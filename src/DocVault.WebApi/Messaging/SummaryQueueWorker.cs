using System.Text.Json;
using DocVault.Core.Exceptions;
using DocVault.Core.Infrastructure.Messaging;
using DocVault.Core.ServiceAgents;
using DocVault.Core.Services;
using Microsoft.Extensions.Options;

namespace DocVault.WebApi.Messaging;

// Nimmt fertige Zusammenfassungen des GenAiWorkers entgegen und laesst sie ueber den DocumentService speichern.
public sealed class SummaryQueueWorker : QueueWorker
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SummaryQueueWorker> _logger;

    public SummaryQueueWorker(
        IOptions<RabbitMqOptions> connectionOptions,
        IOptions<GenAiQueueOptions> queueOptions,
        IServiceScopeFactory scopeFactory,
        ILogger<SummaryQueueWorker> logger)
        : base(connectionOptions.Value, queueOptions.Value.SummaryQueueName, logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task<bool> HandleAsync(ReadOnlyMemory<byte> body, CancellationToken ct)
    {
        try
        {
            var message = JsonSerializer.Deserialize<SummaryCreatedMessage>(body.Span, JsonSerializerOptions.Web);
            if (string.IsNullOrWhiteSpace(message?.Summary))
                return false;

            using var scope = _scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IDocumentService>()
                .SaveSummaryAsync(message.DocumentId, message.Summary, ct);
            return true;
        }
        catch (Exception ex) when (ex is JsonException or DocumentNotFoundException)
        {
            // Ein Retry hilft hier nicht.
            _logger.LogWarning(ex, "Summary message cannot be processed");
            return false;
        }
    }
}
