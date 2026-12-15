// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using CSnakes.Runtime;
using YGrab.Server.Features.Diagnostics;
using YGrab.Server.Features.Jobs;
using YGrab.Server.Infrastructure.Integrations.Python.Catalog;
using YGrab.Server.Infrastructure.Integrations.Python.Configuration;
using YGrab.Server.Infrastructure.Integrations.Python.Diagnostics;
using static YGrab.Server.Configuration.ConfigurationBinding;

namespace YGrab.Server.Infrastructure.Integrations.Python;

public static class YGrabPythonServiceCollectionExtensions
{
    /// <summary>
    /// The version of the CPython redistributable, which <c>requires-python</c> in
    /// <c>Python/pyproject.toml</c> accepts.
    /// </summary>
    internal const string PYTHON_VERSION = "3.13";

    private const string REQUIREMENTS_FILE_NAME = "requirements.txt";

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the Python environment, the catalog and the versions of Python.
        /// </summary>
        /// <remarks>
        /// The environment is built before the host, so it reads its options from
        /// <paramref name="configuration"/> here.
        /// </remarks>
        public IServiceCollection AddYGrabPython(IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);

            services
                .AddOptions<PythonOptions>()
                .BindConfiguration(PythonOptions.SECTION_NAME, FailOnUnknownKeys)
                .ValidateOnStart();
            services.AddSingleton<IValidateOptions<PythonOptions>, PythonOptionsValidator>();

            var options = configuration.GetSection(PythonOptions.SECTION_NAME).Get<PythonOptions>()
                ?? new PythonOptions();
            var home = Path.Combine(AppContext.BaseDirectory, "Python");
            var requirements = Path.Combine(home, REQUIREMENTS_FILE_NAME);
            // CSnakes only warns when the file is missing and then starts without the packages
            if (!File.Exists(requirements))
            {
                throw new FileNotFoundException(
                    $"The Python requirements file is missing: {requirements}",
                    requirements
                );
            }

            services
                .WithPython()
                .WithHome(home)
                .FromRedistributable(PYTHON_VERSION)
                .WithVirtualEnvironment(options.VirtualEnvironment)
                .WithUvInstaller(requirements);

            services.AddSingleton<ICatalog, YtMusicCatalog>();
            services.AddSingleton<IComponentVersions, PythonVersions>();
            return services;
        }
    }
}
