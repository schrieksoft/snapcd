// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts.Dto.Missions;
using SnapCd.Server.Core.Database;
using SnapCd.Server.Core.Entities.Definition.Missions;
using SnapCd.Server.Core.Repositories.Organizations.Secured;
using SnapCd.Server.Core.Services.Secured.Crud.Generic;
using System.Linq.Expressions;

namespace SnapCd.Server.Core.Services.Secured.Crud;

public class StackMissionService(NamespaceMissionSecuredRepository repository)
    : StackChildService<NamespaceMission, StackMissionCreateDto, StackMissionUpdateDto, StackMissionReadDto, StackMissionMetadataReadDto>(repository)
{
    protected override SnapCdDbContext Db => repository.Repository.DbContext;

    protected override Expression<Func<NamespaceMission, bool>> OnRoot =>
        e => Db.Namespaces.Any(n => n.Id == e.NamespaceId && n.ParentNamespaceId == null && n.Id == n.StackId);

    protected override Guid StackIdOf(StackMissionCreateDto dto) => dto.StackId;

    protected override NamespaceMission New(Guid organizationId) => new() { Id = Guid.NewGuid(), OrganizationId = organizationId };

    protected override void Apply(NamespaceMission entity, StackMissionCreateDto dto)
    {
        entity.NamespaceId = dto.StackId;
        entity.AgentId = dto.AgentId;
        entity.MissionType = dto.MissionType;
        entity.SidecarName = dto.SidecarName;
        entity.IsDisabled = dto.IsDisabled;
    }

    protected override StackMissionReadDto ToDto(NamespaceMission entity) => new()
    {
        Id = entity.Id,
        StackId = entity.NamespaceId,
        AgentId = entity.AgentId,
        MissionType = entity.MissionType,
        SidecarName = entity.SidecarName,
        IsDisabled = entity.IsDisabled,
    };

    public override async Task<List<StackMissionMetadataReadDto>> ListMetadata(Guid organizationId) =>
        (await repository.ListMetadata(organizationId, q => q.Where(OnRoot)))
        .Select(m => new StackMissionMetadataReadDto { Id = m.Id, AgentId = m.AgentId, StackId = m.NamespaceId })
        .ToList();

    public override async Task<StackMissionMetadataReadDto> GetMetadata(Guid id, Guid organizationId)
    {
        await EnsureOnRoot(id, organizationId);
        var m = await repository.GetMetadata(id, organizationId);

        return new StackMissionMetadataReadDto { Id = m.Id, AgentId = m.AgentId, StackId = m.NamespaceId };
    }

    public Task<List<StackMissionReadDto>> ListByAgent(Guid agentId, Guid organizationId) =>
        ListWhere(organizationId, m => m.AgentId == agentId);

    public Task<List<StackMissionReadDto>> ListByStack(Guid stackId, Guid organizationId) =>
        ListWhere(organizationId, m => m.NamespaceId == stackId);
}
