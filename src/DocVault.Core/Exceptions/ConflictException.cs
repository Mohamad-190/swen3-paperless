namespace DocVault.Core.Exceptions;

// Basisklasse der Business-Schicht: Aktion widerspricht dem aktuellen Datenbestand (-> 409).
public abstract class ConflictException : Exception
{
    protected ConflictException(string message) : base(message)
    {
    }
}
