param([Parameter(Mandatory)][string]$Worktree)
$ErrorActionPreference = 'Stop'
$target = (Resolve-Path $Worktree).Path
$marked = Join-Path $PSScriptRoot 'marked'
$directory = [IO.Directory]::CreateTempSubdirectory('Preflight MV15 ').FullName
$schema = Join-Path $marked 'review.schema.json'
$rule = Join-Path $marked 'correctness.md'
function New-Review($id, $script, $file) {
    @{ id=$id; name=$id; type='agentic'; executable='pwsh'; arguments=@('-NoProfile','-CommandWithArgs',$script,'{result}');
       rules=$rule; schema=$schema; format='findings'; resultFile=$file; onFailure='continue' }
}
$definition = @{
    version=1; name='Marked review fault diagnostics'
    steps=@(
        @{id='repo-check';name='Check patch whitespace';type='deterministic';executable='git';arguments=@('diff','--check','HEAD~1')}
        @{id='late-launch';name='Missing runtime executable';type='deterministic';executable='preflight-missing-at-runtime';requires=@('repo-check');createdByPrerequisite=$true;onFailure='continue'}
        (New-Review 'reviewer-failed' "[Console]::Error.WriteLine('Reviewer process failure under test'); exit 9" 'failed.json')
        (New-Review 'missing' 'exit 0' 'correctness.json')
        (New-Review 'malformed' "[IO.File]::WriteAllText(`$args[0],'{')" 'malformed.json')
        (New-Review 'schema-mismatch' "[IO.File]::WriteAllText(`$args[0],'{`"findings`":`"invalid`"}')" 'schema.json')
        @{id='lint';name='Run Marked lint independently';type='deterministic';executable='cmd.exe';arguments=@('/d','/c','npm','run','test:lint')}
    )
}
$file = Join-Path $directory 'pipeline.json'
$definition | ConvertTo-Json -Depth 10 | Set-Content $file
Push-Location $target
try {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $version = preflight --version
    $output = @(preflight run --config $file --base HEAD~1 --non-interactive)
    $code = $LASTEXITCODE
    $json = ($output | Where-Object { $_ -like 'JSON: *' }).Substring(6)
    $run = Get-Content -Raw -LiteralPath $json | ConvertFrom-Json
    if ($code -ne 2 -or $run.outcome -ne 'failed' -or $run.steps[-1].outcome -ne 'passed') { throw "Unexpected aggregate or continuation: $json" }
    foreach ($step in $run.steps[1..5]) {
        if ($step.outcome -ne 'failed' -or !(Test-Path $run.location.json)) { throw "False pass or missing result for $($step.id)" }
    }
    if ($run.steps[2].exitCode -ne 9 -or $run.steps[3].evidence -or $run.steps[5].reason -notmatch 'findings') { throw "Wrong review classification. Inspect $json" }
    $lines = @('# MV-15 · Runtime failures and invalid outputs','','Expected the five fault cases to fail individually and allow the independent project lint to finish.',
        "Version: $version","Worktree: $target","Revision: $($run.source.head)","Base: $($run.source.target)","Changed paths: $($run.source.changedPaths -join ', ')",
        "Rules: $rule","Schema: $schema","Command: preflight run --config $file --base HEAD~1 --non-interactive","Duration: $($watch.Elapsed)",
        "Exit: $code","JSON: $json","Report: $($run.location.report)",'')
    foreach ($step in $run.steps) { $lines += "$($step.id): $($step.execution) / $($step.outcome), exit $($step.exitCode), $($step.duration). $($step.reason) Logs: $($step.stdout) $($step.stderr). Raw: $($step.evidence)" }
    $record = Join-Path $directory 'MV-15.md'
    $lines | Set-Content -LiteralPath $record
    Write-Output $record
} finally { Pop-Location }
