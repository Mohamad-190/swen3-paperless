namespace DocVault.Core.ServiceAgents;

public interface ISearchIndexer
{
    // Legt den Eintrag an oder ueberschreibt ihn (gleiche DocumentId = gleiches Dokument im Index).
    Task IndexAsync(DocumentSearchEntry entry, CancellationToken ct = default);

    // Volltext-/Fuzzy-Suche ueber Content, Title und FileName. Liefert Dokument-IDs,
    // absteigend nach Relevanz sortiert.
    Task<IReadOnlyList<Guid>> SearchAsync(string query, CancellationToken ct = default);

    // Liefert den OCR-Text eines Dokuments oder null, wenn es (noch) nicht im Index ist.
    Task<string?> GetContentAsync(Guid documentId, CancellationToken ct = default);

    // Aendert nur den Titel im Index. Tut nichts, wenn das Dokument (noch) nicht indexiert ist.
    Task UpdateTitleAsync(Guid documentId, string title, CancellationToken ct = default);

    // Entfernt das Dokument aus dem Index. Tut nichts, wenn es dort nicht existiert.
    Task DeleteAsync(Guid documentId, CancellationToken ct = default);
}
