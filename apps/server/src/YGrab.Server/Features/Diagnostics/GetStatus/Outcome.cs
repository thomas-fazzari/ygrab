// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Server.Features.Diagnostics.GetStatus;

/// <param name="Components">Versions of every adapter, in registration order.</param>
internal sealed record GetStatusOutcome(
    ImmutableArray<ComponentVersion> Components,
    ServerUsage Usage
);
