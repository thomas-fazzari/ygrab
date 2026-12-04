// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Domain;

internal static class YouTubeHosts
{
    internal const string SHORT_HOST = "youtu.be";

    internal static bool IsHttp(Uri uri) => uri.IsAbsoluteUri && uri.Scheme is "https" or "http";

    /// <summary>
    /// Whether the host is <see cref="SHORT_HOST"/>, where the path is the video id.
    /// </summary>
    internal static bool IsShort(Uri uri) => uri.Host is SHORT_HOST;

    internal static bool IsWeb(Uri uri) =>
        uri.Host is "music.youtube.com" or "www.youtube.com" or "youtube.com" or "m.youtube.com";
}
