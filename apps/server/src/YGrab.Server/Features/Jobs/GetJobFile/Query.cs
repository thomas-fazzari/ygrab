// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.GetJobFile;

internal sealed record GetJobFileQuery(JobId Id) : IQuery<GetJobFileOutcome>;
