param([string]$GameDir='D:\SteamLibrary\steamapps\common\The Escapists 2')
$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $GameDir 'BepInEx\core\Mono.Cecil.dll')
$src=Join-Path $PSScriptRoot '..\src'
$menu=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $src 'TE2_ModMenu\bin\Release\TE2_ModMenu.dll'))
$kbm=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $src 'TE2_BetterKBM\bin\Release\TE2_BetterKBM.dll'))
$qol=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $src 'TE2_Qol\bin\Release\TE2_Qol.dll'))
$game=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GameDir 'TheEscapists2_Data\Managed\Assembly-CSharp.dll'))
try {
 foreach($name in @('MapNameControls','MapControls','HudItemActions','HudItemUse','InventoryDiscardInput','ProfileHotkeyPatches')){
  if($menu.MainModule.Types.Name -contains $name){throw "Business behavior still in ModMenu: $name"}
  if($kbm.MainModule.Types.Name -notcontains $name){throw "Business behavior missing from BetterKBM: $name"}
 }
 if($kbm.MainModule.AssemblyReferences.Name -contains 'TE2_Qol'){throw 'BetterKBM must not depend on QoL'}
 if($qol.MainModule.Types.Name -contains 'SelfMenuMovement'){throw 'Walking behavior still in QoL'}
 if($kbm.MainModule.Types.Name -notcontains 'SelfMenuMovement'){throw 'BetterKBM walking provider missing'}
 if(($qol.MainModule.Types | Where-Object Name -eq 'Plugin').Fields.Name -contains 'MapZoomStep'){throw 'Zoom step still in QoL'}
 if(($kbm.MainModule.Types | Where-Object Name -eq 'Plugin').Fields.Name -notcontains 'MapZoomStep'){throw 'Zoom step missing from BetterKBM'}
 $count=0
 foreach($assembly in @($menu,$kbm)){foreach($type in $assembly.MainModule.Types){foreach($method in $type.Methods){foreach($attr in $method.CustomAttributes | Where-Object {$_.AttributeType.Name -eq 'HarmonyPatch'}){
  if($attr.ConstructorArguments.Count -lt 2){continue}
  $owner=$attr.ConstructorArguments[0].Value;$name=$attr.ConstructorArguments[1].Value
  if($owner.Scope.Name -ne 'Assembly-CSharp'){continue}
  $native=$game.MainModule.Types | Where-Object FullName -eq $owner.FullName
  $matches=@($native.Methods | Where-Object Name -ceq $name)
  if($matches.Count -gt 1 -and $attr.ConstructorArguments.Count -ge 3){
   $signature=@($attr.ConstructorArguments[2].Value | ForEach-Object {$_.Value.FullName})
   $matches=@($matches | Where-Object {($_.Parameters.ParameterType.FullName -join ',') -eq ($signature -join ',')})
  }
  if($matches.Count -ne 1){throw "Missing/ambiguous native hook: $owner.$name"}
  $count++
 }}}}
 "PASS framework/business separation and $count native hook targets"
}finally{$menu.Dispose();$kbm.Dispose();$qol.Dispose();$game.Dispose()}
