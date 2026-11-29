// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore;
using SnapCd.Contracts;
using SnapCd.Contracts.Dto.RoleAssignments.Base;
using SnapCd.Server.Core.Database;
using SnapCd.Server.Core.Entities.Definition.RoleAssignments.Org;
using SnapCd.Server.Core.Entities.Definition.RoleAssignments.Org.Base;
using SnapCd.Server.Core.Mappers.RoleAssignments.Base;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Repositories.Organizations.Secured.RoleAssignments;
using SnapCd.Server.Core.Repositories.Organizations.Secured.RoleAssignments.Base;
using SnapCd.Server.Core.Services.Interfaces.PrincipalProvider;

namespace SnapCd.Server.Core.Services.Secured.Crud.RoleAssignment;

public class StackRoleAssignmentServiceFactory(
    NamespaceRoleAssignmentSecuredRepositoryFactory baseFactory,
    UserNamespaceRoleAssignmentSecuredRepositoryFactory userFactory,
    ServicePrincipalNamespaceRoleAssignmentSecuredRepositoryFactory servicePrincipalFactory,
    GroupNamespaceRoleAssignmentSecuredRepositoryFactory groupFactory)
{
    public StackRoleAssignmentService Create(IPrincipalProvider? principalProvider = null) =>
        new(
            baseFactory.Create(principalProvider),
            userFactory.Create(principalProvider),
            servicePrincipalFactory.Create(principalProvider),
            groupFactory.Create(principalProvider));
}

