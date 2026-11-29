// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore;
using SnapCd.Server.Core.Database;

namespace SnapCd.Server.Core.Services.Nonsecured.Integrations;

/// <summary>
/// Mirrors <c>AgentSupplyResolver</c>: an integration is "supplied" to a scope when
/// <c>Integration.IsSuppliedToAllModules</c> is true OR a matching per-scope
/// <c>Integration{Scope}Assignment</c> row exists. Phase 4's dispatch uses this for supply ∩ demand.
/// </summary>
public class IntegrationSupplyResolver(SnapCdDbContext dbContext)
{
    public async Task<bool> IsIntegrationSuppliedToModule(Guid integrationId, Guid moduleId, Guid organizationId)
    {

        var moduleInfo = await dbContext.Modules
            .Where(m => m.Id == moduleId && m.OrganizationId == organizationId)
            .Select(m => new { m.Id, m.NamespaceId })
            .FirstOrDefaultAsync();
        if (moduleInfo == null)
            return false;

        return await dbContext.Integrations
            .Where(i => i.Id == integrationId && i.OrganizationId == organizationId)
            .AnyAsync(i =>
                i.IsSuppliedToAllModules ||
                i.ModuleAssignments.Any(x => x.ModuleId == moduleId) ||
                i.NamespaceAssignments.Any(x => dbContext.NamespaceAncestors.Any(c =>
                        c.OrganizationId == organizationId
                        && c.NamespaceId == moduleInfo.NamespaceId
                        && c.AncestorNamespaceId == x.NamespaceId
                        && (c.Depth == 0 || x.InheritedByDescendants))));
    }

    public async Task<bool> IsIntegrationSuppliedToNamespace(Guid integrationId, Guid namespaceId, Guid organizationId)
    {

        var nsInfo = await dbContext.Namespaces
            .Where(n => n.Id == namespaceId && n.OrganizationId == organizationId)
            .Select(n => new { n.Id })
            .FirstOrDefaultAsync();
        if (nsInfo == null)
            return false;

        return await dbContext.Integrations
            .Where(i => i.Id == integrationId && i.OrganizationId == organizationId)
            .AnyAsync(i =>
                i.IsSuppliedToAllModules ||
                i.NamespaceAssignments.Any(x => dbContext.NamespaceAncestors.Any(c =>
                        c.OrganizationId == organizationId
                        && c.NamespaceId == namespaceId
                        && c.AncestorNamespaceId == x.NamespaceId
                        && (c.Depth == 0 || x.InheritedByDescendants))));
    }

    /// <summary>A Stack is the root Namespace of its id.</summary>
    public Task<bool> IsIntegrationSuppliedToStack(Guid integrationId, Guid stackId, Guid organizationId) =>
        IsIntegrationSuppliedToNamespace(integrationId, stackId, organizationId);

    /// <summary>Org-wide demand requires org-wide supply — only the <c>IsSuppliedToAllModules</c> flag
    /// provides it (there is deliberately no org-scope assignment sibling).</summary>
    public async Task<bool> IsIntegrationSuppliedOrgWide(Guid integrationId, Guid organizationId)
    {
        return await dbContext.Integrations
            .Where(i => i.Id == integrationId && i.OrganizationId == organizationId)
            .AnyAsync(i => i.IsSuppliedToAllModules);
    }
}
