using DocVault.Core.BusinessEntities;
using DocVault.Core.Exceptions;
using DocVault.Core.Mapping;
using Microsoft.EntityFrameworkCore;

namespace DocVault.Core.Infrastructure.Repositories;

public class FolderRepository : IFolderRepository
{
    private readonly DocVaultDbContext _context;

    public FolderRepository(DocVaultDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Folder>> GetAllAsync(CancellationToken ct = default)
    {
        var entities = await _context.Folders
            .AsNoTracking()
            .Include(f => f.Documents)
            .OrderBy(f => f.Name)
            .ToListAsync(ct);
        return entities.Select(e => e.ToBusiness()).ToList();
    }

    public async Task<Folder?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _context.Folders
            .AsNoTracking()
            .Include(f => f.Documents)
            .ThenInclude(d => d.Tags)
            .FirstOrDefaultAsync(f => f.Id == id, ct);
        return entity?.ToBusiness();
    }

    public async Task<Folder> AddAsync(Folder folder, CancellationToken ct = default)
    {
        _context.Folders.Add(folder.ToEntity());
        await _context.SaveChangesAsync(ct);
        return folder;
    }

    public async Task UpdateAsync(Folder folder, CancellationToken ct = default)
    {
        var entity = await _context.Folders.FindAsync([folder.Id], ct) ?? throw new FolderNotFoundException(folder.Id);
        folder.ApplyTo(entity);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _context.Folders.FindAsync([id], ct) ?? throw new FolderNotFoundException(id);
        _context.Folders.Remove(entity);
        await _context.SaveChangesAsync(ct);
    }
}
