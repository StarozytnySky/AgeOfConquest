param(
    [Parameter(Mandatory = $true)][string]$UnityEditor
)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $UnityEditor -PathType Leaf)) {
    throw "Unity Editor executable not found: $UnityEditor"
}
$Project = Split-Path -Parent $PSScriptRoot
$Results = Join-Path $Project 'TestResults'
New-Item -ItemType Directory -Force -Path $Results | Out-Null
$Log = Join-Path $Results 'EditMode.log'
$Xml = Join-Path $Results 'EditMode.xml'
if (Test-Path -LiteralPath $Xml) { Remove-Item -LiteralPath $Xml }
$Arguments = "-batchmode -nographics -projectPath `"$Project`" -runTests -testPlatform EditMode -testResults `"$Xml`" -logFile `"$Log`""
$Process = Start-Process -FilePath $UnityEditor -ArgumentList $Arguments -Wait -PassThru
if ($Process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $Xml)) {
    throw "Unity test run failed or did not produce results. See $Log"
}
[xml]$Report = Get-Content -LiteralPath $Xml -Raw
if ($Report.'test-run'.result -ne 'Passed' -or [int]$Report.'test-run'.passed -lt 310) {
    throw "EditMode tests did not pass or expected tests were not discovered. See $Xml"
}
Write-Host "EditMode tests passed. Results: $Xml"
