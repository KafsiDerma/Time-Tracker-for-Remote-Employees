namespace ShiftTrack.Core.Services;

public interface IAppLogger
{
    void Error(Exception exception, string message);
    void Info(string message);
}
