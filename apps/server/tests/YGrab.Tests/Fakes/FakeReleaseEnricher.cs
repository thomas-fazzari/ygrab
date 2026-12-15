// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Server.Features.Jobs;

namespace YGrab.Tests.Fakes;

internal sealed class FakeReleaseEnricher : IReleaseEnricher
{
    public EnrichmentResult Result { get; set; } = new NotEnriched(EnrichmentFailure.NoMatch);

    public List<Release> Lookups { get; } = [];

    public ValueTask<EnrichmentResult> EnrichAsync(
        Release release,
        CancellationToken cancellationToken
    )
    {
        Lookups.Add(release);
        return ValueTask.FromResult(Result);
    }
}
