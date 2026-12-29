using DocVault.Core.Dtos;
using DocVault.Core.Services;
using DocVault.WebApi.Controllers;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace DocVault.Tests.Controllers;

public class TagControllerTests
{
    private readonly ITagService _service = Substitute.For<ITagService>();
    private readonly TagController _controller;
    private readonly TagDto _tag = new() { Id = Guid.NewGuid(), Name = "Miete" };
    private readonly Guid _documentId = Guid.NewGuid();

    public TagControllerTests()
    {
        _controller = new TagController(_service);
    }

    [Fact]
    public async Task GetAll_ReturnsOkWithTags()
    {
        _service.GetAllAsync(Arg.Any<CancellationToken>()).Returns([_tag]);

        var ok = Assert.IsType<OkObjectResult>((await _controller.GetAll(default)).Result);

        Assert.Equal(new[] { _tag }, ok.Value);
    }

    [Fact]
    public async Task Create_ReturnsCreatedWithTag()
    {
        var dto = new CreateTagDto { Name = "Miete" };
        _service.CreateAsync(dto, Arg.Any<CancellationToken>()).Returns(_tag);

        var created = Assert.IsType<CreatedAtActionResult>((await _controller.Create(dto, default)).Result);

        Assert.Same(_tag, created.Value);
    }

    [Fact]
    public async Task Delete_ReturnsNoContent()
    {
        Assert.IsType<NoContentResult>(await _controller.Delete(_tag.Id, default));

        await _service.Received(1).DeleteAsync(_tag.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AssignAndRemove_ReturnNoContent()
    {
        Assert.IsType<NoContentResult>(await _controller.AssignToDocument(_documentId, _tag.Id, default));
        Assert.IsType<NoContentResult>(await _controller.RemoveFromDocument(_documentId, _tag.Id, default));

        await _service.Received(1).AssignToDocumentAsync(_documentId, _tag.Id, Arg.Any<CancellationToken>());
        await _service.Received(1).RemoveFromDocumentAsync(_documentId, _tag.Id, Arg.Any<CancellationToken>());
    }
}
