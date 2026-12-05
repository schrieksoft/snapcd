// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SnapCd.Contracts;
using SnapCd.Contracts.Dto.Stacks;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Repositories.Organizations.Secured;
using SnapCd.Server.Core.Views.Metadata;

namespace SnapCd.Server.Core.Services.Secured.Crud;

/// <summary>
/// The Stack surface, answered from root Namespaces. A Stack is the root Namespace that carries its
/// id, and a Namespace that is not a root is not found here.
/// </summary>
public class StackService(NamespaceSecuredRepository namespaces) : IDisposable
{
    private static readonly Expression<Func<Namespace, bool>> IsRoot =
        n => n.ParentNamespaceId == null;

    public void Dispose() => namespaces.Dispose();

    public async Task<StackReadDto> Create(StackCreateDto dto, Guid organizationId)
    {
        var root = await namespaces.Create(new Namespace
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Name = dto.Name,
            TriggerBehaviourOnModified = (NamespaceTriggerBehaviour?)dto.TriggerBehaviourOnModified,
            // What a Stack's boundary was: everything inside reads everything inside, nothing outside does.
            DefaultOutputSetDownstreamRestriction = OutputSetDownstreamRestriction.All,
            DefaultOutputSetDownstreamRestrictionExemption = OutputSetDownstreamRestrictionExemption.OwnNamespaceAndDescendants
        });

        return ToDto(root);
    }

    public async Task<List<StackReadDto>> List(Guid organizationId) =>
        (await namespaces.List(organizationId, q => q.Where(IsRoot))).Select(ToDto).ToList();

    public async Task<StackReadDto> Get(Guid id, Guid organizationId) =>
        ToDto(await namespaces.Get(id, organizationId, q => q.Where(IsRoot)));

    public async Task<StackReadDto> GetByName(string name, Guid organizationId) =>
        await Get(await IdByName(name, organizationId), organizationId);

    public async Task<List<StackMetadataReadDto>> ListMetadata(Guid organizationId) =>
        (await namespaces.ListMetadata(organizationId, q => q.Where(IsRoot))).Select(ToMetadataDto).ToList();

    public async Task<StackMetadataReadDto> GetMetadata(Guid id, Guid organizationId)
    {
        await EnsureIsRoot(id, organizationId);
        return ToMetadataDto(await namespaces.GetMetadata(id, organizationId));
    }

    public async Task<StackMetadataReadDto> GetMetadataByName(string name, Guid organizationId) =>
        ToMetadataDto(await namespaces.GetMetadata(await IdByName(name, organizationId), organizationId));

    public async Task<StackReadDto> Update(StackUpdateDto dto, Guid id, Guid organizationId)
    {
        var root = await namespaces.Get(id, organizationId, q => q.Where(IsRoot));
        root.Name = dto.Name;
        root.TriggerBehaviourOnModified = (NamespaceTriggerBehaviour?)dto.TriggerBehaviourOnModified;

        return ToDto(await namespaces.Update(root));
    }

    public async Task Delete(Guid id, Guid organizationId)
    {
        await EnsureIsRoot(id, organizationId);
        await namespaces.Delete(id, organizationId);
    }

    private async Task<Guid> IdByName(string name, Guid organizationId)
    {
        var id = await namespaces.Repository.DbContext.Namespaces
            .Where(n => n.OrganizationId == organizationId && n.Name == name)
            .Where(IsRoot)
            .Select(n => (Guid?)n.Id)
            .SingleOrDefaultAsync();

        return id ?? throw new EntityNotFoundException($"Stack with Name {name} not found.");
    }

    private async Task EnsureIsRoot(Guid id, Guid organizationId)
    {
        var isRoot = await namespaces.Repository.DbContext.Namespaces
            .Where(n => n.Id == id && n.OrganizationId == organizationId)
            .AnyAsync(IsRoot);

        if (!isRoot) throw new EntityNotFoundException($"Stack with ID {id} not found.");
    }

    private static StackReadDto ToDto(Namespace root) => new()
    {
        Id = root.Id,
        Name = root.Name,
        TriggerBehaviourOnModified = (StackTriggerBehaviour?)root.TriggerBehaviourOnModified
    };

    private static StackMetadataReadDto ToMetadataDto(NamespaceMetadata root) => new() { Id = root.Id, Name = root.Name };
}
