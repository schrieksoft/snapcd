// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore;
using SnapCd.Contracts;
using SnapCd.Contracts.Dto.Integrations;
using SnapCd.Server.Core.Database;
using SnapCd.Server.Core.Entities.Definition.IntegrationSupplies;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured;
using SnapCd.Server.Core.Repositories.Organizations.Secured;

namespace SnapCd.Server.Core.Services.Secured.Integrations;

/// <summary>Manages an integration's supply assignments across the three scope tables. Reading requires
/// read permission on the integration; adding/removing requires update permission (managing supply is an
/// edit of the integration).</summary>
public sealed class IntegrationSupplyService(
    IntegrationNamespaceSupplyRepositoryFactory namespaceRepoFactory,
    IntegrationModuleSupplyRepositoryFactory moduleRepoFactory,
    IntegrationSecuredRepositoryFactory securedFactory,
    SnapCdDbContext dbContext)
{
    /// <summary>
    /// A supply to a Stack is a supply to the root Namespace of its id that the Namespaces below
    /// inherit. Any other supply to a Namespace is reported as one to that Namespace.
    /// </summary>
    private IQueryable<IntegrationSupplyDto> NamespaceSupplies(Guid integrationId, Guid organizationId) =>
        dbContext.IntegrationNamespaceSupplies
            .Where(x => x.IntegrationId == integrationId && x.OrganizationId == organizationId)
            .Select(x => new IntegrationSupplyDto
            {
                Id = x.Id,
                Scope = x.InheritedByDescendants && dbContext.Namespaces.Any(n =>
                    n.Id == x.NamespaceId && n.ParentNamespaceId == null && n.Id == n.StackId)
                    ? IntegrationSupplyScope.Stack
                    : IntegrationSupplyScope.Namespace,
                ScopeId = x.NamespaceId
            });

    public async Task<List<IntegrationSupplyDto>> List(Guid integrationId, Guid organizationId)
    {
        using (var secured = securedFactory.Create())
        {
            if (!secured.CanRead(integrationId, organizationId))
                throw new PrincipalNotAuthorizedException($"Not permitted to read integration '{integrationId}'.");
        }

        var namespaces = await NamespaceSupplies(integrationId, organizationId).ToListAsync();
        var modules = await dbContext.IntegrationModuleSupplies
            .Where(x => x.IntegrationId == integrationId && x.OrganizationId == organizationId)
            .Select(x => new IntegrationSupplyDto { Id = x.Id, Scope = IntegrationSupplyScope.Module, ScopeId = x.ModuleId })
            .ToListAsync();

        return [.. namespaces.OrderBy(x => x.Scope), .. modules];
    }

    public async Task<IntegrationSupplyDto> GetOne(Guid integrationId, Guid organizationId, IntegrationSupplyScope scope, Guid assignmentId)
    {
        using (var secured = securedFactory.Create())
        {
            if (!secured.CanRead(integrationId, organizationId))
                throw new PrincipalNotAuthorizedException($"Not permitted to read integration '{integrationId}'.");
        }

        IntegrationSupplyDto? dto = scope switch
        {
            IntegrationSupplyScope.Stack or IntegrationSupplyScope.Namespace =>
                (await NamespaceSupplies(integrationId, organizationId).Where(x => x.Id == assignmentId).ToListAsync())
                .FirstOrDefault(x => x.Scope == scope),
            IntegrationSupplyScope.Module => await dbContext.IntegrationModuleSupplies
                .Where(x => x.Id == assignmentId && x.IntegrationId == integrationId && x.OrganizationId == organizationId)
                .Select(x => new IntegrationSupplyDto { Id = x.Id, Scope = IntegrationSupplyScope.Module, ScopeId = x.ModuleId }).FirstOrDefaultAsync(),
            _ => throw new ArgumentOutOfRangeException(nameof(scope), scope, "Unknown assignment scope.")
        };
        return dto ?? throw new EntityNotFoundException($"Assignment '{assignmentId}' not found");
    }

    public async Task<Guid> Add(Guid integrationId, Guid organizationId, IntegrationSupplyCreateDto dto)
    {
        using (var secured = securedFactory.Create())
        {
            if (!secured.CanUpdate(integrationId, organizationId))
                throw new PrincipalNotAuthorizedException($"Not permitted to manage assignments on integration '{integrationId}'.");
        }

        var id = Guid.NewGuid();
        switch (dto.Scope)
        {
            case IntegrationSupplyScope.Stack:
                var isRoot = await dbContext.Namespaces.AnyAsync(n =>
                    n.Id == dto.ScopeId && n.OrganizationId == organizationId && n.ParentNamespaceId == null && n.Id == n.StackId);
                if (!isRoot) throw new EntityNotFoundException($"Stack '{dto.ScopeId}' not found");

                using (var repo = namespaceRepoFactory.Create())
                    await repo.Create(new IntegrationNamespaceSupply
                    {
                        Id = id, OrganizationId = organizationId, IntegrationId = integrationId, NamespaceId = dto.ScopeId, InheritedByDescendants = true
                    });
                break;
            case IntegrationSupplyScope.Namespace:
                using (var repo = namespaceRepoFactory.Create())
                    await repo.Create(new IntegrationNamespaceSupply { Id = id, OrganizationId = organizationId, IntegrationId = integrationId, NamespaceId = dto.ScopeId });
                break;
            case IntegrationSupplyScope.Module:
                using (var repo = moduleRepoFactory.Create())
                    await repo.Create(new IntegrationModuleSupply { Id = id, OrganizationId = organizationId, IntegrationId = integrationId, ModuleId = dto.ScopeId });
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(dto), dto.Scope, "Unknown assignment scope.");
        }

        return id;
    }

    public async Task Remove(Guid organizationId, IntegrationSupplyScope scope, Guid assignmentId)
    {
        Guid? integrationId = scope switch
        {
            IntegrationSupplyScope.Stack or IntegrationSupplyScope.Namespace => await dbContext.IntegrationNamespaceSupplies
                .Where(x => x.Id == assignmentId && x.OrganizationId == organizationId).Select(x => (Guid?)x.IntegrationId).FirstOrDefaultAsync(),
            IntegrationSupplyScope.Module => await dbContext.IntegrationModuleSupplies
                .Where(x => x.Id == assignmentId && x.OrganizationId == organizationId).Select(x => (Guid?)x.IntegrationId).FirstOrDefaultAsync(),
            _ => throw new ArgumentOutOfRangeException(nameof(scope), scope, "Unknown assignment scope.")
        };

        if (integrationId is null) throw new EntityNotFoundException($"Assignment '{assignmentId}' not found");

        using (var secured = securedFactory.Create())
        {
            if (!secured.CanUpdate(integrationId.Value, organizationId))
                throw new PrincipalNotAuthorizedException($"Not permitted to manage assignments on integration '{integrationId}'.");
        }

        if (scope == IntegrationSupplyScope.Module)
        {
            using var repo = moduleRepoFactory.Create();
            await repo.Delete(assignmentId, organizationId);
        }
        else
        {
            await GetOne(integrationId.Value, organizationId, scope, assignmentId);

            using var repo = namespaceRepoFactory.Create();
            await repo.Delete(assignmentId, organizationId);
        }
    }
}
