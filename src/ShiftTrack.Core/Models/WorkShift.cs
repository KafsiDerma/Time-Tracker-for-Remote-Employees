namespace ShiftTrack.Core.Models;

public sealed class WorkShift
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly WorkDate { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public bool IsClosed { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public List<ShiftTask> Tasks { get; } = [];
}
