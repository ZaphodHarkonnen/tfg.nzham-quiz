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
/// </summary>
public sealed class StatsStore : IDisposable
{
    private const int SchemaVersion = 3;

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

        Initialize();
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

    private void Initialize()
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            PRAGMA journal_mode = WAL;

            CREATE TABLE IF NOT EXISTS meta (
                key   TEXT PRIMARY KEY,
                value TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS question_stats (
                qid         TEXT PRIMARY KEY,
                correct     INTEGER NOT NULL DEFAULT 0,
                wrong       INTEGER NOT NULL DEFAULT 0,
                skipped     INTEGER NOT NULL DEFAULT 0,
                last_seen   TEXT,
                last_result INTEGER
            );

            CREATE TABLE IF NOT EXISTS attempts (
                id      INTEGER PRIMARY KEY AUTOINCREMENT,
                qid     TEXT NOT NULL,
                ts      TEXT NOT NULL,
                chosen  INTEGER NOT NULL,
                correct INTEGER NOT NULL,
                skipped INTEGER NOT NULL DEFAULT 0
            );

            CREATE INDEX IF NOT EXISTS idx_attempts_qid ON attempts(qid);

            CREATE TABLE IF NOT EXISTS exam_attempts (
                id               INTEGER PRIMARY KEY AUTOINCREMENT,
                ts               TEXT NOT NULL,
                total            INTEGER NOT NULL,
                correct          INTEGER NOT NULL,
                duration_seconds INTEGER NOT NULL
            );

            INSERT OR IGNORE INTO meta(key, value) VALUES ('schema_version', '3');
            """;
        cmd.ExecuteNonQuery();

        Migrate();
    }

    /// <summary>
    /// Brings an older database up to the current schema. Databases created
    /// before skipping existed lack the 'skipped' columns; add them in place.
    /// The exam_attempts table is created by the CREATE TABLE IF NOT EXISTS in
    /// <see cref="Initialize"/>, so it needs no column changes here.
    /// </summary>
    private void Migrate()
    {
        if (!ColumnExists("question_stats", "skipped"))
        {
            using var addStat = _connection.CreateCommand();
            addStat.CommandText =
                "ALTER TABLE question_stats ADD COLUMN skipped INTEGER NOT NULL DEFAULT 0;";
            addStat.ExecuteNonQuery();
        }

        if (!ColumnExists("attempts", "skipped"))
        {
            using var addAttempt = _connection.CreateCommand();
            addAttempt.CommandText =
                "ALTER TABLE attempts ADD COLUMN skipped INTEGER NOT NULL DEFAULT 0;";
            addAttempt.ExecuteNonQuery();
        }

        using var bump = _connection.CreateCommand();
        bump.CommandText =
            "INSERT INTO meta(key, value) VALUES ('schema_version', '3') " +
            "ON CONFLICT(key) DO UPDATE SET value = '3';";
        bump.ExecuteNonQuery();
    }

    private bool ColumnExists(string table, string column)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info({table});";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            // Column 1 is the column name.
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    /// <summary>Records one answered question and updates its running totals.</summary>
    /// <param name="qid">Global question id.</param>
    /// <param name="chosen">1-based index of the choice the user selected.</param>
    /// <param name="isCorrect">Whether the selection was correct.</param>
    public void RecordAttempt(string qid, int chosen, bool isCorrect)
    {
        var now = DateTimeOffset.UtcNow.ToString("o");
        using var tx = _connection.BeginTransaction();

        using (var upsert = _connection.CreateCommand())
        {
            upsert.Transaction = tx;
            upsert.CommandText = """
                INSERT INTO question_stats(qid, correct, wrong, skipped, last_seen, last_result)
                VALUES ($qid, $c, $w, 0, $ts, $r)
                ON CONFLICT(qid) DO UPDATE SET
                    correct     = correct + $c,
                    wrong       = wrong + $w,
                    last_seen   = $ts,
                    last_result = $r;
                """;
            upsert.Parameters.AddWithValue("$qid", qid);
            upsert.Parameters.AddWithValue("$c", isCorrect ? 1 : 0);
            upsert.Parameters.AddWithValue("$w", isCorrect ? 0 : 1);
            upsert.Parameters.AddWithValue("$ts", now);
            upsert.Parameters.AddWithValue("$r", isCorrect ? 1 : 0);
            upsert.ExecuteNonQuery();
        }

        using (var log = _connection.CreateCommand())
        {
            log.Transaction = tx;
            log.CommandText = """
                INSERT INTO attempts(qid, ts, chosen, correct, skipped)
                VALUES ($qid, $ts, $chosen, $r, 0);
                """;
            log.Parameters.AddWithValue("$qid", qid);
            log.Parameters.AddWithValue("$ts", now);
            log.Parameters.AddWithValue("$chosen", chosen);
            log.Parameters.AddWithValue("$r", isCorrect ? 1 : 0);
            log.ExecuteNonQuery();
        }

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

        using (var upsert = _connection.CreateCommand())
        {
            upsert.Transaction = tx;
            upsert.CommandText = """
                INSERT INTO question_stats(qid, correct, wrong, skipped, last_seen, last_result)
                VALUES ($qid, 0, 0, 1, $ts, NULL)
                ON CONFLICT(qid) DO UPDATE SET
                    skipped   = skipped + 1,
                    last_seen = $ts;
                """;
            upsert.Parameters.AddWithValue("$qid", qid);
            upsert.Parameters.AddWithValue("$ts", now);
            upsert.ExecuteNonQuery();
        }

        using (var log = _connection.CreateCommand())
        {
            log.Transaction = tx;
            // chosen = 0 marks "no choice made"; the skipped flag carries the meaning.
            log.CommandText = """
                INSERT INTO attempts(qid, ts, chosen, correct, skipped)
                VALUES ($qid, $ts, 0, 0, 1);
                """;
            log.Parameters.AddWithValue("$qid", qid);
            log.Parameters.AddWithValue("$ts", now);
            log.ExecuteNonQuery();
        }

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
        using (var a = _connection.CreateCommand())
        {
            a.Transaction = tx;
            a.CommandText = "DELETE FROM attempts;";
            a.ExecuteNonQuery();
        }
        using (var b = _connection.CreateCommand())
        {
            b.Transaction = tx;
            b.CommandText = "DELETE FROM question_stats;";
            b.ExecuteNonQuery();
        }
        using (var c = _connection.CreateCommand())
        {
            c.Transaction = tx;
            c.CommandText = "DELETE FROM exam_attempts;";
            c.ExecuteNonQuery();
        }
        tx.Commit();
    }

    /// <summary>Records a completed practice exam.</summary>
    public void RecordExamAttempt(int total, int correct, TimeSpan duration)
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            INSERT INTO exam_attempts(ts, total, correct, duration_seconds)
            VALUES ($ts, $total, $correct, $duration);
            """;
        cmd.Parameters.AddWithValue("$ts", DateTimeOffset.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$total", total);
        cmd.Parameters.AddWithValue("$correct", correct);
        cmd.Parameters.AddWithValue("$duration", (long)Math.Round(duration.TotalSeconds));
        cmd.ExecuteNonQuery();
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

    public void Dispose()
    {
        _connection.Dispose();
    }
}
