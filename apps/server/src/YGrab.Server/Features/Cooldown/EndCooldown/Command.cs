// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Cooldown.EndCooldown;

internal sealed record EndCooldownCommand : ICommand<Done>;
