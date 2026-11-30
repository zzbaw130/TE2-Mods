using TE2_BetterKBM;
using System;
using Rewired;
using TE2_ModMenu;
using System.Reflection;
using HarmonyLib;
using System.Collections.Generic;
using System.Reflection.Emit;
class Program
{
    static int checks;
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
    static int Main(){try{Run();return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
    static void Run()
    {
        AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs args){var file=System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(),"BepInEx/core/"+new AssemblyName(args.Name).Name+".dll");return System.IO.File.Exists(file)?Assembly.LoadFrom(file):null;};
        // Real shipped Rewired assembly, not a constructor stub. Reproduce the
        // failure condition even without starting Unity or loading a save.
        var rawMouse=new MouseMap();
        Check(rawMouse.controllerType==ControllerType.Keyboard,"Shipped MouseMap constructor leaves Keyboard enum value");
        foreach(var type in new[]{ControllerType.Mouse,ControllerType.Keyboard})
        {
            var map=NativeMapFactory.Create(type,4,1);
            Check(map.controllerType==type,"Explicit controller type before element creation");
            Check(type==ControllerType.Mouse?map is MouseMap:map is KeyboardMap,"AddMap dispatch and concrete CLR type agree");
            Check(map.categoryId==4&&map.layoutId==1,"Category and layout initialized");
            var clone=NativeMapFactory.Clone(map);
            Check(clone.controllerType==type&&clone.GetType()==map.GetType(),"Clone retains concrete type and dispatch type");
            Check(clone.id!=map.id&&clone.categoryId==map.categoryId&&clone.layoutId==map.layoutId,"Clone has separate identity and matching scope");
        }
        NonemptyMouse();PromptQueries();MapLegend();HarmonyRegistration();
        Console.WriteLine("PASS "+checks+" checks using shipped Rewired / Harmony and production map factory");
    }
    private static void NonemptyMouse()
    {
        var mouse=(MouseMap)NativeMapFactory.Create(ControllerType.Mouse,6,0);
        var axes=(ICollection<ActionElementMap>)typeof(ControllerMapWithAxes).GetField("axisMaps",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(mouse);
        var buttons=(ICollection<ActionElementMap>)typeof(ControllerMap).GetField("buttonMaps",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(mouse);
        var horizontal=new ActionElementMap(48,ControllerElementType.Axis,0,Pole.Positive,AxisRange.Full,true);
        axes.Add(horizontal);axes.Add(new ActionElementMap(49,ControllerElementType.Axis,1,Pole.Negative,AxisRange.Full));
        buttons.Add(new ActionElementMap(140,ControllerElementType.Button,3));
        Check(new MouseMap(mouse).axisMapCount==0,"Reproduce shipped copy constructor losing nonempty mouse axes");
        var copy=(MouseMap)NativeMapFactory.Clone(mouse);
        Check(copy.axisMapCount==2&&copy.buttonMapCount==1&&copy.GetElementMaps().Length==3,"Production clone preserves axes and buttons together");
        Check(copy.AxisMaps[0].actionId==48&&copy.AxisMaps[0].invert&&copy.AxisMaps[0].axisRange==AxisRange.Full,"Axis action, inversion and full range survive clone");
        Check(copy.AxisMaps[0].id!=horizontal.id&&!object.ReferenceEquals(copy.AxisMaps[0],horizontal),"Axis copies have independent identity");
        Check(copy.DeleteElementMap(copy.AxisMaps[0].id)&&copy.axisMapCount==1&&mouse.axisMapCount==2,"Unbinding cloned axis leaves original input data intact");
    }
    private static void PromptQueries()
    {
        var cache=typeof(Localization).GetField("m_LastTranslatedInput",BindingFlags.NonPublic|BindingFlags.Static);
        Check(cache!=null&&cache.FieldType==typeof(string),"Actual game prompt cache field can be invalidated after rebinding");
        var code=new List<CodeInstruction>();
        foreach(var controller in new[]{ControllerType.Mouse,ControllerType.Keyboard})foreach(string name in new[]{"ButtonMapsWithAction","AxisMapsWithAction"})
        {var method=typeof(Rewired.Player.ControllerHelper.MapHelper).GetMethod(name,new[]{typeof(ControllerType),typeof(string),typeof(bool)});Check(method!=null,"Real prompt mapping query exists");code.Add(new CodeInstruction(OpCodes.Ldc_I4,(int)controller));code.Add(new CodeInstruction(OpCodes.Ldstr,"ZoomIn"));code.Add(new CodeInstruction(OpCodes.Ldc_I4_0));code.Add(new CodeInstruction(OpCodes.Callvirt,method));}
        var patch=typeof(BindingPromptPatches).GetMethod("ActiveBindings",BindingFlags.NonPublic|BindingFlags.Static);
        var changed=new List<CodeInstruction>((IEnumerable<CodeInstruction>)patch.Invoke(null,new object[]{code}));
        for(int i=3;i<changed.Count;i+=4)Check(changed[i-1].opcode==OpCodes.Ldc_I4_1,"Unified prompt formatter queries enabled mappings only");
    }
    private static void MapLegend()
    {
        var target=typeof(MapTextPatches).GetMethod("Target",BindingFlags.Static|BindingFlags.NonPublic);
        var method=(MethodBase)target.Invoke(null,null);
        Check(method!=null&&method.Name=="Get"&&method.GetParameters().Length==4,"Map text hook resolves the exact native localization overload");
        string native="[IN=UI_Cancel] 后退 [IN=UI_CycleLeft] [IN=UI_CycleRight] 循环选择钥匙 [IN=UI_PrevPage] [IN=UI_NextPage] 放大/缩小 [IN=EmoteCategory1] [IN=EmoteCategory4] 变更楼层";
        string rewritten=MapTextPolicy.Rewrite("Text.Menu.Legend08_PC",native,true);
        Check(rewritten.Contains("[IN=CycleFilter2] [IN=CycleFilter1] 向左/右切换图例"),"Legend describes upward then downward filtering in the requested order");
        foreach(string action in new[]{"UI_Cancel","CycleFilter1","CycleFilter2","ZoomIn","ZoomOut","UpAFloor","DownAFloor"})Check(rewritten.Contains("[IN="+action+"]"),"PC legend uses actual native map action: "+action);
        Check(!rewritten.Contains("ToggleKey")&&rewritten.Contains("[KT=MapNpcNames]")&&rewritten.Contains("[KT=MapPlaceNames]"),"Footer replaces legend visibility hint with the two name shortcuts");
        var rendered=MapTextPolicy.CustomNames(rewritten,"Q","未绑定","FFA500FF");
        Check(rendered.Contains("[Q]</color> NPC名称显隐")&&rendered.Contains("[未绑定]</color> 地图名称显隐")&&!rendered.Contains("[KT="),"Custom shortcut markup uses actual remapped or unbound key labels");
        Check(!rewritten.Contains("MoveMap0")&&!rewritten.Contains("拖动"),"Dragging remains configurable without cluttering the footer");
        Check(WheelHintPolicy.Shared(2,"Mouse Wheel +",2,"Mouse Wheel -"),"Two poles on one mouse wheel share one footer hint");
        Check(!WheelHintPolicy.Shared(2,"Mouse Wheel +",3,"Mouse Wheel -"),"Different physical axes keep separate hints");
        Check(!WheelHintPolicy.Shared(1,"Mouse X",1,"Mouse X"),"Only wheel input is compacted");
        foreach(string stale in new[]{"UI_CycleLeft","UI_CycleRight","UI_PrevPage","UI_NextPage","EmoteCategory1","EmoteCategory4"})Check(!rewritten.Contains(stale),"PC legend does not read unrelated input action: "+stale);
        Check(!rewritten.Contains("PAGEUP")&&!rewritten.Contains("PAGEDOWN")&&!rewritten.Contains("[W]"),"Legend contains action references rather than literal keyboard keys");
        Check(MapTextPolicy.Rewrite("Text.Map.KeyTitle","钥匙",true)=="图例","Map key heading is translated as legend");
        Check(MapTextPolicy.Rewrite("Text.Menu.Legend08",native,true)==native,"Controller legend and icon actions stay native");
        Check(MapTextPolicy.Rewrite("Text.Menu.Legend02_PC",native,true)==native,"Other screens keep their own action references");
        Check(MapTextPolicy.Rewrite("Text.Menu.Legend08_PC",native,false).Contains("[IN=ZoomIn]"),"Other keyboard languages also resolve the correct map actions");
    }
    private static void HarmonyRegistration()
    {
        var harmony=new Harmony("te2.keyboard.actual-library-check");
        var field=typeof(PatchClassProcessor).GetField("containerAttributes",BindingFlags.Instance|BindingFlags.NonPublic);
        var skipped=harmony.CreateClassProcessor(typeof(UnannotatedPatch));
        Check(field.GetValue(skipped)==null,"Real Harmony silently skips unannotated classes with the default overload");
        // Do not initialize Harmony's Unity/Mono detour backend under desktop
        // .NET 10. Check the shipped API/default here; the plugin verifier also
        // requires an explicit true argument and nonempty registration results.
        var method=typeof(Harmony).GetMethod("CreateClassProcessor",new[]{typeof(Type),typeof(bool)});
        Check(method!=null&&method.GetParameters()[1].ParameterType==typeof(bool),"Actual Harmony exposes explicit unannotated-type support");
        Check(skipped.Patch()==null,"Skipped processor returns no patches without reporting an exception");
    }
    private static class Target{internal static int Value(){return 1;}}
    private static class UnannotatedPatch
    {
        [HarmonyPrefix,HarmonyPatch(typeof(Target),"Value")]
        private static bool Prefix(ref int __result){__result=2;return false;}
    }
}
namespace TE2_ModMenu
{
    internal static class BindingRuntime{internal static string Context(Rewired.Player player){return "地图";}}
    public enum KeyboardPage {Map}
    internal static class KeyboardApi{internal static string GetBindingLabel(string plugin,string action){return action;} internal static bool IsContext(Rewired.Player player,KeyboardPage page){return true;}}
}
