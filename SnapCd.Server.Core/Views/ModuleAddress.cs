// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

namespace SnapCd.Server.Core.Views;

/// <summary>
/// How a Module is addressed and how it is shown. The address is "namespaceNumber/moduleName",
/// which stays the same when a Namespace is renamed or moved. A person sees the Namespace's name too.
/// </summary>
public static class ModuleAddress
{
    public static string Of(int namespaceNumber, string moduleName) => $"{namespaceNumber}/{moduleName}";

    public static string Label(string namespaceName, int namespaceNumber) => $"{namespaceName} #{namespaceNumber}";

    public static string Label(string namespaceName, int namespaceNumber, string moduleName) =>
        $"{Label(namespaceName, namespaceNumber)} / {moduleName}";

    /// <summary>The parts of an address, or null where the text is not one.</summary>
    public static (int NamespaceNumber, string ModuleName)? Parse(string address)
    {
        var slash = address.IndexOf('/');

        return slash > 0 && int.TryParse(address[..slash], out var number) && slash < address.Length - 1
            ? (number, address[(slash + 1)..])
            : null;
    }
}
