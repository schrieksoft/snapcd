// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Server.Core.Dtos;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>
/// Apply All and Destroy All on a Namespace offer the Modules elsewhere that have to run first, however far
/// away, and leave every other Module elsewhere alone.
/// </summary>
public class ModulesElsewhereTests
{
    private static readonly Guid Inside = Guid.NewGuid();
    private static readonly Guid Outside = Guid.NewGuid();

    [Fact]
    public void A_module_two_steps_away_that_has_to_run_first_is_offered()
    {
        var far = Node(Outside);
        var near = Node(Outside);
        var own = Node(Inside);
        RunsBefore(far, near);
        RunsBefore(near, own);

        var graph = Graph(far, near, own);

        Assert.Equal([far.ModuleId, near.ModuleId], graph.ModulesElsewhereThatRunFirst().Select(n => n.ModuleId));
        Assert.Empty(graph.ModulesElsewhereLeftAlone());
    }

    [Fact]
    public void A_module_that_runs_after_is_left_alone_and_so_is_what_only_it_waits_for()
    {
        var own = Node(Inside);
        var after = Node(Outside);
        var besideIt = Node(Outside);
        RunsBefore(own, after);
        RunsBefore(besideIt, after);

        var graph = Graph(own, after, besideIt);

        Assert.Empty(graph.ModulesElsewhereThatRunFirst());
        Assert.Equal([after.ModuleId, besideIt.ModuleId], graph.ModulesElsewhereLeftAlone().Select(n => n.ModuleId));
    }

    [Fact]
    public void A_module_that_runs_after_one_inside_and_before_another_is_offered()
    {
        var first = Node(Inside);
        var between = Node(Outside);
        var last = Node(Inside);
        RunsBefore(first, between);
        RunsBefore(between, last);

        var graph = Graph(first, between, last);

        Assert.Equal([between.ModuleId], graph.ModulesElsewhereThatRunFirst().Select(n => n.ModuleId));
        Assert.Empty(graph.ModulesElsewhereLeftAlone());
    }

    [Fact]
    public void Modules_that_wait_for_each_other_do_not_loop()
    {
        var a = Node(Outside);
        var b = Node(Outside);
        var own = Node(Inside);
        RunsBefore(a, b);
        RunsBefore(b, a);
        RunsBefore(a, own);

        Assert.Equal(2, Graph(a, b, own).ModulesElsewhereThatRunFirst().Count);
    }

    private static NamespaceDependencyGraphDto Graph(params DependencyGraphNodeStateDto[] nodes) =>
        new() { NamespaceId = Inside, ScopeNamespaceIds = [Inside], NodeStates = nodes.ToList() };

    private static DependencyGraphNodeStateDto Node(Guid namespaceId) =>
        new() { ModuleId = Guid.NewGuid(), NamespaceId = namespaceId };

    private static void RunsBefore(DependencyGraphNodeStateDto before, DependencyGraphNodeStateDto after)
    {
        before.OutgoingEdges.Add(new DependencyGraphEdgeDto { ModuleId = after.ModuleId, NamespaceId = after.NamespaceId });
        after.IncomingEdges.Add(new DependencyGraphEdgeDto { ModuleId = before.ModuleId, NamespaceId = before.NamespaceId });
    }
}
