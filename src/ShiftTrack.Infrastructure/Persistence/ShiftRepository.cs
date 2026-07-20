using Microsoft.Data.Sqlite;
using ShiftTrack.Core.Models;
using ShiftTrack.Core.Persistence;

namespace ShiftTrack.Infrastructure.Persistence;

public sealed class ShiftRepository : IShiftRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;

    public ShiftRepository(SqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<WorkShift?> GetActiveShiftAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);

        var shiftCommand = connection.CreateCommand();
        shiftCommand.CommandText = """
            SELECT Id, WorkDate, StartedAt, EndedAt, IsClosed, CreatedAt
            FROM Shifts
            WHERE IsClosed = 0
            ORDER BY StartedAt DESC
            LIMIT 1;
            """;

        await using var reader = await shiftCommand.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var shift = ReadShift(reader);
        await reader.DisposeAsync();

        await LoadTasksAsync(connection, shift, cancellationToken);
        return shift;
    }

    public async Task SaveShiftAsync(WorkShift shift, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var sqliteTransaction = (SqliteTransaction)transaction;

        var shiftCommand = connection.CreateCommand();
        shiftCommand.Transaction = sqliteTransaction;
        shiftCommand.CommandText = """
            INSERT INTO Shifts (Id, WorkDate, StartedAt, EndedAt, IsClosed, CreatedAt)
            VALUES ($Id, $WorkDate, $StartedAt, $EndedAt, $IsClosed, $CreatedAt)
            ON CONFLICT(Id) DO UPDATE SET
                WorkDate = excluded.WorkDate,
                StartedAt = excluded.StartedAt,
                EndedAt = excluded.EndedAt,
                IsClosed = excluded.IsClosed,
                CreatedAt = excluded.CreatedAt;
            """;
        Add(shiftCommand, "$Id", shift.Id.ToString());
        Add(shiftCommand, "$WorkDate", shift.WorkDate.ToString("yyyy-MM-dd"));
        Add(shiftCommand, "$StartedAt", shift.StartedAt.ToString("O"));
        Add(shiftCommand, "$EndedAt", shift.EndedAt?.ToString("O"));
        Add(shiftCommand, "$IsClosed", shift.IsClosed ? 1 : 0);
        Add(shiftCommand, "$CreatedAt", shift.CreatedAt.ToString("O"));
        await shiftCommand.ExecuteNonQueryAsync(cancellationToken);

        foreach (var task in shift.Tasks)
        {
            await SaveTaskAsync(connection, sqliteTransaction, task, cancellationToken);
            foreach (var session in task.Sessions)
            {
                await SaveSessionAsync(connection, sqliteTransaction, session, cancellationToken);
            }
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DeleteTaskAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Tasks WHERE Id = $Id;";
        Add(command, "$Id", taskId.ToString());
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task SaveTaskAsync(SqliteConnection connection, SqliteTransaction transaction, ShiftTask task, CancellationToken cancellationToken)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO Tasks (Id, ShiftId, Title, Status, CreatedAt, CompletedAt)
            VALUES ($Id, $ShiftId, $Title, $Status, $CreatedAt, $CompletedAt)
            ON CONFLICT(Id) DO UPDATE SET
                ShiftId = excluded.ShiftId,
                Title = excluded.Title,
                Status = excluded.Status,
                CreatedAt = excluded.CreatedAt,
                CompletedAt = excluded.CompletedAt;
            """;
        Add(command, "$Id", task.Id.ToString());
        Add(command, "$ShiftId", task.ShiftId.ToString());
        Add(command, "$Title", task.Title);
        Add(command, "$Status", (int)task.Status);
        Add(command, "$CreatedAt", task.CreatedAt.ToString("O"));
        Add(command, "$CompletedAt", task.CompletedAt?.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task SaveSessionAsync(SqliteConnection connection, SqliteTransaction transaction, TimingSession session, CancellationToken cancellationToken)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO TaskSessions (Id, TaskId, StartedAt, EndedAt)
            VALUES ($Id, $TaskId, $StartedAt, $EndedAt)
            ON CONFLICT(Id) DO UPDATE SET
                TaskId = excluded.TaskId,
                StartedAt = excluded.StartedAt,
                EndedAt = excluded.EndedAt;
            """;
        Add(command, "$Id", session.Id.ToString());
        Add(command, "$TaskId", session.TaskId.ToString());
        Add(command, "$StartedAt", session.StartedAt.ToString("O"));
        Add(command, "$EndedAt", session.EndedAt?.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task LoadTasksAsync(SqliteConnection connection, WorkShift shift, CancellationToken cancellationToken)
    {
        var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, ShiftId, Title, Status, CreatedAt, CompletedAt
            FROM Tasks
            WHERE ShiftId = $ShiftId
            ORDER BY CreatedAt;
            """;
        Add(command, "$ShiftId", shift.Id.ToString());

        var tasks = new List<ShiftTask>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            tasks.Add(ReadTask(reader));
        }

        await reader.DisposeAsync();

        foreach (var task in tasks)
        {
            await LoadSessionsAsync(connection, task, cancellationToken);
            shift.Tasks.Add(task);
        }
    }

    private static async Task LoadSessionsAsync(SqliteConnection connection, ShiftTask task, CancellationToken cancellationToken)
    {
        var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, TaskId, StartedAt, EndedAt
            FROM TaskSessions
            WHERE TaskId = $TaskId
            ORDER BY StartedAt;
            """;
        Add(command, "$TaskId", task.Id.ToString());

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            task.Sessions.Add(ReadSession(reader));
        }
    }

    private static WorkShift ReadShift(SqliteDataReader reader)
    {
        return new WorkShift
        {
            Id = Guid.Parse(reader.GetString(0)),
            WorkDate = DateOnly.Parse(reader.GetString(1)),
            StartedAt = DateTimeOffset.Parse(reader.GetString(2)),
            EndedAt = reader.IsDBNull(3) ? null : DateTimeOffset.Parse(reader.GetString(3)),
            IsClosed = reader.GetInt32(4) == 1,
            CreatedAt = DateTimeOffset.Parse(reader.GetString(5))
        };
    }

    private static ShiftTask ReadTask(SqliteDataReader reader)
    {
        return new ShiftTask
        {
            Id = Guid.Parse(reader.GetString(0)),
            ShiftId = Guid.Parse(reader.GetString(1)),
            Title = reader.GetString(2),
            Status = (TaskTrackingStatus)reader.GetInt32(3),
            CreatedAt = DateTimeOffset.Parse(reader.GetString(4)),
            CompletedAt = reader.IsDBNull(5) ? null : DateTimeOffset.Parse(reader.GetString(5))
        };
    }

    private static TimingSession ReadSession(SqliteDataReader reader)
    {
        return new TimingSession
        {
            Id = Guid.Parse(reader.GetString(0)),
            TaskId = Guid.Parse(reader.GetString(1)),
            StartedAt = DateTimeOffset.Parse(reader.GetString(2)),
            EndedAt = reader.IsDBNull(3) ? null : DateTimeOffset.Parse(reader.GetString(3))
        };
    }

    private static void Add(SqliteCommand command, string name, object? value)
    {
        command.Parameters.AddWithValue(name, value ?? DBNull.Value);
    }
}
