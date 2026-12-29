using DocVault.Core.BusinessEntities;
using DocVault.Core.Exceptions;
using DocVault.Core.Infrastructure.Repositories;
using DocVault.Core.Model;
using DocVault.Core.ServiceAgents;
using DocVault.GenAiWorker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using System.Text;
using System.Text.Json;

namespace DocVault.Tests.GenAiWorker;

public class GenAiMessageHandlerTests
{
    private readonly ISearchIndexer _searchIndexer = Substitute.For<ISearchIndexer>();
    private readonly IGenAiSummarizer _summarizer = Substitute.For<IGenAiSummarizer>();
    private readonly ISummaryQueuePublisher _summaryPublisher = Substitute.For<ISummaryQueuePublisher>();
    private readonly IDocumentRepository _repository = Substitute.For<IDocumentRepository>();
    private readonly GenAiMessageHandler _handler;

    private readonly Guid _documentId = Guid.NewGuid();
    private readonly Document _document;

    public GenAiMessageHandlerTests()
    {
        var services = new ServiceCollection();
        services.AddSingleton(_repository);
        var provider = services.BuildServiceProvider();
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        _handler = new GenAiMessageHandler(_searchIndexer, _summarizer, _summaryPublisher, scopeFactory, NullLogger<GenAiMessageHandler>.Instance);

        _document = new Document
        {
            Id = _documentId,
            Title = "Hello",
            FileName = "HelloWorld.pdf",
            ContentType = "application/pdf",
            Status = DocumentStatus.Completed,
            UploadedAt = DateTime.UtcNow
        };
        _repository.GetByIdAsync(_documentId, Arg.Any<CancellationToken>()).Returns(_document);

        _searchIndexer.GetContentAsync(_documentId, Arg.Any<CancellationToken>()).Returns("Hello World, this is the recognized text.");
        _summarizer.SummarizeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns("Kurze Zusammenfassung.");
    }

    private byte[] ValidMessage() =>
        JsonSerializer.SerializeToUtf8Bytes(new { documentId = _documentId });

    [Fact]
    public async Task HandleAsync_ValidMessage_PublishesSummary()
    {
        var processed = await _handler.HandleAsync(ValidMessage());

        Assert.True(processed);
        await _summarizer.Received(1).SummarizeAsync("Hello World, this is the recognized text.", Arg.Any<CancellationToken>());
        await _summaryPublisher.Received(1).PublishSummaryCreatedAsync(
            new SummaryCreatedMessage(_documentId, "Kurze Zusammenfassung."), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_DocumentAlreadyHasSummary_SkipsReprocessing()
    {
        _document.Summary = "Schon vorhanden.";

        var processed = await _handler.HandleAsync(ValidMessage());

        Assert.True(processed);
        await _summarizer.DidNotReceiveWithAnyArgs().SummarizeAsync(default!, default);
        await _summaryPublisher.DidNotReceiveWithAnyArgs().PublishSummaryCreatedAsync(default!, default);
    }

    [Fact]
    public async Task HandleAsync_DocumentNoLongerExists_ReturnsFalse()
    {
        _repository.GetByIdAsync(_documentId, Arg.Any<CancellationToken>()).Returns((Document?)null);

        var processed = await _handler.HandleAsync(ValidMessage());

        Assert.False(processed);
        await _summarizer.DidNotReceiveWithAnyArgs().SummarizeAsync(default!, default);
    }

    [Fact]
    public async Task HandleAsync_NoRecognizedTextYet_ReturnsFalseWithoutCallingGemini()
    {
        _searchIndexer.GetContentAsync(_documentId, Arg.Any<CancellationToken>()).Returns((string?)null);

        var processed = await _handler.HandleAsync(ValidMessage());

        Assert.False(processed);
        await _summarizer.DidNotReceiveWithAnyArgs().SummarizeAsync(default!, default);
    }

    [Fact]
    public async Task HandleAsync_SearchIndexerFails_ThrowsForRetry()
    {
        _searchIndexer.GetContentAsync(_documentId, Arg.Any<CancellationToken>())
            .ThrowsAsync(new SearchException("es down"));

        await Assert.ThrowsAsync<SearchException>(() => _handler.HandleAsync(ValidMessage()));
    }

    [Fact]
    public async Task HandleAsync_GeminiFails_ReturnsFalseWithoutPublishing()
    {
        _summarizer.SummarizeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new GenAiException("gemini down"));

        var processed = await _handler.HandleAsync(ValidMessage());

        Assert.False(processed);
        await _summaryPublisher.DidNotReceiveWithAnyArgs().PublishSummaryCreatedAsync(default!, default);
    }

    [Fact]
    public async Task HandleAsync_InvalidJson_ReturnsFalse()
    {
        var processed = await _handler.HandleAsync(Encoding.UTF8.GetBytes("not json"));

        Assert.False(processed);
    }

    [Fact]
    public async Task HandleAsync_MissingDocumentId_ReturnsFalse()
    {
        var processed = await _handler.HandleAsync(Encoding.UTF8.GetBytes("{}"));

        Assert.False(processed);
    }
}
