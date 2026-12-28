namespace DocVault.OcrWorker;

public interface IOcrMessageHandler
{
    // true = Nachricht verarbeitet (Ack), false = nicht verarbeitbar (Dead-Letter-Queue),
    // Exception = voruebergehender Fehler (Retry)
    Task<bool> HandleAsync(ReadOnlyMemory<byte> body, CancellationToken ct = default);
}
