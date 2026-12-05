// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

namespace SnapCd.Dashboard.Tests.Infrastructure;

internal static class Paths
{
    private static readonly string OutputDirectory = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);

    // bin/<Configuration>/<TargetFramework> under the test project, which sits two levels below the repository root.
    private static readonly string TargetFramework = Path.GetFileName(OutputDirectory);
    private static readonly string Configuration = Path.GetFileName(Path.GetDirectoryName(OutputDirectory)!);
    private static readonly string RepositoryRoot = Path.GetFullPath(Path.Combine(OutputDirectory, "..", "..", "..", "..", ".."));

    public static string HostProjectDirectory => Path.Combine(RepositoryRoot, "SnapCd.Server.Host");

    public static string HostAssembly =>
        Path.Combine(HostProjectDirectory, "bin", Configuration, TargetFramework, "SnapCd.Server.Host.dll");

    public static string NewArtifactsDirectory()
    {
        var directory = Path.Combine(OutputDirectory, "artifacts", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(directory);
        return directory;
    }
}
