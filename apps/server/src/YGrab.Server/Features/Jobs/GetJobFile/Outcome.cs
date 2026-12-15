// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.GetJobFile;

/// <param name="Name">The file name that the browser saves.</param>
internal sealed record JobFile(string Path, string Name);

internal readonly union GetJobFileOutcome(JobFile, NotFound, NotReady, Expired);
