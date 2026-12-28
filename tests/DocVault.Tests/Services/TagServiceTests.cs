using DocVault.Core.BusinessEntities;
using DocVault.Core.Dtos;
using DocVault.Core.Exceptions;
using DocVault.Core.Infrastructure.Repositories;
using DocVault.Core.Services;
using DocVault.Core.Validation;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace DocVault.Tests.Services;

public class TagServiceTests
{
    private readonly ITagRepository _repository = Substitute.For<ITagRepository>();
    private readonly IDocumentRepository _documentRepository = Substitute.For<IDocumentRepository>();
    private readonly TagService _service;

    public TagServiceTests()
    {
        _service = new TagService(_repository, _documentRepository, new TagValidator(), NullLogger<TagService>.Instance);

        _repository.AddAsync(Arg.Any<Tag>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Tag>());
    }

    [Fact]
    public async Task CreateAsync_ValidInput_SavesTag()
    {
        var result = await _service.CreateAsync(new CreateTagDto { Name = "  Invoice  ", Color = "#FF0000" });

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("Invoice", result.Name);
        Assert.Equal("#FF0000", result.Color);
        await _repository.Received(1).AddAsync(
            Arg.Is<Tag>(t => t.Name == "Invoice"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_EmptyName_ThrowsAndDoesNotSave()
    {
        await Assert.ThrowsAsync<InvalidTagException>(
            () => _service.CreateAsync(new CreateTagDto { Name = "   " }));

        await _repository.DidNotReceive().AddAsync(Arg.Any<Tag>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_NameAlreadyExists_ThrowsConflict()
    {
        _repository.ExistsAsync("Invoice", Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<DuplicateTagException>(
            () => _service.CreateAsync(new CreateTagDto { Name = " Invoice " }));

        await _repository.DidNotReceive().AddAsync(Arg.Any<Tag>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_UnknownTag_ThrowsNotFound()
    {
        var tagId = Guid.NewGuid();
        _repository.ExistsAsync(tagId, Arg.Any<CancellationToken>()).Returns(false);

        var ex = await Assert.ThrowsAsync<TagNotFoundException>(() => _service.DeleteAsync(tagId));

        Assert.Equal(tagId, ex.TagId);
    }

    [Fact]
    public async Task DeleteAsync_ExistingTag_DeletesIt()
    {
        var tagId = Guid.NewGuid();
        _repository.ExistsAsync(tagId, Arg.Any<CancellationToken>()).Returns(true);

        await _service.DeleteAsync(tagId);

        await _repository.Received(1).DeleteAsync(tagId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AssignToDocumentAsync_ExistingDocumentAndTag_AddsTag()
    {
        var document = new Document { Id = Guid.NewGuid(), Title = "Invoice" };
        var tag = new Tag { Id = Guid.NewGuid(), Name = "Invoice" };
        _documentRepository.GetByIdAsync(document.Id, Arg.Any<CancellationToken>()).Returns(document);
        _repository.ExistsAsync(tag.Id, Arg.Any<CancellationToken>()).Returns(true);

        await _service.AssignToDocumentAsync(document.Id, tag.Id);

        await _documentRepository.Received(1).AddTagAsync(document.Id, tag.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AssignToDocumentAsync_UnknownDocument_ThrowsNotFound()
    {
        var documentId = Guid.NewGuid();
        _documentRepository.GetByIdAsync(documentId, Arg.Any<CancellationToken>())
            .Returns((Document?)null);

        await Assert.ThrowsAsync<DocumentNotFoundException>(
            () => _service.AssignToDocumentAsync(documentId, Guid.NewGuid()));
    }

    [Fact]
    public async Task AssignToDocumentAsync_UnknownTag_ThrowsNotFound()
    {
        var document = new Document { Id = Guid.NewGuid(), Title = "Invoice" };
        _documentRepository.GetByIdAsync(document.Id, Arg.Any<CancellationToken>()).Returns(document);
        _repository.ExistsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(false);

        await Assert.ThrowsAsync<TagNotFoundException>(
            () => _service.AssignToDocumentAsync(document.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task RemoveFromDocumentAsync_ExistingTag_RemovesTag()
    {
        var document = new Document { Id = Guid.NewGuid(), Title = "Invoice" };
        var tag = new Tag { Id = Guid.NewGuid(), Name = "Invoice" };
        document.Tags.Add(tag);
        _documentRepository.GetByIdAsync(document.Id, Arg.Any<CancellationToken>()).Returns(document);

        await _service.RemoveFromDocumentAsync(document.Id, tag.Id);

        await _documentRepository.Received(1).RemoveTagAsync(document.Id, tag.Id, Arg.Any<CancellationToken>());
    }
}
