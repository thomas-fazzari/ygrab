// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

namespace YGrab.Server.Features.Cooldown;

public sealed record CooldownChanged(Domain.Cooldown Cooldown) : Change;
