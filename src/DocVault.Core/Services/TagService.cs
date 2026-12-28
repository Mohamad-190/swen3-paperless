using DocVault.Core.BusinessEntities;
using DocVault.Core.Dtos;
using DocVault.Core.Exceptions;
using DocVault.Core.Infrastructure.Repositories;
using DocVault.Core.Mapping;
using DocVault.Core.Validation;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace DocVault.Core.Services;

public class TagService : ITagService
{
    private readonly ITagRepository _repository;
    private readonly IDocumentRepository _documentRepository;
    private readonly IValidator<Tag> _validator;
    private readonly ILogger<TagService> _logger;

    public TagService(
        ITagRepository repository,
        IDocumentRepository documentRepository,
        IValidator<Tag> validator,
        ILogger<TagService> logger)
    {
        _repository = repository;
        _documentRepository = documentRepository;
        _validator = validator;
        _logger = logger;
    }

    public async Task<IReadOnlyList<TagDto>> GetAllAsync(CancellationToken ct = default)
    {
        var tags = await _repository.GetAllAsync(ct);
        return tags.Select(t => t.ToDto()).ToList();
    }

    public async Task<TagDto> CreateAsync(CreateTagDto dto, CancellationToken ct = default)
    {
        var tag = new Tag
        {
            Id = Guid.NewGuid(),
            Name = dto.Name.Trim(),
            Color = dto.Color
        };
        _validator.EnsureValid(tag, message => new InvalidTagException(message));

        if (await _repository.ExistsAsync(tag.Name, ct))
            throw new DuplicateTagException(tag.Name);

        var created = await _repository.AddAsync(tag, ct);
        _logger.LogInformation("Tag {TagId} created ({Name})", created.Id, created.Name);
        return created.ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        if (!await _repository.ExistsAsync(id, ct))
        {
            _logger.LogWarning("Tag {TagId} was requested but does not exist", id);
            throw new TagNotFoundException(id);
        }

        await _repository.DeleteAsync(id, ct);
        _logger.LogInformation("Tag {TagId} deleted", id);
    }

    public async Task AssignToDocumentAsync(Guid documentId, Guid tagId, CancellationToken ct = default)
    {
        var document = await _documentRepository.GetByIdAsync(documentId, ct)
            ?? throw new DocumentNotFoundException(documentId);

        if (!await _repository.ExistsAsync(tagId, ct))
            throw new TagNotFoundException(tagId);

        if (document.Tags.Any(t => t.Id == tagId))
            return;

        await _documentRepository.AddTagAsync(documentId, tagId, ct);
        _logger.LogInformation("Tag {TagId} assigned to document {DocumentId}", tagId, documentId);
    }

    public async Task RemoveFromDocumentAsync(Guid documentId, Guid tagId, CancellationToken ct = default)
    {
        var document = await _documentRepository.GetByIdAsync(documentId, ct)
            ?? throw new DocumentNotFoundException(documentId);

        if (document.Tags.All(t => t.Id != tagId))
            return;

        await _documentRepository.RemoveTagAsync(documentId, tagId, ct);
    }
}
