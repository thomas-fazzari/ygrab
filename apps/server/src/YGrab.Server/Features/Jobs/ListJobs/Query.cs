// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.ListJobs;

internal sealed record ListJobsQuery(int FinishedLimit) : IQuery<ListJobsOutcome>
{
    public const int MAX_FINISHED_LIMIT = 1000;

    public const string FINISHED_LIMIT_CODE = "list_jobs.finished_limit_out_of_range";
}
