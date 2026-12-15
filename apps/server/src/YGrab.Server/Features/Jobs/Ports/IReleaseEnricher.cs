// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Server.Features.Jobs;

/// <summary>
/// Reads the extra tags of a release (label, barcode and ISRC for example) from a provider.
/// </summary>
public interface IReleaseEnricher
{
    /// <summary>
    /// A provider that is down, slow or without the release gives <see cref="NotEnriched"/>, so a
    /// lookup never fails the job.
    /// </summary>
    /// <remarks>
    /// Only a cancellation of <paramref name="cancellationToken"/> throws.
    /// </remarks>
    ValueTask<EnrichmentResult> EnrichAsync(Release release, CancellationToken cancellationToken);
}

public readonly union EnrichmentResult(ReleaseDetails, NotEnriched);

public sealed record NotEnriched(EnrichmentFailure Failure);
