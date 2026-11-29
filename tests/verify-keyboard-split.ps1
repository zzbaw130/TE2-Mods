param([string]$GameDir='D:\SteamLibrary\steamapps\common\The Escapists 2',[string]$KeyboardPath=(Join-Path $PSScriptRoot '..\src\te2_KeyboardTweak\bin\Release\te2_KeyboardTweak.dll'),[string]$QoLPath=(Join-Path $PSScriptRoot '..\src\TE2_Qol\bin\Release\TE2_Qol.dll'))
$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $GameDir 'BepInEx\core\Mono.Cecil.dll')
$keyboard=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($KeyboardPath)
$qol=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($QoLPath)
$game=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GameDir 'TheEscapists2_Data\Managed\Assembly-CSharp.dll'))
function Calls($method,[string]$owner,[string]$name){@($method.Body.Instructions|Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.DeclaringType.Name -eq $owner -and $_.Operand.Name -eq $name})}
try {
 $count=0
 foreach($type in $keyboard.MainModule.Types){foreach($method in $type.Methods){foreach($attribute in $method.CustomAttributes|Where-Object {$_.AttributeType.Name -eq 'HarmonyPatch'}){
  if($attribute.ConstructorArguments.Count -lt 2){continue}
  $owner=$attribute.ConstructorArguments[0].Value;$name=$attribute.ConstructorArguments[1].Value
  $native=$game.MainModule.Types|Where-Object FullName -eq $owner.FullName
  $matches=@($native.Methods|Where-Object Name -ceq $name)
  if($matches.Count -ne 1){throw "Missing/ambiguous keyboard hook $owner.$name"}
  if(!($method.CustomAttributes|Where-Object {$_.AttributeType.Name -eq 'HarmonyTranspiler'})){foreach($parameter in $method.Parameters){if($parameter.Name.StartsWith('__')){continue};if($parameter.Name -notin @($matches[0].Parameters.Name)){throw "Unknown hook parameter $($type.Name).$($method.Name): $($parameter.Name)"}}}
  $count++
 }}}
 "PASS $count keyboard hooks resolve against shipped game methods and parameter names"
 if($keyboard.MainModule.AssemblyReferences.Name -contains 'TE2_Qol'){throw 'KeyboardTweak must run independently of QoL'}
 $qtypes=@($qol.MainModule.Types.Name)
 foreach($name in @('SelfMenuMovementPatches','MenuMovementSavePatches','HudActionPatches','ExpandedControlsPatches','HudItemActions','HudItemUse','MenuControlPolicy','MapNameState','MapNameControls','MapNamePatches','MapControls','MapControlPatches','MapZoomMath')){if($qtypes -contains $name){throw "Input implementation still in QoL: $name"}}
 foreach($name in @('ItemTrackingPatches','ItemTooltipPatches','HudVisibilityPatches','DeskLeftClick','DeskLeftClickPatches')){if($qtypes -notcontains $name){throw "QoL convenience missing: $name"}}
 foreach($name in @('HudVisibilityPatches','DeskInteraction','DeskClickRoute')){if($keyboard.MainModule.Types.Name -contains $name){throw "QoL interface behavior still in keyboard: $name"}}
 foreach($field in @('AlwaysHud','LeftClickOptimization')){if(($keyboard.MainModule.Types|Where-Object Name -eq 'Plugin').Fields.Name -contains $field){throw "UI configuration still in KeyboardTweak: $field"}}
 if($keyboard.MainModule.Types.Name -notcontains 'MapNameControls'){throw 'Map names must be implemented in independent keyboard mod'}
 $focus=($keyboard.MainModule.Types|Where-Object Name -eq 'KeyboardFocusPatches').Methods|Where-Object Name -eq 'BoundInput'
 if(!(Calls $focus 'Player' 'GetCurrentInputSources')){throw 'Keyboard focus must use active mapped UI actions, not raw keys alone'}
 if(($qol.MainModule.Types|Where-Object Name -eq 'Plugin').Fields.Name -contains 'MapZoomStep'){throw 'Wheel configuration must not remain in QoL'}
 if(($keyboard.MainModule.Types|Where-Object Name -eq 'Plugin').Fields.Name -notcontains 'MapZoomStep'){throw 'Wheel configuration must belong to keyboard mod'}
 $wheel=($keyboard.MainModule.Types|Where-Object Name -eq 'MapControls').Methods|Where-Object Name -eq 'BeforeUpdate'
 if(!(Calls $wheel 'MapZoomMath' 'Apply')){throw 'Wheel logic must move with its configuration'}
 'PASS independent keyboard map input and mapped UI focus; QoL retains tooltip/tracking'
 $awake=($keyboard.MainModule.Types|Where-Object Name -eq 'Plugin').Methods|Where-Object Name -eq 'Awake'
 $registered=@($awake.Body.Instructions|Where-Object OpCode -Match 'ldtoken'|ForEach-Object {$_.Operand.FullName})
 foreach($type in $keyboard.MainModule.Types){if(($type.CustomAttributes|Where-Object {$_.AttributeType.Name -eq 'HarmonyPatch'}) -or ($type.Methods.CustomAttributes|Where-Object {$_.AttributeType.Name -eq 'HarmonyPatch'})){if($registered -notcontains $type.FullName){throw "Unregistered input patch class: $($type.Name)"}}}
 $processors=Calls $awake 'Harmony' 'CreateClassProcessor'
 if($processors.Count -ne 1 -or $processors[0].Operand.Parameters.Count -ne 2 -or $processors[0].Previous.OpCode.Name -ne 'ldc.i4.1'){throw 'Harmony must explicitly allow classes with only method-level patch annotations'}
 if(!($awake.Body.Instructions|Where-Object {$_.OpCode.Name -eq 'ldstr' -and $_.Operand -like 'No keyboard patches registered*'})){throw 'Startup must reject silently skipped patch classes'}
 foreach($type in $keyboard.MainModule.Types){foreach($method in $type.Methods){foreach($attr in $method.CustomAttributes|Where-Object {$_.AttributeType.Name -eq 'HarmonyPatch'}){if($attr.ConstructorArguments.Count -gt 1 -and ($attr.ConstructorArguments[0].Value.Name -eq 'T17TabPanel' -and $attr.ConstructorArguments[1].Value -eq 'Update' -or $attr.ConstructorArguments[1].Value -eq 'SendMoveEventToSelectedObject')){throw 'No hardcoded tab/navigation veto is allowed'}}}}
 'PASS all keyboard patch classes registered; no manual Tab or directional navigation veto'
 $runtime=$keyboard.MainModule.Types|Where-Object Name -eq 'BindingRuntime'
 if(!(Calls ($runtime.Methods|Where-Object Name -eq 'Refresh') 'ControllerMap' 'CreateElementMap') -and !(Calls ($runtime.Methods|Where-Object Name -eq 'Add') 'ControllerMap' 'CreateElementMap')){throw 'Bindings must be implemented in native controller maps'}
 $store=$keyboard.MainModule.Types|Where-Object Name -eq 'NativeDataStorePatches'
 if(!(Calls ($store.Methods|Where-Object Name -eq 'Before') 'BindingRuntime' 'Suspend') -or !(Calls ($store.Methods|Where-Object Name -eq 'After') 'BindingRuntime' 'Resume')){throw 'Native load/save must be protected from temporary maps'}
 $use=($keyboard.MainModule.Types|Where-Object Name -eq 'HudItemUse').Methods|Where-Object Name -eq 'TryUse'
 foreach($call in @(@('Item','CanUse'),@('Item','Use'),@('Item','GetOwner'),@('Item','SetOwner'),@('ItemData','IsConsumable'))){if(!(Calls $use $call[0] $call[1])){throw "Missing native consumable gate $call"}}
 if($use.Body.ExceptionHandlers.HandlerType -notcontains 'Finally'){throw 'Native item owner must be restored on error'}
 $tick=($keyboard.MainModule.Types|Where-Object Name -eq 'HudItemActions').Methods|Where-Object Name -eq 'Tick'
 if((Calls $tick 'HudItemActions' 'ShowProgress').Count -ne 2){throw 'Drop feedback must start on mouse-down'}
 'PASS native mapping storage, native item ownership and immediate hold-drop feedback'
}finally{$keyboard.Dispose();$qol.Dispose();$game.Dispose()}
