// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Dapper;
using Microsoft.Data.Sqlite;
using YGrab.Server.Configuration;

namespace YGrab.Server.Infrastructure.Persistence.Sqlite;

public sealed class SqliteDatabase(IOptions<StorageOptions> options)
{
    internal const string DATABASE_FILE_NAME = "ygrab.db";

    // The database and the job files are private to the user
    private const UnixFileMode DIRECTORY_MODE =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    private readonly string _directory = options.Value.DataDirectory;
    private readonly string _path = Path.Combine(options.Value.DataDirectory, DATABASE_FILE_NAME);

    /// <summary>
    /// Creates the data directory and the database file when they are missing.
    /// </summary>
    public SqliteConnection OpenWriteConnection()
    {
        CreateDirectory();
        return Open(SqliteOpenMode.ReadWriteCreate);
    }

    public SqliteConnection OpenReadConnection() => Open(SqliteOpenMode.ReadOnly);

    private void CreateDirectory()
    {
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(_directory);
            return;
        }

        Directory.CreateDirectory(_directory, DIRECTORY_MODE);
    }

    private SqliteConnection Open(SqliteOpenMode mode)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = _path,
            Mode = mode,
        }.ToString();

        var connection = new SqliteConnection(connectionString);
        try
        {
            connection.Open();
            if (mode is SqliteOpenMode.ReadWriteCreate)
            {
                // fullfsync makes macOS flush to the disk and SQLite ignores it on other systems
                connection.Execute("PRAGMA synchronous = FULL");
                connection.Execute("PRAGMA fullfsync = ON");
            }

            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
