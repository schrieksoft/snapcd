// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SnapCd.Contracts;
using SnapCd.Server.Core.Database;
using SnapCd.Server.Core.Entities.Interfaces;
using SnapCd.Server.Core.Enums;
using SnapCd.Server.Core.Events.Repository.Organization.Base;
using SnapCd.Server.Core.Licensing.Services;
using SnapCd.Server.Core.Mappers.Repositories;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Settings.Interfaces;
using System.Linq.Expressions;
using SnapCd.Server.Core.Services.Interfaces.PrincipalProvider;
using SnapCd.Server.Core.Services.Nonsecured.MaintenanceMode;
using SnapCd.Server.Core.Services.Utils;
using SnapCd.Server.Core.Views.Metadata;
using SnapCd.Server.Core.Views;

namespace SnapCd.Server.Core.Repositories.Organizations.Nonsecured.Generic;

public record QuotaCheckResult(bool IsExceeded, int CurrentCount, int Limit);

public abstract class GenericRepository<TEntity, TDto, TMetadata, TCreateEvent, TUpdateEvent, TDeleteEvent, TSettings> : IDisposable
    where TEntity : class, IEntity
    where TMetadata : EntityMetadataBase
    where TCreateEvent : CreatedEvent<TDto>, new()
    where TUpdateEvent : UpdatedEvent<TDto>, new()
    where TDeleteEvent : DeletedEvent<TDto>, new()
    where TSettings : class, IEntitySettings
{
    public readonly SnapCdDbContext DbContext;
    protected readonly IPrincipalProvider PrincipalProvider;
    protected readonly IPublishEndpoint Bus;
    protected readonly IOptions<TSettings> Options;
    protected readonly QuotaService? QuotaService;

    private bool _deferEvents;
    private readonly List<Func<Task>> _pendingEvents = new();

    /// <summary>
    /// When true, create/update/delete events are NOT published by this repository instance regardless
    /// of the entity settings — for high-frequency writes (e.g. streamed mission-log appends) where the
    /// event would be noise. Audit fields are still stamped. Set once via the constructor; default false.
    /// </summary>
    protected readonly bool SuppressEvents;

    /// <summary>The top-level Namespace above each Namespace, to compose into a query on this repository.</summary>
    public IQueryable<NamespaceRoot> NamespaceRoots() => NamespaceRoot.Of(DbContext);

    /// <summary>Each Namespace with every Namespace at or above it, to compose into a query on this repository.</summary>
    public IQueryable<NamespaceAncestor> NamespaceAncestors() => DbContext.NamespaceAncestors;

    public GenericRepository(SnapCdDbContext dbContext, IPrincipalProvider principalProvider, IPublishEndpoint bus, IOptions<TSettings> options, QuotaService? quotaService = null, bool suppressEvents = false)
    {
        DbContext = dbContext;
        PrincipalProvider = principalProvider;
        Bus = bus;
        Options = options;
        QuotaService = quotaService;
        SuppressEvents = suppressEvents;
    }

    /// <summary>
    /// Helper method for derived classes to check quota using QuotaService.
    /// </summary>
    protected async Task<QuotaCheckResult> CheckQuotaWithServiceAsync(Guid organizationId, string quotaName, int currentCount)
    {
        if (QuotaService == null)
        {
            return new QuotaCheckResult(false, 0, 0); // No quota enforcement if service not available
        }

        var allowance = await QuotaService.GetAllowanceAsync(organizationId, quotaName);

        return new QuotaCheckResult(
            allowance.IsExceededAt(currentCount),
            currentCount,
            allowance.LimitOrNull ?? 0);
    }

    /// <summary>
    /// Throws when the organization is not entitled to the resource at all, as opposed to being
    /// within or over a numeric limit.
    /// </summary>
    protected static void EnsureEntitled(QuotaAllowance allowance)
    {
        if (allowance is QuotaAllowance.DeniedAllowance)
            throw new QuotaExceededException(
                "Organization",
                0,
                0,
                "This organization is not entitled to create resources.");
    }

    public void Dispose()
    {
        DbContext.Dispose();
    }

    protected virtual List<object> AdditionalCreateMessages(TEntity entity) => new();
    protected virtual List<object> AdditionalUpdateMessages(TEntity entity) => new();
    protected virtual List<object> AdditionalDeleteMessages(TEntity entity) => new();

    protected virtual Task<QuotaCheckResult> CheckQuotaAsync(TEntity entity)
    {
        // Default: no quota enforcement. Override in derived class and use CheckQuotaWithServiceAsync.
        return Task.FromResult(new QuotaCheckResult(false, 0, 0));
    }

    protected async Task EnqueueOrPublish(Func<Task> publishAction)
    {
        if (_deferEvents)
            _pendingEvents.Add(publishAction);
        else
            await publishAction();
    }

    private async Task FlushPendingEvents()
    {
        foreach (var action in _pendingEvents)
            await action();
        _pendingEvents.Clear();
    }

    protected async Task PublishAdditionalMessages(List<object> messages)
    {
        foreach (var message in messages)
            await EnqueueOrPublish(() => Bus.Publish(message,
                publishContext => { publishContext.TimeToLive = Options.Value.EventTtl; }));
    }

    public virtual async Task<TEntity> Get(
        Guid id,
        Guid organizationId,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? queryModifier = null)
    {
        var query = DbContext.Set<TEntity>().AsQueryable();

        if (queryModifier != null) query = queryModifier(query);

        var entity = query
            .FirstOrDefault(m => m.Id == id && m.OrganizationId == organizationId);

        if (entity == null)
            throw new EntityNotFoundException($"{typeof(TEntity).Name} with ID {id} not found.");

        return entity;
    }
    

    public virtual async Task<TProjection> Get<TProjection>(
        Guid id,
        Guid organizationId,
        Func<IQueryable<TEntity>, IQueryable<TProjection>> queryModifier)
    {
        var query = DbContext.Set<TEntity>()
            .Where(m => m.Id == id && m.OrganizationId == organizationId);

        var projected = queryModifier(query);

        var result = projected.FirstOrDefault();

        if (result == null)
            throw new EntityNotFoundException($"{typeof(TEntity).Name} with ID {id} not found.");

        return result;
    }

    protected virtual async Task<TEntity> CreateInTransaction(TEntity entity)
    {
        _deferEvents = true;
        TEntity result;
        await using var transaction = await DbContext.Database.BeginTransactionAsync();
        try
        {
            result = await ExecuteCreate(entity);
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            _deferEvents = false;
            _pendingEvents.Clear();
            throw;
        }
        _deferEvents = false;
        await FlushPendingEvents();
        return result;
    }

    public async Task<TEntity> Create(TEntity entity)
    {
        // This method is not *virtual* on purpose. Override the "ExecuteCreate" method
        return await CreateInTransaction(entity);
    }

    public virtual async Task<TEntity> ExecuteCreate(TEntity entity)
    {
        await MaintenanceGate.EnsureWriteAllowedAsync();

        if (entity.Id == Guid.Empty)
            throw new IdIsEmptyException($"{typeof(TEntity).Name} ID cannot be empty.");

        if (entity.OrganizationId == Guid.Empty)
            throw new OrganizationIdIsEmptyException();

        // Check quota before creating
        var quotaResult = await CheckQuotaAsync(entity);
        if (quotaResult is { IsExceeded: true })
        {
            throw new QuotaExceededException(
                typeof(TEntity).Name,
                quotaResult.CurrentCount,
                quotaResult.Limit,
                $"{typeof(TEntity).Name} quota exceeded. Current: {quotaResult.CurrentCount}, Limit: {quotaResult.Limit}");
        }

        var principalId = PrincipalProvider.GetSubjectOrDefault(entity.OrganizationId);
        var principalDiscriminator = PrincipalProvider.GetPrincipalDiscriminatorOrDefault();
        var auditDiscriminator = ConvertToAuditPrincipalDiscriminator(principalDiscriminator);
        var agentId = PrincipalProvider.GetAgentId();

        // Set audit fields

        var now = DateTime.UtcNow;

        entity.CreatedBy = principalId;
        entity.CreatedByPrincipalDiscriminator = auditDiscriminator;
        entity.CreatedByAgentId = agentId;
        entity.CreatedDateTime = now;
        entity.ModifiedBy = principalId;
        entity.ModifiedByPrincipalDiscriminator = auditDiscriminator;
        entity.ModifiedByAgentId = agentId;
        entity.ModifiedDateTime = now;

        DbContext.Set<TEntity>().Add(entity);

        // Only set owner if we have a real principal (not system)
        if (principalId != Guid.Empty && principalDiscriminator.HasValue) await MaybeSetOwner(entity.Id, entity.OrganizationId, principalId, principalDiscriminator.Value);

        await DbContext.SaveChangesAsync();

        if (Options.Value.EmitCreateEvents && !SuppressEvents)
        {
            await EnqueueOrPublish(() => Bus.Publish(EventMapper.ToCreateEto<TEntity, TDto, TCreateEvent>(entity, MapToDto, entity.OrganizationId),
                publishContext => { publishContext.TimeToLive = Options.Value.EventTtl; }));
            await PublishAdditionalMessages(AdditionalCreateMessages(entity));
        }

        return entity;
    }

    protected virtual async Task<TEntity> UpdateInTransaction(TEntity entity)
    {
        _deferEvents = true;
        TEntity result;
        await using var transaction = await DbContext.Database.BeginTransactionAsync();
        try
        {
            result = await ExecuteUpdate(entity);
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            _deferEvents = false;
            _pendingEvents.Clear();
            throw;
        }
        _deferEvents = false;
        await FlushPendingEvents();
        return result;
    }

    public async Task<TEntity> Update(TEntity entity)
    {
        // This method is not *virtual* on purpose. Override the "ExecuteUpdate" method
        return await UpdateInTransaction(entity);
    }

    public virtual async Task<TEntity> ExecuteUpdate(TEntity entity)
    {
        await MaintenanceGate.EnsureWriteAllowedAsync();

        if (entity.Id == Guid.Empty)
            throw new IdIsEmptyException($"{typeof(TEntity).Name} ID cannot be empty.");

        var existingEntity = DbContext.Set<TEntity>()
            .FirstOrDefault(m => m.Id == entity.Id && m.OrganizationId == entity.OrganizationId);

        if (existingEntity == null)
            throw new EntityNotFoundException($"{typeof(TEntity).Name} with ID {entity.Id} not found.");

        // The caller may already have changed this tracked instance, so the previous state is what was loaded.
        var previousEntity = OriginalOf(existingEntity);

        var principalId = PrincipalProvider.GetSubjectOrDefault(entity.OrganizationId);
        var principalDiscriminator = PrincipalProvider.GetPrincipalDiscriminatorOrDefault();
        var auditDiscriminator = ConvertToAuditPrincipalDiscriminator(principalDiscriminator);
        var agentId = PrincipalProvider.GetAgentId();

        // Preserve creation audit fields
        entity.CreatedBy = existingEntity.CreatedBy;
        entity.CreatedByPrincipalDiscriminator = existingEntity.CreatedByPrincipalDiscriminator;
        entity.CreatedByAgentId = existingEntity.CreatedByAgentId;
        entity.CreatedDateTime = existingEntity.CreatedDateTime;

        // Update modification audit fields
        entity.ModifiedBy = principalId;
        entity.ModifiedByPrincipalDiscriminator = auditDiscriminator;
        entity.ModifiedByAgentId = agentId;
        entity.ModifiedDateTime = DateTime.UtcNow;

        // Update the existing tracked entity
        DbContext.Entry(existingEntity).CurrentValues.SetValues(entity);
        await DbContext.SaveChangesAsync();

        if (Options.Value.EmitUpdateEvents && !SuppressEvents)
        {
            await EnqueueOrPublish(() => Bus.Publish(EventMapper.ToUpdateEto<TEntity, TDto, TUpdateEvent>(previousEntity, existingEntity, MapToDto, entity.OrganizationId),
                publishContext => { publishContext.TimeToLive = Options.Value.EventTtl; }));
            await PublishAdditionalMessages(AdditionalUpdateMessages(entity));
        }

        return existingEntity;
    }

    protected virtual async Task DeleteInTransaction(Guid id, Guid organizationId)
    {
        _deferEvents = true;
        await using var transaction = await DbContext.Database.BeginTransactionAsync();
        try
        {
            await ExecuteDelete(id, organizationId);
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            _deferEvents = false;
            _pendingEvents.Clear();
            throw;
        }
        _deferEvents = false;
        await FlushPendingEvents();
    }

    public async Task Delete(Guid id, Guid organizationId)
    {
        // This method is not *virtual* on purpose. Override the "ExecuteDelete" method
        await DeleteInTransaction(id, organizationId);
    }

    public virtual async Task ExecuteDelete(Guid id, Guid organizationId)
    {
        await MaintenanceGate.EnsureWriteAllowedAsync();

        var entity = DbContext.Set<TEntity>()
            .FirstOrDefault(m => m.Id == id && m.OrganizationId == organizationId);

        if (entity == null) throw new EntityNotFoundException($"{typeof(TEntity).Name} with ID {id} not found.");

        // Clone the entity before deletion for the event
        var deletedEntity = CloneEntity(entity);

        DbContext.Set<TEntity>().Remove(entity);
        await DbContext.SaveChangesAsync();

        if (Options.Value.EmitDeleteEvents && !SuppressEvents)
        {
            await EnqueueOrPublish(() => Bus.Publish(EventMapper.ToDeleteEto<TEntity, TDto, TDeleteEvent>(deletedEntity, MapToDto, organizationId),
                publishContext => { publishContext.TimeToLive = Options.Value.EventTtl; }));
            await PublishAdditionalMessages(AdditionalDeleteMessages(entity));
        }
    }

    public bool Exists(Guid id, Guid organizationId)
    {
        return DbContext.Set<TEntity>().Any(e => e.Id == id && e.OrganizationId == organizationId);
    }

    public virtual async Task<int> Count(
        Guid organizationId,
        IQueryable<TEntity>? query = null,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? queryModifier = null)
    {
        query ??= DbContext.Set<TEntity>();

        query = query.Where(m => m.OrganizationId == organizationId);

        if (queryModifier != null) query = queryModifier(query);

        // A secured read query holds a row once for each grant that reaches it.
        return query.Select(x => x.Id).Distinct().Count();
    }


    public virtual async Task<List<TEntity>> List(
        Guid organizationId,
        IQueryable<TEntity>? query = null,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? queryModifier = null,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
        int? pageNumber = null,
        int? pageSize = null)
    {
        query ??= DbContext.Set<TEntity>();

        query = query.Where(m => m.OrganizationId == organizationId);

        if (queryModifier != null) query = queryModifier(query);

        // Distinct precedes ordering and paging: the permission joins can fan a row out, and
        // deduplicating after the page has been cut both loses the ordering and leaves duplicates
        // that straddle a page boundary.
        query = query.Distinct();

        if (orderBy != null) query = orderBy(query);

        if (pageNumber.HasValue && pageSize.HasValue) query = query.Skip((pageNumber.Value - 1) * pageSize.Value).Take(pageSize.Value);

        return query.ToList();
    }

    /// <summary>
    /// What a metadata read returns. Declared once per entity so every metadata read agrees on
    /// what may be seen without reading the row.
    /// </summary>
    protected abstract Expression<Func<TEntity, TMetadata>> MetadataProjection { get; }

    /// <summary>
    /// Metadata for one row. Goes through Get, so whatever that narrows to applies here too: a
    /// repository that hides rows from a read hides them from a metadata read by construction.
    /// </summary>
    public virtual Task<TMetadata> GetMetadata(Guid id, Guid organizationId)
        => Get(id, organizationId, q => q.Select(MetadataProjection));

    /// <summary>
    /// Metadata for a set of rows, through List, with the same consequence. The caller narrows
    /// the rows and the projection is this repository's, so a metadata read cannot return a
    /// shape of the caller's choosing.
    /// </summary>
    public virtual Task<List<TMetadata>> ListMetadata(
        Guid organizationId,
        IQueryable<TEntity>? query = null,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? queryModifier = null,
        Func<IQueryable<TMetadata>, IOrderedQueryable<TMetadata>>? orderBy = null,
        int? pageNumber = null,
        int? pageSize = null)
        => List(
            organizationId,
            q => (queryModifier is null ? q : queryModifier(q)).Select(MetadataProjection),
            query,
            orderBy,
            pageNumber,
            pageSize);

    /// <summary>How many rows a metadata read would return. Goes through Count.</summary>
    public virtual Task<int> CountMetadata(
        Guid organizationId,
        IQueryable<TEntity>? query = null,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? queryModifier = null)
        => Count(organizationId, query, queryModifier);

    public virtual async Task<List<TProjection>> List<TProjection>(
        Guid organizationId,
        Func<IQueryable<TEntity>, IQueryable<TProjection>> projection,
        IQueryable<TEntity>? query = null,
        Func<IQueryable<TProjection>, IOrderedQueryable<TProjection>>? orderBy = null,
        int? pageNumber = null,
        int? pageSize = null)
    {
        query ??= DbContext.Set<TEntity>();
        query = query.Where(m => m.OrganizationId == organizationId);

        var projected = projection(query).Distinct();

        if (orderBy != null) projected = orderBy(projected);

        if (pageNumber.HasValue && pageSize.HasValue) projected = projected.Skip((pageNumber.Value - 1) * pageSize.Value).Take(pageSize.Value);

        return projected.ToList();
    }

    public virtual async Task<List<TEntity>> ListByParentId(
        Guid parentId,
        Guid organizationId,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? queryModifier = null,
        IQueryable<TEntity>? query = null,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
        int? pageNumber = null,
        int? pageSize = null
    )
    {
        var parentFilter = ByParentIdQueryModifier(parentId);
        var originalModifier = queryModifier;
        queryModifier = q =>
        {
            var filtered = parentFilter(q);
            return originalModifier != null ? originalModifier(filtered) : filtered;
        };

        return await List(
            organizationId,
            query,
            queryModifier,
            orderBy,
            pageNumber,
            pageSize);
    }

    public virtual async Task<List<TProjection>> ListByParentId<TProjection>(
        Guid parentId,
        Guid organizationId,
        Func<IQueryable<TEntity>, IQueryable<TProjection>> projection,
        IQueryable<TEntity>? query = null,
        Func<IQueryable<TProjection>, IOrderedQueryable<TProjection>>? orderBy = null,
        int? pageNumber = null,
        int? pageSize = null
    )
    {
        query ??= DbContext.Set<TEntity>();
        query = query.Where(m => m.OrganizationId == organizationId);

        // Apply parent ID filter
        query = ByParentIdQueryModifier(parentId)(query);

        var projected = projection(query).Distinct();

        if (orderBy != null) projected = orderBy(projected);

        if (pageNumber.HasValue && pageSize.HasValue) projected = projected.Skip((pageNumber.Value - 1) * pageSize.Value).Take(pageSize.Value);

        return projected.ToList();
    }

    protected abstract Func<IQueryable<TEntity>, IQueryable<TEntity>> ByParentIdQueryModifier(Guid parentId);

    /// <summary>
    /// Maps an entity to its DTO representation. Must be implemented by derived classes.
    /// </summary>
    protected abstract TDto MapToDto(TEntity entity);

    protected virtual async Task MaybeSetOwner(Guid id, Guid organizationId, Guid principalId, PrincipalDiscriminator principalDiscriminator)
    {
        switch (principalDiscriminator)
        {
            case PrincipalDiscriminator.User:
                await SetUserOwner(id, organizationId, principalId);
                break;
            case PrincipalDiscriminator.ServicePrincipal:
                await SetServicePrincipalOwner(id, organizationId, principalId);
                break;
            default:
                throw new InvalidOperationException($"Unsupported principal discriminator: {principalDiscriminator}");
        }
    }


    protected virtual async Task SetServicePrincipalOwner(Guid id, Guid organizationId, Guid servicePrincipalId)
    {
        // by default do nothing. Override in concrete class if owner needs to be set.
    }

    protected virtual async Task SetUserOwner(Guid id, Guid organizationId, Guid userId)
    {
        // by default do nothing. Override in concrete class if owner needs to be set.
    }

    protected AuditPrincipalDiscriminator ConvertToAuditPrincipalDiscriminator(PrincipalDiscriminator? principalDiscriminator)
    {
        if (!principalDiscriminator.HasValue)
            return AuditPrincipalDiscriminator.System;

        return principalDiscriminator.Value switch
        {
            PrincipalDiscriminator.User => AuditPrincipalDiscriminator.User,
            PrincipalDiscriminator.ServicePrincipal => AuditPrincipalDiscriminator.ServicePrincipal,
            _ => throw new InvalidOperationException($"Unsupported principal discriminator: {principalDiscriminator}")
        };
    }

    /// <summary>
    /// The entity as it was loaded from the database, before any change made to the tracked instance since.
    /// Only its own columns are set; navigation properties are left empty.
    /// </summary>
    protected TEntity OriginalOf(TEntity entity) => (TEntity)DbContext.Entry(entity).OriginalValues.ToObject();

    protected TEntity CloneEntity(TEntity entity)
    {
        // A shallow copy of the entry's current values
        var clone = (TEntity)Activator.CreateInstance(typeof(TEntity))!;
        var entry = DbContext.Entry(entity);

        // Copy current values to the clone
        var cloneEntry = DbContext.Entry(clone);
        cloneEntry.CurrentValues.SetValues(entry.CurrentValues);

        // Detach the clone so it doesn't interfere with tracking
        cloneEntry.State = EntityState.Detached;

        return clone;
    }
}