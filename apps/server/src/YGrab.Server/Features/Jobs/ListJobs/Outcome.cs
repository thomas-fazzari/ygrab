// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.ListJobs;

internal sealed record Listed(ImmutableArray<Job> Jobs);

internal readonly union ListJobsOutcome(Listed, Invalid);
