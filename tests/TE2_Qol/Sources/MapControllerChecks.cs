using Mono.Cecil;
using TE2_Qol;

internal static class MapControllerChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var tap=new TagGesture();check(tap.Step(true,true,false,0)==TagAction.None,"tag press starts the shared gesture");check(tap.Step(false,false,true,.1f)==TagAction.Toggle,"short controller/keyboard release toggles one tag");check(tap.Step(false,false,true,.1f)==TagAction.None,"slow input updates cannot repeat the same tag release");
        var hold=new TagGesture();hold.Step(true,true,false,0);check(hold.Step(false,true,false,1.01f)==TagAction.Clear,"holding the same native action clears all tags");check(hold.Step(false,true,false,1.5f)==TagAction.None&&hold.Step(false,false,true,2f)==TagAction.None,"held clear and subsequent release do not create another tag");
        var interrupted=new TagGesture();interrupted.Step(true,true,false,0);interrupted.Reset();check(interrupted.Step(false,false,true,.2f)==TagAction.None,"device/page transition cancels the old gesture");interrupted.Step(false,false,false,.3f);interrupted.Step(true,true,false,.4f);check(interrupted.Step(false,false,true,.5f)==TagAction.Toggle,"a fresh press works after switching devices and releasing");
        check(Math.Abs(MapZoomMath.Apply(4,1,8,1,.4f)-4.4f)<.001f&&MapZoomMath.Apply(7.9f,1,8,1,.4f)==8&&MapZoomMath.Apply(1.1f,1,8,-1,.4f)==1,"mouse wheel retains its configured step and native bounds");
        using var built=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/bin/Release/TE2_Qol.dll"));
        MethodDefinition Method(string type,string name)=>built.MainModule.Types.Single(t=>t.Name==type).Methods.Single(m=>m.Name==name);
        bool Calls(string type,string method,string called)=>Method(type,method).Body.Instructions.Any(i=>i.Operand is MethodReference r&&r.Name==called);
        check(Calls("MapCursor","Position","IsController")&&Calls("MapCursor","Position","TransformPoint")&&Calls("MapCursor","Position","WorldToScreenPoint"),"controller map target uses the real map centre and owning canvas projection");
        check(Calls("MapTagControls","Context","Available")&&Calls("MapTagControls","ToggleAtCursor","Position")&&Calls("MapTagControls","ToggleAtCursor","TileAtPointer"),"controller and mouse tagging share the existing tile projection and toggle path");
        check(Calls("MapNameControls","BeforeUpdate","Read")&&Calls("MapNameControls","BeforeUpdate","Position"),"single NPC name action consumes unified input at the active device cursor");
        check(!Calls("MapNameControls","BeforeUpdate","GetMouseButtonDown")&&!Calls("MapNameControls","BeforeUpdate","GetMouseButtonUp"),"middle click has no second hardcoded handler that could undo the logical action");
        check(!Calls("MapControls","BeforeUpdate","Step")&&Calls("MapControls","BeforeUpdate","Apply")&&Calls("MapControls","BeforeUpdate","GetActionInput"),"only mouse pulses use the wheel-step path without a joystick repeat gate");
        var native=Method("MapControls","NativeButton");var instructions=native.Body.Instructions;
        int controller=instructions.ToList().FindIndex(i=>i.Operand is MethodReference r&&r.Name=="IsController");
        int held=instructions.ToList().FindIndex(i=>i.Operand is MethodReference r&&r.Name=="GetButton");
        int except=instructions.ToList().FindIndex(i=>i.Operand is MethodReference r&&r.Name=="GetButtonExcept");
        check(controller>=0&&held>controller&&except>held&&instructions.Skip(held+1).Take(except-held-1).Any(i=>i.OpCode==Mono.Cecil.Cil.OpCodes.Ret),"active controller returns the original Rewired held-button result before desktop source filtering");
        check(except>0&&instructions[except-1].OpCode==Mono.Cecil.Cil.OpCodes.Ldc_I4_1,"native held zoom excludes only ControllerType.Mouse, preserving joystick and keyboard");
        check(!built.MainModule.Types.Any(t=>t.Name=="MapZoomRepeat"||t.Name=="MapZoomState"),"no stepped controller zoom state remains");
        check(!built.MainModule.Types.Where(t=>t.Name.StartsWith("Map")).SelectMany(t=>t.Methods).Where(m=>m.HasBody).SelectMany(m=>m.Body.Instructions).Any(i=>i.OpCode==Mono.Cecil.Cil.OpCodes.Stfld&&i.Operand is FieldReference f&&new[]{"m_mapZoomSpeed","m_MinMapZoom","m_MaxMapZoom"}.Contains(f.Name)),"map adaptations never change native zoom speed or scale bounds");
        using var schema=System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/TE2_Qol.modmenu.json")));var actions=schema.RootElement.GetProperty("actions").EnumerateArray().ToDictionary(a=>a.GetProperty("id").GetString());
        check(actions["ToggleNpcNames"].GetProperty("controllerDefault").GetString()=="gamepad:LeftShoulder"&&actions["ToggleLandmarks"].GetProperty("controllerDefault").GetString()=="gamepad:RightShoulder","NPC/landmark defaults use left/right shoulders");
        check(actions["ToggleFocusedNpcName"].GetProperty("default").GetString()=="Mouse2"&&actions["ToggleFocusedNpcName"].GetProperty("controllerDefault").GetString()=="gamepad:RightStickPress"&&actions["ToggleFocusedNpcName"].GetProperty("name").GetString()=="选定NPC名称显影","one existing selected-NPC action exposes middle-click/right-stick-click defaults and the requested name");
        var start=Method("Plugin","TE2_ModMenu.IModLifecycle.Start");check(start.Body.Instructions.Any(i=>i.Operand is MethodReference r&&r.DeclaringType.FullName=="TE2_ModMenu.InputApi"&&r.Name=="RegisterInputInheritance"),"map Tag inherits native keyboard/controller mappings through ModMenu");
        check(Calls("MultiTagInput","Tick","ToggleAtCursor")&&Calls("MultiTagInput","Tick","IsController"),"tag gestures track the owning device and route to the map cursor");
    }
}

// Only used by the production ButtonReleaseGate.Read adapter; these checks run
// the real Step implementation without loading Unity or real controller drivers.
namespace Rewired {public class Player {public bool GetButtonDown(string action)=>false;public bool GetButton(string action)=>false;public bool GetButtonUp(string action)=>false;}}
