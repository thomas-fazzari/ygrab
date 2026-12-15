// SPDX-FileCopyrightText: 2026 Thomas Fazzari
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Mime;
using System.Text;
using YGrab.Contracts;
using YGrab.Contracts.Jobs;
using YGrab.Server.Api.Common.Errors;
using YGrab.Tests.Fakes;

namespace YGrab.Tests.Integration.Api;

public sealed class JobsTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_link_that_a_job_already_covers_answers_409_with_the_id_of_that_job()
    {
        await using var factory = new HostFactory();
        using var client = factory.CreateBearerClient();
        var request = new StartJobRequest(Samples.ALBUM_URL);

        var first = await client.PostAsJsonAsync(
            HostFactory.JobsUrl,
            request,
            ApiJsonContext.Default.StartJobRequest,
            Cancellation
        );
        var second = await client.PostAsJsonAsync(
            HostFactory.JobsUrl,
            request,
            ApiJsonContext.Default.StartJobRequest,
            Cancellation
        );

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        var started = await first.Content.ReadFromJsonAsync(
            ApiJsonContext.Default.StartedJobDto,
            Cancellation
        );
        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var problem = await second.Content.ReadFromJsonAsync(
            ApiJsonContext.Default.ProblemBody,
            Cancellation
        );
        problem!.PreviousId.Should().Be(started!.Id);
        problem.Type.Should().Be("/problems/already-grabbed");
        problem.Title.Should().Be("Already grabbed");
    }

    [Theory]
    [InlineData("""{"link":"x"}""", "Paste a YouTube Music album or track link.")]
    [InlineData(
        """{"link":"x","mode":"video"}""",
        "Video mode takes a link to one YouTube video. An album downloads as music."
    )]
    [InlineData(null, "The finished limit is not between 1 and the maximum.")]
    public async Task An_invalid_input_answers_a_400_validation_problem(
        string? body,
        string message
    )
    {
        await using var factory = new HostFactory();
        using var client = factory.CreateBearerClient();
        using var request = body is null
            ? new HttpRequestMessage(
                HttpMethod.Get,
                new Uri($"{HostFactory.JobsUrl}?finishedLimit=0", UriKind.Relative)
            )
            : new HttpRequestMessage(HttpMethod.Post, HostFactory.JobsUrl);
        if (body is not null)
        {
            request.Content = new StringContent(
                body,
                Encoding.UTF8,
                MediaTypeNames.Application.Json
            );
        }

        var response = await client.SendAsync(request, Cancellation);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync(
            ApiJsonContext.Default.ProblemBody,
            Cancellation
        );
        problem!.Type.Should().Be("/problems/validation");
        problem.Title.Should().Be("Validation failed");
        problem.Errors.Should().ContainSingle().Which.Value.Should().Equal(message);
    }

    [Theory]
    [InlineData("""{"mode":"audio"}""")]
    [InlineData("""{"link":"https://music.youtube.com/watch?v=abc","mode":7}""")]
    public async Task A_malformed_body_answers_a_400_bad_request_problem(string body)
    {
        await using var factory = new HostFactory();
        using var client = factory.CreateBearerClient();
        using var content = new StringContent(body, Encoding.UTF8, MediaTypeNames.Application.Json);

        var response = await client.PostAsync(HostFactory.JobsUrl, content, Cancellation);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync(
            ApiJsonContext.Default.ProblemBody,
            Cancellation
        );
        problem!.Type.Should().Be(GlobalExceptionHandler.BAD_REQUEST_TYPE);
    }
}
