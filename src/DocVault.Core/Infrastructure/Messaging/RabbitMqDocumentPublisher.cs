using DocVault.Core.ServiceAgents;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DocVault.Core.Infrastructure.Messaging;

public sealed class RabbitMqDocumentPublisher : RabbitMqPublisher, IDocumentQueuePublisher
{
    public RabbitMqDocumentPublisher(IOptions<RabbitMqOptions> options, ILogger<RabbitMqDocumentPublisher> logger)
        : base(options.Value, options.Value.QueueName, logger)
    {
    }

    public Task PublishDocumentUploadedAsync(DocumentUploadedMessage message, CancellationToken ct = default) =>
        PublishAsync(message, message.DocumentId, ct);
}
