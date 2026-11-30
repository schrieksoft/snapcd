// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts;

namespace SnapCd.Server.Core.Misc.Helpers;

public class PermissionMap
{
    private List<OrganizationRole> _organizationRoles = new();

    /// <summary>A role with a deprecated name and its replacement always appear together here.</summary>
    public List<OrganizationRole> OrganizationRoles
    {
        get => _organizationRoles;
        set => _organizationRoles = DeprecatedOrganizationRoles.WithBothNames(value);
    }
    public List<NamespaceRole> NamespaceRoles { get; set; } = new();

    /// <summary>Namespace roles that grant the action on the Namespaces below the one they are granted on, and not on that one.</summary>
    public List<NamespaceRole> NamespaceRolesBelowOnly { get; set; } = new();
    public List<ModuleRole> ModuleRoles { get; set; } = new();
    public List<AgentRole> AgentRoles { get; set; } = new();
    public List<RunnerRole> RunnerRoles { get; set; } = new();
    public List<IntegrationRole> IntegrationRoles { get; set; } = new();
    public List<StateStoreRole> StateStoreRoles { get; set; } = new();
}