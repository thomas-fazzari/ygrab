// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Frozen;

namespace YGrab.Server.Infrastructure.Persistence.Sqlite;

internal sealed class StoredCodes<T>
    where T : struct, Enum
{
    private readonly string _name;
    private readonly FrozenDictionary<T, string> _codes;
    private readonly FrozenDictionary<string, T> _values;

    public StoredCodes(string name, IReadOnlyDictionary<T, string> codes)
    {
        var missing = Enum.GetValues<T>().Where(value => !codes.ContainsKey(value)).ToList();
        if (missing.Count > 0)
        {
            throw new ArgumentException(
                $"These {name} values have no code: {string.Join(", ", missing)}.",
                nameof(codes)
            );
        }

        _name = name;
        _codes = codes.ToFrozenDictionary();
        _values = codes.ToFrozenDictionary(
            pair => pair.Value,
            pair => pair.Key,
            StringComparer.Ordinal
        );
    }

    public string Code(T value) =>
        _codes.TryGetValue(value, out var code)
            ? code
            : throw new InvalidOperationException($"A job has the unknown {_name} {value}.");

    public T Value(string code) =>
        _values.TryGetValue(code, out var value)
            ? value
            : throw new InvalidOperationException($"A job row has the {_name} {code}.");
}
