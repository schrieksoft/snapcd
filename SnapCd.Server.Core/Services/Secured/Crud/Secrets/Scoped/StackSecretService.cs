// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SnapCd.Contracts.Dto.Secrets.Scoped;
using SnapCd.Server.Core.Database;
using SnapCd.Server.Core.Entities.Definition.Secrets.Scoped;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Repositories.Organizations.Secured.Secrets.Scoped;
using SnapCd.Server.Core.Services.Secured.Crud.Generic;

namespace SnapCd.Server.Core.Services.Secured.Crud.Secrets.Scoped;

public class StackSecretService(NamespaceSecretSecuredRepository repository)
    : StackChildService<NamespaceSecret, StackSecretDto, StackSecretDto, StackSecretDto, StackSecretMetadataReadDto>(repository)
{
    protected override SnapCdDbContext Db => repository.Repository.DbContext;

    protected override Expression<Func<NamespaceSecret, bool>> OnRoot =>
        e => Db.Namespaces.Any(n => n.Id == e.NamespaceId && n.ParentNamespaceId == null && n.Id == n.StackId);

    protected override Guid StackIdOf(StackSecretDto dto) => dto.StackId;

    protected override NamespaceSecret New(Guid organizationId) => new() { Id = Guid.NewGuid(), OrganizationId = organizationId };

    protected override void Apply(NamespaceSecret entity, StackSecretDto dto)
    {
        entity.NamespaceId = dto.StackId;
        entity.Name = dto.Name;
    }

    protected override StackSecretDto ToDto(NamespaceSecret entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        StackId = entity.NamespaceId
    };

    public override async Task<List<StackSecretMetadataReadDto>> ListMetadata(Guid organizationId) =>
        (await repository.ListMetadata(organizationId, q => q.Where(OnRoot)))
        .Select(m => new StackSecretMetadataReadDto { Id = m.Id, Name = m.Name, StackId = m.NamespaceId })
        .ToList();

    public override async Task<StackSecretMetadataReadDto> GetMetadata(Guid id, Guid organizationId)
    {
        await EnsureOnRoot(id, organizationId);
        var m = await repository.GetMetadata(id, organizationId);

        return new StackSecretMetadataReadDto { Id = m.Id, Name = m.Name, StackId = m.NamespaceId };
    }

    public async Task<StackSecretDto> GetByName(string name, Guid organizationId) =>
        await Get(await IdByName(name, organizationId), organizationId);

    public async Task<StackSecretMetadataReadDto> GetMetadataByName(string name, Guid organizationId) =>
        await GetMetadata(await IdByName(name, organizationId), organizationId);

    private async Task<Guid> IdByName(string name, Guid organizationId)
    {
        var id = await Db.Set<NamespaceSecret>()
            .Where(s => s.Name == name && s.OrganizationId == organizationId)
            .Where(OnRoot)
            .Select(s => (Guid?)s.Id)
            .SingleOrDefaultAsync();

        return id ?? throw new EntityNotFoundException($"Stack Secret with Name {name} not found.");
    }
}
