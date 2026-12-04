// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts;
using SnapCd.Server.Core.Services.Utils.Integrations;

namespace SnapCd.Server.Core.Tests.Tests.Integrations;

public class IntegrationTemplateRendererTests
{
    [Fact]
    public void Default_Template_Names_The_Namespace_By_Name_And_Number()
    {
        var context = new Dictionary<string, string?>
        {
            ["jobType"] = "Apply",
            ["moduleName"] = "vpc",
            ["namespaceName"] = "network",
            ["namespaceNumber"] = "1063",
            ["jobUrl"] = "http://host/Tree?namespace=1063&module=vpc"
        };

        var text = IntegrationTemplateRenderer.Render(
            IntegrationTemplateRenderer.DefaultTemplate(IntegrationTrigger.JobFailed), context);

        Assert.Contains("*vpc* (network #1063)", text);
    }

    [Theory]
    [MemberData(nameof(Triggers))]
    public void No_Default_Template_Uses_A_Stack_Token(IntegrationTrigger trigger)
    {
        Assert.DoesNotContain("stack", IntegrationTemplateRenderer.DefaultTemplate(trigger), StringComparison.OrdinalIgnoreCase);
    }

    public static IEnumerable<object[]> Triggers() =>
        Enum.GetValues<IntegrationTrigger>().Select(t => new object[] { t });
}
