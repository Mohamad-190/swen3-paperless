using DocVault.Core.BusinessEntities;
using DocVault.Core.Dtos;
using Riok.Mapperly.Abstractions;

namespace DocVault.Core.Mapping;

// BL-Entitaeten -> DTOs, wird von den Services verwendet.
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class DtoMapper
{
    public static partial DocumentDto ToDto(this Document document);

    [MapProperty("Documents.Count", nameof(FolderDto.DocumentCount))]
    public static partial FolderDto ToDto(this Folder folder);

    public static partial TagDto ToDto(this Tag tag);
}
