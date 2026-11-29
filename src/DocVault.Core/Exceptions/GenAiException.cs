namespace DocVault.Core.Exceptions;

// Fehler der GenAI-Schicht (Gemini nicht erreichbar, Antwort ungueltig, API-Key fehlt, ...).
public class GenAiException : Exception
{
    public GenAiException(string message) : base(message)
    {
    }

    public GenAiException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
