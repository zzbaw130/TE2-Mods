param(
    [string]$GameDir='D:\SteamLibrary\steamapps\common\The Escapists 2',
    [string]$PluginPath=(Join-Path $PSScriptRoot '..\src\TE2_Qol\bin\Release\TE2_Qol.dll')
)
$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $GameDir 'BepInEx\core\Mono.Cecil.dll')
$game=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GameDir 'TheEscapists2_Data\Managed\Assembly-CSharp.dll'))
$plugin=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($PluginPath)
function PluginType([string]$name){$plugin.MainModule.Types | Where-Object Name -eq $name}
function Calls($method,[string]$owner,[string]$name){@($method.Body.Instructions | Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.DeclaringType.Name -eq $owner -and $_.Operand.Name -eq $name})}
try {
    $count=0
    foreach($type in $plugin.MainModule.Types){foreach($method in $type.Methods){
        foreach($attribute in $method.CustomAttributes | Where-Object {$_.AttributeType.FullName -eq 'HarmonyLib.HarmonyPatch'}){
            if($attribute.ConstructorArguments.Count -lt 2){continue}
            if($attribute.ConstructorArguments[0].Value -isnot [Mono.Cecil.TypeReference]){throw 'Harmony string targets must not rely on Type.GetType resolving an unqualified game type'}
            $v=$attribute.ConstructorArguments[0].Value
            $targetName=if($v -is [Mono.Cecil.TypeReference]){$v.FullName}else{[string]$v}
            $name=$attribute.ConstructorArguments[1].Value
            $target=$game.MainModule.Types | Where-Object FullName -eq $targetName
            $matches=@($target.Methods | Where-Object Name -eq $name)
            if($attribute.ConstructorArguments.Count -ge 3){
                $signature=@($attribute.ConstructorArguments[2].Value|ForEach-Object {$_.Value.FullName})
                $matches=@($matches|Where-Object {
                    $candidate=$_;if($candidate.Parameters.Count -ne $signature.Count){return $false}
                    for($i=0;$i -lt $signature.Count;$i++){if($candidate.Parameters[$i].ParameterType.FullName -ne $signature[$i]){return $false}}
                    return $true
                })
            }
            if($matches.Count -ne 1){throw "Missing/ambiguous native hook $targetName.$name"}
            foreach($parameter in $method.Parameters){
                if($method.CustomAttributes | Where-Object {$_.AttributeType.Name -eq 'HarmonyTranspiler'}){continue}
                if(!$parameter.Name.StartsWith('__') -and !($matches[0].Parameters | Where-Object Name -ceq $parameter.Name)){
                    throw "Invalid original-argument binding $($method.Name): $($parameter.Name)"
                }
            }
            $count++
        }
    }}
    Write-Output "PASS all $count native Harmony targets and named parameters resolve"
    $hooks=PluginType 'MultiplayerPatches'
    foreach($pair in @(@('SendInventory','CanSendItems'),@('ReceiveInventory','CanReceiveItems'),@('LoadInventory','RestorePayload'))){
        $method=$hooks.Methods | Where-Object Name -eq $pair[0]
        if((Calls $method 'MultiplayerSession' $pair[1]).Count -ne 1){throw "Missing lifecycle integration $($pair[0])"}
    }
    foreach($pair in @(@('SendingRpcPatches','Sending','AttachRpc','OpRaiseEvent'),@('ReceivingRpcPatches','Receiving','ReceiveRpc','ExecuteRpc'))){
        $type=PluginType $pair[0]
        $method=$type.Methods|Where-Object Name -eq $pair[1]
        if((Calls $method 'MultiplayerSession' $pair[2]).Count -ne 1){throw 'Missing packet extension hook'}
        $resolver=$type.Methods|Where-Object Name -eq 'TargetMethod'
        if(!($resolver.Body.Instructions|Where-Object {$_.OpCode.Name -eq 'ldstr' -and $_.Operand -ceq $pair[3]})){throw 'Missing explicit native method resolver'}
        if(!(Calls $resolver 'Assembly' 'GetType')){throw 'NetworkingPeer must resolve from the known game assembly'}
    }
    $backup=$hooks.Methods|Where-Object Name -eq 'LoadInventory'
    if(!(Calls $backup 'InventorySnapshotBackup' 'Capture')){throw 'Missing pre-load item snapshot backup'}
    Write-Output 'PASS native packet, acknowledgement, snapshot backup and restore hooks call the actual session implementation'
    $peer=$game.MainModule.Types | Where-Object Name -eq 'NetworkingPeer'
    $execute=$peer.Methods | Where-Object Name -eq 'ExecuteRpc'
    $enumerators=@($execute.Body.Instructions | Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.DeclaringType.FullName -eq 'ExitGames.Client.Photon.Hashtable' -and $_.Operand.Name -in @('GetEnumerator','get_Count')})
    if($enumerators.Count){throw 'Native RPC reader now depends on all envelope fields'}
    $session=PluginType 'MultiplayerSession'
    if(($session.Fields | Where-Object Name -eq 'RpcKey').Constant -ne 240){throw 'Unexpected envelope field'}
    Write-Output 'PASS native RPC reader uses named fields and ignores the extension envelope'
    $restore=$hooks.Methods | Where-Object Name -eq 'AfterItems'
    if(!($restore.CustomAttributes | Where-Object {$_.AttributeType.Name -eq 'HarmonyFinalizer'}) -or (Calls $restore 'ContainerCapacity' 'EndRestore').Count -ne 1){throw 'Missing exception-safe restore cleanup'}
    $container=PluginType 'ContainerCapacity'
    $add=$container.Methods | Where-Object Name -eq 'BeforeAdd'
    if((Calls $add 'ContainerCapacity' 'IsPlayerBackpack').Count -eq 0 -or (Calls $add 'ContainerCapacity' 'IsPlayerDesk').Count -eq 0){throw 'Restore expansion must exclude NPCs'}
    Write-Output 'PASS restore overflow handling is limited to player containers and always closes its scope'
    $replicated=PluginType 'ReplicatedInventoryPatches'
    $prefixes=@($replicated.Methods | Where-Object {$_.CustomAttributes | Where-Object {$_.AttributeType.Name -eq 'HarmonyPrefix'}})
    $finalizers=@($replicated.Methods | Where-Object {$_.CustomAttributes | Where-Object {$_.AttributeType.Name -eq 'HarmonyFinalizer'}})
    if($prefixes.Count -ne 5 -or $finalizers.Count -ne 5){throw 'Replicated inventory callbacks need five separately paired finalizers'}
    foreach($m in $replicated.Methods){
        if(@($m.CustomAttributes | Where-Object {$_.AttributeType.Name -eq 'HarmonyPatch'}).Count -gt 1){throw 'Harmony attributes merge; use separate methods for distinct targets'}
    }
    Write-Output 'PASS accepted transfer, bulk, equipped-item and gift callbacks have separate exception-safe replay scopes'
    $timing=PluginType 'InteractionTimingPatches'
    foreach($name in @('PlayerMovement','BeforePotatoSuccess','DeskSeconds')){
        $method=$timing.Methods | Where-Object Name -eq $name
        if((Calls $method 'MultiplayerSession' 'get_Settings').Count -ne 1){throw "Gameplay parameter still reads local config: $name"}
    }
    Write-Output 'PASS all three gameplay modifiers read host-authoritative effective settings'
    $layout=PluginType 'DeskLayout'
    $visibility=$layout.Methods|Where-Object Name -eq 'CanViewHidden'
    if(!(Calls $visibility 'ContainerCapacity' 'IsPlayerDesk') -or !(Calls $visibility 'PlayerDeskPolicy' 'HiddenVisible')){throw 'Sharing must be limited to player desks'}
    if(!(Calls ($timing.Methods|Where-Object Name -eq 'DeskSeconds') 'PlayerDeskPolicy' 'Instant')){throw 'Shared player desks must bypass search duration'}
    $shown=(PluginType 'DeskTabs').Methods|Where-Object Name -eq 'Shown'
    if(!(Calls $shown 'DeskLayout' 'CanViewHidden') -or !(Calls $shown 'DeskMenu' 'PopulateHiddenCompartementWithItemContainer')){throw 'Shared visitors must receive native hidden inventory links'}
    Write-Output 'PASS host sharing controls native hidden inventory links and instant opening only for player desks'
    $index=PluginType 'DeskContentIndex'
    if((Calls ($index.Methods | Where-Object Name -eq 'Synchronize') 'DeskInteraction' 'GetPlayerDesks').Count){throw 'Tracking must not enumerate teammate desks'}
    foreach($name in @('Register','RefreshDirty','Eligible')){
        $method=$index.Methods | Where-Object Name -eq $name
        if(!($method.Body.Instructions | Where-Object {$_.OpCode.Name -eq 'isinst' -and $_.Operand.Name -eq 'Player'})){throw "Missing teammate exclusion in $name"}
    }
    Write-Output 'PASS teammate ordinary and hidden storage is excluded throughout tracking'
    $ownership=$game.MainModule.Types | Where-Object Name -eq 'DeskInteraction'
    if((Calls ($ownership.Methods | Where-Object Name -eq 'SetOwner') 'ItemContainer' 'SetCharacterOwner').Count -ne 1){throw 'Player desk ownership initialization changed'}
    $manager=$game.MainModule.Types | Where-Object Name -eq 'ItemManager'
    if((Calls ($manager.Methods | Where-Object Name -eq 'DeserializeSave') 'ItemManager' 'DeserializeItems').Count -ne 1){throw 'Native saved items bypass the restore scope'}
    if((Calls ($manager.Methods | Where-Object Name -eq 'RPC_RequestStateResponce_Yes') 'ItemManager' 'DeserializeItems').Count -ne 1){throw 'Late join bypasses the restore scope'}
    Write-Output 'PASS both save loading and late-join inventory pass through the guarded native restore path'
} finally {$game.Dispose();$plugin.Dispose()}
