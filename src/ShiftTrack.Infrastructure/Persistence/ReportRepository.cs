using ShiftTrack.Core.Models;
using ShiftTrack.Core.Persistence;

namespace ShiftTrack.Infrastructure.Persistence;

public sealed class ReportRepository : IReportRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;

    public ReportRepository(SqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task SaveReportAsync(DailyReport report, string text, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO DailyReports (Id, ShiftId, WorkDate, GeneratedAt, ReportText)
            VALUES ($Id, $ShiftId, $WorkDate, $GeneratedAt, $ReportText);
            """;
        command.Parameters.AddWithValue("$Id", Guid.NewGuid().ToString());
        command.Parameters.AddWithValue("$ShiftId", report.ShiftId.ToString());
        command.Parameters.AddWithValue("$WorkDate", report.WorkDate.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$GeneratedAt", DateTimeOffset.Now.ToString("O"));
        command.Parameters.AddWithValue("$ReportText", text);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
