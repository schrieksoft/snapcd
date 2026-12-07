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

/// <summary>The defaults on a Namespace's create and edit forms, and the "Below this Namespace" dropdown beside each.</summary>
public class NamespaceSettingsTests(DashboardFixture dashboard) : DashboardTest(dashboard)
{
    private const string Withhold = "Default Withhold Outputs From Downstream";
    private const string NotWithheldFrom = "Default Not Withheld From";
    private const string Engine = "Default Engine";

    [Fact]
    public Task Creating_a_namespace_saves_the_two_output_defaults_and_a_switch_and_the_edit_form_shows_them() => OnTree(async tree =>
    {
        var name = DashboardData.UniqueName("set");

        await tree.Open();
        await tree.CreateTopLevel.ClickAsync();
        await tree.NamespaceNameField.FillAsync(name);
        await tree.Pick(tree.SelectLabelled(Withhold), "Sensitive Outputs");
        await tree.Pick(tree.SelectLabelled(NotWithheldFrom), "Nobody");
        await tree.SwitchLabelled("Ignore Inherited Hooks").ClickAsync();
        await tree.Page.GetByTestId("namespace-create").ClickAsync();
        await Expect(tree.Snackbar.First).ToContainTextAsync("created");

        await using var db = Data.CreateDbContext();
        var stored = await db.Namespaces.SingleAsync(n => n.Name == name);
        Assert.Equal(OutputSetDownstreamRestriction.SensitiveOnly, stored.DefaultOutputSetDownstreamRestriction);
        Assert.Equal(OutputSetDownstreamRestrictionExemption.Nobody, stored.DefaultOutputSetDownstreamRestrictionExemption);
        Assert.True(stored.IgnoreInheritedHooks);

        await tree.OpenNamespace(stored);
        await tree.OpenSection("edit");

        await Expect(tree.SelectLabelled(Withhold)).ToContainTextAsync("Sensitive Outputs");
        await Expect(tree.SelectLabelled(NotWithheldFrom)).ToContainTextAsync("Nobody");
        await Expect(tree.SwitchLabelled("Ignore Inherited Hooks").Locator("input")).ToBeCheckedAsync();
    });

    [Fact]
    public Task Changing_the_same_three_on_the_edit_form_saves_them() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();

        await tree.OpenNamespace(ns);
        await tree.OpenSection("edit");
        await tree.Pick(tree.SelectLabelled(Withhold), "Every Output");
        await tree.Pick(tree.SelectLabelled(NotWithheldFrom), "Nobody");
        await tree.SwitchLabelled("Ignore Inherited Hooks").ClickAsync();
        await tree.Page.GetByTestId("namespace-save").ClickAsync();
        await Expect(tree.Snackbar.First).ToContainTextAsync("updated");

