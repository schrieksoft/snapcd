// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using System.Runtime.CompilerServices;
using SnapCd.Dashboard.Tests.Infrastructure;

namespace SnapCd.Dashboard.Tests.Tests;

[Collection(DashboardCollection.Name)]
public abstract class DashboardTest(DashboardFixture dashboard)
{
    protected DashboardData Data => dashboard.Data;

    protected string Artifacts => dashboard.ArtifactsDirectory;

    protected Task OnTreeAs((SnapCd.Server.Core.Entities.Definition.User User, string Password) who, Func<TreePage, Task> test, [CallerMemberName] string name = "") =>
        dashboard.RunAsAsync($"{GetType().Name}.{name}", who.User.Email!, who.Password, page => test(new TreePage(page)));

    protected Task FromSignIn(string returnUrl, Func<TreePage, Task> test, [CallerMemberName] string name = "") =>
        dashboard.RunFromSignInAsync($"{GetType().Name}.{name}", returnUrl, page => test(new TreePage(page)));

    protected Task OnTree(Func<TreePage, Task> test, [CallerMemberName] string name = "") =>
        dashboard.RunAsync($"{GetType().Name}.{name}", page => test(new TreePage(page)));
}
