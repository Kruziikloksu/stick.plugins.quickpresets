$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot -Parent
$verify = Join-Path $project 'obj\verify'
New-Item -ItemType Directory -Path $verify -Force | Out-Null
$exe = Join-Path $verify 'Test.exe'
& "$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /codepage:65001 /nowarn:0414,0649 "/out:$exe" "$project\Preset.cs" "$project\GameSettings.cs" "$PSScriptRoot\Test.cs"
if ($LASTEXITCODE) { throw "Test compilation failed" }
& $exe
if ($LASTEXITCODE) { throw "Test failed" }
