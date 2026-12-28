using DocVault.Core.BusinessEntities;

namespace DocVault.Core.Infrastructure.Repositories;

public interface IFolderRepository
{
    Task<IReadOnlyList<Folder>> GetAllAsync(CancellationToken ct = default);

    Task<Folder?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<Folder> AddAsync(Folder folder, CancellationToken ct = default);

    Task UpdateAsync(Folder folder, CancellationToken ct = default);

    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
