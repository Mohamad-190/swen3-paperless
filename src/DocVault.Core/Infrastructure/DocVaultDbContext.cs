using DocVault.Core.Exceptions;
using DocVault.Core.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace DocVault.Core.Infrastructure;

public class DocVaultDbContext : DbContext
{
    private readonly ILogger<DocVaultDbContext> _logger;

    public DocVaultDbContext(DbContextOptions<DocVaultDbContext> options, ILogger<DocVaultDbContext> logger) : base(options)
    {
        _logger = logger;
    }

    public DbSet<DocumentEntity> Documents => Set<DocumentEntity>();
    public DbSet<FolderEntity> Folders => Set<FolderEntity>();
    public DbSet<TagEntity> Tags => Set<TagEntity>();
    public DbSet<AccessStatisticEntity> AccessStatistics => Set<AccessStatisticEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Generische Regel: Standard-Loeschverhalten auf Restrict statt Cascade
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var key in entityType.GetForeignKeys())
                key.DeleteBehavior = DeleteBehavior.Restrict;
        }


        modelBuilder.Entity<DocumentEntity>(entity =>
        {
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Title).IsRequired().HasMaxLength(200);
            entity.Property(d => d.FileName).IsRequired().HasMaxLength(255);
            entity.Property(d => d.ContentType).IsRequired().HasMaxLength(100);
            entity.Property(d => d.ObjectKey).HasMaxLength(100);
            // Von Gemini erzeugte Zusammenfassung: bewusst kurz gehalten (siehe GenAiOptions.MaxSummaryLength).
            entity.Property(d => d.Summary).HasMaxLength(500);
            entity.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(d => d.FolderId);
        });

        modelBuilder.Entity<FolderEntity>(entity =>
        {
            entity.HasKey(f => f.Id);
            entity.Property(f => f.Name).IsRequired().HasMaxLength(100);
            entity.Property(f => f.Description).HasMaxLength(500);
            entity.HasMany(f => f.Documents)
                .WithOne(d => d.Folder)
                .HasForeignKey(d => d.FolderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TagEntity>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Name).IsRequired().HasMaxLength(50);
            entity.Property(t => t.Color).HasMaxLength(20);
            entity.HasIndex(t => t.Name).IsUnique();

            // Cascade nur fuer die Zuordnung: wird ein Dokument oder Tag geloescht, verschwinden
            // die Eintraege in DocumentTags mit, Dokument bzw. Tag der Gegenseite bleiben erhalten.
            entity.HasMany(t => t.Documents)
                .WithMany(d => d.Tags)
                .UsingEntity(
                    "DocumentTags",
                    r => r.HasOne(typeof(DocumentEntity)).WithMany().HasForeignKey("DocumentsId").OnDelete(DeleteBehavior.Cascade),
                    l => l.HasOne(typeof(TagEntity)).WithMany().HasForeignKey("TagsId").OnDelete(DeleteBehavior.Cascade));
        });

        modelBuilder.Entity<AccessStatisticEntity>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Source).IsRequired().HasMaxLength(100);
            entity.HasIndex(a => new { a.DocumentId, a.AccessDate, a.Source }).IsUnique();
        });
    }

    // Alle Schreibzugriffe laufen hier durch: DB-Fehler werden in eine eigene Exception der
    // Datenzugriffsschicht uebersetzt, statt EF-/Npgsql-Typen nach oben durchzureichen.
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        // Ist die DB nicht erreichbar, verpackt EF den eigentlichen Fehler in eine InvalidOperationException.
        catch (Exception ex) when (IsDatabaseError(ex) || IsDatabaseError(ex.InnerException))
        {
            _logger.LogError(ex, "Saving changes to the database failed");
            throw new DataAccessException("Saving changes to the database failed.", ex);
        }
    }

    private static bool IsDatabaseError(Exception? ex) => ex is DbUpdateException or NpgsqlException;
}
