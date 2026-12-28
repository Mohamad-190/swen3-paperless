using DocVault.Core.ServiceAgents;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DocVault.Core.Infrastructure.Messaging;

public sealed class RabbitMqGenAiPublisher : RabbitMqPublisher, IGenAiQueuePublisher
{
    public RabbitMqGenAiPublisher(
        IOptions<RabbitMqOptions> connectionOptions,
        IOptions<GenAiQueueOptions> queueOptions,
        ILogger<RabbitMqGenAiPublisher> logger)
        : base(connectionOptions.Value, queueOptions.Value.QueueName, logger)
    {
    }

    public Task PublishSummaryRequestedAsync(GenAiSummaryRequestedMessage message, CancellationToken ct = default) =>
        PublishAsync(message, message.DocumentId, ct);
}