        await using var db = Data.CreateDbContext();
        var stored = await db.Namespaces.SingleAsync(n => n.Id == ns.Id);
        Assert.Equal(OutputSetDownstreamRestriction.All, stored.DefaultOutputSetDownstreamRestriction);
        Assert.Equal(OutputSetDownstreamRestrictionExemption.Nobody, stored.DefaultOutputSetDownstreamRestrictionExemption);
        Assert.True(stored.IgnoreInheritedHooks);
    });

    [Fact]
    public Task The_dropdown_beside_a_default_is_greyed_until_the_default_has_a_value() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();

        await tree.OpenNamespace(ns);
        await tree.OpenSection("edit");

        await Expect(tree.PinBeside(Withhold)).ToContainTextAsync("May set their own");
        await Expect(tree.PinBeside(Withhold).Locator("input").First).ToBeDisabledAsync();

        await tree.Pick(tree.SelectLabelled(Withhold), "Sensitive Outputs");

        await Expect(tree.PinBeside(Withhold).Locator("input").First).ToBeEnabledAsync();
    });

    [Fact]
    public Task The_engine_offers_two_choices_below_and_withholding_offers_three() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();

        await tree.OpenNamespace(ns);
        await tree.OpenSection("edit");
        await tree.Pick(tree.SelectLabelled(Engine), "Terraform");
        await tree.Pick(tree.SelectLabelled(Withhold), "Sensitive Outputs");

        Assert.Equal(["May set their own", "May not change it"], await tree.OptionsOf(tree.PinBeside(Engine)));
        Assert.Equal(["May set their own", "May only withhold more", "May not change it"], await tree.OptionsOf(tree.PinBeside(Withhold)));
    });

    [Fact]
    public Task A_pin_is_saved_with_its_default_and_goes_when_the_default_is_emptied() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();

        await tree.OpenNamespace(ns);
        await tree.OpenSection("edit");
        await tree.Pick(tree.SelectLabelled(Withhold), "Sensitive Outputs");
        await tree.Pick(tree.PinBeside(Withhold), "May only withhold more");
        await tree.Page.GetByTestId("namespace-save").ClickAsync();
        await Expect(tree.Snackbar.First).ToContainTextAsync("updated");

        await tree.OpenNamespace(ns);
        await tree.OpenSection("edit");
        await Expect(tree.PinBeside(Withhold)).ToContainTextAsync("May only withhold more");
        await using (var db = Data.CreateDbContext())
            Assert.Equal(OrderedOverridePolicy.OnlyStricter, (await db.Namespaces.SingleAsync(n => n.Id == ns.Id)).OverrideOnOutputSetDownstreamRestriction);

        await tree.Pick(tree.SelectLabelled(Withhold), "Not set");
        await tree.Page.GetByTestId("namespace-save").ClickAsync();
        await Expect(tree.Snackbar.First).ToContainTextAsync("updated");

        await tree.OpenNamespace(ns);
        await tree.OpenSection("edit");
        await Expect(tree.PinBeside(Withhold)).ToContainTextAsync("May set their own");
        await using (var db = Data.CreateDbContext())
            Assert.Null((await db.Namespaces.SingleAsync(n => n.Id == ns.Id)).OverrideOnOutputSetDownstreamRestriction);
    });

    [Fact]
    public Task On_a_wide_window_the_dropdown_sits_on_the_row_of_its_default() => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();

        await tree.OpenNamespace(ns);
        await tree.OpenSection("edit");
        var theDefault = await tree.SelectLabelled(Withhold).BoundingBoxAsync();
        var pin = await tree.PinBeside(Withhold).BoundingBoxAsync();

        Assert.True(Math.Abs(theDefault!.Y - pin!.Y) < 4, $"The default is at {theDefault.Y} and its dropdown at {pin.Y}.");
        Assert.True(pin.X > theDefault.X + theDefault.Width - 4, "The dropdown is not to the right of its default.");
        Assert.True(theDefault.Width > pin.Width, $"The default is {theDefault.Width} wide and its dropdown {pin.Width}.");
    });

    [Theory]
    [InlineData(900)]
    [InlineData(800)]
    [InlineData(600)]
    public Task On_a_narrow_window_the_dropdown_drops_below_its_default(int width) => OnTree(async tree =>
    {
        var ns = await Data.AddNamespace();

        await tree.Page.SetViewportSizeAsync(width, 1000);
        await tree.OpenNamespace(ns);
        await tree.OpenSection("edit");
        var theDefault = await tree.SelectLabelled(Withhold).BoundingBoxAsync();
        var pin = await tree.PinBeside(Withhold).BoundingBoxAsync();

        Assert.True(pin!.Y >= theDefault!.Y + theDefault.Height - 4, $"The default ends at {theDefault.Y + theDefault.Height} and its dropdown starts at {pin.Y}.");
        Assert.True(theDefault.Width > 200, $"The default is {theDefault.Width} wide.");
    }, $"{nameof(On_a_narrow_window_the_dropdown_drops_below_its_default)}_{width}");
}
