namespace AIEngineeringPatterns.Patterns.ContextAndMemory.Storage;

internal sealed class TemporaryMemoryDirectory : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("aipatterns-memory-");

    internal string Path => _directory.FullName;

    public void Dispose()
    {
        try
        {
            var database = System.IO.Path.Combine(Path, SqliteSessionStore.DatabaseName);
            foreach (var suffix in new[] { "", "-journal", "-wal", "-shm" })
            {
                File.Delete(database + suffix);
            }

            _directory.Delete();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // The operating system's temporary directory owns any remaining synthetic data.
        }
    }
}
