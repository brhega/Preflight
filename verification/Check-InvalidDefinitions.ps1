param(
    [Parameter(Mandatory)][string]$Worktree,
    [Parameter(Mandatory)][string]$Definition
)
$ErrorActionPreference = 'Stop'
$definitionPath = (Resolve-Path $Definition).Path
$worktreePath = (Resolve-Path $Worktree).Path
$original = Get-Content -Raw -LiteralPath $definitionPath | ConvertFrom-Json -AsHashtable
$directory = [IO.Directory]::CreateTempSubdirectory('Preflight MV14 ').FullName
$marker = Join-Path $directory 'started.txt'
$rulesDirectory = Split-Path $definitionPath
foreach ($step in $original.steps) {
    if ($step.rules) { $step.rules = Join-Path $rulesDirectory $step.rules }
    if ($step.schema) { $step.schema = Join-Path $rulesDirectory $step.schema }
}
$first = @{ id='observe-start'; name='Record first command'; type='deterministic'; executable='pwsh'; arguments=@('-NoProfile','-CommandWithArgs','[IO.File]::WriteAllText($args[0],"started")',$marker) }
$original.steps = @($first) + $original.steps
$originalJson = $original | ConvertTo-Json -Depth 15
$cases = [ordered]@{
    'malformed' = 'JSON'
    'duplicate-id' = 'unique'
    'unknown-field' = 'unmapped|mapped|property'
    'unsupported-type' = 'convert|read'
    'later-prerequisite' = 'earlier'
    'invalid-glob' = 'glob'
    'missing-rules' = 'not found'
    'missing-schema' = 'not found'
    'invalid-directory' = 'Directory does not exist'
    'unavailable-command' = 'Cannot find'
}
$records = [Collections.Generic.List[string]]::new()
$records.Add('# MV-14 · Invalid definitions')
$records.Add('')
$records.Add("Installed version: $(preflight --version)")
$records.Add("Worktree: $worktreePath")
$records.Add("Commit: $(git -C $worktreePath rev-parse HEAD)")
$records.Add("Original pipeline: $definitionPath")
$records.Add("Base: HEAD~1. Configuration copies and marker: $directory")
$records.Add('Expected every command to return an actionable error before starting the first step. All defects except malformed JSON affect the final agentic step, which deterministic mode excludes.')
$watch = [Diagnostics.Stopwatch]::StartNew()
Push-Location $worktreePath
try {
    foreach ($case in $cases.Keys) {
        $copy = $originalJson | ConvertFrom-Json -AsHashtable
        $last = $copy.steps[-1]
        switch ($case) {
            'duplicate-id' { $last.id = $copy.steps[1].id }
            'unknown-field' { $last.unrecognized = $true }
            'unsupported-type' { $last.type = 'custom' }
            'later-prerequisite' { $last.requires = @('future-step') }
            'invalid-glob' { $last.include = @('../outside') }
            'missing-rules' { $last.rules = Join-Path $directory 'missing.md' }
            'missing-schema' { $last.schema = Join-Path $directory 'missing.schema.json' }
            'invalid-directory' { $last.workingDirectory = Join-Path $directory 'missing-dir' }
            'unavailable-command' { $last.executable = 'missing-preflight-mv14-executable' }
        }
        $file = Join-Path $directory "$case.json"
        $json = $copy | ConvertTo-Json -Depth 15
        if ($case -eq 'malformed') { $json = $json.Substring(0,$json.Length - 2) }
        [IO.File]::WriteAllText($file,$json)
        $output = @(preflight deterministic --config $file --base HEAD~1 --non-interactive 2>&1)
        $code = $LASTEXITCODE
        $message = $output -join ' '
        if ($code -eq 0 -or (Test-Path $marker) -or $message -notmatch $cases[$case]) { throw "$case ($code): $message" }
        $records.Add("")
        $records.Add("preflight deterministic --config $file --base HEAD~1 --non-interactive")
        $records.Add("Exit $code. Marker absent. $message")
    }
    $repair = Join-Path $directory 'repaired.json'
    [IO.File]::WriteAllText($repair,$originalJson)
    $output = @(preflight deterministic --config $repair --base HEAD~1 --non-interactive 2>&1)
    if ($LASTEXITCODE -ne 0 -or !(Test-Path $marker)) { throw "Repaired run: $($output -join ' ')" }
    $records.Add("")
    $records.Add("Repaired: preflight deterministic --config $repair --base HEAD~1 --non-interactive")
    $records.AddRange([string[]]$output)
    $records.Add("Marker present after repaired run. Total duration: $($watch.Elapsed)")
} finally {
    Pop-Location
    $record = Join-Path $directory 'MV-14.md'
    $records | Set-Content -LiteralPath $record
    Write-Output $record
}
