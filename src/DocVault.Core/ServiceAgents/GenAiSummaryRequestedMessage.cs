namespace DocVault.Core.ServiceAgents;

// Nachricht an die GenAI-Queue, wird vom GenAiWorker konsumiert.
// Der erkannte Text wird NICHT mitgeschickt (koennte gross sein) - der Worker holt ihn
// sich selbst ueber ISearchIndexer.GetContentAsync aus Elasticsearch.
public record GenAiSummaryRequestedMessage(Guid DocumentId);
