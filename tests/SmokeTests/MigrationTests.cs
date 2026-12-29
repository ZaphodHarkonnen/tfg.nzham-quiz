using Microsoft.Data.Sqlite;
using nzart_quiz.Services;

namespace nzart_quiz.tests;

/// <summary>Checks that an older database is upgraded in place.</summary>
static class MigrationTests
{
    public static void Run(TestRunner runner, TestContext context)
    {
        runner.Group("Schema migration", () =>
        {
            var legacyPath = context.NewDatabasePath();
            using (var legacy = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = legacyPath,
                Mode = SqliteOpenMode.ReadWriteCreate,
            }.ToString()))
            {
                legacy.Open();
                using var create = legacy.CreateCommand();
                create.CommandText = """
                    CREATE TABLE meta (key TEXT PRIMARY KEY, value TEXT NOT NULL);
                    CREATE TABLE question_stats (
                        qid TEXT PRIMARY KEY, correct INTEGER NOT NULL DEFAULT 0,
                        wrong INTEGER NOT NULL DEFAULT 0, last_seen TEXT, last_result INTEGER);
                    CREATE TABLE attempts (
                        id INTEGER PRIMARY KEY AUTOINCREMENT, qid TEXT NOT NULL,
                        ts TEXT NOT NULL, chosen INTEGER NOT NULL, correct INTEGER NOT NULL);
                    INSERT INTO meta(key, value) VALUES ('schema_version', '1');
                    INSERT INTO question_stats(qid, correct, wrong, last_seen, last_result)
                        VALUES ('regulations-1', 5, 2, '2026-01-01T00:00:00+00:00', 1);
                    """;
                create.ExecuteNonQuery();
            }

            using var migrated = new StatsStore(legacyPath);
            var migratedStat = migrated.GetAllStats()["regulations-1"];
            runner.Check("migration keeps existing data", migratedStat.Correct == 5 && migratedStat.Wrong == 2);
            runner.Check("migration adds skipped column defaulting to 0", migratedStat.Skipped == 0);
            migrated.RecordSkip("regulations-1");
            runner.Check("skip works on a migrated database", migrated.GetAllStats()["regulations-1"].Skipped == 1);
        });

        runner.Group("Schema migration edge cases", () =>
        {
            // Already at the current version: data is kept and the version stays.
            var currentPath = context.NewDatabasePath();
            using (var store = new StatsStore(currentPath))
                store.RecordAttempt("regulations-1", 1, isCorrect: true);
            using (var reopened = new StatsStore(currentPath))
                runner.Check("reopening a current database keeps its data",
                    reopened.GetAllStats()["regulations-1"].Correct == 1);

            // A database from a newer build opens and is not downgraded.
            var newerPath = context.NewDatabasePath();
            ExecuteRaw(newerPath, """
                CREATE TABLE meta (key TEXT PRIMARY KEY, value TEXT NOT NULL);
                CREATE TABLE question_stats (
                    qid TEXT PRIMARY KEY, correct INTEGER NOT NULL DEFAULT 0,
                    wrong INTEGER NOT NULL DEFAULT 0, skipped INTEGER NOT NULL DEFAULT 0,
                    last_seen TEXT, last_result INTEGER);
                INSERT INTO meta(key, value) VALUES ('schema_version', '99');
                """);

            using (var store = new StatsStore(newerPath))
                store.RecordAttempt("regulations-1", 1, isCorrect: true);
            runner.Check("a newer-than-supported database is not downgraded",
                ReadSchemaVersion(newerPath) == "99");
        });
    }

    private static void ExecuteRaw(string path, string sql)
    {
        using var connection = new SqliteConnection(ConnectionString(path));
        connection.Open();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static string? ReadSchemaVersion(string path)
    {
        using var connection = new SqliteConnection(ConnectionString(path));
        connection.Open();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT value FROM meta WHERE key = 'schema_version';";
        return cmd.ExecuteScalar() as string;
    }

    private static string ConnectionString(string path) => new SqliteConnectionStringBuilder
    {
        DataSource = path,
        Mode = SqliteOpenMode.ReadWriteCreate,
    }.ToString();
}
