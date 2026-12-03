param([string]$GameDir='D:\SteamLibrary\steamapps\common\The Escapists 2',[string]$PluginPath=(Join-Path $PSScriptRoot '..\..\..\src\TE2_Qol\bin\Release\TE2_Qol.dll'))
$ErrorActionPreference='Stop';Add-Type -Path (Join-Path $GameDir 'BepInEx\core\Mono.Cecil.dll')
$mod=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($PluginPath)
function M($type,$name){($mod.MainModule.Types|Where-Object Name -eq $type).Methods|Where-Object Name -eq $name}
function Calls($m,$type,$name){@($m.Body.Instructions|Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.DeclaringType.Name -eq $type -and $_.Operand.Name -eq $name})}
try{
 if((Calls (M 'ItemTooltipDetails' 'Position') 'ItemTooltipPlacement' 'FromCraftIngredient').Count -eq 0){throw 'Craft material placement must use selected ingredient bounds'}
 if((Calls (M 'DeskLayout' 'Apply') 'InventoryPaging' 'TryGrid').Count -eq 0 -or (Calls (M 'DeskLayout' 'Apply') 'DeskPageLayout' 'AlignCombined').Count -eq 0){throw 'Combined desk must derive alignment from actual backpack geometry'}
 'PASS craft ingredient tooltips and combined desks use source UI bounds'
}finally{$mod.Dispose()}
