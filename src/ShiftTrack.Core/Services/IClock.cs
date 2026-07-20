namespace ShiftTrack.Core.Services;

public interface IClock
{
    DateTimeOffset Now { get; }
}
