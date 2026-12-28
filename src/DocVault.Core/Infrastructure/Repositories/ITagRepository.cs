using DocVault.Core.BusinessEntities;

namespace DocVault.Core.Infrastructure.Repositories;

public interface ITagRepository
{
    Task<IReadOnlyList<Tag>> GetAllAsync(CancellationToken ct = default);

    Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);

    Task<bool> ExistsAsync(string name, CancellationToken ct = default);

    Task<Tag> AddAsync(Tag tag, CancellationToken ct = default);

    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
