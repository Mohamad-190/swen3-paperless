namespace DocVault.Core.Model;

// Zugriffe auf ein Dokument an einem Tag, gemeldet von einem externen System (Batch-Import).
public class AccessStatisticEntity
{
    public Guid Id { get; set; }

    // Bewusst kein Fremdschluessel: die Logs kommen von aussen und koennen Dokumente
    // enthalten, die hier schon geloescht wurden.
    public Guid DocumentId { get; set; }

    public DateOnly AccessDate { get; set; }

    public string Source { get; set; } = string.Empty;

    public int AccessCount { get; set; }
}
