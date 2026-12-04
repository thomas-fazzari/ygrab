// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Domain;

public enum EnrichmentFailure
{
    /// <summary>
    /// The provider has no release that is the same product.
    /// </summary>
    NoMatch = 0,

    /// <summary>
    /// The provider did not answer, for example after a network error or a timeout.
    /// </summary>
    Unreachable = 1,

    ProviderError = 2,
}
