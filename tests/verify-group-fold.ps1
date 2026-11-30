param([string]$GameDir='D:\SteamLibrary\steamapps\common\The Escapists 2',[string]$PluginPath=(Join-Path $PSScriptRoot '..\src\TE2_ModMenu\bin\Release\TE2_ModMenu.dll'))
$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $GameDir 'BepInEx\core\Mono.Cecil.dll')
$mod=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($PluginPath)
try{
 $page=$mod.MainModule.Types|Where-Object Name -eq 'ModMenuPage'
 $layout=$page.Methods|Where-Object Name -eq 'LayoutGroups'
 $calls=@($layout.Body.Instructions|Where-Object {$_.Operand -is [Mono.Cecil.MethodReference]}|ForEach-Object Operand)
 if(!($calls|Where-Object {$_.DeclaringType.Name -eq 'GameObject' -and $_.Name -eq 'SetActive'})){throw 'Fold must toggle existing editor rows'}
 if($calls|Where-Object {$_.Name -in @('BuildRows','Read','Reload','Defaults','SetNumber','Clear')}){throw 'Folding must not rebuild or reset pending setting values'}
 if(!($calls|Where-Object Name -eq 'WireNavigation')){throw 'Fold must refresh navigation to skip hidden rows'}
 if(!($page.Fields|Where-Object {$_.Name -eq 'CollapsedGroups' -and $_.IsStatic})){throw 'Fold state must survive reopening the settings page'}
 'PASS mod folding reuses pending editor rows, rebuilds visible navigation and retains session expansion state'
}finally{$mod.Dispose()}
