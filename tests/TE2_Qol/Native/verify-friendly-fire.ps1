param(
    [string]$GameDir = $(if ($env:TE2_GAME_DIR) { $env:TE2_GAME_DIR } else { 'D:\SteamLibrary\steamapps\common\The Escapists 2' })
)
$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$work = Join-Path $repo 'work\TE2_Qol\combat-checks'
New-Item -ItemType Directory -Path $work -Force | Out-Null
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$harmony = Join-Path $GameDir 'BepInEx\core\0Harmony.dll'
$exe = Join-Path $work 'NativeCheck.exe'
& $compiler /nologo /platform:x86 "/out:$exe" "/reference:$harmony" (Join-Path $PSScriptRoot 'FriendlyFireNativeCheck.cs')
if ($LASTEXITCODE -ne 0) { throw 'Friendly fire native harness compilation failed' }
Copy-Item -LiteralPath $harmony -Destination (Join-Path $work '0Harmony.dll')
# The downloaded official runtime may retain its zone marker. Enable loading
# only for this isolated harness; do not alter game files or their streams.
Set-Content -LiteralPath "$exe.config" -Encoding UTF8 -Value '<configuration><runtime><loadFromRemoteSources enabled="true" /></runtime></configuration>'
& $exe $repo $GameDir
if ($LASTEXITCODE -ne 0) { throw 'Friendly fire native Harmony discovery/transpiler check failed' }
