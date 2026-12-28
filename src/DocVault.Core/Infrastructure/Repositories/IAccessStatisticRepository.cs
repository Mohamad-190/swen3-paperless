using DocVault.Core.BusinessEntities;

namespace DocVault.Core.Infrastructure.Repositories;

public interface IAccessStatisticRepository
{
    // Legt neue Eintraege an und aktualisiert vorhandene (gleiches Dokument, Datum und Quelle),
    // damit ein wiederholter Import keine Duplikate erzeugt.
    Task UpsertAsync(IReadOnlyList<AccessStatistic> statistics, CancellationToken ct = default);
}
