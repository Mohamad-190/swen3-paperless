namespace DocVault.Core.ServiceAgents;

public interface IGenAiQueuePublisher
{
    Task PublishSummaryRequestedAsync(GenAiSummaryRequestedMessage message, CancellationToken ct = default);
}
