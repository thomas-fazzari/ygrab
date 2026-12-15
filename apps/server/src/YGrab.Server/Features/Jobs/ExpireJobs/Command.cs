// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.ExpireJobs;

internal sealed record ExpireJobsCommand(Retention Retention) : ICommand<Done>;
