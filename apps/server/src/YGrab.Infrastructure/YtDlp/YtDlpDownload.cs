// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;
using YGrab.Domain;

namespace YGrab.Infrastructure.YtDlp;

internal sealed class YtDlpDownload : IDisposable
{
    internal const string NO_FILE_MESSAGE = "YouTube sent no file.";

    private readonly YtDlpRunner _runner;
    private readonly string _work;
    private readonly IReadOnlyDictionary<string, string> _printed;

    internal YtDlpDownload(
        YtDlpRunner runner,
        string work,
        RemoteFailure? failure,
        string? file,
        IReadOnlyDictionary<string, string> printed
    )
    {
        _runner = runner;
        _work = work;
        _printed = printed;
        if (failure is not null)
        {
            Failure = failure;
            return;
        }

        File = file;
        if (File is not null)
            return;

        NoFile = true;
        Failure = new RemoteFailure.Transient(NO_FILE_MESSAGE);
    }

    public RemoteFailure? Failure { get; }

    public string? File { get; }

    public bool NoFile { get; }

    [MemberNotNullWhen(true, nameof(Failure))]
    [MemberNotNullWhen(false, nameof(File))]
    public bool Failed => Failure is not null;

    public string? Printed(string tag) => _printed.GetValueOrDefault(tag);

    public void Dispose() => _runner.DeleteWork(_work);
}
