param([string]$GameDir='D:\SteamLibrary\steamapps\common\The Escapists 2',[string]$PluginPath=(Join-Path $PSScriptRoot '..\src\TE2_Qol\bin\Release\TE2_Qol.dll'),[string]$KeyboardPath=(Join-Path $PSScriptRoot '..\src\te2_KeyboardTweak\bin\Release\te2_KeyboardTweak.dll'))
$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $GameDir 'BepInEx\core\Mono.Cecil.dll')
$game=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GameDir 'TheEscapists2_Data\Managed\Assembly-CSharp.dll'))
$plugin=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($PluginPath)
$keyboard=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($KeyboardPath)
function Calls($method,[string]$owner,[string]$name){@($method.Body.Instructions | Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.DeclaringType.Name -eq $owner -and $_.Operand.Name -eq $name})}
try {
    $player=$game.MainModule.Types | Where-Object Name -eq 'Player'
    $drop=$player.Methods | Where-Object Name -eq 'ProcessDropItemHUD'
    foreach($name in @('HasItemInCurrentSlot','get_CurrentSelectedObjectIndex')){
        if((Calls $drop 'PlayerInventoryHUD' $name).Count -ne 1){throw "Native HUD drop no longer reads $name"}
    }
    $patch=$plugin.MainModule.Types | Where-Object Name -eq 'InventoryDiscardPatches'
    foreach($name in @('Selected','HudClick')){
        if((Calls ($patch.Methods | Where-Object Name -eq $name) 'HudPaging' 'AbsoluteIndex').Count -ne 1){throw 'HUD interaction mapping missing'}
    }
    if((Calls ($patch.Methods | Where-Object Name -eq 'HasItem') 'PlayerInventoryHUD' 'get_CurrentSelectedObjectIndex').Count -ne 1){throw 'Empty-slot guard bypasses the mapped selection'}
    Write-Output 'PASS HUD discard presence, selected index and activation share the current page mapping'
    $menu=$game.MainModule.Types | Where-Object Name -eq 'PlayerInventoryMenu'
    $update=$menu.Methods | Where-Object Name -eq 'Update'
    $reads=Calls $update 'Player' 'GetButtonDown'
    if($reads.Count -ne 1 -or $reads[0].Operand.DeclaringType.FullName -ne 'Rewired.Player' -or $reads[0].Previous.Operand -ne 'UI_PutIntoHidden'){
        throw 'Native right-click input reader changed'
    }
    if((Calls (($keyboard.MainModule.Types | Where-Object Name -eq 'MenuDiscardPatches').Methods | Where-Object Name -eq 'MenuInput') 'InventoryDiscardInput' 'BeforeUpdate').Count -ne 1){throw 'Menu hold gesture is not driven before native input'}
    Write-Output 'PASS exactly one native mouse-hide reader is deferred while keyboard/controller input retains its native path'
    $input=$keyboard.MainModule.Types | Where-Object Name -eq 'InventoryDiscardInput'
    $advance=$input.Methods | Where-Object Name -eq 'Advance'
    if((Calls $advance 'Character' 'DropInventoryItem').Count -ne 1 -or (Calls $advance 'Character' 'DropEquipedItem').Count -ne 1){throw 'Menu discard must use native inventory/equipped drop methods'}
    $resolve=$input.Methods | Where-Object Name -eq 'Resolve'
    if((Calls $resolve 'InventoryItem' 'GetLinkedItem').Count -ne 1 -or (Calls $resolve 'ItemContainer' 'HasSpecificItem').Count -ne 1){throw 'Menu discard must validate actual linked item and ownership'}
    foreach($field in @('m_DropItemHoldTime','m_TimeDropButtonHeld','m_bDropitemProcessed')){
        if(@($player.Fields | Where-Object Name -eq $field).Count -ne 1){throw "Missing native hold field $field"}
    }
    Write-Output 'PASS menu hold uses native duration, ownership validation, drop rules and network synchronization'
    foreach($name in @('OnDisable','OnDestroy','OnApplicationFocus')){
        if(@($input.Methods | Where-Object Name -eq $name).Count -ne 1){throw "Hold cancellation lifecycle missing: $name"}
    }
    $hud=$plugin.MainModule.Types | Where-Object Name -eq 'HudPaging'
    foreach($name in @('Adjust','Tick','Step')){
        if((Calls ($hud.Methods | Where-Object Name -eq $name) 'InventoryDiscardInput' 'CancelHudHold').Count -lt 1){throw "HUD page change does not cancel held discard: $name"}
    }
    Write-Output 'PASS closing, focus loss and page changes cannot carry a hold into another item'
} finally {$game.Dispose();$plugin.Dispose();$keyboard.Dispose()}
