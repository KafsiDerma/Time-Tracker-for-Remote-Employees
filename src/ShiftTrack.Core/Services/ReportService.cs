using System.Text;
using ShiftTrack.Core.Models;

namespace ShiftTrack.Core.Services;

public sealed class ReportService
{
    private readonly IClock _clock;

    public ReportService(IClock clock)
    {
        _clock = clock;
    }

    public DailyReport Generate(WorkShift shift)
    {
        var endedAt = shift.EndedAt ?? _clock.Now;
        var shiftDuration = Clamp(endedAt - shift.StartedAt);
        var taskRows = shift.Tasks
            .OrderBy(t => t.CreatedAt)
            .Select(t => new DailyReportTask(t.Title, TimeTrackingService.GetTaskDuration(t, endedAt)))
            .ToList();
        var tracked = taskRows.Aggregate(TimeSpan.Zero, (total, row) => total + row.Duration);

        return new DailyReport
        {
            ShiftId = shift.Id,
            WorkDate = shift.WorkDate,
            ShiftStartedAt = shift.StartedAt,
            ShiftEndedAt = endedAt,
            ShiftDuration = shiftDuration,
            TotalTrackedTime = tracked,
            UntrackedTime = Clamp(shiftDuration - tracked),
            Tasks = taskRows
        };
    }

    public string ToPlainText(DailyReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"ShiftTrack report - {report.WorkDate:yyyy-MM-dd}");
        builder.AppendLine($"Shift start: {report.ShiftStartedAt.LocalDateTime:g}");
        builder.AppendLine($"Shift end: {report.ShiftEndedAt.LocalDateTime:g}");
        builder.AppendLine($"Shift duration: {DurationFormatter.Format(report.ShiftDuration)}");
        builder.AppendLine($"Tracked task time: {DurationFormatter.Format(report.TotalTrackedTime)}");
        builder.AppendLine($"Untracked shift time: {DurationFormatter.Format(report.UntrackedTime)}");
        builder.AppendLine();
        builder.AppendLine("Tasks");

        foreach (var task in report.Tasks)
        {
            builder.AppendLine($"{task.Title}: {DurationFormatter.Format(task.Duration)}");
        }

        return builder.ToString();
    }

    private static TimeSpan Clamp(TimeSpan duration) => duration < TimeSpan.Zero ? TimeSpan.Zero : duration;
}
