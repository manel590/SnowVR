# Runs Unity without a window. unity.ps1 scene | edit | play [test name] | apk
param([string]$what, [string]$filter = '')
# Unity somewhere else? Set the environment variable UNITY_EXE to the full path of Unity.exe.
$p = Split-Path $PSScriptRoot; $u = if ($env:UNITY_EXE) { $env:UNITY_EXE } else { 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe' }
if (-not (Test-Path $u)) { "Unity not found at $u. Set UNITY_EXE to your Unity.exe."; exit 1 }
New-Item -ItemType Directory -Force "$p\Logs" | Out-Null
$log = "$p\Logs\$what.log"; $xml = "$p\Logs\$what.xml"
if (Test-Path $xml) { Remove-Item $xml }
$a = @('-batchmode', '-projectPath', "`"$p`"", '-logFile', "`"$log`"")
switch ($what) {
    'scene' { $a += @('-quit', '-executeMethod', 'SceneBuilder.BuildAll') }
    'edit' { $a += @('-nographics', '-runTests', '-testPlatform', 'EditMode', '-testResults', "`"$xml`"") }
    'play' { $a += @('-runTests', '-testPlatform', 'PlayMode', '-testResults', "`"$xml`"") }
    'apk' { $a += @('-quit', '-buildTarget', 'Android', '-executeMethod', 'SceneBuilder.BuildApk') }
}
if ($filter) { $a += @('-testFilter', $filter) }
$t = Get-Date; $q = Start-Process $u -ArgumentList $a -PassThru; $null = $q.Handle; $q.WaitForExit(); "exit $($q.ExitCode) after $([int]((Get-Date) - $t).TotalSeconds) s"
if (Test-Path $xml) { python "$p\Tools\results.py" $xml $log }
else { Select-String -Path $log -Pattern 'error CS|^\[Scene\]|^\[Build\]|Shader error|FAILED|BuildFailed|^Error' | ForEach-Object { $_.Line } | Select-Object -Unique -First 40 }
