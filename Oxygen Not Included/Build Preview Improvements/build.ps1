param(
    [Parameter(Mandatory=$true)][string]$GameDir
)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $GameDir 'OxygenNotIncluded_Data/Managed'
$dotnet = (Get-Command dotnet -ErrorAction Stop).Source
$sdk = (& $dotnet --list-sdks | Select-Object -Last 1)
if ($sdk -notmatch '^([^ ]+) \[(.+)\]') { throw 'Install a .NET SDK with Roslyn.' }
$csc = Join-Path (Join-Path $Matches[2] $Matches[1]) 'Roslyn/bincore/csc.dll'
$output = Join-Path $PSScriptRoot 'dist/PreviewBuild'
[IO.Directory]::CreateDirectory($output) | Out-Null
$names = @('mscorlib','System','System.Core','netstandard','Assembly-CSharp','Assembly-CSharp-firstpass','0Harmony',
    'UnityEngine','UnityEngine.CoreModule','UnityEngine.InputLegacyModule','UnityEngine.UIModule','UnityEngine.UI','FMODUnity')
$references = foreach ($name in $names) { '/reference:' + (Resolve-Path (Join-Path $managed ($name + '.dll'))).Path }
$sources = (Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs').FullName
& $dotnet $csc /nologo /noconfig /nostdlib+ /langversion:latest /optimize+ /target:library ("/out:" + (Join-Path $output 'PreviewBuild.dll')) @references @sources
if ($LASTEXITCODE) { throw 'Mod compilation failed.' }
Copy-Item (Join-Path $PSScriptRoot 'metadata/*.yaml') -Destination $output
Write-Output $output
