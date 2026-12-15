// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Infrastructure.Configuration;
using YGrab.Server.Infrastructure.Diagnostics;
using YGrab.Server.Infrastructure.Integrations;
using YGrab.Server.Infrastructure.Output;
using YGrab.Server.Infrastructure.Persistence.Sqlite;
using YGrab.Server.Infrastructure.Workers;

namespace YGrab.Server.Infrastructure;

public static class YGrabInfrastructureServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddYGrabInfrastructure()
        {
            services.AddInfrastructureOptions();
            // Hosts start services in order and stop them in reverse, so the workers stop before
            // the SQLite writer that they save through
            services.AddSqlitePersistence();
            services.AddIntegrations();
            services.AddOutput();
            services.AddInfrastructureDiagnostics();
            services.AddWorkers();
            return services;
        }
    }
}
