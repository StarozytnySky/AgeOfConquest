param(
    [Parameter(Mandatory = $true)][string]$UnityEditor,
    [switch]$SkipBenchmarks,
    [switch]$SkipBuild
)
$ErrorActionPreference = 'Stop'
$Project = Split-Path -Parent $PSScriptRoot
$UnityEditor = (Resolve-Path -LiteralPath $UnityEditor).Path
$Results = Join-Path $Project 'TestResults'
New-Item -ItemType Directory -Force -Path $Results | Out-Null

# Unity project must be closed before invoking this script. No real GPU results are inferred from batch mode.
function Invoke-Unity([string]$Name, [string]$ExtraArguments) {
    $Log = Join-Path $Results "$Name.log"
    $Arguments = "-batchmode -projectPath `"$Project`" -logFile `"$Log`" $ExtraArguments"
    $Process = Start-Process -FilePath $UnityEditor -ArgumentList $Arguments -Wait -PassThru
    if ($Process.ExitCode -ne 0) { throw "$Name failed with exit code $($Process.ExitCode). See $Log" }
}

Push-Location $Project
try {
    dotnet build Developer/AgeOfConquest.Dev.sln -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Managed build failed.' }
    dotnet test Developer/AgeOfConquest.Dev.sln -c Release --no-build --logger 'trx;LogFileName=managed.trx' --results-directory $Results
    if ($LASTEXITCODE -ne 0) { throw 'Managed tests failed.' }
    $ManagedReport = Join-Path $Results 'managed.trx'
    [xml]$Managed = Get-Content -LiteralPath $ManagedReport -Raw
    if ([int]$Managed.TestRun.ResultSummary.Counters.passed -lt 188) { throw 'Too few managed tests passed.' }
    Invoke-Unity 'prepare-game-scenes' '-quit -executeMethod Aoc.Editor.FrontendSetup.PrepareGameScenes'
    & "$PSScriptRoot/test-unity.ps1" -UnityEditor $UnityEditor
    $PlayXml = Join-Path $Results 'PlayMode.xml'
    if (Test-Path -LiteralPath $PlayXml) { Remove-Item -LiteralPath $PlayXml }
    Invoke-Unity 'PlayMode' "-runTests -testPlatform PlayMode -testResults `"$PlayXml`""
    [xml]$Report = Get-Content -LiteralPath $PlayXml -Raw
    if ($Report.'test-run'.result -ne 'Passed' -or [int]$Report.'test-run'.passed -lt 25) { throw 'PlayMode smoke tests failed or were not discovered.' }
    if (-not $SkipBenchmarks) {
        Invoke-Unity 'simulation-benchmark' '-quit -executeMethod Aoc.Editor.SimulationBenchmarks.Run'
    }
    if (-not $SkipBuild) {
        Invoke-Unity 'windows-build' '-quit -buildTarget Win64 -executeMethod Aoc.Editor.PrototypeSetup.BuildWindowsFromCommandLine'
    }
    Write-Host 'Requested RTS-01 checks passed. Inspect TestResults and Logs; complete the interactive rendering/player checks separately.'
}
finally { Pop-Location }
