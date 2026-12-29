using DocVault.Core.ServiceAgents;

namespace DocVault.Core.Infrastructure.GenAi;

// Ersetzt Gemini im Integrationstest (GenAi:UseFake), damit dieser ohne API-Key und Internet laeuft.
public sealed class FakeSummarizer : IGenAiSummarizer
{
    public Task<string> SummarizeAsync(string text, CancellationToken ct = default) =>
        Task.FromResult($"Test-Zusammenfassung ({text.Length} Zeichen).");
}
