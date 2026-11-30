// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Domain;

/// <param name="Text">The lyrics, in LRC format when <paramref name="Synced"/> is true.</param>
public sealed record TrackLyrics(string Text, bool Synced);
