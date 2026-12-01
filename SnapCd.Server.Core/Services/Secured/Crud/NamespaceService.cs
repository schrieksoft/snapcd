// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts.Dto.Namespaces;
using SnapCd.Server.Core.Events.Repository.Organization;
using SnapCd.Server.Core.Mappers;
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured;
using SnapCd.Server.Core.Repositories.Organizations.Secured;
using SnapCd.Server.Core.Services.Secured.Crud.Generic;
using SnapCd.Server.Core.Settings.Repositories;
using SnapCd.Server.Core.Views.Metadata;

namespace SnapCd.Server.Core.Services.Secured.Crud;

public class
    NamespaceService : GenericCrudService<
    Entities.Definition.Namespace, 
    NamespaceMetadata,NamespaceCreateDto, NamespaceUpdateDto, 
    NamespaceReadDto, 
    NamespaceMetadataReadDto, 
    NamespaceSecuredRepository, 
    NamespaceRepository, 
    NamespaceCreatedEvent, 
    NamespaceUpdatedEvent,
    NamespaceDeletedEvent, 
    NamespaceRepositorySettings>
{
    public NamespaceService(
        NamespaceSecuredRepository securedRepository
    ) : base(securedRepository)
    {
    }

    protected override Entities.Definition.Namespace MapToEntity(NamespaceCreateDto dto, Guid organizationId)
    {
        return NamespaceMapper.ToEntity(dto, organizationId);
    }

    protected override NamespaceReadDto MapToDto(Entities.Definition.Namespace entity)
    {
        return NamespaceMapper.ToDto(entity);
    }

    protected override NamespaceMetadataReadDto MapToMetadataDto(NamespaceMetadata view)
    {
        return NamespaceMapper.ToMetadataDto(view);
    }

    protected override void UpdateEntityFromDto(Entities.Definition.Namespace entity, NamespaceUpdateDto dto)
    {
        NamespaceMapper.UpdateEntity(entity, dto);
    }

    public override async Task<NamespaceReadDto> Get(Guid id, Guid organizationId) =>
        (await WithRoot([await base.Get(id, organizationId)], organizationId))[0];

    public override async Task<NamespaceReadDto> GetByCriteria(Func<NamespaceSecuredRepository, Task<Entities.Definition.Namespace>> criteria)
    {
        var entity = await criteria(SecuredRepository);

        return (await WithRoot([MapToDto(entity)], entity.OrganizationId))[0];
    }

    public override async Task<NamespaceReadDto> Create(NamespaceCreateDto dto, Guid organizationId) =>
        (await WithRoot([await base.Create(dto, organizationId)], organizationId))[0];

    public override async Task<NamespaceReadDto> Update(NamespaceUpdateDto dto, Guid id, Guid organizationId) =>
        (await WithRoot([await base.Update(dto, id, organizationId)], organizationId))[0];

    public override async Task<List<NamespaceReadDto>> List(Guid organizationId) =>
        await WithRoot(await base.List(organizationId), organizationId);

    public override async Task<List<NamespaceReadDto>> ListByParentId(Guid parentId, Guid organizationId) =>
        await WithRoot(await base.ListByParentId(parentId, organizationId), organizationId);

    /// <summary>The Stack id of the DTO is the id of the top-level Namespace above.</summary>
    private async Task<List<NamespaceReadDto>> WithRoot(List<NamespaceReadDto> dtos, Guid organizationId)
    {
        var roots = await SecuredRepository.RootIdsOf(dtos.Select(d => d.Id).ToList(), organizationId);

        foreach (var dto in dtos)
            dto.StackId = roots.GetValueOrDefault(dto.Id);

        return dtos;
    }

    public async Task<NamespaceReadDto> Get(Guid parentNamespaceId, string name, Guid organizationId)
    {
        return await GetByCriteria(repo => repo.Get(parentNamespaceId, name, organizationId));
    }

    public async Task<NamespaceMetadataReadDto> GetMetadata(Guid parentNamespaceId, string name, Guid organizationId)
    {
        var view = await SecuredRepository.GetMetadata(parentNamespaceId, name, organizationId);
        return NamespaceMapper.ToMetadataDto(view);
    }

    public async Task<NamespaceMetadataReadDto> GetMetadata(string topLevelName, string name, Guid organizationId)
    {
        var view = await SecuredRepository.GetMetadata(topLevelName, name, organizationId);
        return NamespaceMapper.ToMetadataDto(view);
    }

    public Task<NamespaceReadDto> GetByParent(Guid parentNamespaceId, string name, Guid organizationId) =>
        GetByCriteria(repo => repo.GetByParent(parentNamespaceId, name, organizationId));

    public Task<NamespaceReadDto> GetRoot(string name, Guid organizationId) =>
        GetByCriteria(repo => repo.GetRoot(name, organizationId));

    public Task<NamespaceReadDto> GetByNumber(int number, Guid organizationId) =>
        GetByCriteria(repo => repo.GetByNumber(number, organizationId));

    public async Task<NamespaceMetadataReadDto> GetMetadataByParent(Guid parentNamespaceId, string name, Guid organizationId) =>
        NamespaceMapper.ToMetadataDto(await SecuredRepository.GetMetadataByParent(parentNamespaceId, name, organizationId));

    public async Task<NamespaceMetadataReadDto> GetRootMetadata(string name, Guid organizationId) =>
        NamespaceMapper.ToMetadataDto(await SecuredRepository.GetRootMetadata(name, organizationId));

    public async Task<NamespaceMetadataReadDto> GetMetadataByNumber(int number, Guid organizationId) =>
        NamespaceMapper.ToMetadataDto(await SecuredRepository.GetMetadataByNumber(number, organizationId));
}
