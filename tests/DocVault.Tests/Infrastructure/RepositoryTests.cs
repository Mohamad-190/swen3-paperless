using DocVault.Core.BusinessEntities;
using DocVault.Core.Exceptions;
using DocVault.Core.Infrastructure;
using DocVault.Core.Infrastructure.Repositories;
using DocVault.Core.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;

namespace DocVault.Tests.Infrastructure;

// Repositories gegen eine In-Memory-Datenbank. Jeder Aufruf von Context() ist ein neuer
// DbContext auf denselben Daten, wie bei getrennten Requests.
public class RepositoryTests
{
    private readonly InMemoryDatabaseRoot _root = new();

    private DocVaultDbContext Context() => new(
        new DbContextOptionsBuilder<DocVaultDbContext>().UseInMemoryDatabase("docvault", _root).Options,
        NullLogger<DocVaultDbContext>.Instance);

    private DocumentRepository Documents() => new(Context());
    private FolderRepository Folders() => new(Context());
    private TagRepository Tags() => new(Context());

    private static Document NewDocument(string title = "Invoice", Guid? folderId = null) => new()
    {
        Id = Guid.NewGuid(),
        Title = title,
        FileName = "invoice.pdf",
        ContentType = "application/pdf",
        FileSize = 1024,
        ObjectKey = "key",
        Status = DocumentStatus.Processing,
        UploadedAt = new DateTime(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc),
        FolderId = folderId
    };

    private static Tag NewTag(string name = "Miete") => new() { Id = Guid.NewGuid(), Name = name, Color = "red" };

    [Fact]
    public async Task Document_AddAndGet_MapsAllProperties()
    {
        var document = NewDocument();
        document.Summary = "Summary";
        document.UpdatedAt = document.UploadedAt.AddHours(1);

        await Documents().AddAsync(document);

        Assert.Equivalent(document, await Documents().GetByIdAsync(document.Id), strict: true);
        Assert.Null(await Documents().GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Document_GetAll_ReturnsNewestFirst()
    {
        var older = NewDocument("Older");
        older.UploadedAt = older.UploadedAt.AddDays(-1);
        await Documents().AddAsync(older);
        await Documents().AddAsync(NewDocument("Newer"));

        Assert.Equal(["Newer", "Older"], (await Documents().GetAllAsync()).Select(d => d.Title));
    }

    [Fact]
    public async Task Document_Update_KeepsConcurrentChangeOfOtherColumn()
    {
        var document = await Documents().AddAsync(NewDocument("Old"));
        var worker = Documents();
        var loadedByWorker = (await worker.GetByIdAsync(document.Id))!;

        document.Title = "New";
        await Documents().UpdateAsync(document);
        loadedByWorker.Status = DocumentStatus.Completed;
        await worker.UpdateAsync(loadedByWorker);

        var saved = (await Documents().GetByIdAsync(document.Id))!;
        Assert.Equal("New", saved.Title);
        Assert.Equal(DocumentStatus.Completed, saved.Status);
    }

    [Fact]
    public async Task Document_UpdateOrDeleteUnknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<DocumentNotFoundException>(() => Documents().UpdateAsync(NewDocument()));
        await Assert.ThrowsAsync<DocumentNotFoundException>(() => Documents().DeleteAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Document_Delete_RemovesIt()
    {
        var document = await Documents().AddAsync(NewDocument());

        await Documents().DeleteAsync(document.Id);

        Assert.Empty(await Documents().GetAllAsync());
    }

    [Fact]
    public async Task Document_AddAndRemoveTag_ChangesAssignmentOnly()
    {
        var document = await Documents().AddAsync(NewDocument());
        var tag = await Tags().AddAsync(NewTag());

        await Documents().AddTagAsync(document.Id, tag.Id);
        Assert.Equal("Miete", Assert.Single((await Documents().GetByIdAsync(document.Id))!.Tags).Name);
        Assert.Equal(1, Assert.Single(await Tags().GetAllAsync()).DocumentCount);

        await Documents().RemoveTagAsync(document.Id, tag.Id);
        Assert.Empty((await Documents().GetByIdAsync(document.Id))!.Tags);
        Assert.True(await Tags().ExistsAsync(tag.Id));
    }

    [Fact]
    public async Task Folder_CreateUpdateDelete_Works()
    {
        var folder = await Folders().AddAsync(new Folder { Id = Guid.NewGuid(), Name = "Old", CreatedAt = DateTime.UtcNow });
        await Documents().AddAsync(NewDocument(folderId: folder.Id));

        folder.Name = "New";
        await Folders().UpdateAsync(folder);

        var saved = (await Folders().GetByIdAsync(folder.Id))!;
        Assert.Equal("New", saved.Name);
        Assert.Single(saved.Documents);
        Assert.Single(await Folders().GetAllAsync());

        await Documents().DeleteAsync(saved.Documents[0].Id);
        await Folders().DeleteAsync(folder.Id);
        Assert.Null(await Folders().GetByIdAsync(folder.Id));
    }

    [Fact]
    public async Task Tag_ExistsAndDelete_Works()
    {
        var tag = await Tags().AddAsync(NewTag());
        Assert.True(await Tags().ExistsAsync("Miete"));

        await Tags().DeleteAsync(tag.Id);

        Assert.False(await Tags().ExistsAsync("Miete"));
        await Assert.ThrowsAsync<TagNotFoundException>(() => Tags().DeleteAsync(tag.Id));
    }

    [Fact]
    public async Task AccessStatistic_ImportedTwice_UpdatesInsteadOfDuplicating()
    {
        var documentId = Guid.NewGuid();
        AccessStatistic Statistic(int count) => new()
        {
            Id = Guid.NewGuid(),
            DocumentId = documentId,
            AccessDate = new DateOnly(2026, 12, 28),
            Source = "portal",
            AccessCount = count
        };

        await new AccessStatisticRepository(Context()).UpsertAsync([Statistic(12)]);
        await new AccessStatisticRepository(Context()).UpsertAsync([Statistic(20)]);

        Assert.Equal(20, Assert.Single(Context().AccessStatistics).AccessCount);
    }
}
