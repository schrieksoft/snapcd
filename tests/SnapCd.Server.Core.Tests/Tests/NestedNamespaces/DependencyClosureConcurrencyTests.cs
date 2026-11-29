// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Tests.Infrastructure;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>
/// Dependencies added at the same moment all end up in the closure of every Module they reach.
/// </summary>
[Collection("NewRoleBasedSharedFixture")]
public class DependencyClosureConcurrencyTests(Fixture fixture) : IAsyncLifetime
{
    private const int Rounds = 40;

    private NestedScenario _scenario = null!;
    private Guid _namespaceId;

    public Task InitializeAsync()
    {
        _scenario = new NestedScenario(fixture);
        _namespaceId = fixture.Namespaces["000"].Id;
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _scenario.DisposeAsync();

    [Fact]
    public async Task Two_links_of_a_chain_added_together_are_both_in_the_closure_of_its_head()
    {
        var missing = 0;
        var failures = new List<string>();

        for (var round = 1; round <= Rounds; round++)
        {
            var head = await _scenario.AddModule(_namespaceId);
            var middle = await _scenario.AddModule(_namespaceId);
            var tail = await _scenario.AddModule(_namespaceId);

            failures.AddRange(await AddTogether((head.Id, middle.Id), (middle.Id, tail.Id)));

            if (!await Reaches(1, head.Id, tail.Id) || !await Reaches(2, tail.Id, head.Id)) missing++;
        }

        AssertClean(missing, failures);
    }

    [Fact]
    public async Task Two_dependencies_added_together_below_one_module_are_both_in_its_closure()
    {
        var missing = 0;
        var failures = new List<string>();

        for (var round = 1; round <= Rounds; round++)
        {
            var app = await _scenario.AddModule(_namespaceId);
            var database = await _scenario.AddModule(_namespaceId);
            var cache = await _scenario.AddModule(_namespaceId);
            var network = await _scenario.AddModule(_namespaceId);
            var storage = await _scenario.AddModule(_namespaceId);

            failures.AddRange(await AddTogether((app.Id, database.Id)));
            failures.AddRange(await AddTogether((app.Id, cache.Id)));
            failures.AddRange(await AddTogether((database.Id, network.Id), (cache.Id, storage.Id)));

            if (!await Reaches(1, app.Id, network.Id) || !await Reaches(1, app.Id, storage.Id)
                || !await Reaches(2, network.Id, app.Id) || !await Reaches(2, storage.Id, app.Id))
                missing++;
        }

        AssertClean(missing, failures);
    }

    [Fact]
    public async Task Many_dependencies_added_together_across_one_graph_all_arrive_and_none_fails()
    {
        var missing = 0;
        var failures = new List<string>();

        for (var round = 1; round <= 10; round++)
        {
            var modules = new List<Module>();
            for (var i = 0; i < 9; i++) modules.Add(await _scenario.AddModule(_namespaceId));

            var links = Enumerable.Range(0, 8).Select(i => (modules[i].Id, modules[i + 1].Id)).ToArray();
            failures.AddRange(await AddTogether(links));

            if (!await Reaches(1, modules[0].Id, modules[8].Id) || !await Reaches(2, modules[8].Id, modules[0].Id)) missing++;
        }

        AssertClean(missing, failures);
    }

    private static void AssertClean(int missing, List<string> failures) =>
        Assert.True(failures.Count == 0 && missing == 0,
            $"In {missing} rounds a closure lacked a Module it reaches. {failures.Count} writes failed." +
            Environment.NewLine + string.Join(Environment.NewLine, failures.Take(3)));

    private async Task<List<string>> AddTogether(params (Guid From, Guid To)[] links)
    {
        var failures = new List<string>();
        using var gate = new SemaphoreSlim(0, links.Length);

        var writers = links.Select(async link =>
        {
            await using var db = fixture.CreateDbContext();
            await using var transaction = await db.Database.BeginTransactionAsync();
            await gate.WaitAsync();

            try
            {
                db.Add(new DependsOnModule
                {
                    Id = Guid.NewGuid(), OrganizationId = _scenario.OrganizationId, ModuleId = link.From, DependsOnModuleId = link.To
                });
                await db.SaveChangesAsync();
                await Task.Delay(20);
                await transaction.CommitAsync();
            }
            catch (Exception e)
            {
                lock (failures) failures.Add((e.InnerException ?? e).Message);
            }
        }).ToArray();

        gate.Release(links.Length);
        await Task.WhenAll(writers);

        return failures;
    }

    private async Task<bool> Reaches(int direction, Guid root, Guid other)
    {
        await using var db = fixture.CreateDbContext();
        var column = direction == 1 ? "ReferencedModuleId" : "DefinedModuleId";

        return await db.Database
            .SqlQueryRaw<int>(
                $"SELECT COUNT(*) AS Value FROM RecursiveDependencyEdges WHERE RootModuleId = {{0}} AND Direction = {{1}} AND {column} = {{2}}",
                root, direction, other)
            .SingleAsync() > 0;
    }
}
