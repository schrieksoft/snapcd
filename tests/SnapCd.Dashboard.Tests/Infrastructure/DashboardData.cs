// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore;
using SnapCd.Contracts;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Entities.Sagas;
using SnapCd.Server.Core.Settings.DataSeeder;
using SnapCd.Server.Core.StateMachine.Gatekeeping;
using SnapCd.Server.Host.Database;

namespace SnapCd.Dashboard.Tests.Infrastructure;

/// <summary>
/// Rows written straight to the Server's database, for a test to find in the dashboard.
/// </summary>
public sealed class DashboardData(string connectionString)
{
    public static Guid OrganizationId => PreseededSettings.DefaultId;

    public SelfHostedSnapCdDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<SelfHostedSnapCdDbContext>().UseSqlServer(connectionString).Options);

    public static string UniqueName(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..(prefix.Length + 9)];

    public async Task<Namespace> AddNamespace(Namespace? parent = null, string? name = null, Action<Namespace>? configure = null)
    {
        var ns = new Namespace
        {
            Id = Guid.NewGuid(),
            Name = name ?? UniqueName("ns"),
            OrganizationId = OrganizationId,
            ParentNamespaceId = parent?.Id,
            CreatedDateTime = DateTime.UtcNow
        };
        configure?.Invoke(ns);

        await using var db = CreateDbContext();
        db.Namespaces.Add(ns);
        await db.SaveChangesAsync();
        return ns;
    }

    /// <summary>A chain of Namespaces, each inside the one before, top-level first.</summary>
    public async Task<List<Namespace>> AddNamespaceChain(int depth)
    {
        var chain = new List<Namespace>();
        for (var level = 0; level < depth; level++)
            chain.Add(await AddNamespace(chain.LastOrDefault()));
        return chain;
    }

    /// <summary>Lets any Namespace use the seeded runner, so a Module can be created anywhere.</summary>
    public async Task SupplySeededRunnerToAllModules()
    {
        await using var db = CreateDbContext();
        await db.Runners.Where(r => r.Id == PreseededSettings.DefaultId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.IsSuppliedToAllModules, true));
    }

    /// <summary>Makes <paramref name="module"/> wait for <paramref name="dependsOn"/>.</summary>
    public async Task AddDependency(Module module, Module dependsOn)
    {
        await using var db = CreateDbContext();
        db.DependsOnModules.Add(new DependsOnModule
        {
            Id = Guid.NewGuid(), OrganizationId = OrganizationId, ModuleId = module.Id, DependsOnModuleId = dependsOn.Id
        });
        await db.SaveChangesAsync();
    }

    public async Task MoveNamespace(Namespace ns, Namespace? newParent)
    {
        await using var db = CreateDbContext();
        var parentId = newParent?.Id;
        await db.Namespaces.Where(n => n.Id == ns.Id).ExecuteUpdateAsync(s => s.SetProperty(n => n.ParentNamespaceId, parentId));
    }

    public async Task DeleteNamespace(Namespace ns)
    {
        await using var db = CreateDbContext();
        await db.Namespaces.Where(n => n.Id == ns.Id).ExecuteDeleteAsync();
    }

    public async Task<Module> AddModule(Namespace ns, string? name = null, Action<Module>? configure = null)
    {
        var module = new Module
        {
            Id = Guid.NewGuid(),
            Name = name ?? UniqueName("mod"),
            NamespaceId = ns.Id,
            RunnerId = PreseededSettings.DefaultId,
            OrganizationId = OrganizationId,
            SourceUrl = "https://github.com/test/module",
            SourceRevision = "main",
            SourceSubdirectory = "terraform",
            CreatedDateTime = DateTime.UtcNow
        };
        module.ModuleSaga = new ModuleSaga
        {
            CorrelationId = module.Id,
            OrganizationId = OrganizationId,
            RowVersion = [],
            CurrentState = nameof(ModuleStateMachine.Gatekeeping),
            DesiredStateHeadline = DesiredStateHeadline.Applied,
            QueuedDesiredStateHeadline = null
        };

        configure?.Invoke(module);

        await using var db = CreateDbContext();
        db.Modules.Add(module);
        await db.SaveChangesAsync();
        return module;
    }
}
