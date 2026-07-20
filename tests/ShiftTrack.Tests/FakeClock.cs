using ShiftTrack.Core.Services;

namespace ShiftTrack.Tests;

public sealed class FakeClock : IClock
{
    public FakeClock(DateTimeOffset start)
    {
        Now = start;
    }

    public DateTimeOffset Now { get; private set; }

    public void Advance(TimeSpan duration)
    {
        Now = Now.Add(duration);
    }
}
