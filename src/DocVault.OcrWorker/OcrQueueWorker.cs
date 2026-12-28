using DocVault.Core.Infrastructure.Messaging;
using Microsoft.Extensions.Options;

namespace DocVault.OcrWorker;

// Abonniert die ocr-queue und gibt jede Nachricht an den IOcrMessageHandler weiter.
public sealed class OcrQueueWorker : QueueWorker
{
    private readonly IOcrMessageHandler _handler;

    public OcrQueueWorker(IOptions<RabbitMqOptions> options, IOcrMessageHandler handler, ILogger<OcrQueueWorker> logger)
        : base(options.Value, options.Value.QueueName, logger)
    {
        _handler = handler;
    }

    protected override Task<bool> HandleAsync(ReadOnlyMemory<byte> body, CancellationToken ct) => _handler.HandleAsync(body, ct);
}
