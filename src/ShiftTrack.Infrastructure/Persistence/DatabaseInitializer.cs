namespace ShiftTrack.Infrastructure.Persistence;

public sealed class DatabaseInitializer
{
    private readonly SqliteConnectionFactory _connectionFactory;

    public DatabaseInitializer(SqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA journal_mode=WAL;

            CREATE TABLE IF NOT EXISTS Shifts (
                Id TEXT PRIMARY KEY,
                WorkDate TEXT NOT NULL,
                StartedAt TEXT NOT NULL,
                EndedAt TEXT NULL,
                IsClosed INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Tasks (
                Id TEXT PRIMARY KEY,
                ShiftId TEXT NOT NULL,
                Title TEXT NOT NULL,
                Status INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL,
                CompletedAt TEXT NULL,
                FOREIGN KEY (ShiftId) REFERENCES Shifts(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS TaskSessions (
                Id TEXT PRIMARY KEY,
                TaskId TEXT NOT NULL,
                StartedAt TEXT NOT NULL,
                EndedAt TEXT NULL,
                FOREIGN KEY (TaskId) REFERENCES Tasks(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS AppSettings (
                Id INTEGER PRIMARY KEY CHECK (Id = 1),
                AlwaysOnTop INTEGER NOT NULL,
                WindowWidth REAL NULL,
                WindowHeight REAL NULL,
                WindowLeft REAL NULL,
                WindowTop REAL NULL
            );

            CREATE TABLE IF NOT EXISTS DailyReports (
                Id TEXT PRIMARY KEY,
                ShiftId TEXT NOT NULL,
                WorkDate TEXT NOT NULL,
                GeneratedAt TEXT NOT NULL,
                ReportText TEXT NOT NULL,
                FOREIGN KEY (ShiftId) REFERENCES Shifts(Id) ON DELETE CASCADE
            );
            """;

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
