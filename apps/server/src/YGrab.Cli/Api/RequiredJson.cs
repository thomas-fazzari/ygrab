// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace YGrab.Cli.Api;

internal static class RequiredJson
{
    public static T Deserialize<T>(string json, JsonTypeInfo<T> info) =>
        JsonSerializer.Deserialize(json, info) ?? throw NullPayload(info);

    public static async Task<T> ReadAsync<T>(
        HttpContent content,
        JsonTypeInfo<T> info,
        CancellationToken cancellationToken
    ) => await content.ReadFromJsonAsync(info, cancellationToken) ?? throw NullPayload(info);

    private static JsonException NullPayload(JsonTypeInfo info) =>
        new($"The {info.Type.Name} payload is null.");
}
