// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Infrastructure.Integrations.Python.Catalog;

namespace YGrab.Tests.Integration.Infrastructure;

public sealed class PythonErrorNamesTests
{
    private const string CATALOG_MODULE_PATH = "apps/server/src/YGrab.Server/Python/yt_music.py";

    [Fact]
    public void The_error_names_that_the_catalog_switches_on_are_classes_of_the_python_module()
    {
        var declared = File.ReadLines(FindRepositoryFile(CATALOG_MODULE_PATH))
            .Where(line =>
                line.StartsWith("class ", StringComparison.Ordinal)
                && line.EndsWith("(Exception):", StringComparison.Ordinal)
            )
            .Select(line => line["class ".Length..line.IndexOf('(', StringComparison.Ordinal)])
            .ToArray();

        declared
            .Should()
            .Contain([
                PythonInvocationExceptionExtensions.RATE_LIMITED_ERROR_NAME,
                PythonInvocationExceptionExtensions.TRANSIENT_ERROR_NAME,
                PythonInvocationExceptionExtensions.UNAVAILABLE_ERROR_NAME,
            ]);
    }

    private static string FindRepositoryFile(string relativePath)
    {
        for (
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            directory is not null;
            directory = directory.Parent
        )
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException($"{relativePath} is not above {AppContext.BaseDirectory}.");
    }
}
