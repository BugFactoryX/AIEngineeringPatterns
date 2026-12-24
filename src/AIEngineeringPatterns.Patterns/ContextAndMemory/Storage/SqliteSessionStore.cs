namespace AIEngineeringPatterns.Patterns.ContextAndMemory.Storage;

internal sealed class SqliteSessionStore(string directory) : IMemoryStore
{
    internal const string DatabaseName = "sessions.sqlite3";
    internal const string HomeVariable = "AIPATTERNS_MEMORY_HOME";
    internal const string StoreDirectory = "context-memory-v1";
    private const int ApplicationId = 0x4149504D;
    private const int SchemaVersion = 1;
    private const int BusyTimeoutSeconds = 1;
    private const int MaximumSnapshotBytes = 65_536;
    private const UnixFileMode PrivateDirectory = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    private const string TableSql = """
        CREATE TABLE sessions (
            owner INTEGER NOT NULL,
            session_id TEXT NOT NULL,
            expires_at INTEGER NOT NULL,
            snapshot TEXT NOT NULL,
            PRIMARY KEY (owner, session_id)
        ) STRICT
        """;
    private static readonly JsonSerializerOptions StorageJson = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        PropertyNameCaseInsensitive = false,
        AllowDuplicateProperties = false,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };

    internal static SqliteSessionStore ForLocalApplication()
    {
        var applicationData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.DoNotVerify);
        var root = Environment.GetEnvironmentVariable(HomeVariable) ??
            (applicationData.Length == 0 ? "" : Path.Combine(applicationData, "AIEngineeringPatterns"));
        return new SqliteSessionStore(Path.Combine(RequireLocalDirectory(root), StoreDirectory));
    }

    public SessionSnapshot Read(SessionScope scope, DateTimeOffset now, CancellationToken cancellationToken)
    {
        MemoryPolicy.RequireScope(scope);
        return InTransaction(false, SessionSnapshot.Empty(scope), now, cancellationToken, (connection, transaction) =>
            ReadSnapshot(connection, transaction, scope));
    }

    public SessionSnapshot Replace(SessionSnapshot expected, IReadOnlyList<ConversationTurn> turns, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var scope = expected.Scope;
        MemoryPolicy.RequireScope(scope);
        return InTransaction(true, SessionSnapshot.Empty(scope), now, cancellationToken, (connection, transaction) =>
        {
            var current = ReadSnapshot(connection, transaction, scope);
            if (current.Revision == Guid.Empty)
            {
                using var count = Command(connection, transaction, "SELECT count(*) FROM sessions");
                if (count.ExecuteScalar() is long rows && rows >= MemoryPolicy.MaximumSessions)
                {
                    throw MemoryPolicy.CapacityExceeded();
                }
            }

            var replacement = MemoryPolicy.Replacement(current, expected, turns, now);
            var payload = JsonSerializer.Serialize(replacement, StorageJson);
            if (Encoding.UTF8.GetByteCount(payload) > MaximumSnapshotBytes)
            {
                throw MemoryPolicy.CapacityExceeded();
            }

            using var command = ScopedCommand(connection, transaction, scope, """
                INSERT INTO sessions (owner, session_id, expires_at, snapshot) VALUES ($owner, $session, $expires, $snapshot)
                ON CONFLICT (owner, session_id) DO UPDATE SET expires_at = excluded.expires_at, snapshot = excluded.snapshot
                """);
            command.Parameters.AddWithValue("$expires", replacement.ExpiresAt);
            command.Parameters.AddWithValue("$snapshot", payload);
            cancellationToken.ThrowIfCancellationRequested();
            command.ExecuteNonQuery();
            return replacement;
        });
    }

    public bool Delete(SessionScope scope, DateTimeOffset now, CancellationToken cancellationToken)
    {
        MemoryPolicy.RequireScope(scope);
        return InTransaction(false, false, now, cancellationToken, (connection, transaction) =>
        {
            using var command = ScopedCommand(connection, transaction, scope, "DELETE FROM sessions WHERE owner = $owner AND session_id = $session");
            cancellationToken.ThrowIfCancellationRequested();
            return command.ExecuteNonQuery() > 0;
        });
    }

    internal static string RuntimeVersion()
    {
        using var connection = new SqliteConnection();
        return connection.ServerVersion;
    }

    private T InTransaction<T>(bool create, T whenMissing, DateTimeOffset now, CancellationToken cancellationToken,
        Func<SqliteConnection, SqliteTransaction, T> operation)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var root = RequireLocalDirectory(directory);
            if (!CheckDirectoryChain(root))
            {
                if (!create)
                {
                    return whenMissing;
                }

                if (OperatingSystem.IsWindows())
                {
                    Directory.CreateDirectory(root);
                }
                else
                {
                    Directory.CreateDirectory(root, PrivateDirectory);
                }

                if (!CheckDirectoryChain(root))
                {
                    throw UnavailableLocation();
                }
            }

            var path = Path.Combine(root, DatabaseName);
            var present = CheckDatabaseFiles(path);
            if (!create && !present)
            {
                return whenMissing;
            }

            var settings = new SqliteConnectionStringBuilder
            {
                DataSource = path,
                Mode = create ? SqliteOpenMode.ReadWriteCreate : SqliteOpenMode.ReadWrite,
                Pooling = false,
                DefaultTimeout = BusyTimeoutSeconds
            };
            using var connection = new SqliteConnection(settings.ToString());
            connection.Open();
            using (var setup = connection.CreateCommand())
            {
                setup.CommandText = "PRAGMA trusted_schema = OFF; PRAGMA secure_delete = ON; PRAGMA synchronous = FULL;";
                setup.ExecuteNonQuery();
            }

            cancellationToken.ThrowIfCancellationRequested();
            // SQLite takes the write lock before reading a revision, across processes as well as threads.
            using var transaction = connection.BeginTransaction(deferred: false);
            if (!EnsureSchema(connection, transaction, create))
            {
                return whenMissing;
            }
            using (var prune = Command(connection, transaction, "DELETE FROM sessions WHERE expires_at <= $cutoff"))
            {
                prune.Parameters.AddWithValue("$cutoff", now.ToUnixTimeSeconds());
                prune.ExecuteNonQuery();
            }

            cancellationToken.ThrowIfCancellationRequested();
            var value = operation(connection, transaction);
            cancellationToken.ThrowIfCancellationRequested();
            transaction.Commit();
            return value;
        }
        catch (SqliteException error) when (error.SqliteErrorCode is 1 or 11 or 17 or 19 or 20 or 26)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw MemoryPolicy.Corrupted();
        }
        catch (JsonException)
        {
            throw MemoryPolicy.Corrupted();
        }
        catch (Exception error) when (error is SqliteException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new MemoryStoreException(RunProblemCode.MemoryUnavailable, "The local SQLite memory is unavailable or locked.");
        }
    }

    private static string RequireLocalDirectory(string path)
    {
        try
        {
            if (!Path.IsPathFullyQualified(path))
            {
                throw UnavailableLocation();
            }

            var fullPath = Path.GetFullPath(path);
            if (OperatingSystem.IsWindows() && (fullPath.StartsWith(@"\\", StringComparison.Ordinal) ||
                Path.GetPathRoot(fullPath) is not { } driveRoot || new DriveInfo(driveRoot).DriveType == DriveType.Network))
            {
                throw UnavailableLocation();
            }

            return fullPath;
        }
        catch (Exception error) when (error is ArgumentException or IOException or NotSupportedException or UnauthorizedAccessException)
        {
            throw UnavailableLocation();
        }
    }

    private static bool CheckDirectoryChain(string directory)
    {
        var ancestors = new Stack<string>();
        for (var entry = new DirectoryInfo(directory); entry is not null; entry = entry.Parent)
        {
            ancestors.Push(entry.FullName);
        }

        foreach (var path in ancestors)
        {
            if (Attributes(path) is not { } attributes)
            {
                return false;
            }

            if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory)
            {
                throw UnavailableLocation();
            }
        }

        if (!OperatingSystem.IsWindows() && (File.GetUnixFileMode(directory) & ~PrivateDirectory) != 0)
        {
            throw UnavailableLocation();
        }

        return true;
    }

    private static bool CheckDatabaseFiles(string database)
    {
        var exists = false;
        foreach (var path in new[] { database, database + "-journal", database + "-wal", database + "-shm" })
        {
            if (Attributes(path) is not { } attributes)
            {
                continue;
            }

            if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint | FileAttributes.Device)) != 0)
            {
                throw UnavailableLocation();
            }

            if (path == database)
            {
                exists = true;
            }
        }

        return exists;
    }

    private static FileAttributes? Attributes(string path)
    {
        try
        {
            return File.GetAttributes(path);
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    private static MemoryStoreException UnavailableLocation() => new(RunProblemCode.MemoryUnavailable,
        "The memory store requires a private local directory and regular database files.");

    private static bool EnsureSchema(SqliteConnection connection, SqliteTransaction transaction, bool create)
    {
        using var id = Command(connection, transaction, "PRAGMA application_id");
        using var version = Command(connection, transaction, "PRAGMA user_version");
        if (id.ExecuteScalar() is not long applicationId || version.ExecuteScalar() is not long schemaVersion)
        {
            throw MemoryPolicy.Corrupted();
        }

        if (applicationId == ApplicationId && schemaVersion == SchemaVersion)
        {
            if (!HasExpectedSchema(connection, transaction))
            {
                throw MemoryPolicy.Corrupted();
            }

            return true;
        }

        using var objects = Command(connection, transaction, "SELECT count(*) FROM sqlite_schema");
        if (applicationId != 0 || schemaVersion != 0 || objects.ExecuteScalar() is not 0L)
        {
            throw MemoryPolicy.Corrupted();
        }

        if (!create)
        {
            return false;
        }

        using var initialize = Command(connection, transaction, $"""
            {TableSql};
            PRAGMA application_id = {ApplicationId};
            PRAGMA user_version = {SchemaVersion};
            """);
        initialize.ExecuteNonQuery();
        return true;
    }

    private static bool HasExpectedSchema(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = Command(connection, transaction, "SELECT type, name, tbl_name, sql FROM sqlite_schema ORDER BY name");
        using var reader = command.ExecuteReader();
        return reader.Read() && reader.GetValue(0) is "table" && reader.GetValue(1) is "sessions" &&
            reader.GetValue(2) is "sessions" && reader.GetValue(3) is TableSql &&
            reader.Read() && reader.GetValue(0) is "index" && reader.GetValue(1) is "sqlite_autoindex_sessions_1" &&
            reader.GetValue(2) is "sessions" && reader.IsDBNull(3) && !reader.Read();
    }

    private static SessionSnapshot ReadSnapshot(SqliteConnection connection, SqliteTransaction transaction, SessionScope scope)
    {
        using var command = ScopedCommand(connection, transaction, scope, """
            SELECT expires_at, CASE WHEN length(CAST(snapshot AS BLOB)) <= $size THEN snapshot END
            FROM sessions WHERE owner = $owner AND session_id = $session
            """);
        command.Parameters.AddWithValue("$size", MaximumSnapshotBytes);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return SessionSnapshot.Empty(scope);
        }

        if (reader.GetValue(0) is not long expiresAt || reader.GetValue(1) is not string payload)
        {
            throw MemoryPolicy.Corrupted();
        }

        try
        {
            var result = MemoryPolicy.ValidateStored(JsonSerializer.Deserialize<SessionSnapshot>(payload, StorageJson), scope, expiresAt);
            return result with { Turns = Array.AsReadOnly(result.Turns.ToArray()) };
        }
        catch (InvalidOperationException)
        {
            throw MemoryPolicy.Corrupted();
        }
    }

    private static SqliteCommand ScopedCommand(SqliteConnection connection, SqliteTransaction transaction, SessionScope scope, string sql)
    {
        var command = Command(connection, transaction, sql);
        command.Parameters.AddWithValue("$owner", (int)scope.Owner);
        command.Parameters.AddWithValue("$session", scope.SessionId);
        return command;
    }

    private static SqliteCommand Command(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        return command;
    }
}
