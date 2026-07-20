using ShiftTrack.Core.Models;

namespace ShiftTrack.Core.Persistence;

public interface IShiftRepository
{
    Task<WorkShift?> GetActiveShiftAsync(CancellationToken cancellationToken = default);
    Task SaveShiftAsync(WorkShift shift, CancellationToken cancellationToken = default);
    Task DeleteTaskAsync(Guid taskId, CancellationToken cancellationToken = default);
}
