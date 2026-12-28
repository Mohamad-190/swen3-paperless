using DocVault.Core.BusinessEntities;

namespace DocVault.Core.Infrastructure.Repositories;

// Nach aussen nur BL-Entitaeten: die EF-Entitaeten bleiben in der Datenzugriffsschicht.
public interface IDocumentRepository
{
    Task<IReadOnlyList<Document>> GetAllAsync(CancellationToken ct = default);

    Task<Document?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<Document> AddAsync(Document document, CancellationToken ct = default);

    // Speichert die Eigenschaften des Dokuments. Tags aendern AddTagAsync/RemoveTagAsync.
    Task UpdateAsync(Document document, CancellationToken ct = default);

    Task DeleteAsync(Guid id, CancellationToken ct = default);

    Task AddTagAsync(Guid documentId, Guid tagId, CancellationToken ct = default);

    Task RemoveTagAsync(Guid documentId, Guid tagId, CancellationToken ct = default);
}
