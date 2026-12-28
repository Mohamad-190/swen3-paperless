namespace DocVault.GenAiWorker;

public interface IGenAiMessageHandler
{
    // true = Nachricht verarbeitet (Ack), false = nicht verarbeitbar (Dead-Letter-Queue),
    // Exception = voruebergehender Fehler (Retry)
    Task<bool> HandleAsync(ReadOnlyMemory<byte> body, CancellationToken ct = default);
}
