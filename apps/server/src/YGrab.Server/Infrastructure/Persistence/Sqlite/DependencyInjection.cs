// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features;

namespace YGrab.Server.Infrastructure.Persistence.Sqlite;

internal static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddSqlitePersistence()
        {
            services.AddSingleton<SqliteDatabase>();
            services.AddSingleton<SchemaMigrator>();
            services.AddSingleton<IJobStore, SqliteJobStore>();
            services.AddSingleton<SqliteWriter>();
            services.AddHostedService(provider => provider.GetRequiredService<SqliteWriter>());
            return services;
        }
    }
}
