// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.MoveJob;

internal sealed record Moved;

internal readonly union MoveJobOutcome(Moved, NotFound, NotMovable);
