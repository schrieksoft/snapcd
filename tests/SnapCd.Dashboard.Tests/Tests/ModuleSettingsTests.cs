// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.EntityFrameworkCore;
using SnapCd.Contracts;
using SnapCd.Dashboard.Tests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace SnapCd.Dashboard.Tests.Tests;

/// <summary>A Module's edit form: the line under each setting that says where its value comes from, and two fields that must survive a save.</summary>
public class ModuleSettingsTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    [Fact]
    public Task A_setting_the_module_leaves_empty_and_a_namespace_above_sets_reads_inherited() => OnTree(async tree =>
    {
        var top = await Data.AddNamespace(configure: n => n.DefaultEngine = StateManagementEngine.Terraform);
        var ns = await Data.AddNamespace(top);
        var module = await Data.AddModule(ns);

        await tree.OpenModule(ns, module);
        await tree.OpenSection("edit");

        await Expect(tree.InheritedLine("Engine")).ToHaveTextAsync("Inherited: Terraform");
    });

    [Fact]
    public Task A_setting_the_module_sets_itself_reads_set_here() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();
        var module = await Data.AddModule(ns, configure: m => m.Engine = StateManagementEngine.Pulumi);

        await tree.OpenModule(ns, module);
        await tree.OpenSection("edit");

        await Expect(tree.InheritedLine("Engine")).ToHaveTextAsync("Set here");
    });

    [Fact]
    public Task A_setting_a_namespace_above_forbids_changing_reads_inherited_and_says_the_own_value_is_not_used() => OnTree(async tree =>
    {
        var top = await Data.AddNamespace(configure: n =>
        {
            n.DefaultEngine = StateManagementEngine.Terraform;
            n.OverrideOnEngine = OverridePolicy.Forbidden;
        });
        var ns = await Data.AddNamespace(top);
        var module = await Data.AddModule(ns, configure: m => m.Engine = StateManagementEngine.Pulumi);

        await tree.OpenModule(ns, module);
        await tree.OpenSection("edit");

        await Expect(tree.InheritedLine("Engine")).ToHaveTextAsync("Inherited: Terraform. The value set here is not used.");
    });

    [Fact]
    public Task A_setting_set_nowhere_shows_no_line() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();
        var module = await Data.AddModule(ns);

        await tree.OpenModule(ns, module);
        await tree.OpenSection("edit");

        await Expect(tree.SelectLabelled("Withhold Outputs From Downstream")).ToBeVisibleAsync();
        await Expect(tree.InheritedLine("Withhold Outputs From Downstream")).ToHaveCountAsync(0);
        await Expect(tree.InheritedLine("Approval Threshold (Apply)")).ToHaveCountAsync(0);
    });

    [Fact]
    public Task The_line_follows_the_saved_value_not_the_one_being_edited() => OnTree(async tree =>
    {
        var top = await Data.AddNamespace(configure: n => n.DefaultEngine = StateManagementEngine.Terraform);
        var ns = await Data.AddNamespace(top);
        var module = await Data.AddModule(ns);

        await tree.OpenModule(ns, module);
        await tree.OpenSection("edit");
        await tree.Pick(tree.SelectLabelled("Engine"), "Pulumi");

        await Expect(tree.InheritedLine("Engine")).ToHaveTextAsync("Inherited: Terraform");

        await tree.Page.GetByTestId("module-save").ClickAsync();
        await Expect(tree.Snackbar.First).ToContainTextAsync("updated");
        await tree.OpenModule(ns, module);
        await tree.OpenSection("edit");

        await Expect(tree.InheritedLine("Engine")).ToHaveTextAsync("Set here");
    });

    [Fact]
    public Task The_approval_fields_show_the_same_lines() => OnTree(async tree =>
    {
        var top = await Data.AddNamespace(configure: n =>
        {
            n.DefaultApplyApprovalThreshold = 2;
            n.DefaultApprovalTimeoutMinutes = 30;
        });
        var ns = await Data.AddNamespace(top);
        var module = await Data.AddModule(ns, configure: m => m.DestroyApprovalThreshold = 3);

        await tree.OpenModule(ns, module);
        await tree.OpenSection("edit");

        await Expect(tree.InheritedLine("Approval Threshold (Apply)")).ToHaveTextAsync("Inherited: 2");
        await Expect(tree.InheritedLine("Approval Timeout Minutes")).ToHaveTextAsync("Inherited: 30");
        await Expect(tree.InheritedLine("Approval Threshold (Destroy)")).ToHaveTextAsync("Set here");
        await Expect(tree.InheritedLine("Approval Threshold (State Migration)")).ToHaveCountAsync(0);
    });

    [Fact]
    public Task Not_withheld_from_and_ignore_namespace_policies_survive_a_save_on_the_edit_form() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();
        var module = await Data.AddModule(ns);

        await tree.OpenModule(ns, module);
        await tree.OpenSection("edit");
        await tree.Pick(tree.SelectLabelled("Not Withheld From"), "Nobody");
        await tree.SwitchLabelled("Ignore Namespace Policies").ClickAsync();
        await tree.Page.GetByTestId("module-save").ClickAsync();
        await Expect(tree.Snackbar.First).ToContainTextAsync("updated");

        await using (var db = Data.CreateDbContext())
        {
            var stored = await db.Modules.SingleAsync(m => m.Id == module.Id);
            Assert.Equal(OutputSetDownstreamRestrictionExemption.Nobody, stored.OutputSetDownstreamRestrictionExemption);
            Assert.True(stored.IgnoreInheritedPolicies);
        }

        await tree.OpenModule(ns, module);
        await tree.OpenSection("edit");
        await Expect(tree.SelectLabelled("Not Withheld From")).ToContainTextAsync("Nobody");
        await Expect(tree.SwitchLabelled("Ignore Namespace Policies").Locator("input")).ToBeCheckedAsync();
    });

    [Fact]
    public Task Not_withheld_from_and_ignore_namespace_policies_are_saved_by_the_create_form() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();
        var name = DashboardData.UniqueName("new");

        await tree.OpenNamespace(ns);
        await tree.CreateModuleIn(ns).ClickAsync();
        await tree.Page.GetByTestId("module-name").FillAsync(name);
        await tree.Page.GetByTestId("module-source-url").FillAsync("https://github.com/test/module");
        await tree.Page.GetByTestId("module-source-revision").FillAsync("main");
        await tree.SelectFirst("module-runner");
        await tree.Pick(tree.SelectLabelled("Not Withheld From"), "Nobody");
        await tree.SwitchLabelled("Ignore Namespace Policies").ClickAsync();
        await tree.Page.GetByTestId("module-create").ClickAsync();
        await Expect(tree.ModuleRowNamed(ns, name)).ToBeVisibleAsync();

        await using var db = Data.CreateDbContext();
        var stored = await db.Modules.SingleAsync(m => m.Name == name);
        Assert.Equal(OutputSetDownstreamRestrictionExemption.Nobody, stored.OutputSetDownstreamRestrictionExemption);
        Assert.True(stored.IgnoreInheritedPolicies);
    });
}
