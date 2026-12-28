using System.Text;
using DocVault.BatchService;
using DocVault.Core.Validation;
using Microsoft.Extensions.Logging.Abstractions;

namespace DocVault.Tests.BatchService;

public class AccessLogParserTests
{
    private const string DocumentId = "3f2b8c1e-6a0d-4a55-9a53-0c7f1f0f9a11";

    private readonly AccessLogParser _parser = new(new AccessStatisticValidator(), NullLogger<AccessLogParser>.Instance);

    private static MemoryStream Xml(string xml) => new(Encoding.UTF8.GetBytes(xml));

    [Fact]
    public void Parse_ValidFile_ReturnsStatistics()
    {
        var result = _parser.Parse(Xml(
            $"""<accessLog source="portal" date="2026-12-28"><entry documentId="{DocumentId}" accessCount="12" /></accessLog>"""));

        var statistic = Assert.Single(result);
        Assert.Equal(Guid.Parse(DocumentId), statistic.DocumentId);
        Assert.Equal(new DateOnly(2026, 12, 28), statistic.AccessDate);
        Assert.Equal("portal", statistic.Source);
        Assert.Equal(12, statistic.AccessCount);
    }

    [Fact]
    public void Parse_SameDocumentTwice_SumsAccessCount()
    {
        var result = _parser.Parse(Xml(
            $"""
             <accessLog source="portal" date="2026-12-28">
               <entry documentId="{DocumentId}" accessCount="2" />
               <entry documentId="{DocumentId}" accessCount="3" />
             </accessLog>
             """));

        Assert.Equal(5, Assert.Single(result).AccessCount);
    }

    [Theory]
    [InlineData("""<entry documentId="not-a-guid" accessCount="1" />""")]
    [InlineData("""<entry documentId="3f2b8c1e-6a0d-4a55-9a53-0c7f1f0f9a11" accessCount="-1" />""")]
    [InlineData("""<entry documentId="3f2b8c1e-6a0d-4a55-9a53-0c7f1f0f9a11" />""")]
    public void Parse_InvalidEntry_IsSkipped(string entry)
    {
        var result = _parser.Parse(Xml($"""<accessLog source="portal" date="2026-12-28">{entry}</accessLog>"""));

        Assert.Empty(result);
    }

    [Theory]
    [InlineData("no xml")]
    [InlineData("""<other source="portal" date="2026-12-28" />""")]
    [InlineData("""<accessLog date="2026-12-28" />""")]
    [InlineData("""<accessLog source="portal" date="28.12.2026" />""")]
    [InlineData("""<!DOCTYPE accessLog [<!ENTITY x "y">]><accessLog source="portal" date="2026-12-28" />""")]
    public void Parse_InvalidFile_Throws(string xml)
    {
        Assert.Throws<InvalidAccessLogException>(() => _parser.Parse(Xml(xml)));
    }
}
