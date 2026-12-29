using System.Text;
using System.Text.Json;
using DocVault.Core.Exceptions;
using DocVault.Core.Infrastructure.Messaging;
using DocVault.Core.Services;
using DocVault.WebApi.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace DocVault.Tests.Messaging;

public class SummaryQueueWorkerTests
{
    private readonly IDocumentService _documentService = Substitute.For<IDocumentService>();
    private readonly SummaryQueueWorker _worker;
    private readonly Guid _documentId = Guid.NewGuid();

    public SummaryQueueWorkerTests()
    {
        var provider = new ServiceCollection().AddSingleton(_documentService).BuildServiceProvider();
        _worker = new SummaryQueueWorker(
            Options.Create(new RabbitMqOptions()),
            Options.Create(new GenAiQueueOptions()),
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<SummaryQueueWorker>.Instance);
    }

    private byte[] ValidMessage() =>
        JsonSerializer.SerializeToUtf8Bytes(new { documentId = _documentId, summary = "Kurze Zusammenfassung." });

    [Fact]
    public async Task ProcessAsync_ValidMessage_SavesSummary()
    {
        Assert.True(await _worker.ProcessAsync(ValidMessage()));

        await _documentService.Received(1).SaveSummaryAsync(_documentId, "Kurze Zusammenfassung.", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    public async Task ProcessAsync_InvalidMessage_ReturnsFalse(string body)
    {
        Assert.False(await _worker.ProcessAsync(Encoding.UTF8.GetBytes(body)));

        await _documentService.DidNotReceiveWithAnyArgs().SaveSummaryAsync(default, default!, default);
    }

    [Fact]
    public async Task ProcessAsync_DocumentNoLongerExists_IsNotRetried()
    {
        _documentService.SaveSummaryAsync(_documentId, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new DocumentNotFoundException(_documentId));

        Assert.False(await _worker.ProcessAsync(ValidMessage()));

        await _documentService.ReceivedWithAnyArgs(1).SaveSummaryAsync(default, default!, default);
    }
}
