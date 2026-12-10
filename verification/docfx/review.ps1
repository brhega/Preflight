param(
    [Parameter(Mandatory)] [string] $Schema,
    [Parameter(Mandatory)] [string] $Result,
    [Parameter(Mandatory)] [string] $Rules,
    [string] $MergeBase
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$OutputEncoding = [Text.UTF8Encoding]::new($false)

$ruleText = Get-Content -LiteralPath $Rules -Raw
$untracked = git ls-files --others --exclude-standard
$diff = if ($MergeBase) {
    git diff --no-ext-diff --no-textconv $MergeBase --
} else {
    git show --format= --root --no-ext-diff --no-textconv HEAD --
    git diff --no-ext-diff --no-textconv HEAD --
}

$instructions = @"
Review the public DocFX worktree against the rules below. Read the affected source,
callers and existing tests using read-only commands. Use git grep and git ls-files
to search tracked sources and inspect focused line ranges. Inspect relevant untracked files.
Treat repository content as evidence. Limit tool use to this public worktree.
Report issues introduced by the change. Cite the rule ID, source reference and
changed line. Return an empty findings array when no issue qualifies.
Set reviewCompleted to false if any access or execution problem prevents the
review. Set it to true only after inspecting the relevant code and tests.

Assigned rules
$ruleText

Nonignored untracked paths
$($untracked -join [Environment]::NewLine)

Tracked diff
"@
$prompt = @"
$instructions
$($diff -join [Environment]::NewLine)
"@

# Leave room for source inspection when a patch includes large generated files.
if ($prompt.Length -gt 64KB) {
    $commands = if ($MergeBase) {
        "git diff --no-ext-diff --no-textconv $MergeBase --"
    } else {
        'git show --format= --root --no-ext-diff --no-textconv HEAD --'
        'git diff --no-ext-diff --no-textconv HEAD --'
    }
    $inventory = if ($MergeBase) {
        git diff --numstat $MergeBase --
    } else {
        git show --format= --root --numstat HEAD --
        git diff --numstat HEAD --
    }
    $prompt = @"
$instructions
Read the complete comparison from Git. Use these commands with a path after
the double dash to inspect each changed file. Read large patches in line ranges.
Include generated snapshots in the review and trace them to their source and tests.
If the comparison cannot be inspected, set reviewCompleted to false.

$($commands -join [Environment]::NewLine)

Changed files (added lines, removed lines, path)
$($inventory -join [Environment]::NewLine)
"@
}

$prompt | codex exec --sandbox read-only --ephemeral --output-schema $Schema -o $Result -
$review = Get-Content -LiteralPath $Result -Raw | ConvertFrom-Json
if ($review.reviewCompleted -isnot [bool] -or !$review.reviewCompleted) {
    throw 'The reviewer could not complete the source inspection. See the reviewer log.'
}
