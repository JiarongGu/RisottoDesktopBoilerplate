using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using RisottoDesktop.Modules.Ai.Models;
using RisottoDesktop.Modules.Ai.Providers;
using RisottoDesktop.Modules.Ai.Services;
using RisottoDesktop.Modules.Core.Constants;
using RisottoDesktop.Modules.Core.Exceptions;
using RisottoDesktop.Modules.Core.Helpers;
using Xunit;

namespace RisottoDesktop.Tests.Modules.Ai.Services;

public class StructuredLlmClientTests
{
    private const string Kind = "fake";
    private const string EndpointId = "ep1";

    private sealed class Box { public int Value { get; set; } }

    /// <summary>Fake provider that returns the next queued response text per StreamAsync call,
    /// or hangs (until cancelled) when constructed in hang mode.</summary>
    private sealed class FakeLlmProvider : ILlmProvider
    {
        private readonly Queue<string> _responses;
        private readonly bool _hang;
        public int Calls { get; private set; }

        public FakeLlmProvider(IEnumerable<string> responses) { _responses = new Queue<string>(responses); _hang = false; }
        private FakeLlmProvider(bool hang) { _responses = new Queue<string>(); _hang = hang; }
        public static FakeLlmProvider Hanging() => new(hang: true);

        public string ProviderKind => Kind;

        public IAsyncEnumerable<LlmDelta> StreamAsync(
            AiEndpoint endpoint, string apiKey, IReadOnlyList<ChatMessage> messages, CancellationToken cancellationToken)
        {
            Calls++;
            return _hang ? Hang(cancellationToken) : Text(_responses.Dequeue(), cancellationToken);
        }

        private static async IAsyncEnumerable<LlmDelta> Text(string s, [EnumeratorCancellation] CancellationToken ct)
        {
            await Task.Yield();
            yield return new LlmDelta { Text = s };
            yield return new LlmDelta { Done = true };
        }

        private static async IAsyncEnumerable<LlmDelta> Hang([EnumeratorCancellation] CancellationToken ct)
        {
            await Task.Delay(Timeout.Infinite, ct);
            yield break;
        }
    }

    private static Mock<IAiEndpointStore> EndpointStore()
    {
        var store = new Mock<IAiEndpointStore>();
        store.Setup(s => s.GetAsync(EndpointId)).ReturnsAsync(new AiEndpoint
        {
            Id = EndpointId, Name = "Fake", ProviderKind = Kind, BaseUrl = "http://x", Model = "m"
        });
        store.Setup(s => s.GetApiKeyAsync(EndpointId)).ReturnsAsync(string.Empty);
        return store;
    }

    private static StructuredLlmClient Sut(FakeLlmProvider provider, Mock<IAiEndpointStore> store) =>
        new(new[] { provider }, store.Object, new Mock<ILogHelper>().Object);

    private static readonly IReadOnlyList<ChatMessage> Msgs = new[] { new ChatMessage { Content = "go" } };

    [Fact]
    public async Task GenerateAsync_Accumulates_Full_Text()
    {
        var sut = Sut(new FakeLlmProvider(new[] { "hello world" }), EndpointStore());
        (await sut.GenerateAsync(EndpointId, Msgs)).Should().Be("hello world");
    }

    [Fact]
    public async Task GenerateStructured_Parses_Json_From_Prose()
    {
        var sut = Sut(new FakeLlmProvider(new[] { "Sure: {\"value\": 7} done" }), EndpointStore());
        (await sut.GenerateStructuredAsync<Box>(EndpointId, Msgs)).Value.Should().Be(7);
    }

    [Fact]
    public async Task GenerateStructured_Retries_Then_Succeeds()
    {
        var provider = new FakeLlmProvider(new[] { "not json at all", "{\"value\": 9}" });
        var sut = Sut(provider, EndpointStore());

        (await sut.GenerateStructuredAsync<Box>(EndpointId, Msgs)).Value.Should().Be(9);
        provider.Calls.Should().Be(2); // initial + one corrective retry
    }

    [Fact]
    public async Task GenerateStructured_Fails_After_Retry_Throws()
    {
        var provider = new FakeLlmProvider(new[] { "nope", "still nope" });
        var sut = Sut(provider, EndpointStore());

        var act = async () => await sut.GenerateStructuredAsync<Box>(EndpointId, Msgs);
        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(ErrorCodes.AI_STRUCTURED_PARSE_FAILED);
    }

    [Fact]
    public async Task GenerateAsync_Times_Out()
    {
        var sut = Sut(FakeLlmProvider.Hanging(), EndpointStore());

        var act = async () => await sut.GenerateAsync(EndpointId, Msgs, TimeSpan.FromMilliseconds(100));
        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(ErrorCodes.AI_TIMEOUT);
    }

    [Fact]
    public async Task GenerateAsync_Unknown_Endpoint_Throws()
    {
        var store = new Mock<IAiEndpointStore>();
        store.Setup(s => s.GetAsync(It.IsAny<string>())).ReturnsAsync((AiEndpoint?)null);
        var sut = Sut(new FakeLlmProvider(Array.Empty<string>()), store);

        var act = async () => await sut.GenerateAsync("missing", Msgs);
        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(ErrorCodes.AI_ENDPOINT_NOT_FOUND);
    }
}
