// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using Dapper;
using YGrab.Domain;
using YGrab.Server.Features;

namespace YGrab.Server.Infrastructure.Persistence.Sqlite;

/// <summary>
/// Stores each job and the cooldown as one row each.
/// </summary>
/// <remarks>
/// A save writes the whole row, so a repeated save is safe. It updates no row for a deleted job.
/// </remarks>
internal sealed class SqliteJobStore(SqliteDatabase database, SqliteWriter writer) : IJobStore
{
    private const string SELECT_JOBS_SQL = $"""
        SELECT {JobRow.SELECT_COLUMNS}
        FROM jobs
        """;

    private const string SELECT_COOLDOWN_SQL = """
        SELECT strikes AS Strikes, until AS Until, reason AS Reason
        FROM cooldown
        WHERE id = 1
        """;

    private const string INSERT_JOB_SQL = """
        INSERT INTO jobs (
            id, url, link_kind, link_id, quality, force, status, created_at, queue_rank, release,
            tracks, video_title, video_channel, attempt, retry_at, error, file_name, file_size,
            duplicate_of, finished_at, enrichment_failure)
        VALUES (
            @Id, @Url, @LinkKind, @LinkId, @Quality, @Force, @Status, @CreatedAt, @QueueRank,
            @Release, @Tracks, @VideoTitle, @VideoChannel, @Attempt, @RetryAt, @Error, @FileName, @FileSize,
            @DuplicateOf, @FinishedAt, @EnrichmentFailure)
        """;

    private const string UPDATE_JOB_SQL = """
        UPDATE jobs SET
            url = @Url, link_kind = @LinkKind, link_id = @LinkId, quality = @Quality,
            force = @Force, status = @Status, created_at = @CreatedAt, queue_rank = @QueueRank,
            release = @Release,
            tracks = @Tracks, video_title = @VideoTitle, video_channel = @VideoChannel,
            attempt = @Attempt, retry_at = @RetryAt, error = @Error, file_name = @FileName,
            file_size = @FileSize, duplicate_of = @DuplicateOf, finished_at = @FinishedAt,
            enrichment_failure = @EnrichmentFailure
        WHERE id = @Id
        """;

    private const string DELETE_JOB_SQL = """
        DELETE FROM jobs
        WHERE id = @Id
        """;

    private const string UPSERT_COOLDOWN_SQL = """
        INSERT INTO cooldown (id, strikes, until, reason)
        VALUES (1, @Strikes, @Until, @Reason)
        ON CONFLICT (id) DO UPDATE SET
            strikes = excluded.strikes, until = excluded.until, reason = excluded.reason
        """;

    public async ValueTask<JobSnapshot> LoadAsync(CancellationToken cancellationToken)
    {
        await using var connection = database.OpenReadConnection();
        var rows = await connection.QueryAsync<JobRow>(
            new CommandDefinition(SELECT_JOBS_SQL, cancellationToken: cancellationToken)
        );
        var cooldown = await connection.QuerySingleOrDefaultAsync<CooldownRow>(
            new CommandDefinition(SELECT_COOLDOWN_SQL, cancellationToken: cancellationToken)
        );
        return new JobSnapshot([.. rows.Select(JobRowMapper.ToJob)], ToCooldown(cooldown));
    }

    public async ValueTask InsertAsync(Job job, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);

        var row = JobRowMapper.ToRow(job);
        await writer.WriteAsync(
            connection => connection.Execute(INSERT_JOB_SQL, row),
            cancellationToken
        );
    }

    public async ValueTask SaveAsync(Func<Job?> current, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(current);

        await writer.WriteAsync(
            connection =>
            {
                if (current() is { } job)
                    connection.Execute(UPDATE_JOB_SQL, JobRowMapper.ToRow(job));
            },
            cancellationToken
        );
    }

    public async ValueTask DeleteAsync(JobId id, CancellationToken cancellationToken)
    {
        var blob = GuidBlob.ToBlob(id.Value);
        await writer.WriteAsync(
            connection => connection.Execute(DELETE_JOB_SQL, new { Id = blob }),
            cancellationToken
        );
    }

    public async ValueTask SaveAsync(Func<Cooldown> current, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(current);

        await writer.WriteAsync(
            connection =>
            {
                var cooldown = current();
                var row = new CooldownRow(
                    cooldown.Strikes,
                    cooldown.Until?.ToUnixTimeMilliseconds(),
                    cooldown.Reason
                );
                connection.Execute(UPSERT_COOLDOWN_SQL, row);
            },
            cancellationToken
        );
    }

    private static Cooldown ToCooldown(CooldownRow? row) =>
        row is null
            ? Cooldown.None
            : Cooldown.Restore(
                checked((int)row.Strikes),
                row.Until is { } until ? DateTimeOffset.FromUnixTimeMilliseconds(until) : null,
                row.Reason
            );

    private sealed record CooldownRow(long Strikes, long? Until, string? Reason);
}
