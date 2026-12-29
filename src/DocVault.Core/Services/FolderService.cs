using DocVault.Core.BusinessEntities;
using DocVault.Core.Dtos;
using DocVault.Core.Exceptions;
using DocVault.Core.Infrastructure.Repositories;
using DocVault.Core.Mapping;
using DocVault.Core.Validation;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace DocVault.Core.Services;

public class FolderService : IFolderService
{
    private readonly IFolderRepository _repository;
    private readonly IDocumentRepository _documentRepository;
    private readonly IValidator<Folder> _validator;
    private readonly ILogger<FolderService> _logger;

    public FolderService(
        IFolderRepository repository,
        IDocumentRepository documentRepository,
        IValidator<Folder> validator,
        ILogger<FolderService> logger)
    {
        _repository = repository;
        _documentRepository = documentRepository;
        _validator = validator;
        _logger = logger;
    }

    public async Task<IReadOnlyList<FolderDto>> GetAllAsync(CancellationToken ct = default)
    {
        var folders = await _repository.GetAllAsync(ct);
        return folders.Select(f => f.ToDto()).ToList();
    }

    public async Task<FolderDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var folder = await GetExistingAsync(id, ct);
        return folder.ToDto();
    }

    public async Task<FolderDto> CreateAsync(CreateFolderDto dto, CancellationToken ct = default)
    {
        var folder = new Folder
        {
            Id = Guid.NewGuid(),
            Name = dto.Name.Trim(),
            Description = dto.Description,
            CreatedAt = DateTime.UtcNow
        };
        _validator.EnsureValid(folder, message => new InvalidFolderException(message));

        var created = await _repository.AddAsync(folder, ct);
        _logger.LogInformation("Folder {FolderId} created ({Name})", created.Id, created.Name);
        return created.ToDto();
    }

    public async Task<FolderDto> UpdateAsync(Guid id, UpdateFolderDto dto, CancellationToken ct = default)
    {
        var folder = await GetExistingAsync(id, ct);

        folder.Name = dto.Name.Trim();
        folder.Description = dto.Description;
        _validator.EnsureValid(folder, message => new InvalidFolderException(message));

        await _repository.UpdateAsync(folder, ct);
        return folder.ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var folder = await GetExistingAsync(id, ct);

        if (folder.Documents.Count > 0)
        {
            _logger.LogWarning("Deletion of folder {FolderId} blocked: still contains {DocumentCount} document(s)",
                id, folder.Documents.Count);
            throw new InvalidFolderException("Folder must be empty before it can be deleted.");
        }

        await _repository.DeleteAsync(id, ct);
        _logger.LogInformation("Folder {FolderId} deleted", id);
    }

    public async Task<IReadOnlyList<DocumentDto>> GetDocumentsAsync(Guid id, CancellationToken ct = default)
    {
        var folder = await GetExistingAsync(id, ct);
        return folder.Documents.Select(d => d.ToDto()).ToList();
    }

    public async Task MoveDocumentAsync(Guid folderId, Guid documentId, CancellationToken ct = default)
    {
        await GetExistingAsync(folderId, ct);

        var document = await _documentRepository.GetByIdAsync(documentId, ct)
            ?? throw new DocumentNotFoundException(documentId);

        document.FolderId = folderId;

        await _documentRepository.UpdateAsync(document, ct);
    }

    private async Task<Folder> GetExistingAsync(Guid id, CancellationToken ct)
    {
        var folder = await _repository.GetByIdAsync(id, ct);
        if (folder is null)
        {
            _logger.LogWarning("Folder {FolderId} was requested but does not exist", id);
            throw new FolderNotFoundException(id);
        }
        return folder;
    }
}
