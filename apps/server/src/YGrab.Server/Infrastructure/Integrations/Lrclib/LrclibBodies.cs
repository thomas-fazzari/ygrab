// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json.Serialization;

namespace YGrab.Server.Infrastructure.Integrations.Lrclib;

/// <param name="Duration">The duration in seconds.</param>
internal sealed record LrclibRecord(
    double? Duration,
    bool? Instrumental,
    string? PlainLyrics,
    string? SyncedLyrics
);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(LrclibRecord[]))]
[JsonSerializable(typeof(LrclibRecord))]
internal sealed partial class LrclibJson : JsonSerializerContext;
