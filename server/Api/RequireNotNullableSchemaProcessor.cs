using NJsonSchema;
using NJsonSchema.Generation;

namespace Api;

// kol property mish nullable bisir required bi swagger, fa Api.ts ma bihutt "?" ala kol shi
public class RequireNotNullableSchemaProcessor : ISchemaProcessor
{
    public void Process(SchemaProcessorContext context)
    {
        foreach (var property in context.Schema.ActualProperties)
            if (!property.Value.IsNullable(SchemaType.OpenApi3))
                property.Value.IsRequired = true;
    }
}
