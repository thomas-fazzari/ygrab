// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Api.Modules.Jobs.GetJob;
using YGrab.Server.Api.Modules.Jobs.GetJobFile;
using YGrab.Server.Api.Modules.Jobs.ListJobs;
using YGrab.Server.Api.Modules.Jobs.MoveJob;
using YGrab.Server.Api.Modules.Jobs.RemoveJob;
using YGrab.Server.Api.Modules.Jobs.RetryJob;
using YGrab.Server.Api.Modules.Jobs.StartJob;

namespace YGrab.Server.Api.Modules.Jobs;

internal static class DependencyInjection
{
    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapJobs()
        {
            var jobs = endpoints.MapGroup("/jobs");
            jobs.MapPost("/", StartJobEndpoint.HandleAsync);
            jobs.MapGet("/", ListJobsEndpoint.HandleAsync);
            jobs.MapGet("/{id:guid}", GetJobEndpoint.HandleAsync);
            jobs.MapGet("/{id:guid}/file", GetJobFileEndpoint.HandleAsync);
            jobs.MapPost("/{id:guid}/retry", RetryJobEndpoint.HandleAsync);
            jobs.MapPost("/{id:guid}/move", MoveJobEndpoint.HandleAsync);
            jobs.MapDelete("/{id:guid}", RemoveJobEndpoint.HandleAsync);
            return endpoints;
        }
    }
}
