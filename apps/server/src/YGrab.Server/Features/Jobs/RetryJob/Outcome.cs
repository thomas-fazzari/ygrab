// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.RetryJob;

internal sealed record Retried;

internal readonly union RetryJobOutcome(Retried, NotFound, NotRetryable, AlreadyGrabbed);
