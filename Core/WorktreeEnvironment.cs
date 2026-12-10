using System.Diagnostics;

namespace Preflight.Core;

internal static class WorktreeEnvironment
{
    // Git hooks export these values for their own repository. The explicit working directory chooses ours.
    private static readonly string[] RepositoryVariables = [
        "GIT_DIR", "GIT_WORK_TREE", "GIT_COMMON_DIR", "GIT_INDEX_FILE", "GIT_OBJECT_DIRECTORY",
        "GIT_ALTERNATE_OBJECT_DIRECTORIES", "GIT_IMPLICIT_WORK_TREE", "GIT_GRAFT_FILE", "GIT_PREFIX",
        "GIT_SHALLOW_FILE", "GIT_NO_REPLACE_OBJECTS", "GIT_REPLACE_REF_BASE", "GIT_CONFIG",
        "GIT_CONFIG_PARAMETERS", "GIT_CONFIG_COUNT"
    ];

    internal static void Apply(ProcessStartInfo start)
    {
        foreach (var variable in RepositoryVariables) start.Environment.Remove(variable);
    }
}
