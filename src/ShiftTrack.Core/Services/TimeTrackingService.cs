using ShiftTrack.Core.Models;

namespace ShiftTrack.Core.Services;

public sealed class TimeTrackingService
{
    private readonly IClock _clock;

    public TimeTrackingService(IClock clock)
    {
        _clock = clock;
    }

    public WorkShift StartShift()
    {
        var now = _clock.Now;
        return new WorkShift
        {
            Id = Guid.NewGuid(),
            WorkDate = DateOnly.FromDateTime(now.LocalDateTime.Date),
            StartedAt = now,
            CreatedAt = now,
            IsClosed = false
        };
    }

    public ShiftTask AddTask(WorkShift shift, string title)
    {
        EnsureOpenShift(shift);

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Task title cannot be blank.", nameof(title));
        }

        var now = _clock.Now;
        var task = new ShiftTask
        {
            Id = Guid.NewGuid(),
            ShiftId = shift.Id,
            Title = title.Trim(),
            CreatedAt = now,
            Status = TaskTrackingStatus.NotStarted
        };

        shift.Tasks.Add(task);
        return task;
    }

    public void StartOrResumeTask(WorkShift shift, Guid taskId)
    {
        EnsureOpenShift(shift);

        var task = FindTask(shift, taskId);
        if (task.Status == TaskTrackingStatus.Completed)
        {
            throw new InvalidOperationException("Completed tasks cannot be started.");
        }

        if (task.Sessions.Any(s => s.EndedAt is null))
        {
            task.Status = TaskTrackingStatus.Running;
            return;
        }

        var now = _clock.Now;
        task.Sessions.Add(new TimingSession
        {
            Id = Guid.NewGuid(),
            TaskId = task.Id,
            StartedAt = now
        });
        task.Status = TaskTrackingStatus.Running;
        task.CompletedAt = null;
    }

    public void PauseTask(WorkShift shift, Guid taskId)
    {
        var task = FindTask(shift, taskId);
        PauseTask(task, _clock.Now);
    }

    public void CompleteTask(WorkShift shift, Guid taskId)
    {
        EnsureOpenShift(shift);

        var task = FindTask(shift, taskId);
        var now = _clock.Now;
        PauseTask(task, now);
        task.Status = TaskTrackingStatus.Completed;
        task.CompletedAt = now;
    }

    public void EndShift(WorkShift shift)
    {
        EnsureOpenShift(shift);

        var now = _clock.Now;
        foreach (var task in shift.Tasks.Where(t => t.Status == TaskTrackingStatus.Running || t.Sessions.Any(s => s.EndedAt is null)))
        {
            PauseTask(task, now);
        }

        shift.EndedAt = now;
        shift.IsClosed = true;
    }

    public void PauseRunningTasks(WorkShift shift)
    {
        var now = _clock.Now;
        foreach (var task in shift.Tasks.Where(t => t.Status == TaskTrackingStatus.Running || t.Sessions.Any(s => s.EndedAt is null)))
        {
            PauseTask(task, now);
        }
    }

    public void RecoverAfterRestart(WorkShift shift)
    {
        var now = _clock.Now;
        foreach (var task in shift.Tasks)
        {
            foreach (var session in task.Sessions.Where(s => s.EndedAt is null))
            {
                session.EndedAt = now;
            }

            if (task.Status == TaskTrackingStatus.Completed)
            {
                continue;
            }

            task.Status = task.Sessions.Count == 0 ? TaskTrackingStatus.NotStarted : TaskTrackingStatus.Paused;
        }
    }

    public TimeSpan GetShiftElapsed(WorkShift shift)
    {
        var end = shift.EndedAt ?? _clock.Now;
        return Clamp(end - shift.StartedAt);
    }

    public TimeSpan GetTaskDuration(ShiftTask task)
    {
        return GetTaskDuration(task, _clock.Now);
    }

    public static TimeSpan GetTaskDuration(ShiftTask task, DateTimeOffset now)
    {
        var total = TimeSpan.Zero;
        foreach (var session in task.Sessions)
        {
            var end = session.EndedAt ?? now;
            total += Clamp(end - session.StartedAt);
        }

        return total;
    }

    public bool HasTrackedTime(ShiftTask task) => GetTaskDuration(task) > TimeSpan.Zero;

    private static void PauseTask(ShiftTask task, DateTimeOffset endedAt)
    {
        foreach (var session in task.Sessions.Where(s => s.EndedAt is null))
        {
            session.EndedAt = endedAt;
        }

        if (task.Status != TaskTrackingStatus.Completed)
        {
            task.Status = task.Sessions.Count == 0 ? TaskTrackingStatus.NotStarted : TaskTrackingStatus.Paused;
        }
    }

    private static ShiftTask FindTask(WorkShift shift, Guid taskId)
    {
        return shift.Tasks.FirstOrDefault(t => t.Id == taskId)
            ?? throw new InvalidOperationException("Task was not found.");
    }

    private static void EnsureOpenShift(WorkShift shift)
    {
        if (shift.IsClosed)
        {
            throw new InvalidOperationException("This shift is closed.");
        }
    }

    private static TimeSpan Clamp(TimeSpan duration) => duration < TimeSpan.Zero ? TimeSpan.Zero : duration;
}
