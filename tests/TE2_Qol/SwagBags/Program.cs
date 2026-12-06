using Mono.Cecil;
using TE2_Qol;
using UnityEngine;

class Program
{
    static int checks;
    static void Check(bool result,string message){if(!result)throw new Exception(message);checks++;}
    static void Main()
    {
        var bag=new SwagBagInteraction();bool hidden=true;
        SwagBagPatches.Placed(ref hidden);Check(!hidden,"Placement must clear the initial guest hidden flag");
        hidden=true;bag.transform.position=new(-500,-500,0);SwagBagPatches.Opening(bag,new Vector3(-500,-500,0),ref hidden);Check(hidden,"Actual hidden bag was exposed");
        hidden=true;bag.transform.position=new(20,-8,-2);SwagBagPatches.Opening(bag,new Vector3(-500,-500,0),ref hidden);Check(!hidden,"Restored visible bag kept stale hidden flag");
        SwagBagPatches.Opening(bag,new Vector3(-500,-500,0),ref hidden);Check(!hidden,"Visible bag changed state unexpectedly");
        SwagBagPatches.Opened(bag);Check(Plugin.Log.Messages.Count==0,"Missing interactor must not emit diagnostic");
        var player=new Player{m_PlayerNumber=1,m_PlayerCameraManagerBindingID=2};bag.Interactor=player;
        var flow=InGameMenuFlow.Instance=new();flow.Data=new(){m_PlayerRootMenu=new(){Ready=true}};
        bag.m_LinkedItemContainer=new(){Count=3};player.m_OpenContainer=bag.m_LinkedItemContainer;
        flow.Open=true;SwagBagPatches.Opened(bag);Check(Plugin.Log.Messages.Count==0,"Successful opening emitted failure diagnostic");
        flow.Open=false;SwagBagPatches.Opened(bag);
        Check(Plugin.Log.Messages.Single().Contains("binding=2")&&Plugin.Log.Messages.Single().Contains("menuReady=True")&&Plugin.Log.Messages.Single().Contains("items=3"),"Diagnostic must identify the actual player's bag path");
        Check(bag.m_LinkedItemContainer.Count==3&&ReferenceEquals(player.m_OpenContainer,bag.m_LinkedItemContainer),"Opening fix changed items or container ownership");
        Plugin.Log.Messages.Clear();player.m_Gamer.Local=false;SwagBagPatches.Opened(bag);Check(Plugin.Log.Messages.Count==0,"Remote interactor used local UI");
        player.m_Gamer.Local=true;flow.Data=null;SwagBagPatches.Opened(bag);Check(Plugin.Log.Messages.Single().Contains("menuReady=False"),"Not-yet-ready local menu must be diagnosable");
        using var game=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data/Managed/Assembly-CSharp.dll"));
        using var mod=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/bin/Release/TE2_Qol.dll"));
        var native=game.MainModule.GetType("SwagBagInteraction");
        Check(native.Fields.Any(f=>f.Name=="m_bIsHidden"&&f.FieldType.FullName=="System.Boolean"),"Actual hidden flag injection missing");
        var opening=native.Methods.Single(m=>m.Name=="TryOpenSwagBag");
        Check(opening.Body.Instructions.Any(i=>i.Operand is FieldReference f&&f.Name=="m_bIsHidden")&&opening.Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="ViewContainer"),"Native menu gate no longer matches reviewed path");
        var patches=mod.MainModule.GetType("TE2_Qol.SwagBagPatches");
        var attributes=patches.Methods.SelectMany(m=>m.CustomAttributes.Where(a=>a.AttributeType.Name=="HarmonyPatch")).ToArray();
        Check(attributes.Length==3,"Missing built bag patches");
        foreach(var attr in attributes)
        {
            var target=game.MainModule.GetType(((TypeReference)attr.ConstructorArguments[0].Value).FullName);
            Check(target.Methods.Count(m=>m.Name==(string)attr.ConstructorArguments[1].Value)==1,"Missing or ambiguous native bag target");
        }
        var calls=patches.Methods.Where(m=>m.HasBody).SelectMany(m=>m.Body.Instructions).Select(i=>i.Operand).OfType<MethodReference>();
        Check(!calls.Any(m=>m.Name.Contains("RPC")||m.Name.Contains("Lock")||m.Name.Contains("MoveItem")||m.Name.Contains("RemoveItem")||m.Name.Contains("AddItem")),"Bag fix must not override network, item or locking flows");
        Console.WriteLine($"PASS {checks} swag bag checks (production hooks and actual native metadata; no gameplay).");
    }
}
namespace UnityEngine
{
    public struct Vector3
    {
        public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static bool operator ==(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        public static bool operator !=(Vector3 a,Vector3 b)=>!(a==b);
        public override bool Equals(object value)=>value is Vector3 v&&this==v;
        public override int GetHashCode()=>HashCode.Combine(x,y,z);
    }
    public class Transform{public Vector3 position;}
}
public class Gamer{public bool Local=true;public bool IsLocal()=>Local;}
public class Character{}
public class Player:Character{public Gamer m_Gamer=new();public int m_PlayerNumber,m_PlayerCameraManagerBindingID;public ItemContainer m_OpenContainer;}
public class ItemContainer{public int Count;public int GetItemCount()=>Count;}
public class SwagBagInteraction
{
    public Transform transform=new();public ItemContainer m_LinkedItemContainer;public Character Interactor;public bool IsHidden;
    public Character GetLocalInteractingCharacter()=>Interactor;
    public void RPC_SetBagPosition(){}public void TryOpenSwagBag(){}
}
public class InGameRootMenu
{
    public enum InGameMenuTypeToOpen{SwagBag}
    public bool Ready;public bool HasPanelsToShow(InGameMenuTypeToOpen kind)=>Ready;
}
public class InGameMenuFlow
{
    public class PlayerIGMData{public InGameRootMenu m_PlayerRootMenu;}
    public static InGameMenuFlow Instance;public bool Open;public PlayerIGMData Data;
    public bool AnyMenusOpen(int binding)=>Open;
    public bool GetCorrectIGMData(int binding,out PlayerIGMData data){data=Data;return data!=null;}
}
namespace TE2_Qol
{
    public class Log{public List<string> Messages=new();public void LogInfo(string text)=>Messages.Add(text);}
    public static class Plugin{public static Log Log=new();}
}
