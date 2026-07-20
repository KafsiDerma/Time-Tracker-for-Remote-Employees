namespace ShiftTrack.Core.Models;

public sealed class ShiftTask
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ShiftId { get; set; }
    public string Title { get; set; } = string.Empty;
    public TaskTrackingStatus Status { get; set; } = TaskTrackingStatus.NotStarted;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public List<TimingSession> Sessions { get; } = [];
}
