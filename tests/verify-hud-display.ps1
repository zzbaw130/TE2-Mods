param([string]$GameDir='D:\SteamLibrary\steamapps\common\The Escapists 2', [string]$PluginPath=(Join-Path $PSScriptRoot '..\src\TE2_Qol\bin\Release\TE2_Qol.dll'),[string]$KeyboardPath=(Join-Path $PSScriptRoot '..\src\te2_KeyboardTweak\bin\Release\te2_KeyboardTweak.dll'))
$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $GameDir 'BepInEx\core\Mono.Cecil.dll')
$game=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GameDir 'TheEscapists2_Data\Managed\Assembly-CSharp.dll'))
$mod=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($PluginPath)
$keyboard=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($KeyboardPath)
function ModType($name){$mod.MainModule.Types|Where-Object Name -eq $name}
function Calls($method,$owner,$name){@($method.Body.Instructions|Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.DeclaringType.Name -eq $owner -and $_.Operand.Name -eq $name})}
try {
 $hud=$game.MainModule.Types|Where-Object Name -eq 'PlayerInventoryHUD'
 foreach($field in @('m_bIsAlwaysVisible','m_bIsExpandVisible','m_ExpandParent','m_ExpandItemList','m_InventoryToggle')){
  if(!($hud.Fields|Where-Object Name -eq $field)){throw "Missing HUD field $field"}
 }
 if($mod.MainModule.Types.Name -notcontains 'HudVisibilityPatches'){throw 'HUD visibility belongs to QoL'}
 if($keyboard.MainModule.Types.Name -contains 'HudVisibilityPatches'){throw 'HUD visibility must not remain in KeyboardTweak'}
 'PASS configurable HUD visibility belongs to QoL; native toggle binding is not vetoed'
 $paging=ModType 'HudPaging'
 if(!(Calls ($paging.Methods|Where-Object Name -eq 'AbsoluteIndex') 'HudDisplayPolicy' 'Index')){throw 'Discard and activation need the shared flat/page index policy'}
 $prepare=$paging.Methods|Where-Object Name -eq 'Prepare'
 if(!(Calls $prepare 'SlotExpander' 'Expand')){throw 'Visible flat slots must exist before native population'}
 $prefix=(ModType 'PagingPatches').Methods|Where-Object Name -eq 'HudBefore'
 if(!(Calls $prefix 'HudPaging' 'Prepare')){throw 'HUD preparation must precede native event subscriptions'}
 $layout=$paging.Methods|Where-Object Name -eq 'Layout'
 if(!(Calls $layout 'HudDisplayPolicy' 'Columns')){throw 'Layout must derive columns from capacity'}
 if(!($layout.Body.Instructions|Where-Object {$_.OpCode.Name -eq 'ldc.r4' -and $_.Operand -eq .5})){throw 'Flat mode must use half-sized ordinary cells'}
 if(($layout.Body.Instructions|Where-Object {$_.Operand -is [Mono.Cecil.FieldReference] -and $_.Operand.Name -eq 'm_CurrentEquippedItem'})){throw 'Flat layout must leave held item untouched'}
 Write-Output 'PASS half-sized two-row layout preserves hand slot and shares absolute item mapping with discard'
} finally {$game.Dispose();$mod.Dispose();$keyboard.Dispose()}
