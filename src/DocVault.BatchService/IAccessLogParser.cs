using DocVault.Core.BusinessEntities;

namespace DocVault.BatchService;

public interface IAccessLogParser
{
    // Wirft InvalidAccessLogException, wenn die Datei als Ganzes nicht lesbar ist.
    IReadOnlyList<AccessStatistic> Parse(Stream xml);
}
