using Mono.Cecil;
using TE2_Qol;

internal static class MapControllerChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var tap=new TagGesture();check(tap.Step(true,true,false,0)==TagAction.None,"tag press starts the shared gesture");check(tap.Step(false,false,true,.1f)==TagAction.Toggle,"short controller/keyboard release toggles one tag");check(tap.Step(false,false,true,.1f)==TagAction.None,"slow input updates cannot repeat the same tag release");
        var hold=new TagGesture();hold.Step(true,true,false,0);check(hold.Step(false,true,false,1.01f)==TagAction.Clear,"holding the same native action clears all tags");check(hold.Step(false,true,false,1.5f)==TagAction.None&&hold.Step(false,false,true,2f)==TagAction.None,"held clear and subsequent release do not create another tag");
        var interrupted=new TagGesture();interrupted.Step(true,true,false,0);interrupted.Reset();check(interrupted.Step(false,false,true,.2f)==TagAction.None,"device/page transition cancels the old gesture");interrupted.Step(false,false,false,.3f);interrupted.Step(true,true,false,.4f);check(interrupted.Step(false,false,true,.5f)==TagAction.Toggle,"a fresh press works after switching devices and releasing");
        using var built=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/bin/Release/TE2_Qol.dll"));
        MethodDefinition Method(string type,string name)=>built.MainModule.Types.Single(t=>t.Name==type).Methods.Single(m=>m.Name==name);
        bool Calls(string type,string method,string called)=>Method(type,method).Body.Instructions.Any(i=>i.Operand is MethodReference r&&r.Name==called);
        check(Calls("MapCursor","Position","IsController")&&Calls("MapCursor","Position","TransformPoint")&&Calls("MapCursor","Position","WorldToScreenPoint"),"controller map target uses the real map centre and owning canvas projection");
        check(Calls("MapTagControls","Context","Available")&&Calls("MapTagControls","ToggleAtCursor","Position")&&Calls("MapTagControls","ToggleAtCursor","TileAtPointer"),"controller and mouse tagging share the existing tile projection and toggle path");
        check(Calls("MapNameControls","BeforeUpdate","Read")&&Calls("MapNameControls","BeforeUpdate","Position"),"single NPC name action consumes unified input at the active device cursor");
        var start=Method("Plugin","TE2_ModMenu.IModLifecycle.Start");check(start.Body.Instructions.Any(i=>i.Operand is MethodReference r&&r.DeclaringType.FullName=="TE2_ModMenu.InputApi"&&r.Name=="RegisterInputInheritance"),"map Tag inherits native keyboard/controller mappings through ModMenu");
        check(Calls("MultiTagInput","Tick","ToggleAtCursor")&&Calls("MultiTagInput","Tick","IsController"),"tag gestures track the owning device and route to the map cursor");
    }
}

// Only used by the production ButtonReleaseGate.Read adapter; these checks run
// the real Step implementation without loading Unity or real controller drivers.
namespace Rewired {public class Player {public bool GetButtonDown(string action)=>false;public bool GetButton(string action)=>false;public bool GetButtonUp(string action)=>false;}}
