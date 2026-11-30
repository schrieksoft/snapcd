// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts;

namespace SnapCd.Server.Core.Misc.Helpers;

/// <summary>
/// The organization roles named after Stack and the role each one is the same as. Both names are
/// accepted and stored as given, and each grants what the other grants.
/// </summary>
public static class DeprecatedOrganizationRoles
{
    public static readonly IReadOnlyDictionary<OrganizationRole, OrganizationRole> Replacement =
        new Dictionary<OrganizationRole, OrganizationRole>
        {
            [OrganizationRole.StackCreator] = OrganizationRole.NamespaceCreator,
            [OrganizationRole.StackContributor] = OrganizationRole.NamespaceContributor,
            [OrganizationRole.StackReader] = OrganizationRole.NamespaceReader,
            [OrganizationRole.StackMetadataReader] = OrganizationRole.NamespaceMetadataReader
        };

    public static bool IsDeprecated(OrganizationRole role) => Replacement.ContainsKey(role);

    /// <summary>The roles given, each deprecated name joined by its replacement and each replacement by its deprecated name.</summary>
    public static List<OrganizationRole> WithBothNames(IEnumerable<OrganizationRole> roles)
    {
        var all = roles.ToList();

        foreach (var (deprecated, replacement) in Replacement)
        {
            if (all.Contains(deprecated) && !all.Contains(replacement)) all.Add(replacement);
            if (all.Contains(replacement) && !all.Contains(deprecated)) all.Add(deprecated);
        }

        return all;
    }

    public static string Warning(OrganizationRole role) =>
        $"The organization role '{role}' is deprecated. Use '{Replacement[role]}', which grants the same.";
}
