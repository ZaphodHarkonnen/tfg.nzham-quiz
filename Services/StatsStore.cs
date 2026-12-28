using Microsoft.Data.Sqlite;

namespace nzart_quiz.Services;

/// <summary>
/// Durable statistics storage backed by SQLite.
///
/// Two tables are kept:
///  * question_stats  - one row per question, running correct/wrong totals.
///  * attempts        - an append-only log, enabling future analytics.
/// </summary>
public sealed class StatsStore : IDisposable
{
    private const int SchemaVersion = 1;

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
                last_seen   TEXT,
                last_result INTEGER
            );

            CREATE TABLE IF NOT EXISTS attempts (
                id      INTEGER PRIMARY KEY AUTOINCREMENT,
                qid     TEXT NOT NULL,
                ts      TEXT NOT NULL,
                chosen  INTEGER NOT NULL,
                correct INTEGER NOT NULL
            );

            CREATE INDEX IF NOT EXISTS idx_attempts_qid ON attempts(qid);

            INSERT OR IGNORE INTO meta(key, value) VALUES ('schema_version', '1');
            """;
        cmd.ExecuteNonQuery();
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
                INSERT INTO question_stats(qid, correct, wrong, last_seen, last_result)
                VALUES ($qid, $c, $w, $ts, $r)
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
                INSERT INTO attempts(qid, ts, chosen, correct)
                VALUES ($qid, $ts, $chosen, $r);
                """;
            log.Parameters.AddWithValue("$qid", qid);
            log.Parameters.AddWithValue("$ts", now);
            log.Parameters.AddWithValue("$chosen", chosen);
            log.Parameters.AddWithValue("$r", isCorrect ? 1 : 0);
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
            SELECT qid, correct, wrong, last_seen, last_result
            FROM question_stats;
            """;
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            result[reader.GetString(0)] = new QuestionStat
            {
                Qid = reader.GetString(0),
                Correct = reader.GetInt32(1),
                Wrong = reader.GetInt32(2),
                LastSeen = reader.IsDBNull(3) ? null : DateTimeOffset.Parse(reader.GetString(3)),
                LastWasCorrect = reader.IsDBNull(4) ? null : reader.GetInt32(4) == 1,
            };
        }
        return result;
    }

    /// <summary>Aggregate totals across every recorded attempt.</summary>
    public StatsSummary GetOverallSummary()
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            SELECT COALESCE(SUM(correct), 0),
                   COALESCE(SUM(wrong), 0),
                   COUNT(*)
            FROM question_stats;
            """;
        using var reader = cmd.ExecuteReader();
        reader.Read();
        return new StatsSummary
        {
            Correct = reader.GetInt32(0),
            Wrong = reader.GetInt32(1),
            QuestionsAttempted = reader.GetInt32(2),
        };
    }

    /// <summary>Deletes all recorded statistics.</summary>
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
        tx.Commit();
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}
