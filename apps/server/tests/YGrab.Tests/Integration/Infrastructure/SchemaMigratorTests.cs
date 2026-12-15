// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using YGrab.Server.Infrastructure.Persistence.Sqlite;

namespace YGrab.Tests.Integration.Infrastructure;

public sealed class SchemaMigratorTests
{
    [Fact]
    public void An_up_to_date_database_opens_again_and_one_from_a_newer_build_is_refused()
    {
        var migrator = new SchemaMigrator(TimeProvider.System, NullLogger<SchemaMigrator>.Instance);
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        migrator.Migrate(connection);
        migrator.Migrate(connection);
        using var command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO schema_version (version, name, applied_at) VALUES (999999, 'future', 0)";
        command.ExecuteNonQuery();

        migrator
            .Invoking(current => current.Migrate(connection))
            .Should()
            .Throw<InvalidOperationException>();
    }
}
