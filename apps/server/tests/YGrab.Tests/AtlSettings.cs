// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Runtime.CompilerServices;
using YGrab.Server.Infrastructure.Output;

namespace YGrab.Tests;

internal static class AtlSettings
{
    [ModuleInitializer]
    internal static void Configure() =>
        ATL.Settings.DisplayValueSeparator = TrackTagger.VALUE_SEPARATOR;
}
