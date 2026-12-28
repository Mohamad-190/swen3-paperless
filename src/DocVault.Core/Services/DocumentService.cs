using DocVault.Core.Dtos;
using DocVault.Core.Exceptions;
using DocVault.Core.Infrastructure.Repositories;
using DocVault.Core.Model;
using DocVault.Core.ServiceAgents;
using Microsoft.Extensions.Logging;

namespace DocVault.Core.Services;

public class DocumentService : IDocumentService
{
    private const int MaxTitleLength = 200;
    private const long MaxFileSizeBytes = 20 * 1024 * 1024; // 20 MB

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "image/png",
        "image/jpeg"
    };

    // Dateisignaturen: der Content-Type kommt vom Client und kann falsch sein.
    private static readonly Dictionary<string, byte[]> FileSignatures = new(StringComparer.OrdinalIgnoreCase)
    {
        ["application/pdf"] = "%PDF-"u8.ToArray(),
        ["image/png"] = [0x89, 0x50, 0x4E, 0x47],
        ["image/jpeg"] = [0xFF, 0xD8, 0xFF]
    };

    private readonly IDocumentRepository _repository;
    private readonly IFolderRepository _folderRepository;
    private readonly IDocumentQueuePublisher _queuePublisher;
    private readonly IDocumentStorage _storage;
    private readonly ISearchIndexer _searchIndexer;
    private readonly ILogger<DocumentService> _logger;

    public DocumentService(
        IDocumentRepository repository,
        IFolderRepository folderRepository,
        IDocumentQueuePublisher queuePublisher,
        IDocumentStorage storage,
        ISearchIndexer searchIndexer,
        ILogger<DocumentService> logger)
    {
        _repository = repository;
        _folderRepository = folderRepository;
        _queuePublisher = queuePublisher;
        _storage = storage;
        _searchIndexer = searchIndexer;
        _logger = logger;
    }

    public async Task<IReadOnlyList<DocumentDto>> GetAllAsync(CancellationToken ct = default)
    {
        var documents = await _repository.GetAllAsync(ct);
        return documents.Select(ToDto).ToList();
    }

    public async Task<DocumentDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var document = await GetExistingAsync(id, ct);
        return ToDto(document);
    }

    public async Task<DocumentContentDto> GetContentAsync(Guid id, CancellationToken ct = default)
    {
        await GetExistingAsync(id, ct);
        var content = await _searchIndexer.GetContentAsync(id, ct);
        return new DocumentContentDto { Content = content };
    }

    public async Task<IReadOnlyList<DocumentDto>> SearchAsync(string query, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            throw new InvalidDocumentException("Search query must not be empty.");

        var documentIds = await _searchIndexer.SearchAsync(query.Trim(), ct);

        var results = new List<DocumentDto>(documentIds.Count);
        foreach (var id in documentIds)
        {
            // Dokument kann zwischenzeitlich geloescht worden sein, ohne dass der
            // Index-Eintrag entfernt wurde - solche Treffer einfach ueberspringen.
            var document = await _repository.GetByIdAsync(id, ct);
            if (document is not null)
                results.Add(ToDto(document));
        }

        return results;
    }

    public async Task<DocumentDto> CreateAsync(CreateDocumentCommand command, CancellationToken ct = default)
    {
        ValidateTitle(command.Title);

        if (string.IsNullOrWhiteSpace(command.FileName))
            throw new InvalidDocumentException("File name must not be empty.");

        if (command.FileSize <= 0)
            throw new InvalidDocumentException("File must not be empty.");

        if (command.FileSize > MaxFileSizeBytes)
            throw new InvalidDocumentException($"File must not exceed {MaxFileSizeBytes / (1024 * 1024)} MB.");

        if (!AllowedContentTypes.Contains(command.ContentType))
            throw new InvalidDocumentException(
                $"File type '{command.ContentType}' is not allowed. Allowed types: {string.Join(", ", AllowedContentTypes)}.");

        await ValidateContentAsync(command, ct);
        await EnsureFolderExistsAsync(command.FolderId, ct);

        var objectKey = Guid.NewGuid().ToString();

        // Erst die Datei wirklich in RustFS ablegen - schlaegt das fehl, wird gar nichts
        // in der DB gespeichert, statt ein Dokument ohne zugehoerige Datei anzulegen.
        await _storage.UploadAsync(objectKey, command.Content, command.ContentType, ct);

        var document = new DocumentEntity
        {
            Id = Guid.NewGuid(),
            Title = command.Title.Trim(),
            FileName = command.FileName,
            ContentType = command.ContentType,
            FileSize = command.FileSize,
            ObjectKey = objectKey,
            Status = DocumentStatus.Uploaded,
            UploadedAt = DateTime.UtcNow,
            FolderId = command.FolderId
        };

        var created = await _repository.AddAsync(document, ct);
        _logger.LogInformation("Document {DocumentId} created ({FileName}, {FileSize} bytes)",
            created.Id, created.FileName, created.FileSize);

        // Erst nach dem Speichern publishen, damit der Worker das Dokument in der DB findet.
        try
        {
            await _queuePublisher.PublishDocumentUploadedAsync(
                new DocumentUploadedMessage(created.Id, created.Title, created.FileName, created.ContentType,
                    objectKey, created.UploadedAt), ct);
        }
        catch (MessagingException ex)
        {
            // Dokument ist gespeichert, wird aber nie verarbeitet -> sichtbar als fehlgeschlagen markieren.
            _logger.LogError(ex, "Failed to queue document {DocumentId} for OCR processing, marking as Failed",
                created.Id);
            created.Status = DocumentStatus.Failed;
            await _repository.UpdateAsync(created, ct);
            throw;
        }

        return ToDto(created);
    }

    public async Task<DocumentDto> UpdateAsync(Guid id, UpdateDocumentDto dto, CancellationToken ct = default)
    {
        ValidateTitle(dto.Title);

        var document = await GetExistingAsync(id, ct);
        await EnsureFolderExistsAsync(dto.FolderId, ct);

        document.Title = dto.Title.Trim();
        document.FolderId = dto.FolderId;
        document.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(document, ct);
        await _searchIndexer.UpdateTitleAsync(id, document.Title, ct);
        return ToDto(document);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var document = await GetExistingAsync(id, ct);

        // DB zuletzt: schlaegt vorher etwas fehl, bleibt das Dokument sichtbar und das
        // Loeschen kann wiederholt werden, statt verwaiste Dateien zu hinterlassen.
        await _searchIndexer.DeleteAsync(id, ct);
        if (document.ObjectKey is not null)
            await _storage.DeleteAsync(document.ObjectKey, ct);
        await _repository.DeleteAsync(document, ct);
        _logger.LogInformation("Document {DocumentId} deleted", id);
    }

    private async Task<DocumentEntity> GetExistingAsync(Guid id, CancellationToken ct)
    {
        var document = await _repository.GetByIdAsync(id, ct);
        if (document is null)
        {
            _logger.LogWarning("Document {DocumentId} was requested but does not exist", id);
            throw new DocumentNotFoundException(id);
        }
        return document;
    }

    private async Task EnsureFolderExistsAsync(Guid? folderId, CancellationToken ct)
    {
        if (folderId is { } id && await _folderRepository.GetByIdAsync(id, ct) is null)
            throw new FolderNotFoundException(id);
    }

    private static async Task ValidateContentAsync(CreateDocumentCommand command, CancellationToken ct)
    {
        var signature = FileSignatures[command.ContentType];
        var header = new byte[signature.Length];
        await command.Content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        command.Content.Position = 0;

        if (!header.AsSpan().SequenceEqual(signature))
            throw new InvalidDocumentException("File content does not match the file type.");
    }

    private static void ValidateTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new InvalidDocumentException("Title must not be empty.");

        if (title.Trim().Length > MaxTitleLength)
            throw new InvalidDocumentException($"Title must not exceed {MaxTitleLength} characters.");
    }

    private static DocumentDto ToDto(DocumentEntity entity)
    {
        return new DocumentDto
        {
            Id = entity.Id,
            Title = entity.Title,
            FileName = entity.FileName,
            ContentType = entity.ContentType,
            FileSize = entity.FileSize,
            Summary = entity.Summary,
            Status = entity.Status,
            UploadedAt = entity.UploadedAt,
            UpdatedAt = entity.UpdatedAt,
            FolderId = entity.FolderId,
            Tags = entity.Tags.Select(t => new DocumentTagDto { Id = t.Id, Name = t.Name }).ToList()
        };
    }
}