/// <summary>
/// A role on a Stack, held as a role on the root Namespace of that id. Contributor on a Stack could
/// change the Namespaces in it, so it is two rows on the root: Contributor, whose id is the one
/// returned here, and NestedNamespaceContributor, which is kept beside it.
/// </summary>
public class StackRoleAssignmentService(
    NamespaceRoleAssignmentSecuredRepository all,
    UserNamespaceRoleAssignmentSecuredRepository users,
    ServicePrincipalNamespaceRoleAssignmentSecuredRepository servicePrincipals,
    GroupNamespaceRoleAssignmentSecuredRepository groups) : IDisposable
{
    private const NamespaceRole Companion = NamespaceRole.NestedNamespaceContributor;

    public void Dispose()
    {
        all.Dispose();
        users.Dispose();
        servicePrincipals.Dispose();
        groups.Dispose();
    }

    public static NamespaceRole ToNamespaceRole(StackRole role) => role switch
    {
        StackRole.Owner => NamespaceRole.Owner,
        StackRole.Contributor => NamespaceRole.Contributor,
        StackRole.Reader => NamespaceRole.Reader,
        StackRole.MetadataReader => NamespaceRole.MetadataReader,
        StackRole.NamespaceCreator => NamespaceRole.NestedNamespaceCreator,
        StackRole.IdentityAccessManager => NamespaceRole.IdentityAccessManager,
        StackRole.JobManager => NamespaceRole.JobManager,
        _ => throw new ArgumentException($"Unknown Stack role: {role}")
    };

    private static StackRole? ToStackRole(NamespaceRole role) => role switch
    {
        NamespaceRole.Owner => StackRole.Owner,
        NamespaceRole.Contributor => StackRole.Contributor,
        NamespaceRole.Reader => StackRole.Reader,
        NamespaceRole.MetadataReader => StackRole.MetadataReader,
        NamespaceRole.NestedNamespaceCreator => StackRole.NamespaceCreator,
        NamespaceRole.IdentityAccessManager => StackRole.IdentityAccessManager,
        NamespaceRole.JobManager => StackRole.JobManager,
        _ => null
    };

    public async Task<StackRoleAssignmentDto> Get(Guid id, Guid organizationId)
    {
        var row = await all.Get(id, organizationId);

        return await AsStackRole(all.Repository.DbContext, row) ?? throw NotFound(id);
    }

    public async Task<List<StackRoleAssignmentDto>> List(Guid organizationId)
    {
        var db = all.Repository.DbContext;
        var rows = await all.List(organizationId, q => q.Where(r =>
            db.Namespaces.Any(n => n.Id == r.NamespaceId && n.ParentNamespaceId == null && n.Id == n.StackId)));

        var withCompanion = rows
            .Where(r => r.RoleName == Companion)
            .Select(r => (r.NamespaceId, r.PrincipalId, r.PrincipalDiscriminator))
            .ToHashSet();

        return rows
            .Where(r => r.RoleName != NamespaceRole.Contributor
                        || withCompanion.Contains((r.NamespaceId, r.PrincipalId, r.PrincipalDiscriminator)))
            .Select(ToDto)
            .OfType<StackRoleAssignmentDto>()
            .ToList();
    }

    public async Task<StackRoleAssignmentDto> Create(StackRoleAssignmentDto dto, Guid organizationId)
    {
        var db = DbFor(dto.PrincipalDiscriminator);
        await EnsureIsRoot(db, dto.StackId, organizationId);

        await using var transaction = await db.Database.BeginTransactionAsync();

        var created = await CreateRow(Row(dto.StackId, dto.PrincipalId, dto.PrincipalDiscriminator, ToNamespaceRole(dto.RoleName), organizationId));
        await KeepCompanion(db, created.NamespaceId, dto.PrincipalId, dto.PrincipalDiscriminator, organizationId);

        await transaction.CommitAsync();

        return ToDto(created)!;
    }

    public async Task<StackRoleAssignmentDto> Update(StackRoleAssignmentUpdateDto dto, Guid id, Guid organizationId)
    {
        var row = await all.Get(id, organizationId);
        if (await AsStackRole(all.Repository.DbContext, row) == null) throw NotFound(id);

        if (row.PrincipalDiscriminator != dto.PrincipalDiscriminator)
            throw new InvalidOperationException(
                $"Cannot change PrincipalDiscriminator from {row.PrincipalDiscriminator} to {dto.PrincipalDiscriminator}. " +
                "Delete the existing role assignment and create a new one instead.");

        var db = DbFor(row.PrincipalDiscriminator);
        await EnsureIsRoot(db, dto.StackId, organizationId);

        var (stackBefore, principalBefore) = (row.NamespaceId, row.PrincipalId);

        NamespaceRoleAssignmentMapper.UpdateEntity(row, new NamespaceRoleAssignmentUpdateDto
        {
            Id = id,
            NamespaceId = dto.StackId,
            PrincipalId = dto.PrincipalId,
            PrincipalDiscriminator = dto.PrincipalDiscriminator,
            RoleName = ToNamespaceRole(dto.RoleName)
        });

        await using var transaction = await db.Database.BeginTransactionAsync();

        var updated = row switch
        {
            UserNamespaceRoleAssignment u => (NamespaceRoleAssignment)await users.Update(u, false),
            ServicePrincipalNamespaceRoleAssignment s => await servicePrincipals.Update(s, false),
            GroupNamespaceRoleAssignment g => await groups.Update(g, false),
            _ => throw new ArgumentException($"Unknown PrincipalDiscriminator: {row.PrincipalDiscriminator}")
        };

        await KeepCompanion(db, stackBefore, principalBefore, row.PrincipalDiscriminator, organizationId);
        await KeepCompanion(db, dto.StackId, dto.PrincipalId, dto.PrincipalDiscriminator, organizationId);

        await transaction.CommitAsync();

        return ToDto(updated)!;
    }

    public async Task Delete(Guid id, Guid organizationId)
    {
        var row = await all.Repository.DbContext.Set<NamespaceRoleAssignment>().AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id && r.OrganizationId == organizationId);

        if (row == null || await AsStackRole(all.Repository.DbContext, row) == null) throw NotFound(id);

        var db = DbFor(row.PrincipalDiscriminator);
        await using var transaction = await db.Database.BeginTransactionAsync();

        await DeleteRow(row.PrincipalDiscriminator, id, organizationId);
        await KeepCompanion(db, row.NamespaceId, row.PrincipalId, row.PrincipalDiscriminator, organizationId);

        await transaction.CommitAsync();
    }

    /// <summary>
    /// The nested role exists for a principal on a root exactly while that principal holds
    /// Contributor there.
    /// </summary>
    private async Task KeepCompanion(
        SnapCdDbContext db, Guid stackId, Guid principalId, RoleAssignmentPrincipalDiscriminator discriminator, Guid organizationId)
    {
        var held = await db.Set<NamespaceRoleAssignment>().AsNoTracking()
            .Where(r => r.NamespaceId == stackId && r.OrganizationId == organizationId
                        && r.PrincipalId == principalId && r.PrincipalDiscriminator == discriminator
                        && (r.RoleName == NamespaceRole.Contributor || r.RoleName == Companion))
            .Select(r => new { r.Id, r.RoleName })
            .ToListAsync();

        var isContributor = held.Any(r => r.RoleName == NamespaceRole.Contributor);
        var companions = held.Where(r => r.RoleName == Companion).Select(r => r.Id).ToList();

        if (isContributor && companions.Count == 0)
            await CreateRow(Row(stackId, principalId, discriminator, Companion, organizationId));

        if (!isContributor)
            foreach (var companionId in companions)
                await DeleteRow(discriminator, companionId, organizationId);
    }

    private async Task<StackRoleAssignmentDto?> AsStackRole(SnapCdDbContext db, NamespaceRoleAssignment row)
    {
        var onRoot = await db.Namespaces.AnyAsync(n =>
            n.Id == row.NamespaceId && n.OrganizationId == row.OrganizationId && n.ParentNamespaceId == null && n.Id == n.StackId);
        if (!onRoot) return null;

        if (row.RoleName == NamespaceRole.Contributor)
        {
            var hasCompanion = await db.Set<NamespaceRoleAssignment>().AnyAsync(r =>
                r.NamespaceId == row.NamespaceId && r.OrganizationId == row.OrganizationId
                && r.PrincipalId == row.PrincipalId && r.PrincipalDiscriminator == row.PrincipalDiscriminator
                && r.RoleName == Companion);
            if (!hasCompanion) return null;
        }

        return ToDto(row);
    }

    private static StackRoleAssignmentDto? ToDto(NamespaceRoleAssignment row) =>
        ToStackRole(row.RoleName) is { } role
            ? new StackRoleAssignmentDto
            {
                Id = row.Id,
                StackId = row.NamespaceId,
                PrincipalId = row.PrincipalId,
                PrincipalDiscriminator = row.PrincipalDiscriminator,
                RoleName = role
            }
            : null;

    private static NamespaceRoleAssignment Row(
        Guid stackId, Guid principalId, RoleAssignmentPrincipalDiscriminator discriminator, NamespaceRole role, Guid organizationId) =>
        NamespaceRoleAssignmentMapper.ToEntity(
            new NamespaceRoleAssignmentCreateDto
            {
                NamespaceId = stackId, PrincipalId = principalId, PrincipalDiscriminator = discriminator, RoleName = role
            },
            organizationId);

    private async Task<NamespaceRoleAssignment> CreateRow(NamespaceRoleAssignment row) => row switch
    {
        UserNamespaceRoleAssignment u => await users.Create(u, false),
        ServicePrincipalNamespaceRoleAssignment s => await servicePrincipals.Create(s, false),
        GroupNamespaceRoleAssignment g => await groups.Create(g, false),
        _ => throw new ArgumentException($"Unknown PrincipalDiscriminator: {row.PrincipalDiscriminator}")
    };

    private Task DeleteRow(RoleAssignmentPrincipalDiscriminator discriminator, Guid id, Guid organizationId) => discriminator switch
    {
        RoleAssignmentPrincipalDiscriminator.User => users.Delete(id, organizationId, false),
        RoleAssignmentPrincipalDiscriminator.ServicePrincipal => servicePrincipals.Delete(id, organizationId, false),
        RoleAssignmentPrincipalDiscriminator.Group => groups.Delete(id, organizationId, false),
        _ => throw new ArgumentException($"Unknown PrincipalDiscriminator: {discriminator}")
    };

    private SnapCdDbContext DbFor(RoleAssignmentPrincipalDiscriminator discriminator) => discriminator switch
    {
        RoleAssignmentPrincipalDiscriminator.User => users.Repository.DbContext,
        RoleAssignmentPrincipalDiscriminator.ServicePrincipal => servicePrincipals.Repository.DbContext,
        RoleAssignmentPrincipalDiscriminator.Group => groups.Repository.DbContext,
        _ => throw new ArgumentException($"Unknown PrincipalDiscriminator: {discriminator}")
    };

    private static async Task EnsureIsRoot(SnapCdDbContext db, Guid stackId, Guid organizationId)
    {
        var isRoot = await db.Namespaces.AnyAsync(n =>
            n.Id == stackId && n.OrganizationId == organizationId && n.ParentNamespaceId == null && n.Id == n.StackId);

        if (!isRoot) throw new EntityNotFoundException($"Stack with ID {stackId} not found.");
    }

    private static EntityNotFoundException NotFound(Guid id) => new($"StackRoleAssignment with ID {id} not found.");
}
