using System.Text;
using ShiftTrack.Core.Models;

namespace ShiftTrack.Core.Services;

public sealed class CsvExportService
{
    public string CreateCsv(DailyReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Work date,Shift start,Shift end,Shift duration,Task title,Task duration");

        if (report.Tasks.Count == 0)
        {
            AppendRow(builder, report, string.Empty, TimeSpan.Zero);
        }
        else
        {
            foreach (var task in report.Tasks)
            {
                AppendRow(builder, report, task.Title, task.Duration);
            }
        }

        return builder.ToString();
    }

    public static string Escape(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\r') || value.Contains('\n'))
        {
            return '"' + value.Replace("\"", "\"\"") + '"';
        }

        return value;
    }

    private static void AppendRow(StringBuilder builder, DailyReport report, string taskTitle, TimeSpan taskDuration)
    {
        var values = new[]
        {
            report.WorkDate.ToString("yyyy-MM-dd"),
            report.ShiftStartedAt.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss"),
            report.ShiftEndedAt.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss"),
            DurationFormatter.Format(report.ShiftDuration),
            taskTitle,
            DurationFormatter.Format(taskDuration)
        };

        builder.AppendLine(string.Join(",", values.Select(Escape)));
    }
}
