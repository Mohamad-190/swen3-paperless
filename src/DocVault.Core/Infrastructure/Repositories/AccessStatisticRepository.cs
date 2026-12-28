using DocVault.Core.BusinessEntities;
using DocVault.Core.Mapping;
using Microsoft.EntityFrameworkCore;

namespace DocVault.Core.Infrastructure.Repositories;

public class AccessStatisticRepository : IAccessStatisticRepository
{
    private readonly DocVaultDbContext _context;

    public AccessStatisticRepository(DocVaultDbContext context)
    {
        _context = context;
    }

    public async Task UpsertAsync(IReadOnlyList<AccessStatistic> statistics, CancellationToken ct = default)
    {
        foreach (var statistic in statistics)
        {
            var existing = await _context.AccessStatistics.FirstOrDefaultAsync(a =>
                a.DocumentId == statistic.DocumentId &&
                a.AccessDate == statistic.AccessDate &&
                a.Source == statistic.Source, ct);

            if (existing is null)
                _context.AccessStatistics.Add(statistic.ToEntity());
            else
                existing.AccessCount = statistic.AccessCount;
        }

        // Ein SaveChanges = eine Transaktion: eine Datei wird ganz oder gar nicht gespeichert.
        await _context.SaveChangesAsync(ct);
    }
}
