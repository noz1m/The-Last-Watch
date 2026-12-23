param(
    [string]$Unity,
    [switch]$SmokeTest
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (!$Unity) {
    $version = (Get-Content (Join-Path $root 'ProjectSettings/ProjectVersion.txt') -First 1).Split(' ')[1]
    $Unity = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Unity.exe"
}
$build = Join-Path $root 'Builds'
New-Item -ItemType Directory -Path $build -Force | Out-Null
$log = Join-Path $build 'Win64.log'
$arguments = "-batchmode -quit -projectPath `"$root`" -buildTarget Win64 -executeMethod TheLastWatcher.MapGen.DesktopBuild.Windows -logFile `"$log`""
$editor = Start-Process -FilePath $Unity -ArgumentList $arguments -Wait -PassThru
if ($editor.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch 'Windows x64 build verified:' -Quiet)) {
    throw "Build failed. See $log"
}
$exe = Join-Path $build 'Windows/The Last Watch.exe'
Write-Output $exe
if ($SmokeTest) {
    $playerLog = Join-Path $build "Win64-player-$PID.log"
    $player = Start-Process -FilePath $exe -ArgumentList "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -forest-benchmark -logFile `"$playerLog`"" -PassThru
    if (!$player.WaitForExit(300000)) {
        $player.Kill()
        throw "Player timed out. See $playerLog"
    }
    if ($player.ExitCode -ne 0 -or !(Select-String -LiteralPath $playerLog -SimpleMatch 'FOREST BENCHMARK woodland' -Quiet) -or
        (Select-String -LiteralPath $playerLog -Pattern 'Exception:|Shader error|Crash!!!' -Quiet)) {
        throw "Player smoke test failed. See $playerLog"
    }
    Write-Output "Player smoke test passed. See $playerLog"
}
