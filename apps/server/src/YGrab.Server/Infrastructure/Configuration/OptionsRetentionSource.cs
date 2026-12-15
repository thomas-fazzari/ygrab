// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Server.Features.Jobs;

namespace YGrab.Server.Infrastructure.Configuration;

internal sealed class OptionsRetentionSource(LastValidOptions<JobsOptions> options)
    : IRetentionSource
{
    public Retention Current => options.Current.Retention;
}
