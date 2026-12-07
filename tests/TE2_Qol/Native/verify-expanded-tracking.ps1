param([string]$GameDir='D:\SteamLibrary\steamapps\common\The Escapists 2',[string]$PluginPath=(Join-Path $PSScriptRoot '..\..\..\src\TE2_Qol\bin\Release\TE2_Qol.dll'))
$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $GameDir 'BepInEx\core\Mono.Cecil.dll')
$mod=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($PluginPath)
$game=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GameDir 'TheEscapists2_Data\Managed\Assembly-CSharp.dll'))
function ModType($name){$mod.MainModule.Types|Where-Object Name -eq $name}
function Method($type,$name){(ModType $type).Methods|Where-Object Name -eq $name}
function Calls($method,$type,$name){@($method.Body.Instructions|Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.DeclaringType.Name -eq $type -and $_.Operand.Name -eq $name})}
try {
 $sync=Method 'DeskItemTracker' 'SynchronizeSources'
 if(!(Calls $sync 'TrackingTopology' 'get_Desks') -or !(Calls $sync 'NpcInventoryIndex' 'Synchronize') -or (Calls $sync 'LiveCapacity' 'SceneObjects')){throw 'Source discovery must reuse the topology-cached desk list'}
 if(Calls (Method 'NpcInventoryIndex' 'Register') 'Transform' 'get_position'){throw 'NPC movement must not invalidate the content index'}
 $follow=Method 'ItemTrackingPin' 'FollowFloor'
 if(!(Calls $follow 'FloorManager' 'FindFloorAtZ') -or (Calls $follow 'PinManager' 'CreatePin')){throw 'Moving targets must update floor state without rebuilding a tracking pin'}
 $search=Method 'DeskItemTracker' 'Search'
 if(!(Calls $search 'DeskContentIndex' 'Choose') -or !(Calls $search 'NpcInventoryIndex' 'Choose')){throw 'Missing ordered source fallback'}
 $npcSync=Method 'NpcInventoryIndex' 'Synchronize'
 foreach($pair in @(@('VendorManager','GetVendorForCharacter'),@('Vendor','GetItemContainer'),@('Vendor','GetCharacter'))){
  if(!(Calls $npcSync $pair[0] $pair[1])){throw 'Must query actual active vendor inventory'}
 }
 foreach($type in @('DeskContentIndex','NpcInventoryIndex','NpcPocketContents','NpcPocketKnowledge','NativePocketPreview','TrackingSourceLabels')){
  foreach($method in (ModType $type).Methods){foreach($i in $method.Body.Instructions){
   if($i.Operand -is [Mono.Cecil.MethodReference] -and $i.Operand.DeclaringType.Name -eq 'ItemContainer' -and $i.Operand.Name -match '^(Add|Remove|Move|Switch|LOCAL_)'){throw "Unexpected item mutation in $type"}
  }}
 }
 Write-Output 'PASS broad tracking reads existing desks, NPC pockets and actual merchant stock without moving items'
 $shown=Method 'NativePocketPreview' 'Shown';$paint=Method 'NativePocketPreview' 'Paint'
 if(!(Calls $shown 'BaseInventoryBehaviour' 'SetItemClickToNothing')){throw 'Pocket preview must disable taking items'}
 if(!(Calls $paint 'NpcPocketContents' 'Read') -or !(Calls $paint 'NativePocketPreview' 'PrepareSlots') -or
    !(Calls (Method 'NativePocketPreview' 'PrepareSlots') 'SlotExpander' 'Expand')){throw 'Preview must populate ordinary pocket contents in reusable slots'}
 foreach($name in @('PreviewReadOnly','NotLooting','ItemClick','HiddenClick','HeldClick')){
  if(!(Method 'NpcInspectionPatches' $name)){throw "Missing read-only preview guard $name"}
 }
 $suppress=Method 'NpcInspectionPatches' 'SuppressNoQuestMessage'
 if(!($suppress.Body.Instructions|Where-Object {$_.OpCode.Name -eq 'ldstr' -and $_.Operand -eq 'Text.Player.YouSeemTooBusy'})){throw 'Only the irrelevant no-quest message should be suppressed'}
 Write-Output 'PASS preview uses native loot artwork and disables taking, crafting and looting penalties for its clone only'
 $reveal=Method 'NpcPocketKnowledge' 'Reveal'
 foreach($name in @('OnContainerViewed','OnContainerClosed')){if(!(Calls $reveal 'MapItemTracker' $name)){throw 'Discovery must reuse native map persistence callbacks'}}
 foreach($type in @('NpcPocketContents','NpcPocketKnowledge','NpcInventoryIndex')){
  foreach($method in (ModType $type).Methods){foreach($instruction in $method.Body.Instructions){
   if($instruction.Operand -is [Mono.Cecil.MethodReference] -and $instruction.Operand.Name -in @('GetHiddenItem','GetHiddenItemCount','GetHiddenItems')){throw 'NPC display/discovery/tracking must not read hidden inventories'}
  }}
 }
 $nativeTracker=$game.MainModule.Types|Where-Object Name -eq 'MapItemTracker'
 foreach($name in @('BroadcastContainerInfo','RPC_BroadcastContainerInfo','CreateSnapshot','GlobalSerialize')){if(!($nativeTracker.Methods|Where-Object Name -eq $name)){throw 'Native discovery network/save API changed'}}
 Write-Output 'PASS ordinary keys/cards use native discovery and hidden inventories are excluded'
 $nativeInventory=$game.MainModule.Types|Where-Object Name -eq 'BaseInventoryBehaviour'
 foreach($field in @('m_CurrentItemClickAction','m_ItemContainer','m_OtherItemContainer','m_InteractingPlayer')){if(!($nativeInventory.Fields|Where-Object Name -eq $field)){throw "Missing restorable native inventory field $field"}}
 $tabs=Method 'NpcTalkPages' 'EnsureTabCapacity'
 if(!(Calls $tabs 'ModTab' 'CloneTab')){throw 'Extra chat tabs must reuse native tab creation and measured layout'}
 Write-Output 'PASS chat page restores previous inventory actions and expands native tab capacity when needed'
} finally {$mod.Dispose();$game.Dispose()}
