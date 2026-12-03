param([string]$GameDir='D:\SteamLibrary\steamapps\common\The Escapists 2',[string]$PluginPath=(Join-Path $PSScriptRoot '..\..\..\src\TE2_Qol\bin\Release\TE2_Qol.dll'))
$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $GameDir 'BepInEx\core\Mono.Cecil.dll')
$mod=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($PluginPath)
function M([string]$type,[string]$method){($mod.MainModule.Types|Where-Object Name -eq $type).Methods|Where-Object Name -eq $method}
function Calls($method,[string]$type,[string]$name){@($method.Body.Instructions|Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.DeclaringType.Name -eq $type -and $_.Operand.Name -eq $name})}
try{
 if((Calls (M 'NpcInspectionPatches' 'InspectingCharacter') 'NpcTalkPages' 'Prepare').Count -ne 1){throw 'Normal information/gift interaction must append pocket'}
 if((Calls (M 'NpcInspectionPatches' 'StartingTalk') 'NpcTalkPages' 'Prepare').Count -ne 1){throw 'Quest conversation must append pocket'}
 if((Calls (M 'NpcTalkPages' 'Build') 'NpcPagePolicy' 'Compose').Count -ne 1){throw 'Native conversation pages must be composed without replacement'}
 'PASS normal NPC interaction and quest conversation retain native tabs and append pocket'
 if((Calls (M 'NpcInspectionPatches' 'AllowInspection') 'VendorManager' 'IsVendor').Count -eq 0){throw 'Fallback talk must defer to native merchant interaction'}
 if((Calls (M 'NpcTalkPages' 'Build') 'NpcPagePolicy' 'DefaultIndex').Count -eq 0){throw 'Ordinary NPC pocket default must preserve native quest and shop defaults'}
 'PASS merchants keep native trade priority and ordinary NPCs default to pocket'
 if((Calls (M 'NativePocketPreview' 'Shown') 'NpcTalkPages' 'MatchTabFrame').Count -ne 1){throw 'Pocket page must match its actual tab position'}
 if((Calls (M 'NpcTalkPages' 'RememberSplitters') 'Image' 'get_sprite').Count -eq 0 -or (Calls (M 'NpcTalkPages' 'MatchTabFrame') 'Image' 'set_sprite').Count -eq 0){throw 'Pocket selected border must reuse native page sprites'}
 'PASS pocket selection uses the native border sprite for its actual tab position'
 $reveal=M 'NpcPocketKnowledge' 'Reveal'
 foreach($name in @('OnContainerViewed','OnContainerClosed')){if((Calls $reveal 'MapItemTracker' $name).Count -ne 1){throw 'Must reuse native discovery callbacks'}}
 foreach($method in (($mod.MainModule.Types|Where-Object Name -eq 'NpcPocketKnowledge').Methods)){
  foreach($call in $method.Body.Instructions|Where-Object {$_.Operand -is [Mono.Cecil.MethodReference]}){
   if($call.Operand.DeclaringType.Name -in @('PinManager','MainMap','MiniMap') -or $call.Operand.Name -eq 'CreatePin'){throw 'NPC discovery must not draw its own map pins'}
  }
 }
 'PASS chatting reuses native discovery, with no custom map rendering in NPC knowledge'
}finally{$mod.Dispose()}
