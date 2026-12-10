using Preflight.Core.Access.Pipeline.Interface;
using Preflight.Core.Engine.Execution.Interface;
using Preflight.Core.Access.Run.Interface;
using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;


namespace Preflight.Core.Engine.Execution.Service;

internal static class CommandExecution
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        AllowDuplicateProperties = false, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true
    };

    internal static async Task<StepResult> RunAsync(PipelineStep step, ExecutionPlan plan, RunLocation run, Action<string> output, CancellationToken token)
    {
        var clock = Stopwatch.StartNew();
        var directory = Path.GetFullPath(step.WorkingDirectory, plan.Source.Worktree);
        string? evidence = step.ResultFile == null ? null : run.Evidence(step.ResultFile);
        var stdout = run.Log(step.Id, "out");
        var stderr = run.Log(step.Id, "err");
        int? exitCode = null;
        StepCommand? command = null;
        string? rulesText = null;
        string? prompt = null;
        StepResult Result(ExecutionStatus execution, Outcome outcome, string? reason, IReadOnlyList<Finding>? findings = null)
            => new(step.Id, step.Name, step.Type, true, execution, outcome, clock.Elapsed, exitCode, reason,
                findings ?? [], File.Exists(stdout) ? stdout : null, File.Exists(stderr) ? stderr : null,
                File.Exists(evidence) ? evidence : null)
            { Command = command, RulesText = rulesText, Prompt = prompt };

        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(step.TimeoutSeconds));
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(limit.Token, token);
        var info = new ProcessStartInfo
        {
            FileName = DefinitionValidation.ResolveExecutable(step.Executable, directory) ?? step.Executable,
            WorkingDirectory = directory, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        WorktreeEnvironment.Apply(info);
        var tokens = new Dictionary<string, string?>
        {
            ["{rules}"] = step.Rules, ["{schema}"] = step.Schema, ["{result}"] = evidence, ["{run}"] = run.Folder,
            ["{worktree}"] = plan.Source.Worktree, ["{head}"] = plan.Source.Head, ["{base}"] = plan.Source.Base,
            ["{mergeBase}"] = plan.Source.MergeBase
        };
        foreach (var argument in step.Arguments)
            info.ArgumentList.Add(Regex.Replace(argument, @"\{(?:rules|schema|result|run|worktree|head|base|mergeBase)\}", m => tokens[m.Value] ?? ""));
        using var process = new Process { StartInfo = info };
        try
        {
            stop.Token.ThrowIfCancellationRequested();
            if (File.Exists(evidence)) return Result(ExecutionStatus.Error, Outcome.Failed, "Expected output already exists before the step.");
            if (step.Type == StepType.Agentic && step.Rules != null)
                rulesText = await File.ReadAllTextAsync(step.Rules, stop.Token);
            stop.Token.ThrowIfCancellationRequested();
            process.Start();
            command = new(info.FileName, info.ArgumentList.ToArray(), info.WorkingDirectory);
            using var job = ProcessJob.Attach(process);
            process.StandardInput.Close();
            var drain = Task.WhenAll(Capture(process.StandardOutput, stdout), Capture(process.StandardError, stderr));
            try
            {
                await process.WaitForExitAsync(stop.Token);
                if (process.ExitCode != 0 && !drain.IsCompleted)
                    job?.Dispose(); // Failed launchers can leave a worker holding the output pipes.
                await drain.WaitAsync(stop.Token);
            }
            catch
            {
                job?.Dispose();
                if (!process.HasExited) process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
                try { await drain; } catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
                throw;
            }
            exitCode = process.ExitCode;
            if (exitCode != 0)
                return Result(ExecutionStatus.Completed, Outcome.Failed, $"Command exited with code {exitCode}. See the step logs.");
            if (evidence == null) return Result(ExecutionStatus.Completed, Outcome.Passed, null);
            if (!File.Exists(evidence)) return Result(ExecutionStatus.Error, Outcome.Failed, $"Required output missing: {evidence}");
            if (step.Format == ResultFormat.File) return Result(ExecutionStatus.Completed, Outcome.Passed, null);
            var raw = await File.ReadAllTextAsync(evidence, stop.Token);
            using var document = JsonDocument.Parse(raw);
            if (step.Schema != null)
            {
                var schema = await ReviewSchema.ReadAsync(step.Schema, stop.Token);
                var error = ReviewSchema.Check(schema, document);
                if (error != null) return Result(ExecutionStatus.Error, Outcome.Failed, error);
            }
            if (step.Format != ResultFormat.Findings) return Result(ExecutionStatus.Completed, Outcome.Passed, null);
            var report = document.Deserialize<ReviewOutput>(Json) ?? throw new InvalidDataException("Expected an object with findings.");
            if (document.RootElement.TryGetProperty("prompt", out var promptValue) && promptValue.ValueKind == JsonValueKind.String)
                prompt = promptValue.GetString();
            if (step.Type == StepType.Agentic && report.ReviewCompleted == false)
                return Result(ExecutionStatus.Error, Outcome.Failed, "The reviewer reported that the review did not complete.");
            if (report.Findings.Any(f => f == null || string.IsNullOrWhiteSpace(f.Description) || f.Line < 1))
                throw new InvalidDataException("Each finding needs a description and any supplied line must be positive.");
            return Result(ExecutionStatus.Completed, report.Findings.Count > 0 ? Outcome.Findings : Outcome.Passed, null, report.Findings);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            return token.IsCancellationRequested
                ? Result(ExecutionStatus.Cancelled, Outcome.Cancelled, "Cancelled by caller")
                : Result(ExecutionStatus.TimedOut, Outcome.Failed, $"Exceeded {step.TimeoutSeconds} seconds");
        }
        catch (Exception ex) when (ex is not (OutOfMemoryException or OperationCanceledException))
        {
            return Result(ExecutionStatus.Error, Outcome.Failed, ex.Message);
        }

        async Task Capture(StreamReader reader, string path)
        {
            await using var writer = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read)) { AutoFlush = true };
            var buffer = new char[4096];
            int count;
            while ((count = await reader.ReadAsync(buffer.AsMemory(), stop.Token)) > 0)
            {
                await writer.WriteAsync(buffer.AsMemory(0, count));
                output(new string(buffer, Math.Max(0, count - 400), Math.Min(count, 400)));
            }
        }
    }

    private sealed record ReviewOutput(IReadOnlyList<Finding> Findings)
    {
        public bool? ReviewCompleted { get; init; }
    }
}
