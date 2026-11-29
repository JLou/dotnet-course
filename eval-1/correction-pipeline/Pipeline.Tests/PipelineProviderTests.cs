using System.Net;
using System.Text;
using System.Text.Json;

namespace Pipeline.Tests;

public class PipelineProviderTests
{
    private static readonly Uri PipelineUrl = new("https://pipeline.test/input.json");

    [Test]
    public async Task GetPipelineAsync_DownloadsAndDeserializesJson()
    {
        Uri? requestedUri = null;
        using var handler = new StubHandler((request, _) =>
        {
            requestedUri = request.RequestUri;
            return Task.FromResult(JsonResponse(
                """{"Jobs":[{"Name":"Compiler","Dependencies":[]}]}"""));
        });
        using var client = new HttpClient(handler);

        var pipeline = await new PipelineProvider(client).GetPipelineAsync(PipelineUrl);

        await Assert.That(requestedUri).IsEqualTo(PipelineUrl);
        await Assert.That(pipeline.Jobs.Count).IsEqualTo(1);
        await Assert.That(pipeline.Jobs[0].Name).IsEqualTo("Compiler");
        await Assert.That(pipeline.Jobs[0].Dependencies.Count).IsEqualTo(0);
    }

    [Test]
    public async Task GetPipelineAsync_PropagatesHttpErrors()
    {
        using var handler = new StubHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));
        using var client = new HttpClient(handler);

        await Assert.That(async () =>
            {
                await new PipelineProvider(client).GetPipelineAsync(PipelineUrl);
            })
            .Throws<HttpRequestException>();
    }

    [Test]
    public async Task GetPipelineAsync_ThrowsForMalformedJson()
    {
        using var handler = new StubHandler((_, _) => Task.FromResult(JsonResponse("{")));
        using var client = new HttpClient(handler);

        await Assert.That(async () =>
            {
                await new PipelineProvider(client).GetPipelineAsync(PipelineUrl);
            })
            .Throws<JsonException>();
    }

    [Test]
    public async Task GetPipelineAsync_ThrowsForMissingRequiredProperty()
    {
        using var handler = new StubHandler((_, _) => Task.FromResult(JsonResponse("{}")));
        using var client = new HttpClient(handler);

        await Assert.That(async () =>
            {
                await new PipelineProvider(client).GetPipelineAsync(PipelineUrl);
            })
            .Throws<JsonException>();
    }

    [Test]
    [Arguments("null")]
    [Arguments("""{"Jobs":null}""")]
    [Arguments("""{"Jobs":[null]}""")]
    [Arguments("""{"Jobs":[{"Name":"Compiler","Dependencies":null}]}""")]
    [Arguments("""{"Jobs":[{"Name":"","Dependencies":[]}]}""")]
    [Arguments("""{"Jobs":[{"Name":"Compiler","Dependencies":[null]}]}""")]
    public async Task GetPipelineAsync_RejectsInvalidModels(string json)
    {
        using var handler = new StubHandler((_, _) => Task.FromResult(JsonResponse(json)));
        using var client = new HttpClient(handler);

        await Assert.That(async () =>
            {
                await new PipelineProvider(client).GetPipelineAsync(PipelineUrl);
            })
            .Throws<InvalidDataException>();
    }

    [Test]
    public async Task GetPipelineAsync_PropagatesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        using var handler = new StubHandler(async (_, token) =>
        {
            cancellation.Cancel();
            await Task.Delay(Timeout.Infinite, token);
            return JsonResponse("""{"Jobs":[]}""");
        });
        using var client = new HttpClient(handler);

        await Assert.That(async () =>
            {
                await new PipelineProvider(client).GetPipelineAsync(PipelineUrl, cancellation.Token);
            })
            .Throws<OperationCanceledException>();
    }

    private static HttpResponseMessage JsonResponse(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };

    private sealed class StubHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> sendAsync)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            sendAsync(request, cancellationToken);
    }
}
