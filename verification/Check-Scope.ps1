param([Parameter(Mandatory)][string]$Worktree)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path $Worktree).Path
$config = (Resolve-Path (Join-Path $PSScriptRoot 'docfx/pipeline.json')).Path
$definition = Get-Content $config -Raw | ConvertFrom-Json -AsHashtable
$definition.base = '313077c44426d596596696a799f0d672bf347920'
foreach ($step in $definition.steps) {
    foreach ($field in 'rules','schema') {
        if ($step[$field]) { $step[$field] = Join-Path (Split-Path $config) $step[$field] }
    }
}
$tmp = [IO.Directory]::CreateTempSubdirectory('Preflight scope ').FullName
$configWithBase = Join-Path $tmp 'configured-base.json'
$definition | ConvertTo-Json -Depth 16 | Set-Content $configWithBase
$records = [Collections.Generic.List[string]]::new()
function Plan($name, [string[]]$arguments, [string[]]$include, [string[]]$exclude) {
    $output = @(preflight plan @arguments 2>&1)
    if ($LASTEXITCODE -ne 0) { throw ($output -join ' ') }
    $flat = $output -join "\n"
    foreach ($needle in $include) { if (!$flat.Contains($needle)) { throw "$name missing: $needle" } }
    foreach ($needle in $exclude) { if ($flat.Contains($needle)) { throw "$name unexpectedly includes: $needle" } }
    $records.Add("## $name")
    $records.Add("preflight plan $($arguments -join ' ')")
    $records.AddRange([string[]]$output)
    $records.Add('')
}
function WithEdit($path,$before,$after,[scriptblock]$check) {
    $file = Join-Path $root $path
    $originalBytes = [IO.File]::ReadAllBytes($file)
    $old = [IO.File]::ReadAllText($file)
    if (!$old.Contains($before)) { throw "Expected original text in $path" }
    [IO.File]::WriteAllText($file,$old.Replace($before,$after))
    try { & $check } finally { [IO.File]::WriteAllBytes($file,$originalBytes) }
}
$watch = [Diagnostics.Stopwatch]::StartNew()
Push-Location $root
try {
    $base = (git rev-parse "$($definition.base)^").Trim()
    $head = (git rev-parse HEAD).Trim()
    if (git branch --show-current) { throw 'Use the dedicated detached scope worktree.' }
    if ((git status --porcelain) -or ($head -ne $base -and (git log -1 --format=%s) -ne 'Normalize direction in the template RTL helper')) { throw 'Requires the dedicated clean scope worktree.' }
    $records.Add('# MV-05 · Git comparison and applicability')
    $records.Add("Expected selection follows the DocFX pipeline globs and prerequisite closure in $config.")
    $records.Add("Version: $(preflight --version). Worktree: $root. Common ancestor: $base.")
    $frontend = 'templates/modern/src/helper.ts'
    $frontPath = Join-Path $root $frontend
    if ($head -eq $base) {
    $original = [IO.File]::ReadAllText($frontPath)
    $edited = $original.Replace("document.documentElement.dir === 'rtl'","document.documentElement.dir.toLowerCase() === 'rtl'")
    if ($edited -eq $original) { throw 'Missing RTL helper.' }
    [IO.File]::WriteAllText($frontPath,$edited)
    git add -- $frontend
    git -c user.name=Preflight -c user.email=preflight@example.invalid commit -qm 'Normalize direction in the template RTL helper'
    if ($LASTEXITCODE -ne 0) { throw 'Could not create the local source commit.' }
    }
    $records.Add("Detached source commit: $(git rev-parse HEAD). Separate target changes: $(git diff --name-only $base $definition.base)")
    Plan 'Frontend change against diverged configured target' @('--config',$configWithBase) @($frontend,"Merge base $base",'[x] Build') @('  templates/modern/src/search-worker.ts')
    Plan 'Explicit base overrides configured target' @('--config',$configWithBase,'--base','HEAD') @('Base HEAD','[ ]') @("  $frontend")
    $opts = @('--config',$configWithBase,'--base','HEAD')
    WithEdit 'src/Docfx.Common/CollectionUtility.cs' 'int leftItemCount = leftItems.Length;' 'var leftItemCount = leftItems.Length;' {
        Plan 'Tracked backend edit' $opts @('  src/Docfx.Common/CollectionUtility.cs','(restore) · Matched src/') @('  templates/modern/src/')
    }
    WithEdit '.github/actions/build/action.yml' 'node-version: 24' "node-version: '24.x'" {
        Plan 'Shared build-tool dependency' $opts @('  .github/actions/build/action.yml','(restore) · Matched .github/actions/build/','(npm-ci) · Matched .github/actions/build/') @()
    }
    WithEdit 'docs/index.md' 'Create a New Website' 'Create a documentation site' {
        Plan 'Documentation change' $opts @('  docs/index.md','(docs-site) · Matched docs/') @('  src/Docfx.Common/')
    }
    $oldName = 'docs/index.md'
    $newName = 'docs/introduction.md'
    git mv -- $oldName $newName
    if ($LASTEXITCODE -ne 0) { throw 'Rename failed.' }
    try {
        Plan 'Staged rename includes old and new paths' $opts @("  $oldName","  $newName") @()
    } finally { git mv -- $newName $oldName }
    $bytes = [IO.File]::ReadAllBytes($frontPath)
    try {
        [IO.File]::Delete($frontPath)
        Plan 'Deleted frontend file' $opts @("  $frontend",'(npm-ci) · Matched templates/') @()
    } finally { [IO.File]::WriteAllBytes($frontPath,$bytes) }
    $newFile = Join-Path $root 'docs/template-build.md'
    if (Test-Path $newFile) { throw 'Unexpected existing file.' }
    [IO.File]::WriteAllText($newFile,"# Build the site templates\n\nRun npm ci and npm run build from templates/.")
    try { Plan 'Untracked documentation' $opts @('  docs/template-build.md','(docs-site) · Matched docs/') @() }
    finally { [IO.File]::Delete($newFile) }
    Plan 'No configured or supplied ref' @('--config',$config) @('Base (none)','No comparison supplied') @('[ ]')
    $output = @(preflight plan --config $config --base preflight-nonexistent-ref 2>&1)
    if ($LASTEXITCODE -eq 0) { throw 'Unknown ref was accepted.' }
    $records.Add("Invalid explicit ref rejected: $($output -join ' ')")
    if ((git status --porcelain) -or (Test-Path 'templates/node_modules')) { throw 'Plan changed the fresh worktree.' }
    $records.Add("All plans left the worktree clean and templates/node_modules absent. Elapsed: $($watch.Elapsed)")
} finally {
    Pop-Location
    $record = Join-Path $tmp 'MV-05.md'
    $records | Set-Content -LiteralPath $record
    Write-Output $record
}
