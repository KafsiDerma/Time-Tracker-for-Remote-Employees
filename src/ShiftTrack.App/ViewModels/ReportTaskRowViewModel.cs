using ShiftTrack.Core.Models;
using ShiftTrack.Core.Services;

namespace ShiftTrack.App.ViewModels;

public sealed class ReportTaskRowViewModel
{
    public ReportTaskRowViewModel(DailyReportTask task)
    {
        Title = task.Title;
        Duration = DurationFormatter.Format(task.Duration);
    }

    public string Title { get; }
    public string Duration { get; }
}
