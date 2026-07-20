using ShiftTrack.Core.Models;
using ShiftTrack.Core.Services;

namespace ShiftTrack.Tests;

public sealed class ReportAndCsvTests
{
    private static readonly DateTimeOffset Start = new(2026, 7, 19, 8, 0, 0, TimeSpan.FromHours(-6));

    [Fact]
    public void Daily_report_totals_are_correct()
    {
        var clock = new FakeClock(Start);
        var tracking = new TimeTrackingService(clock);
        var shift = tracking.StartShift();
        var first = tracking.AddTask(shift, "First");
        var second = tracking.AddTask(shift, "Second");
        tracking.StartOrResumeTask(shift, first.Id);
        clock.Advance(TimeSpan.FromMinutes(30));
        tracking.PauseTask(shift, first.Id);
        tracking.StartOrResumeTask(shift, second.Id);
        clock.Advance(TimeSpan.FromMinutes(20));
        tracking.EndShift(shift);

        var report = new ReportService(clock).Generate(shift);

        Assert.Equal(TimeSpan.FromMinutes(50), report.ShiftDuration);
        Assert.Equal(TimeSpan.FromMinutes(50), report.TotalTrackedTime);
        Assert.Equal(TimeSpan.Zero, report.UntrackedTime);
    }

    [Fact]
    public void Untracked_time_is_calculated_correctly()
    {
        var clock = new FakeClock(Start);
        var tracking = new TimeTrackingService(clock);
        var shift = tracking.StartShift();
        var task = tracking.AddTask(shift, "Task");
        tracking.StartOrResumeTask(shift, task.Id);
        clock.Advance(TimeSpan.FromMinutes(30));
        tracking.PauseTask(shift, task.Id);
        clock.Advance(TimeSpan.FromMinutes(15));
        tracking.EndShift(shift);

        var report = new ReportService(clock).Generate(shift);

        Assert.Equal(TimeSpan.FromMinutes(45), report.ShiftDuration);
        Assert.Equal(TimeSpan.FromMinutes(30), report.TotalTrackedTime);
        Assert.Equal(TimeSpan.FromMinutes(15), report.UntrackedTime);
    }

    [Fact]
    public void Untracked_time_cannot_be_negative()
    {
        var shift = new WorkShift
        {
            Id = Guid.NewGuid(),
            WorkDate = DateOnly.FromDateTime(Start.LocalDateTime),
            StartedAt = Start,
            EndedAt = Start.AddMinutes(10),
            CreatedAt = Start,
            IsClosed = true
        };
        var task = new ShiftTask
        {
            Id = Guid.NewGuid(),
            ShiftId = shift.Id,
            Title = "Imported",
            CreatedAt = Start,
            Status = TaskTrackingStatus.Paused
        };
        task.Sessions.Add(new TimingSession
        {
            TaskId = task.Id,
            StartedAt = Start,
            EndedAt = Start.AddMinutes(20)
        });
        shift.Tasks.Add(task);

        var report = new ReportService(new FakeClock(Start.AddMinutes(10))).Generate(shift);

        Assert.Equal(TimeSpan.Zero, report.UntrackedTime);
    }

    [Fact]
    public void Duration_formatting_handles_shifts_longer_than_24_hours_without_wrapping()
    {
        var formatted = DurationFormatter.Format(TimeSpan.FromHours(27) + TimeSpan.FromMinutes(4) + TimeSpan.FromSeconds(5));

        Assert.Equal("27:04:05", formatted);
    }

    [Fact]
    public void Csv_escaping_works_for_commas_quotation_marks_and_line_breaks()
    {
        var report = new DailyReport
        {
            ShiftId = Guid.NewGuid(),
            WorkDate = new DateOnly(2026, 7, 19),
            ShiftStartedAt = Start,
            ShiftEndedAt = Start.AddHours(1),
            ShiftDuration = TimeSpan.FromHours(1),
            TotalTrackedTime = TimeSpan.FromHours(1),
            UntrackedTime = TimeSpan.Zero,
            Tasks =
            [
                new DailyReportTask("Plan, \"ship\"\r\nreview", TimeSpan.FromHours(1))
            ]
        };

        var csv = new CsvExportService().CreateCsv(report);

        Assert.Contains("\"Plan, \"\"ship\"\"\r\nreview\"", csv);
    }
}
