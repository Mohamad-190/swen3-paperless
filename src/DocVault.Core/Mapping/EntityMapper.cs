using DocVault.Core.BusinessEntities;
using DocVault.Core.Model;
using Riok.Mapperly.Abstractions;

namespace DocVault.Core.Mapping;

// DAL-Entitaeten <-> BL-Entitaeten, wird nur von den Repositories verwendet.
// Mapperly erzeugt den Code beim Kompilieren (https://mapperly.riok.app/docs/intro/).
// Beziehungen (Ordner, Tags) aendern die Repositories gezielt, nicht der Mapper.
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class EntityMapper
{
    public static partial Document ToBusiness(this DocumentEntity entity);

    public static partial Folder ToBusiness(this FolderEntity entity);

    [MapProperty("Documents.Count", nameof(Tag.DocumentCount))]
    public static partial Tag ToBusiness(this TagEntity entity);

    [MapperIgnoreTarget(nameof(DocumentEntity.Folder))]
    [MapperIgnoreTarget(nameof(DocumentEntity.Tags))]
    public static partial DocumentEntity ToEntity(this Document document);

    [MapperIgnoreTarget(nameof(FolderEntity.Documents))]
    public static partial FolderEntity ToEntity(this Folder folder);

    [MapperIgnoreTarget(nameof(TagEntity.Documents))]
    public static partial TagEntity ToEntity(this Tag tag);

    public static partial AccessStatisticEntity ToEntity(this AccessStatistic statistic);

    [MapperIgnoreTarget(nameof(DocumentEntity.Folder))]
    [MapperIgnoreTarget(nameof(DocumentEntity.Tags))]
    public static partial void ApplyTo(this Document document, DocumentEntity entity);

    [MapperIgnoreTarget(nameof(FolderEntity.Documents))]
    public static partial void ApplyTo(this Folder folder, FolderEntity entity);
}
