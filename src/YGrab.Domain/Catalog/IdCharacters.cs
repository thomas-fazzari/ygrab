// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Domain;

internal static class IdCharacters
{
    private const string INVALID_CHARACTERS_CODE = "id.invalid_characters";
    private const string MISSING_PREFIX_CODE = "id.missing_prefix";

    private static readonly SearchValues<char> _allowed = SearchValues.Create(
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_"
    );

    /// <returns>The error, or null when <paramref name="value"/> is a valid id.</returns>
    internal static ValidationError? Validate(string? value, string? prefix = null)
    {
        if (string.IsNullOrWhiteSpace(value) || value.AsSpan().ContainsAnyExcept(_allowed))
            return new ValidationError(INVALID_CHARACTERS_CODE);

        return prefix is not null && !value.StartsWith(prefix, StringComparison.Ordinal)
            ? new ValidationError(MISSING_PREFIX_CODE)
            : null;
    }
}
