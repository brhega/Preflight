using Preflight.Core.Access.Pipeline.Interface;
using System.Text.RegularExpressions;

namespace Preflight.Core.Engine.Execution.Service;

internal static partial class DefinitionValidation
{
    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9_.-]{0,119}\z", RegexOptions.CultureInvariant)]
    private static partial Regex SafeName();
    [GeneratedRegex(@"^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(\.|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DeviceName();
    private static bool Safe(string? value) => value != null && SafeName().IsMatch(value)
        && !DeviceName().IsMatch(value) && !value.EndsWith('.');

    public static async Task<List<string>> CheckAsync(PipelineDefinition pipeline, string root, CancellationToken token)
    {
        var errors = new List<string>();
        if (pipeline.Version != 1) errors.Add("version: expected 1.");
        if (string.IsNullOrWhiteSpace(pipeline.Name)) errors.Add("name: enter a pipeline name.");
        if (pipeline.Steps.Count == 0) errors.Add("steps: define at least one step.");
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var earlier = new HashSet<string>(StringComparer.Ordinal);
        var outputs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var step in pipeline.Steps)
        {
            void Error(string field, string reason) => errors.Add($"{step.Id}.{field}: {reason}");
            if (!Safe(step.Id) || !ids.Add(step.Id)) Error("id", "Use a unique filename-safe identifier.");
            if (string.IsNullOrWhiteSpace(step.Name)) Error("name", "Enter a display name.");
            if (step.Arguments.Any(arg => arg == null)) Error("arguments", "Expected string arguments.");
            foreach (var id in step.Requires)
                if (!earlier.Contains(id)) Error("requires", $"Expected an earlier step, got '{id}'.");
            earlier.Add(step.Id);
            if (step.TimeoutSeconds is < 1 or > 604800) Error("timeoutSeconds", "Use 1 through 604800.");
            if (step.CreatedByPrerequisite && step.Requires.Count == 0) Error("createdByPrerequisite", "Specify the prerequisite that creates the executable or directory.");
            var directory = Path.GetFullPath(step.WorkingDirectory, root);
            if (!step.CreatedByPrerequisite && !Directory.Exists(directory)) Error("workingDirectory", $"Directory does not exist: {directory}");
            if (string.IsNullOrWhiteSpace(step.Executable) || (!step.CreatedByPrerequisite && ResolveExecutable(step.Executable, directory) == null))
                Error("executable", $"Cannot find '{step.Executable}' in the working directory or PATH.");
            foreach (var pattern in step.Include.Concat(step.Exclude))
            {
                if (string.IsNullOrWhiteSpace(pattern) || pattern.Contains('\\') || pattern.StartsWith('/')
                    || pattern.Contains(':') || pattern.Split('/').Any(p => p is ".." or "." or "" || (p.Contains("**") && p != "**")))
                    Error("include/exclude", $"Invalid repository-relative glob '{pattern}'.");
            }
            if (step.Rules != null && !File.Exists(step.Rules)) Error("rules", $"File not found: {step.Rules}");
            if (step.Type == StepType.Agentic && (step.Format != ResultFormat.Findings || step.Rules == null))
                Error("format/rules", "Agentic reviews require findings output and a focused rules file.");
            if ((step.ResultFile == null) != (step.Format == null)) Error("resultFile/format", "Specify both fields together.");
            if (step.ResultFile != null && (!Safe(step.ResultFile) || !outputs.Add(step.ResultFile)))
                Error("resultFile", "Use a unique filename within this run's evidence folder.");
            if (step.Schema == null) continue;
            if (step.Format is not (ResultFormat.Json or ResultFormat.Findings)) Error("schema", "A schema requires JSON or findings output.");
            if (!File.Exists(step.Schema)) Error("schema", $"File not found: {step.Schema}");
            else
            {
                try
                {
                    await ReviewSchema.ReadAsync(step.Schema, token);
                }
                catch (Exception ex) when (ex is not OperationCanceledException) { Error("schema", $"{step.Schema}: {ex.Message}"); }
            }
        }
        return errors;
    }

    internal static string? ResolveExecutable(string executable, string directory)
    {
        var names = OperatingSystem.IsWindows() && !Path.HasExtension(executable)
            ? new[] { executable + ".exe", executable } : new[] { executable };
        var explicitPath = Path.IsPathRooted(executable) || executable.IndexOfAny(['/', '\\']) >= 0;
        var folders = explicitPath ? new[] { directory } : (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator);
        foreach (var folder in folders.Where(f => !string.IsNullOrWhiteSpace(f)))
            foreach (var name in names)
            {
                var path = Path.GetFullPath(Path.Combine(folder.Trim('"'), name), directory);
                if (File.Exists(path)) return path;
            }
        return null;
    }
}
