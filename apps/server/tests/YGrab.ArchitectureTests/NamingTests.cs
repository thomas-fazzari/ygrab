// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using static YGrab.ArchitectureTests.Production;

namespace YGrab.ArchitectureTests;

public sealed class NamingTests
{
    private const string JOBS = FEATURES + ".Jobs";

    private static readonly string[] _vagueSuffixes =
    [
        "Manager",
        "Helper",
        "Helpers",
        "Utils",
        "Utilities",
        "Service",
    ];

    private static readonly string[] _repositorySuffixes = ["Repository", "Store"];

    // Each port with one production adapter, and the boundary that the adapter isolates
    private static readonly Dictionary<string, string> _singleAdapters = new(StringComparer.Ordinal)
    {
        [$"{FEATURES}.Diagnostics.IServerUsage"] = "process start and disk usage",
        [$"{FEATURES}.IJobStore"] = "SQLite",
        [$"{JOBS}.IAudioSource"] = "audio download and files",
        [$"{JOBS}.ICatalog"] = "Python catalog",
        [$"{JOBS}.ICoverSource"] = "HTTP cover lookup",
        [$"{JOBS}.IJobOutput"] = "files and tags",
        [$"{JOBS}.ILyricsSource"] = "lyrics HTTP requests",
        [$"{JOBS}.IReleaseEnricher"] = "release HTTP requests",
        [$"{JOBS}.IRetentionSource"] = "live configuration shared by HTTP and the sweeper",
        [$"{JOBS}.IVideoSource"] = "video download and files",
    };

    [Fact]
    public void Interfaces_have_two_production_implementations_or_a_named_boundary()
    {
        var counts = DeclaredTypes
            .Where(type => type.IsInterface)
            .ToDictionary(
                contract => contract.FullName!,
                contract => DeclaredTypes.Count(type => Implements(type, contract)),
                StringComparer.Ordinal
            );

        counts.Keys.Should().Contain(_singleAdapters.Keys);
        counts
            .Where(count => count.Value < 2 && !_singleAdapters.ContainsKey(count.Key))
            .Select(count => $"{count.Key} has {count.Value} production implementations")
            .Should()
            .BeEmpty();
        _singleAdapters
            .Where(boundary => counts[boundary.Key] != 1)
            .Select(boundary =>
                $"{boundary.Key} has {counts[boundary.Key]} production implementations, not one adapter for {boundary.Value}"
            )
            .Should()
            .BeEmpty();
    }

    [Fact]
    public void Types_have_specific_names() =>
        DeclaredTypes
            .Where(type => EndsWithAny(type, _vagueSuffixes))
            .Select(type => type.FullName)
            .Should()
            .BeEmpty();

    [Fact]
    public void Repositories_are_not_generic()
    {
        var repositories = DeclaredTypes
            .Where(type => EndsWithAny(type, _repositorySuffixes))
            .ToArray();

        repositories.Should().NotBeEmpty();
        repositories
            .Where(type => type.IsGenericType)
            .Select(type => type.FullName)
            .Should()
            .BeEmpty();
    }

    private static bool EndsWithAny(Type type, IReadOnlyList<string> suffixes) =>
        suffixes.Any(suffix => BaseName(type).EndsWith(suffix, StringComparison.Ordinal));
}
