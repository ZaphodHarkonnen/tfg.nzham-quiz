using Microsoft.Data.Sqlite;

namespace nzart_quiz.Services;

/// <summary>
/// Creates and migrates the statistics database schema. It is kept apart from
/// <see cref="StatsStore"/> so "how the database is shaped" is separate from
/// "how it is read and written". Upgrades move one version at a time, driven by
/// the stored schema version, so an older database is brought forward in place
/// without losing data.
/// </summary>
internal static class StatsSchema
{
    /// <summary>Schema version written by the current build.</summary>
    public const int Version = 3;

    /// <summary>Creates the tables on a fresh database and upgrades an old one.</summary>
    public static void Initialize(SqliteConnection connection)
    {
        using (var cmd = connection.CreateCommand())
        {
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
                """;
            cmd.ExecuteNonQuery();
        }

        Migrate(connection);
    }

    /// <summary>
    /// Brings an existing database up to <see cref="Version"/>, one step at a
    /// time. A fresh database reports version 0 and runs every step. Version 2
    /// added the 'skipped' columns to databases created before skipping existed;
    /// version 3 added the exam_attempts table, which the CREATE TABLE IF NOT
    /// EXISTS above already creates, so it needs no step here. A database from a
    /// newer build is left as it is rather than downgraded.
    /// </summary>
    private static void Migrate(SqliteConnection connection)
    {
        var version = ReadVersion(connection);

        if (version < 2)
        {
            AddColumnIfMissing(connection, "question_stats", "skipped");
            AddColumnIfMissing(connection, "attempts", "skipped");
        }

        if (version < Version)
            WriteVersion(connection, Version);
    }

    private static int ReadVersion(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT value FROM meta WHERE key = 'schema_version';";
        return cmd.ExecuteScalar() is string value && int.TryParse(value, out var version)
            ? version
            : 0;
    }

    private static void WriteVersion(SqliteConnection connection, int version)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText =
            "INSERT INTO meta(key, value) VALUES ('schema_version', $version) " +
            "ON CONFLICT(key) DO UPDATE SET value = $version;";
        cmd.Parameters.AddWithValue("$version", version.ToString());
        cmd.ExecuteNonQuery();
    }

    private static void AddColumnIfMissing(SqliteConnection connection, string table, string column)
    {
        if (ColumnExists(connection, table, column))
            return;

        using var cmd = connection.CreateCommand();
        cmd.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} INTEGER NOT NULL DEFAULT 0;";
        cmd.ExecuteNonQuery();
    }

    private static bool ColumnExists(SqliteConnection connection, string table, string column)
    {
        using var cmd = connection.CreateCommand();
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
}
