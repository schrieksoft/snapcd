// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.


using System.Reflection;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using SnapCd.Server.Core.Misc.Attributes;

namespace SnapCd.Server.Core.Startup;

/// <summary>Carries <see cref="DeprecatedRouteAttribute"/> into the API document.</summary>
public class DeprecatedRouteOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (context.Description.ActionDescriptor is not ControllerActionDescriptor action)
            return Task.CompletedTask;

        var deprecated = action.ControllerTypeInfo.GetCustomAttribute<DeprecatedRouteAttribute>(inherit: true);
        if (deprecated == null) return Task.CompletedTask;

        operation.Deprecated = true;

        var notice = $"Deprecated. Use {deprecated.ReplacedBy}.";
        operation.Description = string.IsNullOrEmpty(operation.Description) ? notice : $"{notice}\n\n{operation.Description}";

        return Task.CompletedTask;
    }
}
