using System.Text.Json;
using Json.Schema;

namespace Preflight.Core.Engine.Execution.Service;

internal static class ReviewSchema
{
    public static async Task<JsonSchema> ReadAsync(string path, CancellationToken token)
    {
        await using var stream = File.OpenRead(path);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: token);
        var root = document.RootElement;
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("$schema", out var dialect)
            && dialect.GetString() != "https://json-schema.org/draft/2020-12/schema")
            throw new InvalidDataException("Use the JSON Schema 2020-12 dialect.");
        var validation = MetaSchemas.Draft202012.Evaluate(root, Options());
        if (!validation.IsValid) throw new InvalidDataException(Describe(validation));
        var schema = JsonSchema.Build(root.Clone(), new BuildOptions { Dialect = Dialect.Draft202012, SchemaRegistry = new() });
        CheckReferences(schema.Root);
        return schema;
    }

    private static void CheckReferences(JsonSchemaNode root)
    {
        var nodes = new HashSet<JsonSchemaNode>();
        var anchors = new HashSet<(Uri Resource, string Name)>();
        var unresolved = new List<Uri>();
        Visit(root);
        foreach (var reference in unresolved)
            if (!anchors.Contains((reference, reference.Fragment.TrimStart('#'))))
                throw new InvalidDataException($"Unresolved dynamic schema reference {reference}.");

        void Visit(JsonSchemaNode node)
        {
            if (!nodes.Add(node)) return;
            foreach (var keyword in node.Keywords)
            {
                // A dynamic anchor is looked up at evaluation time. Ordinary references already have a target node.
                if (keyword.Handler.Name == "$dynamicAnchor")
                    anchors.Add((node.BaseUri, keyword.RawValue.GetString()!));
                if (!keyword.Subschemas.Any())
                {
                    if (keyword.Handler.Name == "$ref")
                        throw new InvalidDataException($"Unresolved schema reference {keyword.RawValue} at {node.RelativePath}.");
                    if (keyword.Handler.Name == "$dynamicRef")
                        unresolved.Add(new Uri(node.BaseUri, keyword.RawValue.GetString()));
                }
                foreach (var child in keyword.Subschemas) Visit(child);
            }
        }
    }

    public static string? Check(JsonSchema schema, JsonDocument document)
    {
        var result = schema.Evaluate(document.RootElement, Options());
        return result.IsValid ? null : Describe(result);
    }

    private static EvaluationOptions Options() => new() { RequireFormatValidation = true, OutputFormat = OutputFormat.List };

    private static string Describe(EvaluationResults result)
    {
        var messages = (result.Details ?? []).Prepend(result).Where(r => r.Errors != null)
            .SelectMany(r => r.Errors!.Select(error => $"{r.InstanceLocation} {error.Key}: {error.Value}"));
        return "JSON Schema validation failed. " + string.Join("; ", messages);
    }
}
