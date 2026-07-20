using ShiftTrack.Core.Services;
using ShiftTrack.Infrastructure.Persistence;

namespace ShiftTrack.Infrastructure.Diagnostics;

public sealed class FileLogger : IAppLogger
{
    private readonly string _logPath;
    private readonly object _sync = new();

    public FileLogger(AppDataPaths paths)
    {
        _logPath = paths.LogPath;
    }

    public void Error(Exception exception, string message)
    {
        Write($"ERROR {message}{Environment.NewLine}{exception}");
    }

    public void Info(string message)
    {
        Write($"INFO {message}");
    }

    private void Write(string message)
    {
        try
        {
            lock (_sync)
            {
                File.AppendAllText(_logPath, $"{DateTimeOffset.Now:O} {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Logging must never crash the application.
        }
    }
}
