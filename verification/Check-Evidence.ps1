param(
    [Parameter(Mandatory)][Guid[]]$RunId,
    [Guid[]]$Headless = @()
)

$ErrorActionPreference = 'Stop'
$root = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Preflight/Runs'
foreach ($id in $RunId) {
    $matches = @(Get-ChildItem -Path (Join-Path $root "*/$id/result.json") -File)
    if ($matches.Count -ne 1) { throw "Expected one finalized result for $id." }
    $folder = $matches[0].Directory.FullName
    $run = Get-Content -LiteralPath $matches[0].FullName -Raw | ConvertFrom-Json -Depth 100
    if ($run.location.id -ne $id -or $run.location.folder -ne $folder) { throw "Location mismatch for $id." }
    $count = 0
    foreach ($step in $run.steps) {
        $path = Join-Path $folder "steps/$($step.id).json"
        $saved = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json -Depth 100
        if (($saved | ConvertTo-Json -Depth 100 -Compress) -cne ($step | ConvertTo-Json -Depth 100 -Compress)) {
            throw "Consolidated step differs from $path."
        }
        foreach ($artifact in @($step.stdout, $step.stderr, $step.evidence)) {
            if ($null -eq $artifact) { continue }
            if (-not [IO.Path]::GetFullPath($artifact).StartsWith($folder + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) -or -not (Test-Path -LiteralPath $artifact -PathType Leaf)) {
                throw "Missing or external artifact $artifact in $id."
            }
        }
        $count += $step.findings.Count
    }
    if ($run.findingCount -ne $count) { throw "Finding count mismatch for $id." }
    $html = Test-Path -LiteralPath $run.location.report -PathType Leaf
    if (($id -in $Headless) -eq $html) { throw "Unexpected HTML report presence for $id." }
    [PSCustomObject]@{Run=$id; Outcome=$run.outcome; Steps=$run.steps.Count; Findings=$count; HTML=$html}
}
