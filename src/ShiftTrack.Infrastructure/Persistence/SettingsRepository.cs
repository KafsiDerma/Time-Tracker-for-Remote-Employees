using ShiftTrack.Core.Models;
using ShiftTrack.Core.Persistence;

namespace ShiftTrack.Infrastructure.Persistence;

public sealed class SettingsRepository : ISettingsRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;

    public SettingsRepository(SqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = """
            SELECT AlwaysOnTop, WindowWidth, WindowHeight, WindowLeft, WindowTop
            FROM AppSettings
            WHERE Id = 1;
            """;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return new AppSettings();
        }

        return new AppSettings
        {
            AlwaysOnTop = reader.GetInt32(0) == 1,
            WindowWidth = reader.IsDBNull(1) ? null : reader.GetDouble(1),
            WindowHeight = reader.IsDBNull(2) ? null : reader.GetDouble(2),
            WindowLeft = reader.IsDBNull(3) ? null : reader.GetDouble(3),
            WindowTop = reader.IsDBNull(4) ? null : reader.GetDouble(4)
        };
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO AppSettings (Id, AlwaysOnTop, WindowWidth, WindowHeight, WindowLeft, WindowTop)
            VALUES (1, $AlwaysOnTop, $WindowWidth, $WindowHeight, $WindowLeft, $WindowTop)
            ON CONFLICT(Id) DO UPDATE SET
                AlwaysOnTop = excluded.AlwaysOnTop,
                WindowWidth = excluded.WindowWidth,
                WindowHeight = excluded.WindowHeight,
                WindowLeft = excluded.WindowLeft,
                WindowTop = excluded.WindowTop;
            """;
        command.Parameters.AddWithValue("$AlwaysOnTop", settings.AlwaysOnTop ? 1 : 0);
        command.Parameters.AddWithValue("$WindowWidth", settings.WindowWidth is null ? DBNull.Value : settings.WindowWidth);
        command.Parameters.AddWithValue("$WindowHeight", settings.WindowHeight is null ? DBNull.Value : settings.WindowHeight);
        command.Parameters.AddWithValue("$WindowLeft", settings.WindowLeft is null ? DBNull.Value : settings.WindowLeft);
        command.Parameters.AddWithValue("$WindowTop", settings.WindowTop is null ? DBNull.Value : settings.WindowTop);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
