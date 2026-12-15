// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;
using YGrab.Server.Features.Cqrs;

namespace YGrab.Server.Features.Jobs.StartJob;

/// <param name="Force">Grabs the link even when an earlier job already covers it.</param>
/// <param name="Quality">The resolution cap of a video, which an audio job ignores.</param>
internal sealed record StartJobCommand(
    string Link,
    bool Force = false,
    JobMode Mode = JobMode.Audio,
    VideoQuality Quality = VideoQuality.P1080
) : ICommand<StartJobOutcome>;
