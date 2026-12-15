// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Server.Features.Cqrs;

public static class Unreachable
{
    /// <summary>
    /// For the <c>null</c> arm of a switch over a <c>union</c>, since a default union is null.
    /// </summary>
    public static UnreachableException NullUnion() => new("A union value is never null.");
}
