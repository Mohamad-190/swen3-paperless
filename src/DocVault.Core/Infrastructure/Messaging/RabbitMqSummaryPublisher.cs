using DocVault.Core.ServiceAgents;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DocVault.Core.Infrastructure.Messaging;

public sealed class RabbitMqSummaryPublisher : RabbitMqPublisher, ISummaryQueuePublisher
{
    public RabbitMqSummaryPublisher(
        IOptions<RabbitMqOptions> connectionOptions,
        IOptions<GenAiQueueOptions> queueOptions,
        ILogger<RabbitMqSummaryPublisher> logger)
        : base(connectionOptions.Value, queueOptions.Value.SummaryQueueName, logger)
    {
    }

    public Task PublishSummaryCreatedAsync(SummaryCreatedMessage message, CancellationToken ct = default) =>
        PublishAsync(message, message.DocumentId, ct);
}
