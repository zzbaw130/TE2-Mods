using TE2_Qol;
using UnityEngine;
using Mono.Cecil;

static partial class Program
{
    static int count;
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);count++;}
    static bool Inside(Rect outer,Rect inner){return inner.xMin>=outer.xMin-.01f&&inner.xMax<=outer.xMax+.01f&&inner.yMin>=outer.yMin-.01f&&inner.yMax<=outer.yMax+.01f;}
    static void StorageLayout()
    {
        foreach(var size in new[]{new Vector2(1280,720),new Vector2(1280,800),new Vector2(1024,768),new Vector2(3440,1440),new Vector2(1280,800)})
        {
            float scale=size.y/1080f,width=828f*scale,start,end;
            var viewport=new Rect(37,0,size.x,size.y);
            bool fits=BackpackLayout.TryPair(viewport,width,8*scale,out start,out end);
            if(size.x==1024)
                Check(!fits,"insufficient width retains native left panel and uses remaining right space");
            else
            {
                float space=(size.x-2*width)/5f;
                Check(fits&&Math.Abs(start-viewport.xMin-2*space)<.01f,"weighted equal-width pair fits current viewport "+size);
                Check(Math.Abs(end-start-width-space)<.01f&&Math.Abs(viewport.xMax-end-width-2*space)<.01f,"each outer margin is twice middle space "+size);
            }
        }
        float pairLeft,pairRight;
        Check(!BackpackLayout.TryPair(new Rect(0,0,1000,800),500,8,out pairLeft,out pairRight),"no touching panels when minimum spacing cannot fit");
        Check(BackpackLayout.TryPair(new Rect(640,0,640,720),300,8,out pairLeft,out pairRight)&&pairLeft>=640&&pairRight+300<=1280,"pair stays within an offset player viewport");
        const float cell=122,gap=8;
        var frame=new Rect(0,0,772,660);var nativeCell=new Vector2(cell,cell);var nativeGap=new Vector2(gap,gap);
        var spacious=DeskPageLayout.Calculate(frame,36,nativeCell,nativeGap,6,12,48,32);
        Check(spacious.SameGeometry(DeskPageLayout.Calculate(frame,36,nativeCell,nativeGap,6,12,48,32)),"identical desks can reuse the same visible grid geometry");
        Check(!spacious.SameGeometry(DeskPageLayout.Calculate(frame,36,nativeCell,nativeGap,6,0,48,32)),"losing access to the hidden section invalidates the desk geometry");
        Check(spacious.Cell==cell&&Math.Abs(spacious.DrawerHeader.yMin-spacious.DrawerGrid.yMax-48)<.01f,"custom desk retains native label clearance and full cell size");
        Check(Math.Abs(spacious.DrawerGrid.yMin-spacious.HiddenHeader.yMax-32)<.01f&&Math.Abs(spacious.HiddenHeader.yMin-spacious.HiddenGrid.yMax-48)<.01f,"hidden section retains native section and label spacing");
        var matching=DeskPageLayout.AlignCombined(frame,36,nativeCell,nativeGap,cell,nativeGap,6,12,spacious.HiddenGrid.yMin,48,32);
        Check(matching.Aligned&&Math.Abs(matching.HiddenGrid.yMin-spacious.HiddenGrid.yMin)<.01f,"aligned desk retains native gutter proportions");
        var constrained=DeskPageLayout.AlignCombined(frame,36,nativeCell,nativeGap,cell,nativeGap,6,12,180,48,32);
        Check(!constrained.Aligned&&constrained.Cell==cell&&Math.Abs(constrained.DrawerHeader.yMin-constrained.DrawerGrid.yMax-48)<.01f,"alignment cannot consume native label clearance");
        var capacityArea=new Rect(800,0,820,660);
        var three=BackpackLayout.Calculate(capacityArea,12,12,36,18,cell,gap);
        var two=BackpackLayout.Calculate(capacityArea,12,12,36,12,cell,gap);
        var threeAgain=BackpackLayout.Calculate(capacityArea,12,12,36,18,cell,gap);
        Check(two.Rows==2&&three.Rows==3&&Math.Abs(three.Frame.height-two.Frame.height-cell-gap)<.01f,"18 to 12 slots immediately removes exactly one background row");
        Check(Math.Abs(two.Viewport.yMin-two.Frame.yMin-12)<.01f&&threeAgain.Frame==three.Frame&&Inside(capacityArea,two.Frame),"background hugs two rows and restores three rows without stale height");
        var narrow=new Rect(800,0,400,660);
        var bag=BackpackLayout.Calculate(narrow,12,12,36,12,cell,gap);
        Check(bag.Cell<cell&&bag.Gap<gap&&Inside(narrow,bag.Viewport),"narrow backpack fits remaining space");
        Check(Math.Abs(bag.Cell/cell-bag.Gap/gap)<.0001f,"backpack cells and gaps scale proportionally");
        Check(Math.Abs(6*bag.Cell+5*bag.Gap-bag.Viewport.width)<.01f,"six narrow columns fill available width without extra spacing");
        var unaligned=BackpackLayout.AlignTwoRows(narrow,150,12,12,12,36,cell,gap);
        Check(unaligned==narrow,"narrow backpack retains independent bottom");
        var wide=new Rect(800,0,820,660);
        Check(BackpackLayout.AlignTwoRows(wide,150,12,12,12,36,cell,gap).yMin==150,"native-sized backpack may align bottom");
        Check(BackpackLayout.AlignTwoRows(wide,450,12,12,12,36,cell,gap)==wide,"height-constrained backpack does not force alignment");
        foreach(var counts in new[]{new[]{6,12},new[]{12,6}})
        {
            var left=DeskPageLayout.AlignCombined(frame,36,nativeCell,nativeGap,bag.Cell,new Vector2(bag.Gap,bag.Gap),counts[0],counts[1],100);
            Check(!left.Aligned&&left.Cell==cell&&left.Gap==nativeGap,"narrow backpack leaves native desk cells/gaps independent");
            Check(Inside(frame,left.DrawerGrid)&&Inside(frame,left.HiddenGrid),"independent desk rows stay within native panel");
            var aligned=DeskPageLayout.AlignCombined(frame,36,nativeCell,nativeGap,cell,nativeGap,counts[0],counts[1],100);
            Check(aligned.Aligned&&aligned.Cell==cell&&aligned.Gap==nativeGap&&Math.Abs(aligned.HiddenGrid.yMin-100)<.01f,"roomy layout aligns without changing native cells/gaps");
            var shortAlign=DeskPageLayout.AlignCombined(frame,36,nativeCell,nativeGap,cell,nativeGap,counts[0],counts[1],350);
            Check(!shortAlign.Aligned&&shortAlign.Cell==cell,"alignment cannot shrink desk to meet backpack bottom");
        }
        using(var assembly=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src","TE2_Qol","bin","Release","TE2_Qol.dll")))
        {
            var shell=assembly.MainModule.Types.Single(t=>t.Name=="NativeInventoryPanels");
            var position=shell.Methods.Single(m=>m.Name=="LayoutBackpack");
            var calls=position.Body.Instructions.Where(i=>i.Operand is MethodReference).Select(i=>(MethodReference)i.Operand).ToList();
            Check(calls.Any(m=>m.Name=="CalculateSplit")&&calls.Any(m=>m.DeclaringType.Name=="RelativeUiPlacement"&&m.Name=="PlacePixels"),"all viewports use adaptive geometry and reversible native panel placement");
            Check(!shell.Methods.Any(m=>m.Name=="PositionPair"||m.Name=="BackpackArea"),"retired single-player-only positioning cannot compete with the shared adaptive chooser");
            var reset=assembly.MainModule.Types.Single(t=>t.Name=="InventoryPaging").Methods.Single(m=>m.Name=="ResetAll");
            Check(reset.Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="RestorePosition"),"leaving expanded inventory restores native menu position");
            Check(reset.Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.DeclaringType.Name=="DeskSlotAppearance"&&m.Name=="Restore"),"native inventory restores original HUD slot appearance");
            var skin=assembly.MainModule.Types.Single(t=>t.Name=="DeskSlotAppearance").Methods.Single(m=>m.Name=="ApplyTo");
            var skinCalls=skin.Body.Instructions.Where(i=>i.Operand is MethodReference).Select(i=>(MethodReference)i.Operand).ToList();
            Check(skinCalls.Any(m=>m.Name=="set_sprite")&&skinCalls.Any(m=>m.Name=="set_spriteState")&&skinCalls.Any(m=>m.Name=="CopyLayoutTo"),"backpack adopts desk border, button sprites and internal anchors");
            Check(!skinCalls.Any(m=>new[]{"SetItem","SetItemContentImage","SetIndexOfRepresentation","add_OnItemSelected"}.Contains(m.Name)),"shared appearance never overwrites backpack item bindings");
        }
        Console.WriteLine(count+" focused storage layout checks passed (geometry/IL; no Unity runtime).");
    }
    static void Main(string[] args)
    {
        if(args.Contains("--split-layout")){SplitLayout();return;}
        if(args.Contains("--inventory-controller")){InventoryController();return;}
        if(args.Contains("--map-footer")){MapFooter();return;}
        if(args.Contains("--storage-layout")){StorageLayout();return;}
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
