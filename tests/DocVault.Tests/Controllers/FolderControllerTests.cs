using DocVault.Core.Dtos;
using DocVault.Core.Services;
using DocVault.WebApi.Controllers;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace DocVault.Tests.Controllers;

public class FolderControllerTests
{
    private readonly IFolderService _service = Substitute.For<IFolderService>();
    private readonly FolderController _controller;
    private readonly FolderDto _folder = new() { Id = Guid.NewGuid(), Name = "Invoices" };

    public FolderControllerTests()
    {
        _controller = new FolderController(_service);
    }

    [Fact]
    public async Task GetAll_ReturnsOkWithFolders()
    {
        _service.GetAllAsync(Arg.Any<CancellationToken>()).Returns([_folder]);

        var ok = Assert.IsType<OkObjectResult>((await _controller.GetAll(default)).Result);

        Assert.Equal(new[] { _folder }, ok.Value);
    }

    [Fact]
    public async Task GetById_ReturnsOkWithFolder()
    {
        _service.GetByIdAsync(_folder.Id, Arg.Any<CancellationToken>()).Returns(_folder);

        var ok = Assert.IsType<OkObjectResult>((await _controller.GetById(_folder.Id, default)).Result);

        Assert.Same(_folder, ok.Value);
    }

    [Fact]
    public async Task Create_ReturnsCreatedWithLocation()
    {
        var dto = new CreateFolderDto { Name = "Invoices" };
        _service.CreateAsync(dto, Arg.Any<CancellationToken>()).Returns(_folder);

        var created = Assert.IsType<CreatedAtActionResult>((await _controller.Create(dto, default)).Result);

        Assert.Equal(nameof(FolderController.GetById), created.ActionName);
        Assert.Equal(_folder.Id, created.RouteValues!["id"]);
    }

    [Fact]
    public async Task Update_ReturnsOkWithFolder()
    {
        var dto = new UpdateFolderDto { Name = "Invoices" };
        _service.UpdateAsync(_folder.Id, dto, Arg.Any<CancellationToken>()).Returns(_folder);

        var ok = Assert.IsType<OkObjectResult>((await _controller.Update(_folder.Id, dto, default)).Result);

        Assert.Same(_folder, ok.Value);
    }

    [Fact]
    public async Task Delete_ReturnsNoContent()
    {
        Assert.IsType<NoContentResult>(await _controller.Delete(_folder.Id, default));

        await _service.Received(1).DeleteAsync(_folder.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetDocuments_ReturnsOkWithDocuments()
    {
        var document = new DocumentDto { Id = Guid.NewGuid() };
        _service.GetDocumentsAsync(_folder.Id, Arg.Any<CancellationToken>()).Returns([document]);

        var ok = Assert.IsType<OkObjectResult>((await _controller.GetDocuments(_folder.Id, default)).Result);

        Assert.Equal(new[] { document }, ok.Value);
    }

    [Fact]
    public async Task MoveDocument_ReturnsNoContent()
    {
        var documentId = Guid.NewGuid();

        Assert.IsType<NoContentResult>(await _controller.MoveDocument(_folder.Id, documentId, default));

        await _service.Received(1).MoveDocumentAsync(_folder.Id, documentId, Arg.Any<CancellationToken>());
    }
}
