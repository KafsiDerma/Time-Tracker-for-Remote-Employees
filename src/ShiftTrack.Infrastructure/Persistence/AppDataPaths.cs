namespace ShiftTrack.Infrastructure.Persistence;

public sealed class AppDataPaths
{
    public AppDataPaths()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ShiftTrack");

        Directory.CreateDirectory(root);
        DataDirectory = root;
        DatabasePath = Path.Combine(root, "shifttrack.db");
        LogPath = Path.Combine(root, "shifttrack.log");
    }

    public string DataDirectory { get; }
    public string DatabasePath { get; }
    public string LogPath { get; }
}
