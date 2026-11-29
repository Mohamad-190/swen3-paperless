namespace DocVault.Core.ServiceAgents;

public interface IGenAiSummarizer
{
    // Fasst den uebergebenen Text kurz zusammen (siehe GenAiOptions.MaxSummaryLength).
    Task<string> SummarizeAsync(string text, CancellationToken ct = default);
}
