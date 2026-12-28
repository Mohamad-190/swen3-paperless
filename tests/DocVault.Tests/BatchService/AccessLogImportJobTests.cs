using DocVault.BatchService;
using DocVault.Core.BusinessEntities;
using DocVault.Core.Infrastructure.Repositories;
using DocVault.Core.Validation;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace DocVault.Tests.BatchService;

public sealed class AccessLogImportJobTests : IDisposable
{
    private readonly IAccessStatisticRepository _repository = Substitute.For<IAccessStatisticRepository>();
    private readonly string _root = Directory.CreateTempSubdirectory("batch-").FullName;
    private readonly string _input;
    private readonly string _archive;
    private readonly AccessLogImportJob _job;

    public AccessLogImportJobTests()
    {
        _input = Path.Combine(_root, "input");
        _archive = Path.Combine(_root, "archive");
        Directory.CreateDirectory(_input);

        _job = new AccessLogImportJob(
            new AccessLogParser(new AccessStatisticValidator(), NullLogger<AccessLogParser>.Instance),
            _repository,
            Options.Create(new BatchOptions { InputFolder = _input, ArchiveFolder = _archive }),
            NullLogger<AccessLogImportJob>.Instance);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private void WriteInput(string fileName, string content) => File.WriteAllText(Path.Combine(_input, fileName), content);

    private const string ValidXml =
        """<accessLog source="portal" date="2026-12-28"><entry documentId="3f2b8c1e-6a0d-4a55-9a53-0c7f1f0f9a11" accessCount="12" /></accessLog>""";

    [Fact]
    public async Task ImportAsync_ValidFile_SavesAndArchives()
    {
        WriteInput("access-log-1.xml", ValidXml);

        await _job.ImportAsync();

        await _repository.Received(1).UpsertAsync(
            Arg.Is<IReadOnlyList<AccessStatistic>>(s => s.Count == 1 && s[0].AccessCount == 12), Arg.Any<CancellationToken>());
        Assert.False(File.Exists(Path.Combine(_input, "access-log-1.xml")));
        Assert.True(File.Exists(Path.Combine(_archive, "access-log-1.xml")));
    }

    [Fact]
    public async Task ImportAsync_BrokenFile_StaysInInputAndOthersAreImported()
    {
        WriteInput("access-log-1.xml", "broken");
        WriteInput("access-log-2.xml", ValidXml);

        await _job.ImportAsync();

        Assert.True(File.Exists(Path.Combine(_input, "access-log-1.xml")));
        Assert.True(File.Exists(Path.Combine(_archive, "access-log-2.xml")));
    }

    [Fact]
    public async Task ImportAsync_FileNameDoesNotMatchPattern_IsIgnored()
    {
        WriteInput("other.xml", ValidXml);

        await _job.ImportAsync();

        await _repository.DidNotReceiveWithAnyArgs().UpsertAsync(default!, default);
        Assert.True(File.Exists(Path.Combine(_input, "other.xml")));
    }
}
