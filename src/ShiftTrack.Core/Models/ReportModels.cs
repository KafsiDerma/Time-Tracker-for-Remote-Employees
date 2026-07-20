namespace ShiftTrack.Core.Models;

public sealed record DailyReportTask(string Title, TimeSpan Duration);

public sealed class DailyReport
{
    public Guid ShiftId { get; init; }
    public DateOnly WorkDate { get; init; }
    public DateTimeOffset ShiftStartedAt { get; init; }
    public DateTimeOffset ShiftEndedAt { get; init; }
    public TimeSpan ShiftDuration { get; init; }
    public TimeSpan TotalTrackedTime { get; init; }
    public TimeSpan UntrackedTime { get; init; }
    public IReadOnlyList<DailyReportTask> Tasks { get; init; } = [];
}
