using DocVault.Core.Model;

namespace DocVault.BatchService;

public interface IAccessLogParser
{
    // Wirft InvalidAccessLogException, wenn die Datei als Ganzes nicht lesbar ist.
    IReadOnlyList<AccessStatisticEntity> Parse(Stream xml);
}
