using System.Diagnostics;
using System.Text;

namespace Preflight.Core.Access.Source.Service;

internal static class Git
{
    public static async Task<(int Code, string Text, string Error)> Query(string directory, CancellationToken token, params string[] args)
    {
        var info = new ProcessStartInfo("git")
        {
            WorkingDirectory = directory, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardError = true, RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8
        };
        WorktreeEnvironment.Apply(info);
        info.Environment["GIT_OPTIONAL_LOCKS"] = "0";
        foreach (var arg in args) info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new IOException("Could not start Git.");
        var stdout = process.StandardOutput.ReadToEndAsync(token);
        var stderr = process.StandardError.ReadToEndAsync(token);
        try
        {
            await Task.WhenAll(process.WaitForExitAsync(token), stdout, stderr);
            return (process.ExitCode, await stdout, await stderr);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(true);
            throw;
        }
    }

    public static async Task<string> Read(string directory, CancellationToken token, params string[] args)
    {
        var result = await Query(directory, token, args);
        if (result.Code != 0) throw new InvalidDataException($"git {args[0]}: {result.Error.Trim()}");
        return result.Text.TrimEnd('\n', '\r');
    }
}
