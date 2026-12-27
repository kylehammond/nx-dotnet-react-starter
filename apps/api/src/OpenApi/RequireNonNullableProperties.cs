using NJsonSchema;
using NJsonSchema.Generation;

namespace Api.OpenApi;

/// <summary>Marks non-nullable C# properties as required, so generated clients don't treat them as optional.</summary>
public sealed class RequireNonNullableProperties : ISchemaProcessor
{
    public void Process(SchemaProcessorContext context)
    {
        foreach (var property in context.Schema.Properties.Values)
            if (!property.IsNullable(SchemaType.OpenApi3))
                property.IsRequired = true;
    }
}
