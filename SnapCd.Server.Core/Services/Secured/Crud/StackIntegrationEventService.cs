// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts.Dto.IntegrationEvents;
using SnapCd.Server.Core.Database;
using SnapCd.Server.Core.Entities.Definition.IntegrationEvents;
using SnapCd.Server.Core.Repositories.Organizations.Secured;
using SnapCd.Server.Core.Services.Secured.Crud.Generic;
using System.Linq.Expressions;

namespace SnapCd.Server.Core.Services.Secured.Crud;

public class StackIntegrationEventService(NamespaceIntegrationEventSecuredRepository repository)
    : StackChildService<NamespaceIntegrationEvent, StackIntegrationEventCreateDto, StackIntegrationEventUpdateDto, StackIntegrationEventReadDto, StackIntegrationEventMetadataReadDto>(repository)
{
    protected override SnapCdDbContext Db => repository.Repository.DbContext;

    protected override Expression<Func<NamespaceIntegrationEvent, bool>> OnRoot =>
        e => Db.Namespaces.Any(n => n.Id == e.NamespaceId && n.ParentNamespaceId == null && n.Id == n.StackId);

    protected override Guid StackIdOf(StackIntegrationEventCreateDto dto) => dto.StackId;

    protected override NamespaceIntegrationEvent New(Guid organizationId) => new() { Id = Guid.NewGuid(), OrganizationId = organizationId };

    protected override void Apply(NamespaceIntegrationEvent entity, StackIntegrationEventCreateDto dto)
    {
        entity.NamespaceId = dto.StackId;
        entity.IntegrationId = dto.IntegrationId;
        entity.Trigger = dto.Trigger;
        entity.Template = dto.Template;
        entity.Filter = dto.Filter;
        entity.IsDisabled = dto.IsDisabled;
    }

    protected override StackIntegrationEventReadDto ToDto(NamespaceIntegrationEvent entity) => new()
    {
        Id = entity.Id,
        StackId = entity.NamespaceId,
        IntegrationId = entity.IntegrationId,
        Trigger = entity.Trigger,
        Template = entity.Template,
        Filter = entity.Filter,
        IsDisabled = entity.IsDisabled,
    };

    public override async Task<List<StackIntegrationEventMetadataReadDto>> ListMetadata(Guid organizationId) =>
        (await repository.ListMetadata(organizationId, q => q.Where(OnRoot)))
        .Select(m => new StackIntegrationEventMetadataReadDto { Id = m.Id, IntegrationId = m.IntegrationId, StackId = m.NamespaceId })
        .ToList();

    public override async Task<StackIntegrationEventMetadataReadDto> GetMetadata(Guid id, Guid organizationId)
    {
        await EnsureOnRoot(id, organizationId);
        var m = await repository.GetMetadata(id, organizationId);

        return new StackIntegrationEventMetadataReadDto { Id = m.Id, IntegrationId = m.IntegrationId, StackId = m.NamespaceId };
    }

    public Task<List<StackIntegrationEventReadDto>> ListByIntegration(Guid integrationId, Guid organizationId) =>
        ListWhere(organizationId, e => e.IntegrationId == integrationId);

    public Task<List<StackIntegrationEventReadDto>> ListByStack(Guid stackId, Guid organizationId) =>
        ListWhere(organizationId, e => e.NamespaceId == stackId);
}
