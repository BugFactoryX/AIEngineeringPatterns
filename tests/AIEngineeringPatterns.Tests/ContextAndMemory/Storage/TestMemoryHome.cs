namespace AIEngineeringPatterns.Tests.ContextAndMemory.Storage;

internal sealed class TestMemoryHome : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("aipatterns-test-memory-");

    internal string Path => _directory.FullName;

    internal string Database => System.IO.Path.Combine(StorePath, SqliteSessionStore.DatabaseName);

    private string StorePath => System.IO.Path.Combine(Path, SqliteSessionStore.StoreDirectory);

    internal SqliteSessionStore Open() => new(StorePath);

    internal SqliteConnection Connect()
    {
        var settings = new SqliteConnectionStringBuilder { DataSource = Database, Pooling = false };
        var connection = new SqliteConnection(settings.ToString());
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(StorePath))
        {
            foreach (var suffix in new[] { "", "-journal", "-wal", "-shm" })
            {
                File.Delete(Database + suffix);
            }

            Directory.Delete(StorePath);
        }

        _directory.Delete();
    }
}
