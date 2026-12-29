using Microsoft.Data.Sqlite;

namespace nzart_quiz.Services;

/// <summary>
/// Durable statistics storage backed by SQLite.
///
/// Two tables are kept:
///  * question_stats  - one row per question, running correct/wrong/skipped totals.
///  * attempts        - an append-only log, enabling future analytics.
///
/// A skipped question is counted separately from a wrong answer: it does not
/// count against the success rate, but it does mark the question as seen.
///
/// The schema is created and upgraded by <see cref="StatsSchema"/>.
/// </summary>
public sealed class StatsStore : IDisposable
{
    private readonly SqliteConnection _connection;

    public string DatabasePath { get; }

    public StatsStore(string databasePath)
    {
        DatabasePath = databasePath;
        var dir = Path.GetDirectoryName(databasePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        _connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
        }.ToString());
        _connection.Open();

        StatsSchema.Initialize(_connection);
    }

    /// <summary>Default per-user database location, following XDG conventions.</summary>
    public static string DefaultDatabasePath()
    {
        var xdg = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        var baseDir = !string.IsNullOrWhiteSpace(xdg)
            ? xdg
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".local", "share");

        return Path.Combine(baseDir, "nzart-quiz", "stats.db");
    }

    /// <summary>Records one answered question and updates its running totals.</summary>
    /// <param name="qid">Global question id.</param>
    /// <param name="chosen">1-based index of the choice the user selected.</param>
    /// <param name="isCorrect">Whether the selection was correct.</param>
    public void RecordAttempt(string qid, int chosen, bool isCorrect)
    {
        var now = DateTimeOffset.UtcNow.ToString("o");
        using var tx = _connection.BeginTransaction();

        Execute(
            """
            INSERT INTO question_stats(qid, correct, wrong, skipped, last_seen, last_result)
            VALUES ($qid, $c, $w, 0, $ts, $r)
            ON CONFLICT(qid) DO UPDATE SET
                correct     = correct + $c,
                wrong       = wrong + $w,
                last_seen   = $ts,
                last_result = $r;
            """,
            tx,
            ("$qid", qid),
            ("$c", isCorrect ? 1 : 0),
            ("$w", isCorrect ? 0 : 1),
            ("$ts", now),
            ("$r", isCorrect ? 1 : 0));

        Execute(
            """
            INSERT INTO attempts(qid, ts, chosen, correct, skipped)
            VALUES ($qid, $ts, $chosen, $r, 0);
            """,
            tx,
            ("$qid", qid),
            ("$ts", now),
            ("$chosen", chosen),
            ("$r", isCorrect ? 1 : 0));

        tx.Commit();
    }

    /// <summary>
    /// Records that the user skipped a question without answering it. The
    /// question is marked as seen but is not counted as correct or wrong.
    /// </summary>
    /// <param name="qid">Global question id.</param>
    public void RecordSkip(string qid)
    {
        var now = DateTimeOffset.UtcNow.ToString("o");
        using var tx = _connection.BeginTransaction();

        Execute(
            """
            INSERT INTO question_stats(qid, correct, wrong, skipped, last_seen, last_result)
            VALUES ($qid, 0, 0, 1, $ts, NULL)
            ON CONFLICT(qid) DO UPDATE SET
                skipped   = skipped + 1,
                last_seen = $ts;
            """,
            tx,
            ("$qid", qid),
            ("$ts", now));

        // chosen = 0 marks "no choice made"; the skipped flag carries the meaning.
        Execute(
            """
            INSERT INTO attempts(qid, ts, chosen, correct, skipped)
            VALUES ($qid, $ts, 0, 0, 1);
            """,
            tx,
            ("$qid", qid),
            ("$ts", now));

        tx.Commit();
    }

    /// <summary>Returns stats for every question that has been attempted.</summary>
    public IReadOnlyDictionary<string, QuestionStat> GetAllStats()
    {
        var result = new Dictionary<string, QuestionStat>(StringComparer.Ordinal);
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            SELECT qid, correct, wrong, skipped, last_seen, last_result
            FROM question_stats;
            """;
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            result[reader.GetString(0)] = ReadStat(reader);
        return result;
    }

    /// <summary>
    /// Returns stats for a single question. Returns false when the question has
    /// never been attempted, so "no stats" is distinct from "all zero".
    /// </summary>
    public bool TryGetStat(string qid, out QuestionStat stat)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            SELECT qid, correct, wrong, skipped, last_seen, last_result
            FROM question_stats
            WHERE qid = $qid;
            """;
        cmd.Parameters.AddWithValue("$qid", qid);
        using var reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            stat = ReadStat(reader);
            return true;
        }

        stat = null!;
        return false;
    }

    private static QuestionStat ReadStat(SqliteDataReader reader) => new()
    {
        Qid = reader.GetString(0),
        Correct = reader.GetInt32(1),
        Wrong = reader.GetInt32(2),
        Skipped = reader.GetInt32(3),
        LastSeen = reader.IsDBNull(4) ? null : DateTimeOffset.Parse(reader.GetString(4)),
        LastWasCorrect = reader.IsDBNull(5) ? null : reader.GetInt32(5) == 1,
    };

    /// <summary>
    /// Aggregate totals across every recorded attempt, plus the number of
    /// distinct questions seen. Note that the answer counts are totals over
    /// attempts, so they can exceed <see cref="StatsSummary.QuestionsSeen"/>.
    /// </summary>
    public StatsSummary GetOverallSummary()
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            SELECT COALESCE(SUM(correct), 0),
                   COALESCE(SUM(wrong), 0),
                   COALESCE(SUM(skipped), 0),
                   COUNT(*)
            FROM question_stats;
            """;
        using var reader = cmd.ExecuteReader();
        reader.Read();
        return new StatsSummary
        {
            Correct = reader.GetInt32(0),
            Wrong = reader.GetInt32(1),
            Skipped = reader.GetInt32(2),
            QuestionsSeen = reader.GetInt32(3),
        };
    }

    /// <summary>Deletes all recorded statistics, including exam attempts.</summary>
    public void Reset()
    {
        using var tx = _connection.BeginTransaction();
        Execute("DELETE FROM attempts;", tx);
        Execute("DELETE FROM question_stats;", tx);
        Execute("DELETE FROM exam_attempts;", tx);
        tx.Commit();
    }

    /// <summary>Records a completed practice exam.</summary>
    public void RecordExamAttempt(int total, int correct, TimeSpan duration)
    {
        Execute(
            """
            INSERT INTO exam_attempts(ts, total, correct, duration_seconds)
            VALUES ($ts, $total, $correct, $duration);
            """,
            transaction: null,
            ("$ts", DateTimeOffset.UtcNow.ToString("o")),
            ("$total", total),
            ("$correct", correct),
            ("$duration", (long)Math.Round(duration.TotalSeconds)));
    }

    /// <summary>Returns recorded exam attempts, most recent first.</summary>
    public IReadOnlyList<ExamAttempt> GetExamAttempts()
    {
        var result = new List<ExamAttempt>();
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            SELECT ts, total, correct, duration_seconds
            FROM exam_attempts
            ORDER BY id DESC;
            """;
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new ExamAttempt
            {
                Timestamp = DateTimeOffset.Parse(reader.GetString(0)),
                Total = reader.GetInt32(1),
                Correct = reader.GetInt32(2),
                Duration = TimeSpan.FromSeconds(reader.GetInt64(3)),
            });
        }
        return result;
    }

    /// <summary>Runs a non-query command, optionally inside a transaction.</summary>
    private void Execute(
        string sql,
        SqliteTransaction? transaction,
        params (string Name, object? Value)[] parameters)
    {
        using var cmd = _connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = sql;
        foreach (var (name, value) in parameters)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public void Dispose() => _connection.Dispose();
}
