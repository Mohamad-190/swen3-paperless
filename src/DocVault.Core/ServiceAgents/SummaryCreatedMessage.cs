namespace DocVault.Core.ServiceAgents;

// Ergebnis des GenAiWorkers, die WebApi speichert es in der Datenbank.
public record SummaryCreatedMessage(Guid DocumentId, string Summary);
