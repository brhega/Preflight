using Preflight.Core.Access.Source.Interface;
using System.Security.Cryptography;
using System.Text;

namespace Preflight.Core.Access.Source.Service;

public sealed class SourceAccess : ISourceAccess
{
    public async Task<string?> RepositoryKeyAsync(string directory, CancellationToken token)
    {
        var common = await Git.Query(directory, token, "rev-parse", "--path-format=absolute", "--git-common-dir");
        if (common.Code != 0)
        {
            if (common.Error.Contains("not a git repository", StringComparison.OrdinalIgnoreCase)) return null;
            throw new IOException(common.Error.Trim());
        }
        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(common.Text.TrimEnd('\r','\n')));
        if (OperatingSystem.IsWindows()) path = path.ToUpperInvariant();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path)))[..24];
    }

    public async Task<SourceContext> InspectAsync(string directory, string? comparison, CancellationToken token)
    {
        var root = await Git.Read(directory, token, "rev-parse", "--show-toplevel");
        root = Path.GetFullPath(root);
        var key = await RepositoryKeyAsync(root, token) ?? throw new InvalidDataException("Expected a Git worktree.");
        var head = await Git.Read(root, token, "rev-parse", "--verify", "HEAD");
        var branch = await Git.Query(root, token, "symbolic-ref", "--short", "-q", "HEAD");
        string? target = null, mergeBase = null;
        if (comparison != null)
        {
            var reference = await Git.Query(root, token, "rev-parse", "--verify", "--end-of-options", comparison + "^{commit}");
            if (reference.Code != 0) throw new InvalidDataException($"Cannot resolve local comparison '{comparison}': {reference.Error.Trim()}");
            target = reference.Text.TrimEnd('\r', '\n');
            mergeBase = await Git.Read(root, token, "merge-base", target, head);
        }

        var local = await Paths(root, head, token);
        var changed = mergeBase == null ? local : await Paths(root, mergeBase, token);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Append(string value) => hash.AppendData(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
        Append(head);
        Append(target ?? "");
        // Include index-only edits even when the working file matches HEAD again.
        Append(await Git.Read(root, token, "diff", "--cached", "--raw", "--no-abbrev", "-z", head, "--"));
        foreach (var path in local)
        {
            token.ThrowIfCancellationRequested();
            Append(path);
            var full = Path.Combine(root, path);
            var info = new FileInfo(full);
            if (info.LinkTarget is string link) { Append("link"); Append(link); }
            else if (File.Exists(full))
            {
                Append("file");
                using var stream = File.OpenRead(full);
                hash.AppendData(await SHA256.HashDataAsync(stream, token));
            }
            else if (Directory.Exists(full) && (File.Exists(Path.Combine(full, ".git")) || Directory.Exists(Path.Combine(full, ".git"))))
            {
                Append("repository");
                Append((await InspectAsync(full, null, token)).Fingerprint);
            }
            else Append("missing");
        }
        return new(root, key, branch.Code == 0 ? branch.Text.TrimEnd('\r','\n') : null,
            head, comparison, target, mergeBase, changed, local, Convert.ToHexString(hash.GetHashAndReset()));
    }

    private static async Task<string[]> Paths(string root, string revision, CancellationToken token)
    {
        var tracked = await Git.Read(root, token, "diff", "--no-ext-diff", "--ignore-submodules=none", "--no-renames", "--name-only", "-z", revision, "--");
        var staged = await Git.Read(root, token, "diff", "--cached", "--no-renames", "--name-only", "-z", "HEAD", "--");
        var untracked = await Git.Read(root, token, "ls-files", "--others", "--exclude-standard", "-z");
        return (tracked + staged + untracked).Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
    }
}
