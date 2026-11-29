param([string]$GameDir='D:\SteamLibrary\steamapps\common\The Escapists 2',[string]$PluginPath=(Join-Path $PSScriptRoot '..\src\te2_KeyboardTweak\bin\Release\te2_KeyboardTweak.dll'))
$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $GameDir 'BepInEx\core\Mono.Cecil.dll')
$game=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GameDir 'TheEscapists2_Data\Managed\Assembly-CSharp.dll'))
$plugin=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($PluginPath)
try {
    $map=$game.MainModule.Types | Where-Object Name -eq 'MainMap'
    $update=$map.Methods | Where-Object Name -eq 'Update'
    $reads=@($update.Body.Instructions | Where-Object {$_.OpCode.Name -eq 'ldfld' -and $_.Operand.Name -eq 'm_mapZoomSpeed'})
    if($reads.Count -ne 2){throw 'Native zoom transpiler requires exactly two speed reads'}
    foreach($read in $reads){
        if($read.Previous.OpCode.Name -ne 'ldarg.0'){throw 'Unexpected stack source for zoom speed read'}
    }
    Write-Output 'PASS native map zoom has two compatible speed reads'
    $count=0
    foreach($type in $plugin.MainModule.Types){
        foreach($method in $type.Methods){
            foreach($attribute in $method.CustomAttributes | Where-Object {$_.AttributeType.FullName -eq 'HarmonyLib.HarmonyPatch'}){
                if($attribute.ConstructorArguments.Count -ne 2){continue}
                $targetValue=$attribute.ConstructorArguments[0].Value
                $targetName=if($targetValue -is [Mono.Cecil.TypeReference]){$targetValue.FullName}else{[string]$targetValue}
                $methodName=$attribute.ConstructorArguments[1].Value
                $target=$game.MainModule.Types | Where-Object FullName -eq $targetName
                $matches=@($target.Methods | Where-Object Name -eq $methodName)
                if($matches.Count -ne 1){throw "Ambiguous/missing patch target: $targetName.$methodName"}
                $count++
            }
        }
    }
    Write-Output "PASS all $count Harmony target methods resolve uniquely"
    $controls=$plugin.MainModule.Types | Where-Object Name -eq 'MapControls'
    $helper=$controls.Methods | Where-Object Name -eq 'NativeZoomSpeed'
    if(!$helper.IsStatic -or $helper.ReturnType.FullName -ne 'System.Single' -or $helper.Parameters.Count -ne 1 -or $helper.Parameters[0].ParameterType.FullName -ne 'MainMap'){throw 'Replacement zoom reader has incompatible signature'}
    Write-Output 'PASS map zoom replacement preserves the native evaluation stack'
    $version=($plugin.MainModule.Types | Where-Object Name -eq 'Plugin').CustomAttributes | Where-Object {$_.AttributeType.Name -eq 'BepInPlugin'}
    Write-Output ('Plugin version: '+$version.ConstructorArguments[2].Value)
} finally {$game.Dispose();$plugin.Dispose()}
