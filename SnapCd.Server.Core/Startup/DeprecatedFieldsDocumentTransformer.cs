// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using System.Reflection;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using SnapCd.Contracts;

namespace SnapCd.Server.Core.Startup;

/// <summary>Carries <see cref="DeprecatedFieldAttribute"/> into the API document.</summary>
public class DeprecatedFieldsDocumentTransformer : IOpenApiDocumentTransformer
{
    private static readonly Dictionary<string, Type> TypesByName = typeof(DeprecatedFieldAttribute).Assembly.GetTypes()
        .GroupBy(t => t.Name)
        .ToDictionary(g => g.Key, g => g.First());

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        foreach (var (name, schema) in document.Components?.Schemas ?? new Dictionary<string, IOpenApiSchema>())
        {
            if (schema is not OpenApiSchema { Properties: not null } concrete || !TypesByName.TryGetValue(name, out var type))
                continue;

            foreach (var clrProperty in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (clrProperty.GetCustomAttribute<DeprecatedFieldAttribute>() is null) continue;

                var jsonName = concrete.Properties.Keys.FirstOrDefault(k => string.Equals(k, clrProperty.Name, StringComparison.OrdinalIgnoreCase));
                if (jsonName is null) continue;

                switch (concrete.Properties[jsonName])
                {
                    case OpenApiSchema inline: inline.Deprecated = true; break;
                    case OpenApiSchemaReference reference: reference.Deprecated = true; break;
                }
            }
        }

        return Task.CompletedTask;
    }
}
