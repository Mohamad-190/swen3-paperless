namespace DocVault.Core.ServiceAgents;

public interface ISummaryQueuePublisher
{
    Task PublishSummaryCreatedAsync(SummaryCreatedMessage message, CancellationToken ct = default);
}
