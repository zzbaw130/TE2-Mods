param([string]$GameDir='D:\SteamLibrary\steamapps\common\The Escapists 2',[string]$PluginPath=(Join-Path $PSScriptRoot '..\src\TE2_Qol\bin\Release\TE2_Qol.dll'),[string]$KeyboardPath=(Join-Path $PSScriptRoot '..\src\te2_KeyboardTweak\bin\Release\te2_KeyboardTweak.dll'))
& (Join-Path $PSScriptRoot 'verify-keyboard-split.ps1') -GameDir $GameDir -QoLPath $PluginPath -KeyboardPath $KeyboardPath
