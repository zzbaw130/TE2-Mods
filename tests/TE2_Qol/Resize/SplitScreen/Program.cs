using System.Reflection;
using TE2_Qol;
using UnityEngine;
using UnityEngine.UI;

static partial class Program
{
    static int checks;
    static void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
    static T Node<T>(GameObject parent=null) where T:Component,new()
    {var go=new GameObject();if(parent!=null)go.transform.SetParent(parent.transform,false);return go.AddComponent<T>();}
    sealed record Screen(Canvas Root,PlayerInventoryMenu Menu,PlayerInventoryHUD Hud,ItemContainer Container);
    static Screen Create(Screen source=null)
    {
        var root=Node<Canvas>();var menu=Node<PlayerInventoryMenu>(root.gameObject);var hud=Node<PlayerInventoryHUD>(root.gameObject);
        foreach(var pair in new[]{(owner:(Component)menu,original:(Component)source?.Menu,count:7),(owner:(Component)hud,original:(Component)source?.Hud,count:6)})
        {
            TestUi.Populate(pair.owner,pair.original!=null?TestUi.Slots(pair.original).Length:pair.count);
            var slots=TestUi.Slots(pair.owner);var originals=pair.original!=null?TestUi.Slots(pair.original):null;
            for(int i=0;i<slots.Length;i++){
                var target=(RectTransform)slots[i].transform;var original=originals!=null?(RectTransform)originals[i].transform:null;
                target.anchoredPosition3D=original!=null?original.anchoredPosition3D:new Vector3(i*20,0,0);
                target.localScale=original!=null?original.localScale:new Vector3(1,1,1);
                slots[i].gameObject.SetActive(originals==null||originals[i].gameObject.activeSelf);
            }
            TestUi.Link(slots);
            NativeInventoryState.Capture(pair.owner,pair.owner.transform);
        }
        var player=Node<Player>();var container=player.gameObject.AddComponent<ItemContainer>();container.Owner=player;
        container.m_ContainerType=ItemContainer.ItemContainerType.Inmate;container.m_MaxSize=source!=null?source.Container.m_MaxSize:6;
        ContainerCapacity.Remember(container);menu.Container=container;
        return new(root,menu,hud,container);
    }
    static void Call(string name,params object[] args)=>typeof(SplitScreenInventoryPatches).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,args);
    static void Config(int count,params Screen[] screens)
    {
        Plugin.Capacity=count;Trace.Events.Clear();SplitScreenInventory.Complete();
        Check(Trace.Events[0]=="containers"&&Trace.Events.IndexOf("unlink")<Trace.Events.IndexOf("restore menu"),"all container limits and old links update before repopulating any player");
        Check(Trace.Events.IndexOf("canvas")<Trace.Events.IndexOf("navigation")&&Trace.Events[^1]=="layout","navigation rebuild waits for all screens and canvas geometry");
        foreach(var screen in screens){
            Check(screen.Container.m_MaxSize==count,"configured capacity reaches each independent local container");
            Check(screen.Hud.m_ExpandItemList.Length==count&&screen.Menu.m_InventoryItems.Length==count+1,"both HUD and panel arrays update for every screen");
            Check(TestUi.Slots(screen.Hud).Count(s=>s.gameObject.activeSelf)==count&&TestUi.Slots(screen.Menu).Count(s=>s.gameObject.activeSelf)==count+1,"shrinking hides every excess slot, including inactive screens");
            foreach(var slots in new[]{screen.Hud.m_ExpandItemList,screen.Menu.m_InventoryItems}){
                var local=slots.Select(s=>s.GetComponent<Selectable>()).ToHashSet();
                Check(slots.All(s=>{var n=s.GetComponent<Selectable>().navigation;return(n.selectOnLeft==null||local.Contains(n.selectOnLeft))&&(n.selectOnRight==null||local.Contains(n.selectOnRight));}),"rebuilt slot links stay inside their owning screen and visible array");
            }
        }
    }
    static void Main(string[] options)
    {
        if(options.Contains("--hud-navigation")){HudNavigation();return;}
        var one=Create();Config(12,one);
        // Simulate a layout already rearranged by the expanded HUD.
        foreach(var slot in TestUi.Slots(one.Hud)){((RectTransform)slot.transform).anchoredPosition3D=new(900,20,0);slot.transform.localScale=new(.5f,.5f,.5f);}
        var hudFlow=new HUDMenuFlow();hudFlow.m_PlayersHUDData.Add(new(){m_ParentObject=one.Root});CameraManager.Current.Count=2;
        var args=new object[]{hudFlow,false};Call("HudBefore",args);
        Check((bool)args[1],"HUD clone preparation runs when another local camera is added");
        Check(TestUi.Slots(one.Hud).Length==6,"clone template excludes inactive expanded slots, not just visible extras");
        Check(((RectTransform)TestUi.Slots(one.Hud)[1].transform).anchoredPosition3D.x==20&&TestUi.Slots(one.Hud)[1].transform.localScale.x==1,"clone template uses native geometry rather than expanded positions and scale");
        Call("HudFinished",true);Check(one.Hud.m_ExpandItemList.Length==12,"source HUD is restored even if native clone creation ends early");

        var flow=new InGameMenuFlow();flow.m_PlayersIGMData.Add(new(){m_ParentObject=one.Root});
        args=new object[]{flow,false};Call("MenuBefore",args);
        Check((bool)args[1]&&TestUi.Slots(one.Menu).Length==7&&TestUi.Slots(one.Hud).Length==6,"menu cloning also trims the panel back to hand plus six native slots");
        var two=Create(one);flow.m_PlayersIGMData.Add(new(){m_ParentObject=two.Root});Call("MenuFinished",true);
        Check(two.Container.m_MaxSize==12,"new local player inherits current configured capacity after native binding");
        Config(6,one,two);Check(two.Hud.m_ExpandItemList.Length==6,"second player's native snapshot remains six after joining an expanded first screen");
        Config(18,one,two);Config(6,one,two);Config(12,one,two);
        CameraManager.Current.Count=3;args=new object[]{flow,false};Call("MenuBefore",args);var three=Create(one);flow.m_PlayersIGMData.Add(new(){m_ParentObject=three.Root});Call("MenuFinished",true);
        Config(6,one,two,three);two.Root.gameObject.SetActive(false);Config(18,one,two,three);Config(6,one,two,three);
        Config(18,one,two,three);CameraManager.Current.Count=4;args=new object[]{flow,false};Call("MenuBefore",args);
        var four=Create(one);flow.m_PlayersIGMData.Add(new(){m_ParentObject=four.Root});Call("MenuFinished",true);
        Config(6,one,two,three,four);Config(12,one,two,three,four);Config(6,one,two,three,four);
        Trace.Events.Clear();args=new object[]{flow,false};Call("MenuBefore",args);Call("MenuFinished",args[1]);
        Check(!(bool)args[1]&&Trace.Events.Count==0,"ordinary menu checks with no new camera do not rebuild or disturb the current screens");
        var prefab=Node<ItemContainer>();prefab.gameObject.scene=new(false);prefab.m_MaxSize=99;
        var expanded=Node<Player>();var c=expanded.gameObject.AddComponent<ItemContainer>();c.Owner=expanded;c.m_ContainerType=ItemContainer.ItemContainerType.Inmate;c.m_MaxSize=12;ContainerCapacity.Remember(c);
        Config(6,one,two,three,four);Check(c.m_MaxSize==6,"six-slot configuration overrides a container whose first recorded size was twelve");Check(prefab.m_MaxSize==99,"asset prefabs are excluded from live scene updates");
        ViewportChecks.Run(Check);
        JoinDispatchChecks.Run(Check);
        TooltipFirstLayoutChecks.Run(Check);
        AdaptiveLayoutChecks.Run(Check);
        Console.WriteLine(checks+" split-screen inventory checks passed (production snapshots/containers/refresh/hooks/viewport/placement; engine boundary stubs, no Unity runtime).");
    }
}
