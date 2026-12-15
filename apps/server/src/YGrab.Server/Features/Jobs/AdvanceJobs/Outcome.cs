// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Server.Features.Jobs.AdvanceJobs;

internal sealed record Idle;

/// <param name="NotBefore">The time before which no ring ends the wait.</param>
internal sealed record WaitUntil(DateTimeOffset At, DateTimeOffset NotBefore);

internal sealed record Stepped;

internal readonly union AdvanceJobsOutcome(Idle, WaitUntil, Stepped);
