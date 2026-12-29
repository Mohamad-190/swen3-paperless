using System.Text.Json;
using DocVault.Core.Exceptions;
using DocVault.Core.Infrastructure.Repositories;
using DocVault.Core.ServiceAgents;
using Microsoft.Extensions.DependencyInjection;

namespace DocVault.GenAiWorker;

// Ablauf pro Nachricht: erkannten Text aus Elasticsearch holen -> Gemini um eine
// Zusammenfassung bitten -> Ergebnis an die WebApi schicken, die es in Postgres speichert.
public sealed class GenAiMessageHandler : IGenAiMessageHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private const int LogPreviewLength = 80;

    private readonly ISearchIndexer _searchIndexer;
    private readonly IGenAiSummarizer _summarizer;
    private readonly ISummaryQueuePublisher _summaryPublisher;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<GenAiMessageHandler> _logger;

    public GenAiMessageHandler(
        ISearchIndexer searchIndexer,
        IGenAiSummarizer summarizer,
        ISummaryQueuePublisher summaryPublisher,
        IServiceScopeFactory scopeFactory,
        ILogger<GenAiMessageHandler> logger)
    {
        _searchIndexer = searchIndexer;
        _summarizer = summarizer;
        _summaryPublisher = summaryPublisher;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<bool> HandleAsync(ReadOnlyMemory<byte> body, CancellationToken ct = default)
    {
        var message = Parse(body);
        if (message is null)
            return false;

        _logger.LogInformation("Received document {DocumentId} for GenAI summary", message.DocumentId);

        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IDocumentRepository>();

        //Dokument in Postgres nachschauen
        var document = await repository.GetByIdAsync(message.DocumentId, ct);
        if (document is null)
        {
            _logger.LogWarning("Document {DocumentId} no longer exists, discarding message", message.DocumentId);
            return false;
        }

        if (!string.IsNullOrWhiteSpace(document.Summary))
        {
            _logger.LogInformation("Document {DocumentId} already has a summary, skipping", message.DocumentId);
            return true;
        }


        //Den OCR-Text aus Elasticsearch holen.
        try
        {
            var content = await _searchIndexer.GetContentAsync(message.DocumentId, ct);
            if (string.IsNullOrWhiteSpace(content))
            {
                _logger.LogWarning("Document {DocumentId} has no recognized text yet, discarding message", message.DocumentId);
                return false;
            }

            var summary = await _summarizer.SummarizeAsync(content, ct);

            await _summaryPublisher.PublishSummaryCreatedAsync(new SummaryCreatedMessage(message.DocumentId, summary), ct);

            _logger.LogInformation("Generated summary for document {DocumentId}: {Preview}",
                message.DocumentId, Preview(summary));

            return true;
        }
        catch (GenAiException ex)
        {
            _logger.LogError(ex, "Generating summary for document {DocumentId} failed", message.DocumentId);
            return false;
        }
    }

    //macht aus Bytes ein Objekt
    private GenAiSummaryRequestedMessage? Parse(ReadOnlyMemory<byte> body)
    {
        GenAiSummaryRequestedMessage? message;
        try
        {
            message = JsonSerializer.Deserialize<GenAiSummaryRequestedMessage>(body.Span, JsonOptions);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Received message is not valid JSON, discarding it");
            return null;
        }

        if (message is null || message.DocumentId == Guid.Empty)
        {
            _logger.LogWarning("Received message without document id, discarding it");
            return null;
        }

        return message;
    }

    //Kürzt die Zusammenfassung auf 80 Zeichen für die Log-Ausgabe 
    private static string Preview(string text)
    {
        var singleLine = text.ReplaceLineEndings(" ");
        return singleLine.Length <= LogPreviewLength ? singleLine : singleLine[..LogPreviewLength] + "...";
    }
}
