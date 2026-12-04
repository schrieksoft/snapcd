// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts;

namespace SnapCd.Server.Core.Dtos;

public class NamespaceDependencyGraphDto : IDependencyGraphDto
{
    public Guid NamespaceId { get; set; }
    public string NamespaceName { get; set; } = null!;

    /// <summary>The Namespaces the graph was built for: this one, and those below it where they were asked for.</summary>
    public HashSet<Guid> ScopeNamespaceIds { get; set; } = new();
    public string Direction { get; set; } = "Apply"; // "Apply" or "Destroy"
    public DesiredStateHeadline TargetState { get; set; }
    public List<DependencyGraphNodeStateDto> NodeStates { get; set; } = new();

    Guid IDependencyGraphDto.ScopeId => NamespaceId;

    string IDependencyGraphDto.ScopeName => NamespaceName;

    /// <summary>The Modules outside the scope that have to run before one inside it can, however many steps away.</summary>
    public List<DependencyGraphNodeStateDto> ModulesElsewhereThatRunFirst()
    {
        var byId = NodeStates.ToDictionary(n => n.ModuleId);
        var reached = new HashSet<Guid>();
        var pending = new Stack<DependencyGraphNodeStateDto>(NodeStates.Where(n => ScopeNamespaceIds.Contains(n.NamespaceId)));

        while (pending.Count > 0)
            foreach (var edge in pending.Pop().IncomingEdges)
                if (byId.TryGetValue(edge.ModuleId, out var before) && reached.Add(before.ModuleId))
                    pending.Push(before);

        return NodeStates.Where(n => reached.Contains(n.ModuleId) && !ScopeNamespaceIds.Contains(n.NamespaceId)).ToList();
    }

    /// <summary>The Modules outside the scope that nothing inside it waits for.</summary>
    public List<DependencyGraphNodeStateDto> ModulesElsewhereLeftAlone()
    {
        var first = ModulesElsewhereThatRunFirst().Select(n => n.ModuleId).ToHashSet();
        return NodeStates.Where(n => !ScopeNamespaceIds.Contains(n.NamespaceId) && !first.Contains(n.ModuleId)).ToList();
    }
}