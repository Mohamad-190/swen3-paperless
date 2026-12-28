using DocVault.Core.BusinessEntities;
using DocVault.Core.Exceptions;
using DocVault.Core.Mapping;
using DocVault.Core.Model;
using Microsoft.EntityFrameworkCore;

namespace DocVault.Core.Infrastructure.Repositories;

public class DocumentRepository : IDocumentRepository
{
    private readonly DocVaultDbContext _context;

    public DocumentRepository(DocVaultDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Document>> GetAllAsync(CancellationToken ct = default)
    {
        var entities = await _context.Documents
            .AsNoTracking()
            .Include(d => d.Tags)
            .OrderByDescending(d => d.UploadedAt)
            .ToListAsync(ct);
        return entities.Select(e => e.ToBusiness()).ToList();
    }

    public async Task<Document?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return (await FindAsync(id, ct))?.ToBusiness();
    }

    public async Task<Document> AddAsync(Document document, CancellationToken ct = default)
    {
        _context.Documents.Add(document.ToEntity());
        await _context.SaveChangesAsync(ct);
        return document;
    }

    // Uebertraegt die Werte auf die geladene DAL-Entitaet: EF schreibt dadurch nur geaenderte Spalten und
    // ein Worker ueberschreibt keinen Titel, der waehrend der Verarbeitung geaendert wurde.
    public async Task UpdateAsync(Document document, CancellationToken ct = default)
    {
        var entity = await _context.Documents.FindAsync([document.Id], ct) ?? throw new DocumentNotFoundException(document.Id);
        document.ApplyTo(entity);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _context.Documents.FindAsync([id], ct) ?? throw new DocumentNotFoundException(id);
        _context.Documents.Remove(entity);
        await _context.SaveChangesAsync(ct);
    }

    public async Task AddTagAsync(Guid documentId, Guid tagId, CancellationToken ct = default)
    {
        var document = await FindAsync(documentId, ct) ?? throw new DocumentNotFoundException(documentId);
        var tag = await _context.Tags.FindAsync([tagId], ct) ?? throw new TagNotFoundException(tagId);
        document.Tags.Add(tag);
        await _context.SaveChangesAsync(ct);
    }

    public async Task RemoveTagAsync(Guid documentId, Guid tagId, CancellationToken ct = default)
    {
        var document = await FindAsync(documentId, ct) ?? throw new DocumentNotFoundException(documentId);
        var tag = document.Tags.FirstOrDefault(t => t.Id == tagId) ?? throw new TagNotFoundException(tagId);
        document.Tags.Remove(tag);
        await _context.SaveChangesAsync(ct);
    }

    private Task<DocumentEntity?> FindAsync(Guid id, CancellationToken ct) =>
        _context.Documents.Include(d => d.Tags).FirstOrDefaultAsync(d => d.Id == id, ct);
}
