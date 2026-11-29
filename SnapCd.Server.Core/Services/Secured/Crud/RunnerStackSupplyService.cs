// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts.Dto.RunnerStackSupplies;
using SnapCd.Server.Core.Database;
using SnapCd.Server.Core.Entities.Definition.RunnerSupplies;
using SnapCd.Server.Core.Repositories.Organizations.Secured.RunnerSupplies;
using SnapCd.Server.Core.Services.Secured.Crud.Generic;
using System.Linq.Expressions;

namespace SnapCd.Server.Core.Services.Secured.Crud;

public class RunnerStackSupplyService(RunnerNamespaceSupplySecuredRepository repository)
    : StackChildService<RunnerNamespaceSupply, RunnerStackSupplyCreateDto, RunnerStackSupplyUpdateDto, RunnerStackSupplyReadDto, RunnerStackSupplyMetadataReadDto>(repository)
{
    protected override SnapCdDbContext Db => repository.Repository.DbContext;

    protected override Expression<Func<RunnerNamespaceSupply, bool>> OnRoot =>
        e => Db.Namespaces.Any(n => n.Id == e.NamespaceId && n.ParentNamespaceId == null && n.Id == n.StackId);

    protected override Guid StackIdOf(RunnerStackSupplyCreateDto dto) => dto.StackId;

    protected override RunnerNamespaceSupply New(Guid organizationId) => new() { Id = Guid.NewGuid(), OrganizationId = organizationId };

    protected override void Apply(RunnerNamespaceSupply entity, RunnerStackSupplyCreateDto dto)
    {
        entity.NamespaceId = dto.StackId;
        entity.RunnerId = dto.RunnerId;
        // A supply to a Stack reached every Namespace in it.
        entity.InheritedByDescendants = true;
    }

    protected override RunnerStackSupplyReadDto ToDto(RunnerNamespaceSupply entity) => new()
    {
        Id = entity.Id,
        StackId = entity.NamespaceId,
        RunnerId = entity.RunnerId,
    };

    public override async Task<List<RunnerStackSupplyMetadataReadDto>> ListMetadata(Guid organizationId) =>
        (await repository.ListMetadata(organizationId, q => q.Where(OnRoot)))
        .Select(m => new RunnerStackSupplyMetadataReadDto { Id = m.Id, RunnerId = m.RunnerId, StackId = m.NamespaceId })
        .ToList();

    public override async Task<RunnerStackSupplyMetadataReadDto> GetMetadata(Guid id, Guid organizationId)
    {
        await EnsureOnRoot(id, organizationId);
        var m = await repository.GetMetadata(id, organizationId);

        return new RunnerStackSupplyMetadataReadDto { Id = m.Id, RunnerId = m.RunnerId, StackId = m.NamespaceId };
    }
}
