// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Server.Configuration;

internal static class ConfigurationBinding
{
    internal static void FailOnUnknownKeys(BinderOptions options) =>
        options.ErrorOnUnknownConfiguration = true;
}
