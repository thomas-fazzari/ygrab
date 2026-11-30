// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using YGrab.Domain;

namespace YGrab.Engine.Jobs;

/// <summary>
/// Removes a job from the registry, then stops its step and deletes its row and its files.
/// </summary>
/// <remarks>
/// <para>
/// The job leaves the registry first, so no later update brings it back.
/// </para>
/// <para>
/// The row is deleted with no token, since the writer drops a queued item whose token is
/// cancelled.
/// </para>
/// </remarks>
internal sealed class JobRemoval(
    JobRegistry jobs,
    ActiveStep activeStep,
    IJobStore store,
    IJobOutput output,
    JobSignal signal
)
{
    /// <returns>False when the job is gone already.</returns>
    public async ValueTask<bool> RemoveAsync(JobId id)
    {
        if (jobs.Remove(id) is null)
            return false;

        signal.Ring();
        await activeStep.CancelAsync(id);
        await store.DeleteAsync(id, CancellationToken.None);
        output.Delete(id);
        return true;
    }
}
