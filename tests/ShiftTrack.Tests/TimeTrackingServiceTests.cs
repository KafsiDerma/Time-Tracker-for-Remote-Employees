using ShiftTrack.Core.Models;
using ShiftTrack.Core.Services;

namespace ShiftTrack.Tests;

public sealed class TimeTrackingServiceTests
{
    private static readonly DateTimeOffset Start = new(2026, 7, 19, 8, 0, 0, TimeSpan.FromHours(-6));

    [Fact]
    public void Starting_a_shift_records_its_start_time()
    {
        var clock = new FakeClock(Start);
        var service = new TimeTrackingService(clock);

        var shift = service.StartShift();

        Assert.Equal(Start, shift.StartedAt);
        Assert.False(shift.IsClosed);
    }

    [Fact]
    public void Starting_a_task_creates_a_timing_session()
    {
        var clock = new FakeClock(Start);
        var service = new TimeTrackingService(clock);
        var shift = service.StartShift();
        var task = service.AddTask(shift, "Email");

        service.StartOrResumeTask(shift, task.Id);

        Assert.Single(task.Sessions);
        Assert.Equal(Start, task.Sessions[0].StartedAt);
        Assert.Null(task.Sessions[0].EndedAt);
        Assert.Equal(TaskTrackingStatus.Running, task.Status);
    }

    [Fact]
    public void Pausing_a_task_accumulates_the_correct_duration()
    {
        var clock = new FakeClock(Start);
        var service = new TimeTrackingService(clock);
        var shift = service.StartShift();
        var task = service.AddTask(shift, "Build");
        service.StartOrResumeTask(shift, task.Id);

        clock.Advance(TimeSpan.FromMinutes(42));
        service.PauseTask(shift, task.Id);

        Assert.Equal(TimeSpan.FromMinutes(42), service.GetTaskDuration(task));
        Assert.Equal(TaskTrackingStatus.Paused, task.Status);
    }

    [Fact]
    public void Resuming_a_task_creates_another_timing_session()
    {
        var clock = new FakeClock(Start);
        var service = new TimeTrackingService(clock);
        var shift = service.StartShift();
        var task = service.AddTask(shift, "Review");
        service.StartOrResumeTask(shift, task.Id);
        clock.Advance(TimeSpan.FromMinutes(10));
        service.PauseTask(shift, task.Id);

        clock.Advance(TimeSpan.FromMinutes(5));
        service.StartOrResumeTask(shift, task.Id);

        Assert.Equal(2, task.Sessions.Count);
        Assert.Equal(TaskTrackingStatus.Running, task.Status);
    }

    [Fact]
    public void Starting_a_second_task_keeps_the_first_task_running()
    {
        var clock = new FakeClock(Start);
        var service = new TimeTrackingService(clock);
        var shift = service.StartShift();
        var first = service.AddTask(shift, "First");
        var second = service.AddTask(shift, "Second");
        service.StartOrResumeTask(shift, first.Id);

        clock.Advance(TimeSpan.FromMinutes(12));
        service.StartOrResumeTask(shift, second.Id);

        Assert.Equal(TaskTrackingStatus.Running, first.Status);
        Assert.Equal(TimeSpan.FromMinutes(12), service.GetTaskDuration(first));
        Assert.Equal(TaskTrackingStatus.Running, second.Status);
        Assert.Null(first.Sessions[0].EndedAt);
    }

    [Fact]
    public void Multiple_tasks_can_run_at_once()
    {
        var clock = new FakeClock(Start);
        var service = new TimeTrackingService(clock);
        var shift = service.StartShift();
        var first = service.AddTask(shift, "First");
        var second = service.AddTask(shift, "Second");

        service.StartOrResumeTask(shift, first.Id);
        service.StartOrResumeTask(shift, second.Id);

        Assert.Equal(2, shift.Tasks.Count(t => t.Status == TaskTrackingStatus.Running));
        Assert.Equal(2, shift.Tasks.SelectMany(t => t.Sessions).Count(s => s.EndedAt is null));
    }

    [Fact]
    public void Completing_a_running_task_stops_its_timer()
    {
        var clock = new FakeClock(Start);
        var service = new TimeTrackingService(clock);
        var shift = service.StartShift();
        var task = service.AddTask(shift, "Deploy");
        service.StartOrResumeTask(shift, task.Id);

        clock.Advance(TimeSpan.FromMinutes(7));
        service.CompleteTask(shift, task.Id);

        Assert.Equal(TaskTrackingStatus.Completed, task.Status);
        Assert.NotNull(task.CompletedAt);
        Assert.All(task.Sessions, s => Assert.NotNull(s.EndedAt));
        Assert.Equal(TimeSpan.FromMinutes(7), service.GetTaskDuration(task));
    }

    [Fact]
    public void Ending_the_day_stops_the_active_task()
    {
        var clock = new FakeClock(Start);
        var service = new TimeTrackingService(clock);
        var shift = service.StartShift();
        var task = service.AddTask(shift, "Calls");
        service.StartOrResumeTask(shift, task.Id);

        clock.Advance(TimeSpan.FromHours(1));
        service.EndShift(shift);

        Assert.True(shift.IsClosed);
        Assert.Equal(TaskTrackingStatus.Paused, task.Status);
        Assert.All(task.Sessions, s => Assert.NotNull(s.EndedAt));
    }

    [Fact]
    public void Task_with_multiple_sessions_reports_the_sum_of_all_sessions()
    {
        var clock = new FakeClock(Start);
        var service = new TimeTrackingService(clock);
        var shift = service.StartShift();
        var task = service.AddTask(shift, "Coding");
        service.StartOrResumeTask(shift, task.Id);
        clock.Advance(TimeSpan.FromMinutes(15));
        service.PauseTask(shift, task.Id);
        clock.Advance(TimeSpan.FromMinutes(10));
        service.StartOrResumeTask(shift, task.Id);
        clock.Advance(TimeSpan.FromMinutes(20));
        service.PauseTask(shift, task.Id);

        Assert.Equal(TimeSpan.FromMinutes(35), service.GetTaskDuration(task));
    }

    [Fact]
    public void Restart_recovery_returns_tasks_in_a_paused_state()
    {
        var clock = new FakeClock(Start);
        var service = new TimeTrackingService(clock);
        var shift = service.StartShift();
        var task = service.AddTask(shift, "Focus");
        service.StartOrResumeTask(shift, task.Id);

        clock.Advance(TimeSpan.FromMinutes(3));
        service.RecoverAfterRestart(shift);

        Assert.Equal(TaskTrackingStatus.Paused, task.Status);
        Assert.All(task.Sessions, s => Assert.NotNull(s.EndedAt));
        Assert.False(shift.IsClosed);
    }
}
