using DocVault.Core.Infrastructure.Messaging;
using Microsoft.Extensions.Options;

namespace DocVault.GenAiWorker;

// Abonniert die genai-queue und gibt jede Nachricht an den IGenAiMessageHandler weiter.
public sealed class GenAiQueueWorker : QueueWorker
{
    private readonly IGenAiMessageHandler _handler;

    public GenAiQueueWorker(
        IOptions<RabbitMqOptions> connectionOptions,
        IOptions<GenAiQueueOptions> queueOptions,
        IGenAiMessageHandler handler,
        ILogger<GenAiQueueWorker> logger)
        : base(connectionOptions.Value, queueOptions.Value.QueueName, logger)
    {
        _handler = handler;
    }

    protected override Task<bool> HandleAsync(ReadOnlyMemory<byte> body, CancellationToken ct) => _handler.HandleAsync(body, ct);
}
