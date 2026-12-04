using TE2_Qol;
using UnityEngine;
using Mono.Cecil;

static class Program
{
    static int count;
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);count++;}
    static bool Inside(Rect outer,Rect inner){return inner.xMin>=outer.xMin-.01f&&inner.xMax<=outer.xMax+.01f&&inner.yMin>=outer.yMin-.01f&&inner.yMax<=outer.yMax+.01f;}
    static void Main()
    {
        var gate=new LayoutRefreshGate();
        Check(gate.NeedsRefresh(1,true),"first display reflows");gate.Complete(1);
        Check(!gate.NeedsRefresh(1,true),"unchanged view stays idle");
        gate.Invalidate();Check(!gate.NeedsRefresh(2,false),"hidden view defers work");
        Check(!gate.NeedsRefresh(3,false),"multiple hidden resizes remain deferred");
        Check(gate.NeedsRefresh(3,true),"first reopen uses latest revision");gate.Complete(3);
        Check(!gate.NeedsRefresh(3,true),"second reopen is not needed");
        gate.Invalidate();Check(gate.NeedsRefresh(3,true),"parent geometry can invalidate at same screen size");gate.Complete(3);
        Check(gate.NeedsRefresh(4,true),"later resolution reflows again");
        var cached=new LayoutRefreshGate();var bounds=new Rect(-400,-300,800,600);var parent=new Rect(-600,-400,1200,800);
        Check(!cached.Observe(bounds,parent)&&cached.NeedsRefresh(1,true),"first geometry capture needs one layout without global invalidation");cached.Complete(1);
        for(int reopen=0;reopen<3;reopen++)
            Check(!cached.Observe(bounds,parent)&&!cached.NeedsRefresh(1,true),"ordinary reopen reuses cached layout "+reopen);
        var resizedParent=new Rect(-700,-400,1400,800);
        Check(cached.Observe(bounds,resizedParent)&&!cached.NeedsRefresh(1,false),"hidden parent change is retained without rendering hidden window");
        Check(cached.NeedsRefresh(1,true),"changed hidden window reflows on first display");cached.Complete(1);
        Check(!cached.Observe(bounds,resizedParent)&&!cached.NeedsRefresh(1,true),"duplicate dimensions callback does not invalidate clean cache");
        Check(!cached.Observe(new Rect(bounds.x+.001f,bounds.y,bounds.width,bounds.height),resizedParent)&&!cached.NeedsRefresh(1,true),"subpixel rounding does not trigger layout churn");
        foreach(var size in new[]{new Vector2(2560,1440),new Vector2(1280,1024),new Vector2(3440,1440),new Vector2(2560,1440)})
        {
            var area=new Rect(20,30,size.x*.3f,size.y*.55f);
            var bag=BackpackLayout.Calculate(area,12,12,36,18,122,8);
            Check(bag.Cell>0&&Inside(area,bag.Viewport),"backpack fits resized native area "+size);
            var desk=DeskPageLayout.Calculate(area,36,new Vector2(122,122),new Vector2(8,8),24,12);
            Check(desk.Cell>0&&Inside(area,desk.DrawerGrid)&&Inside(area,desk.HiddenGrid),"desk fits resized native area "+size);
        }
        using(var assembly=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src","TE2_Qol","bin","Release","TE2_Qol.dll")))
        {
            var refresh=assembly.MainModule.Types.Single(t=>t.Name=="QolLayoutRefresh");
            var tick=refresh.Methods.Single(m=>m.Name=="Tick");
            var calls=tick.Body.Instructions.Where(i=>i.Operand is MethodReference).Select(i=>(MethodReference)i.Operand).ToList();
            int views=calls.FindIndex(m=>m.Name=="Refresh"),craft=calls.FindIndex(m=>m.DeclaringType.Name=="CraftIngredientNames"&&m.Name=="RefreshOpenGeometry"),items=calls.FindIndex(m=>m.DeclaringType.Name=="ItemTooltipDetails"&&m.Name=="RefreshOpenGeometry");
            Check(calls.FindIndex(m=>m.Name=="Sort")<views,"parent pages are ordered before dependent inventory/desk layouts");
            Check(calls.FindIndex(m=>m.Name=="RemoveAll")>=0&&calls.FindIndex(m=>m.Name=="RemoveAll")<calls.FindIndex(m=>m.Name=="Sort"),"clean windows filtered before expensive layout dispatch");
            Check(views>=0&&craft>views&&items>craft,"native window anchors refresh before craft and nested item tooltips");
            foreach(var name in new[]{"Start","Stop"})
            {
                var method=refresh.Methods.Single(m=>m.Name==name);
                Check(method.Body.Instructions.Any(i=>i.Operand is MethodReference r&&r.Name==(name=="Start"?"add_PostScreenChangeEvent":"remove_PostScreenChangeEvent")),"native resize subscription lifetime "+name);
            }
            var watcher=assembly.MainModule.Types.Single(t=>t.Name=="QolLayoutWatcher");
            Check(!watcher.Methods.Single(m=>m.Name=="OnEnable").Body.Instructions.Any(i=>i.Operand is MethodReference r&&r.Name=="Invalidate"),"reopening never unconditionally invalidates layout");
            Check(!refresh.Methods.Single(m=>m.Name=="Watch").Body.Instructions.Any(i=>i.Operand is MethodReference r&&new[]{"Invalidate","Changed"}.Contains(r.Name)),"Show hook only probes current cache");
            var dispatch=refresh.Methods.Single(m=>m.Name=="Reflow");
            var forbidden=new[]{"ItemManager","Vendor","VendorManager","PlayerInteraction"};
            Check(!dispatch.Body.Instructions.Any(i=>i.Operand is MethodReference r&&(forbidden.Contains(r.DeclaringType.Name)||r.Name.Contains("RPC")||r.Name=="PopulateWithItemContainer")),"resize dispatcher does not enter gameplay/network operations");
            var hud=assembly.MainModule.Types.Single(t=>t.Name=="BackpackHud").Methods.Single(m=>m.Name=="RefreshGeometry");
            Check(!hud.Body.Instructions.Any(i=>i.Operand is MethodReference r&&new[]{"Refill","Adjust","SetItem"}.Contains(r.Name)),"HUD resize never refills items");
            foreach(var type in new[]{"ItemTooltipDetails","CraftIngredientNames","TrackingJournalView","NpcTalkPages","DeskTabs","InventoryPaging"})
                Check(assembly.MainModule.Types.Single(t=>t.Name==type).Methods.Any(m=>m.Name=="RefreshGeometry"),"visual refresh adapter "+type);
        }
        Console.WriteLine(count+" focused QoL resize checks passed (geometry/scheduling/IL; no Unity runtime).");
    }
}
