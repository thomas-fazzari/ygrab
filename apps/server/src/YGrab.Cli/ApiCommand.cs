// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.CommandLine;
using YGrab.Cli.Api;

namespace YGrab.Cli;

/// <summary>
/// Exits with the usage code when no server is configured.
/// </summary>
internal abstract class ApiCommand : Command
{
    protected ApiCommand(CliSession session, string name, string description)
        : base(name, description)
    {
        Reporter = session.Reporter;
        SetAction(
            async (parse, cancellationToken) =>
                session.Api() is { } api
                    ? await RunAsync(api, parse, cancellationToken)
                    : ExitCodes.USAGE
        );
    }

    protected Reporter Reporter { get; }

    protected abstract Task<int> RunAsync(
        ApiClient api,
        ParseResult parse,
        CancellationToken cancellationToken
    );
}
