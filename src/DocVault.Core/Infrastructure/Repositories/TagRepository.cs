using DocVault.Core.BusinessEntities;
using DocVault.Core.Exceptions;
using DocVault.Core.Mapping;
using Microsoft.EntityFrameworkCore;

namespace DocVault.Core.Infrastructure.Repositories;

public class TagRepository : ITagRepository
{
    private readonly DocVaultDbContext _context;

    public TagRepository(DocVaultDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Tag>> GetAllAsync(CancellationToken ct = default)
    {
        var entities = await _context.Tags
            .AsNoTracking()
            .Include(t => t.Documents)
            .OrderBy(t => t.Name)
            .ToListAsync(ct);
        return entities.Select(e => e.ToBusiness()).ToList();
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Tags.AnyAsync(t => t.Id == id, ct);
    }

    public async Task<bool> ExistsAsync(string name, CancellationToken ct = default)
    {
        return await _context.Tags.AnyAsync(t => t.Name == name, ct);
    }

    public async Task<Tag> AddAsync(Tag tag, CancellationToken ct = default)
    {
        _context.Tags.Add(tag.ToEntity());
        await _context.SaveChangesAsync(ct);
        return tag;
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _context.Tags.FindAsync([id], ct) ?? throw new TagNotFoundException(id);
        _context.Tags.Remove(entity);
        await _context.SaveChangesAsync(ct);
    }
}
