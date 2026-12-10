using Preflight.Core.Access.Run.Interface;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Preflight.Core.Access.Run.Service;

public sealed class RunAccess : IRunAccess
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true
    };
    private static string Root
    {
        get
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(local)) throw new IOException("Local application data directory is unavailable.");
            return Path.Combine(local, "Preflight", "Runs");
        }
    }

    public RunLocation Create(string repositoryKey)
    {
        var id = Guid.NewGuid();
        var folder = Path.Combine(Root, repositoryKey, id.ToString());
        var run = new RunLocation(id, folder);
        foreach (var child in new[] { "", "steps", "logs", "evidence" })
        {
            var directory = Directory.CreateDirectory(Path.Combine(folder, child));
            using var probe = new FileStream(Path.Combine(directory.FullName, ".probe"), FileMode.CreateNew,
                FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            probe.WriteByte(0);
        }
        return run;
    }

    public Task SaveAsync(RunLocation run, StepResult result) => Write(run.StepFile(result.Id), result);
    public Task SaveAsync(RunResult result) => Write(result.Location.Json, result);

    private static async Task Write<T>(string path, T value)
    {
        var temp = path + ".tmp";
        await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            await JsonSerializer.SerializeAsync(stream, value, Options);
        File.Move(temp, path);
    }

    public async Task<IReadOnlyList<RunResult>> HistoryAsync(string? repositoryKey, Guid? id, CancellationToken token)
    {
        var results = new List<RunResult>();
        if (!Directory.Exists(Root)) return results;
        var repos = repositoryKey == null ? Directory.EnumerateDirectories(Root) : new[] { Path.Combine(Root, repositoryKey) };
        foreach (var repo in repos.Where(Directory.Exists))
        {
            foreach (var folder in Directory.EnumerateDirectories(repo, id?.ToString() ?? "*"))
            {
                token.ThrowIfCancellationRequested();
                var path = Path.Combine(folder, "result.json");
                if (!File.Exists(path)) continue;
                try
                {
                    await using var stream = File.OpenRead(path);
                    var record = await JsonSerializer.DeserializeAsync<RunResult>(stream, Options, token);
                    if (record == null || record.Location.Id.ToString() != Path.GetFileName(folder))
                        throw new InvalidDataException("Run identity mismatch in " + path);
                    results.Add(record with { Location = new(record.Location.Id, folder) });
                }
                catch (JsonException ex) { throw new InvalidDataException($"Invalid history record {path}: {ex.Message}", ex); }
            }
        }
        return results.OrderByDescending(run => run.Started).ToArray();
    }
}
