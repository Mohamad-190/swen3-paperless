using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using DocVault.Core.Model;

namespace DocVault.BatchService;

// Liest eine Zugriffslog-Datei (Format siehe batch/samples).
public sealed class AccessLogParser : IAccessLogParser
{
    private readonly ILogger<AccessLogParser> _logger;

    public AccessLogParser(ILogger<AccessLogParser> logger)
    {
        _logger = logger;
    }

    public IReadOnlyList<AccessStatisticEntity> Parse(Stream xml)
    {
        var root = LoadRoot(xml);

        var source = root.Attribute("source")?.Value;
        if (string.IsNullOrWhiteSpace(source))
            throw new InvalidAccessLogException("Attribute 'source' is missing.");

        if (!DateOnly.TryParseExact(root.Attribute("date")?.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
            throw new InvalidAccessLogException("Attribute 'date' is missing or not in the format yyyy-MM-dd.");

        var statistics = new Dictionary<Guid, AccessStatisticEntity>();
        foreach (var entry in root.Elements("entry"))
        {
            // Ein ungueltiger Eintrag soll nicht die ganze Datei verwerfen.
            if (!Guid.TryParse(entry.Attribute("documentId")?.Value, out var documentId) ||
                !int.TryParse(entry.Attribute("accessCount")?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var count))
            {
                _logger.LogWarning("Skipping invalid entry: {Entry}", entry);
                continue;
            }

            if (statistics.TryGetValue(documentId, out var existing))
                existing.AccessCount += count;
            else
                statistics[documentId] = new AccessStatisticEntity
                {
                    Id = Guid.NewGuid(),
                    DocumentId = documentId,
                    AccessDate = date,
                    Source = source.Trim(),
                    AccessCount = count
                };
        }

        return statistics.Values.ToList();
    }

    private static XElement LoadRoot(Stream xml)
    {
        try
        {
            // XmlReader verbietet DTDs standardmaessig (Schutz vor XXE), XDocument.Load(Stream) nicht.
            using var reader = XmlReader.Create(xml);
            var root = XDocument.Load(reader).Root!;
            return root.Name == "accessLog"
                ? root
                : throw new InvalidAccessLogException($"Unexpected root element '{root.Name}'.");
        }
        catch (XmlException ex)
        {
            throw new InvalidAccessLogException("File is not valid XML.", ex);
        }
    }
}
