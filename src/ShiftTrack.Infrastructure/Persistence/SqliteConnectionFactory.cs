using Microsoft.Data.Sqlite;

namespace ShiftTrack.Infrastructure.Persistence;

public sealed class SqliteConnectionFactory
{
    private readonly AppDataPaths _paths;

    public SqliteConnectionFactory(AppDataPaths paths)
    {
        _paths = paths;
    }

    public SqliteConnection Create()
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = _paths.DatabasePath,
            ForeignKeys = true
        };

        return new SqliteConnection(builder.ToString());
    }
}
