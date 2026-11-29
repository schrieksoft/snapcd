// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SnapCd.Server.Core.Database;
using SnapCd.Server.Core.Entities.Interfaces;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Repositories.Organizations.Secured.Generic;

namespace SnapCd.Server.Core.Services.Secured.Crud.Generic;

public interface IStackChildService<TCreateDto, TUpdateDto, TDto, TMetadataDto>
{
    Task<TDto> Create(TCreateDto dto, Guid organizationId);
    Task<List<TDto>> List(Guid organizationId);
    Task<TDto> Get(Guid id, Guid organizationId);
    Task<List<TMetadataDto>> ListMetadata(Guid organizationId);
    Task<TMetadataDto> GetMetadata(Guid id, Guid organizationId);
    Task<TDto> Update(TUpdateDto dto, Guid id, Guid organizationId);
    Task Delete(Guid id, Guid organizationId);
}

/// <summary>
/// Something that belonged to a Stack, answered from the rows the root Namespace of that id holds.
/// A row on a Namespace that is not a root is not found here, and none is created on one.
/// </summary>
public abstract class StackChildService<TEntity, TCreateDto, TUpdateDto, TDto, TMetadataDto>(
    IEntitySecuredRepository<TEntity> repository)
    : IStackChildService<TCreateDto, TUpdateDto, TDto, TMetadataDto>, IDisposable
    where TEntity : class, IEntity
    where TUpdateDto : TCreateDto
{
    protected abstract SnapCdDbContext Db { get; }

    /// <summary>Whether the row sits on a root Namespace.</summary>
    protected abstract Expression<Func<TEntity, bool>> OnRoot { get; }

    protected abstract Guid StackIdOf(TCreateDto dto);
    protected abstract TEntity New(Guid organizationId);
    protected abstract void Apply(TEntity entity, TCreateDto dto);
    protected abstract TDto ToDto(TEntity entity);

    public abstract Task<List<TMetadataDto>> ListMetadata(Guid organizationId);
    public abstract Task<TMetadataDto> GetMetadata(Guid id, Guid organizationId);

    public void Dispose() => repository.Dispose();

    public async Task<TDto> Create(TCreateDto dto, Guid organizationId)
    {
        await EnsureIsRoot(StackIdOf(dto), organizationId);

        var entity = New(organizationId);
        Apply(entity, dto);

        return ToDto(await repository.Create(entity));
    }

    public Task<List<TDto>> List(Guid organizationId) => ListWhere(organizationId, _ => true);

    public async Task<TDto> Get(Guid id, Guid organizationId) =>
        ToDto(await repository.Get(id, organizationId, q => q.Where(OnRoot)));

    public async Task<TDto> Update(TUpdateDto dto, Guid id, Guid organizationId)
    {
        var entity = await repository.Get(id, organizationId, q => q.Where(OnRoot));
        await EnsureIsRoot(StackIdOf(dto), organizationId);
        Apply(entity, dto);

        return ToDto(await repository.Update(entity));
    }

    public async Task Delete(Guid id, Guid organizationId)
    {
        await EnsureOnRoot(id, organizationId);
        await repository.Delete(id, organizationId);
    }

    protected async Task<List<TDto>> ListWhere(Guid organizationId, Expression<Func<TEntity, bool>> filter) =>
        (await repository.List(organizationId, q => q.Where(OnRoot).Where(filter))).Select(ToDto).ToList();

    protected async Task EnsureOnRoot(Guid id, Guid organizationId)
    {
        var onRoot = await Db.Set<TEntity>()
            .Where(e => e.Id == id && e.OrganizationId == organizationId)
            .AnyAsync(OnRoot);

        if (!onRoot) throw new EntityNotFoundException($"{typeof(TDto).Name.Replace("ReadDto", "")} with ID {id} not found.");
    }

    private async Task EnsureIsRoot(Guid stackId, Guid organizationId)
    {
        var isRoot = await Db.Namespaces.AnyAsync(n =>
            n.Id == stackId && n.OrganizationId == organizationId && n.ParentNamespaceId == null && n.Id == n.StackId);

        if (!isRoot) throw new EntityNotFoundException($"Stack with ID {stackId} not found.");
    }
}
