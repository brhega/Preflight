using Preflight.Core.Access.Pipeline.Interface;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Preflight.Core.Access.Pipeline.Service;

public sealed class PipelineAccess : IPipelineAccess
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, false) }
    };

    public async Task<PipelineInput> ReadAsync(string path, CancellationToken token)
    {
        path = Path.GetFullPath(path);
        var bytes = await File.ReadAllBytesAsync(path, token);
        PipelineDefinition definition;
        try
        {
            definition = JsonSerializer.Deserialize<PipelineDefinition>(bytes, Options)
                ?? throw new InvalidDataException("Expected a pipeline object in " + path);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{path} {ex.Path}: {ex.Message}", ex);
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(SHA256.HashData(bytes));
        var directory = Path.GetDirectoryName(path)!;
        var steps = new List<PipelineStep>();
        foreach (var step in definition.Steps)
        {
            if (step is null) throw new InvalidDataException($"steps[{steps.Count}] must be an object.");
            var rules = Resolve(step.Rules);
            var schema = Resolve(step.Schema);
            foreach (var file in new[] { rules, schema }.OfType<string>())
            {
                if (File.Exists(file))
                {
                    using var stream = File.OpenRead(file);
                    hash.AppendData(await SHA256.HashDataAsync(stream, token));
                }
            }
            steps.Add(step with { Rules = rules, Schema = schema });
        }
        return new(path, Convert.ToHexString(hash.GetHashAndReset()), definition with { Steps = steps.AsReadOnly() });

        string? Resolve(string? file) => file == null ? null : Path.GetFullPath(file, directory);
    }
}
