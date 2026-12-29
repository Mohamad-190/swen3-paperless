using System.Net;
using DocVault.Core.Exceptions;
using DocVault.Core.Infrastructure.GenAi;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DocVault.Tests.Infrastructure;

public class GeminiSummarizerTests
{
    private static GeminiSummarizer Create(Func<HttpRequestMessage, HttpResponseMessage> respond, string apiKey = "test-key") =>
        new(new HttpClient(new StubHandler(respond)),
            Options.Create(new GenAiOptions { ApiKey = apiKey, MaxSummaryLength = 10 }),
            NullLogger<GeminiSummarizer>.Instance);

    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body) };

    [Fact]
    public async Task SummarizeAsync_ValidResponse_ReturnsTrimmedAndTruncatedText()
    {
        HttpRequestMessage? request = null;
        var summarizer = Create(r =>
        {
            request = r;
            return Json("""{"candidates":[{"content":{"parts":[{"text":" 1234567890abc "}]}}]}""");
        });

        Assert.Equal("1234567890", await summarizer.SummarizeAsync("text"));
        Assert.Equal("test-key", request!.Headers.GetValues("x-goog-api-key").Single());
    }

    [Fact]
    public async Task SummarizeAsync_NoApiKey_Throws()
    {
        var summarizer = Create(_ => throw new InvalidOperationException("must not be called"), apiKey: "");

        await Assert.ThrowsAsync<GenAiException>(() => summarizer.SummarizeAsync("text"));
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task SummarizeAsync_ErrorStatus_Throws(HttpStatusCode status)
    {
        await Assert.ThrowsAsync<GenAiException>(() => Create(_ => Json("error", status)).SummarizeAsync("text"));
    }

    [Theory]
    [InlineData("no json")]
    [InlineData("{}")]
    [InlineData("""{"candidates":[]}""")]
    [InlineData("""{"candidates":[{"content":{"parts":[{"text":""}]}}]}""")]
    public async Task SummarizeAsync_InvalidResponse_Throws(string body)
    {
        await Assert.ThrowsAsync<GenAiException>(() => Create(_ => Json(body)).SummarizeAsync("text"));
    }

    [Fact]
    public async Task SummarizeAsync_Timeout_Throws()
    {
        await Assert.ThrowsAsync<GenAiException>(
            () => Create(_ => throw new TaskCanceledException("timeout")).SummarizeAsync("text"));
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(respond(request));
    }
}
