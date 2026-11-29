// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts.Dto.IntegrationStackSupplies;
using SnapCd.Server.Core.Database;
using SnapCd.Server.Core.Entities.Definition.IntegrationSupplies;
using SnapCd.Server.Core.Repositories.Organizations.Secured.IntegrationSupplies;
using SnapCd.Server.Core.Services.Secured.Crud.Generic;
using System.Linq.Expressions;

namespace SnapCd.Server.Core.Services.Secured.Crud;

public class IntegrationStackSupplyService(IntegrationNamespaceSupplySecuredRepository repository)
    : StackChildService<IntegrationNamespaceSupply, IntegrationStackSupplyCreateDto, IntegrationStackSupplyUpdateDto, IntegrationStackSupplyReadDto, IntegrationStackSupplyMetadataReadDto>(repository)
{
    protected override SnapCdDbContext Db => repository.Repository.DbContext;

    protected override Expression<Func<IntegrationNamespaceSupply, bool>> OnRoot =>
        e => Db.Namespaces.Any(n => n.Id == e.NamespaceId && n.ParentNamespaceId == null && n.Id == n.StackId);

    protected override Guid StackIdOf(IntegrationStackSupplyCreateDto dto) => dto.StackId;

    protected override IntegrationNamespaceSupply New(Guid organizationId) => new() { Id = Guid.NewGuid(), OrganizationId = organizationId };

    protected override void Apply(IntegrationNamespaceSupply entity, IntegrationStackSupplyCreateDto dto)
    {
        entity.NamespaceId = dto.StackId;
        entity.IntegrationId = dto.IntegrationId;
        // A supply to a Stack reached every Namespace in it.
        entity.InheritedByDescendants = true;
    }

    protected override IntegrationStackSupplyReadDto ToDto(IntegrationNamespaceSupply entity) => new()
    {
        Id = entity.Id,
        StackId = entity.NamespaceId,
        IntegrationId = entity.IntegrationId,
    };

    public override async Task<List<IntegrationStackSupplyMetadataReadDto>> ListMetadata(Guid organizationId) =>
        (await repository.ListMetadata(organizationId, q => q.Where(OnRoot)))
        .Select(m => new IntegrationStackSupplyMetadataReadDto { Id = m.Id, IntegrationId = m.IntegrationId, StackId = m.NamespaceId })
        .ToList();

    public override async Task<IntegrationStackSupplyMetadataReadDto> GetMetadata(Guid id, Guid organizationId)
    {
        await EnsureOnRoot(id, organizationId);
        var m = await repository.GetMetadata(id, organizationId);

        return new IntegrationStackSupplyMetadataReadDto { Id = m.Id, IntegrationId = m.IntegrationId, StackId = m.NamespaceId };
    }
}
