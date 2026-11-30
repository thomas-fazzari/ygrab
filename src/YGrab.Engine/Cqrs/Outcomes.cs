// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Engine;

/// <summary>
/// Outcome of a command that has nothing to report.
/// </summary>
public readonly record struct Done;

/// <summary>
/// The base of the outcome cases that report a failure.
/// </summary>
public closed record Failure;

/// <summary>
/// Outcome case of a command whose input field fails its validation.
/// </summary>
/// <param name="Code">A stable code, such as <c>music_link.invalid</c>, that the caller maps to a message.</param>
public sealed record Invalid(string Field, string Code) : Failure;

/// <summary>
/// Outcome case of a use case that names something that does not exist.
/// </summary>
public sealed record NotFound : Failure;

/// <param name="Previous">The job that already covers the link.</param>
public sealed record AlreadyGrabbed(Job Previous) : Failure;
