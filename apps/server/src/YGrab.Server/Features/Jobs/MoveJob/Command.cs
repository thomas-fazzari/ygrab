// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.MoveJob;

internal sealed record MoveJobCommand(JobId Id, Destination To) : ICommand<MoveJobOutcome>;

internal closed record Destination
{
    public sealed record Before(JobId Job) : Destination;

    public sealed record Last : Destination;
}
