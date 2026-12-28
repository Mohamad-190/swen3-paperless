namespace DocVault.Core.BusinessEntities;

// Zugriffe auf ein Dokument an einem Tag, gemeldet von einem externen System (Batch-Import).
public class AccessStatistic
{
    public Guid Id { get; set; }

    public Guid DocumentId { get; set; }

    public DateOnly AccessDate { get; set; }

    public string Source { get; set; } = string.Empty;

    public int AccessCount { get; set; }
}
