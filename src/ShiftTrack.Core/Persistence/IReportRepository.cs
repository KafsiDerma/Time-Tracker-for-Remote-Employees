using ShiftTrack.Core.Models;

namespace ShiftTrack.Core.Persistence;

public interface IReportRepository
{
    Task SaveReportAsync(DailyReport report, string text, CancellationToken cancellationToken = default);
}
