namespace DocVault.GenAiWorker;

public interface IGenAiMessageHandler
{
    // true = Nachricht verarbeitet (Ack), false = ungueltige Nachricht (wird verworfen)
    Task<bool> HandleAsync(ReadOnlyMemory<byte> body, CancellationToken ct = default);
}
