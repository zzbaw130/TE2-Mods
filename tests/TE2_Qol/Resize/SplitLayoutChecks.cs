using Mono.Cecil;
using TE2_Qol;
using UnityEngine;

static partial class Program
{
    static void SplitLayout()
    {
        foreach(float width in new[]{180f,360f,720f})foreach(var nativeCell in new[]{new Vector2(40,40),new Vector2(122,122),new Vector2(90,60)}){
            const float spacing=8;
            var size=ItemTooltipLayout.ProductSize(nativeCell,width,spacing);
            Check(Math.Abs(size.x*3+spacing*2-width)<.001f,"three tooltip cards fill the available body width whether the native template is smaller or larger");
            Check(Math.Abs(size.y/size.x-nativeCell.y/nativeCell.x)<.001f,"card fitting preserves native aspect ratio without changing the tooltip or font scale");
            Check(Math.Abs(ItemTooltipLayout.ProductSize(size,width,spacing).x-size.x)<.001f,"repeated measurement retains the same column width without accumulated scaling");
        }
        Check(ItemTooltipLayout.ProductSize(new Vector2(40,40),720,8).x>40,"a small inherited recipe template cannot cap tooltip card and wrapped-name width");
        var viewports=new[]{new Rect(0,0,588,664),new Rect(588,0,588,664),new Rect(0,0,960,1080),new Rect(960,0,960,1080),
            new Rect(0,0,960,540),new Rect(960,540,960,540),new Rect(37,19,1720,1440),new Rect(640,360,640,360)};
        foreach(var viewport in viewports)foreach(int count in new[]{12,18,24,12}){
            var map=new Rect(viewport.xMax-160,viewport.yMax-180,145,154);
            var nativeMain=new Rect(viewport.xMin+16,viewport.yMin+100,346,334);
            var layout=SplitBackpackLayout.Calculate(viewport,nativeMain,map,count,20,12,10,20,48,4);
            var bag=layout.Backpack;
            Check(Inside(viewport,layout.Main)&&Inside(viewport,layout.Map)&&Inside(viewport,bag.Frame)&&Inside(viewport,bag.Hand),"all windows and the side hand remain inside their own offset viewport");
            Check(Math.Abs(layout.Main.xMin-bag.Frame.xMin)<.01f&&Math.Abs(layout.Main.width-bag.Frame.width)<.01f,"stacked main and backpack retain matching widths and left edges");
            Check(Math.Abs((viewport.yMax-layout.Main.yMax)-(bag.Frame.yMin-viewport.yMin))<.02f,"main and dynamic backpack form one vertically centered group");
            Check(Math.Abs(layout.Main.yMin-bag.Frame.yMax-20*layout.Scale)<.02f,"native vertical spacing scales with the group instead of its row count");
            float middle=layout.Map.xMin-layout.Main.xMax;
            Check(layout.Redistributed?Math.Abs(layout.Main.xMin-viewport.xMin-2f*middle)<.02f&&Math.Abs(viewport.xMax-layout.Map.xMax-2f*middle)<.02f:
                Math.Abs(layout.Main.center.x-nativeMain.center.x)<.02f&&Math.Abs(layout.Map.xMin-map.xMin)<.02f,"nonoverlapping original horizontal positions remain unchanged; only collision uses 2:1:2");
            Check(Math.Abs(layout.Map.yMax-map.yMax)<.02f,"minimap keeps its native top for each player's viewport");
            Check(layout.MapScale==1&&layout.Map.size==map.size,"minimap retains exact native dimensions even when the stack needs to shrink");
            Check(bag.Hand.xMin>=bag.Frame.xMax&&bag.Hand.yMax<=bag.Frame.yMax+.01f&&!bag.Hand.Overlaps(layout.Map),"hand occupies the backpack's upper-right side below the minimap");
            Check(Math.Abs(bag.Hand.yMax-bag.Viewport.yMax)<.01f&&Math.Abs(bag.Hand.height-bag.Cell)<.01f,"side hand matches the first item row rather than the title/frame top");
            var cells=Enumerable.Range(0,count).Select(i=>new Vector2(bag.Viewport.xMin+bag.Cell*.5f+(i%6)*(bag.Cell+bag.Gap),bag.Viewport.yMax-bag.Cell*.5f-(i/6)*(bag.Cell+bag.Gap))).ToArray();
            Check(PanelNavigationMath.Closest(cells,Enumerable.Range(0,count).ToList(),bag.Hand.center)==5,"aligned hand returns to the first row's rightmost cell through spatial navigation");
            Check(bag.Rows==(count+5)/6&&bag.Cell>0&&bag.Gap>=0,"row changes keep positive cells and spacing");
        }
        var area=new Rect(0,0,960,1080);var originalMap=new Rect(760,800,160,250);
        SplitBackpackLayout For(int n)=>SplitBackpackLayout.Calculate(area,new Rect(64,100,414,405),originalMap,n,11.62f,14,12,24,61,4);
        var two=For(12);var three=For(18);var twoAgain=For(12);
        var half=SplitBackpackLayout.Calculate(area,new Rect(60,100,579.6f,567.34f),new Rect(665,725,249.2f,300.24f),18,16,20,12,25,85,5);
        Check(half.Scale==1,"a native-size minimap never forces an otherwise fitting half-screen stack to shrink just to reserve unused hand space");
        Check(three.Main.yMax>two.Main.yMax&&three.Backpack.Frame.yMin<two.Backpack.Frame.yMin,"adding a row moves the centered main up and backpack bottom down");
        Check(two.Main==twoAgain.Main&&two.Backpack.Frame==twoAgain.Backpack.Frame&&two.Backpack.Hand==twoAgain.Backpack.Hand,"12 to 18 to 12 restores geometry without accumulating offsets");
        Check(two.Map==three.Map,"row changes leave minimap position and size unchanged when the group fits");
        foreach(var viewport in new[]{new Rect(0,0,960,1080),new Rect(960,540,960,540),new Rect(960,0,960,540),new Rect(0,540,960,540)})foreach(int capacity in new[]{12,18,24}){
            var nativeMap=new Rect(viewport.xMax-220,viewport.yMax-230,200,210);
            var nativeMain=new Rect(viewport.xMin+60,viewport.yMin+60,400,360);
            var lifted=SplitBackpackLayout.Calculate(viewport,nativeMain,nativeMap,capacity,16,14,12,24,61,4);
            Check(!lifted.Redistributed&&lifted.Map==nativeMap,"a separated native map stays in its exact original position on either quarter screen or the large half");
            Check(Math.Abs(lifted.Main.center.x-nativeMain.center.x)<.01f,"lifting or height-fitting keeps the native main-panel horizontal center");
            var obstructingMain=new Rect(viewport.xMax-330,viewport.yMin+60,400,360);
            var obstructingMap=new Rect(nativeMap.xMin,viewport.yMax-380,nativeMap.width,370);
            var separated=SplitBackpackLayout.Calculate(viewport,obstructingMain,obstructingMap,capacity,16,14,12,24,61,4);
            float middle=separated.Map.xMin-separated.Main.xMax;
            Check(separated.Redistributed&&!separated.Main.Overlaps(separated.Map)&&!separated.Backpack.Frame.Overlaps(separated.Map)&&!separated.Backpack.Hand.Overlaps(separated.Map),"actual collision with the raised main/backpack/hand selects the distribution fallback");
            Check(Math.Abs(separated.Main.xMin-viewport.xMin-2*middle)<.01f&&Math.Abs(viewport.xMax-separated.Map.xMax-2*middle)<.01f&&separated.Map.size==obstructingMap.size,"collision fallback uses 2:1:2 while keeping the exact native map size");
            var repeat=SplitBackpackLayout.Calculate(viewport,obstructingMain,obstructingMap,capacity,16,14,12,24,61,4);
            Check(repeat.Map==separated.Map&&repeat.Main==separated.Main,"using the native baseline makes collision decisions stable across HUD/open/close refreshes");
        }
        foreach(var misplacedMap in new[]{new Rect(0,-600,145,154),new Rect(0,1000,145,154),new Rect(0,-100,145,800)}){
            var fitted=SplitBackpackLayout.Calculate(area,new Rect(64,100,414,405),misplacedMap,18,11.62f,14,12,24,61,4);
            Check(Inside(area,fitted.Main)&&Inside(area,fitted.Map)&&Inside(area,fitted.Backpack.Hand),"an out-of-range native minimap or oversized right column cannot put any fitted object outside the viewport");
            Check(!fitted.Map.Overlaps(fitted.Backpack.Hand),"right-column fallback reserves room for the side hand below the minimap");
            Check(Math.Abs(fitted.Backpack.Hand.yMax-fitted.Backpack.Viewport.yMax)<.01f,"even a displaced or tall minimap cannot displace the hand from row one");
            Check(fitted.Map.size==misplacedMap.size&&fitted.MapScale==1,"even a tall minimap moves without shrinking; left-stack spacing protects the hand");
        }
        Check(SplitBackpackLayout.Calculate(area,new Rect(),originalMap,18,12,14,12,24,61,4).Backpack.Cell==0,"uninitialized native rectangles defer layout instead of dividing by zero");
        Check(ViewportGeometry.Intersect(new Rect(96,54,1728,972),new Rect(0,0,960,1080)).xMax==960,"left tooltip boundary stops exactly at the split divider");
        Check(ViewportGeometry.Intersect(new Rect(96,54,1728,972),new Rect(960,0,960,1080)).xMin==960,"right tooltip boundary includes the viewport's screen offset");
        Check(Math.Abs(ViewportGeometry.Fit(new Vector2(800,1000),new Vector2(400,700))-.5f)<.0001f,"oversized tooltip fits both width and height");
        bool Valid(int i)=>i>=0&&i<18;
        Check(HudBrowseMath.WithSideHand(18,6,5,BrowseDirection.Right,true,Valid)==HudBrowseMath.Hand,"rightmost backpack cell enters the right-side hand");
        Check(HudBrowseMath.WithSideHand(18,6,HudBrowseMath.Hand,BrowseDirection.Left,true,Valid)==5,"hand left returns to the nearest upper-right backpack cell");
        Check(HudBrowseMath.WithSideHand(18,6,5,BrowseDirection.Up,true,Valid)==5,"top row up no longer enters a hand on the right");
        Check(HudBrowseMath.WithSideHand(18,6,HudBrowseMath.Hand,BrowseDirection.Up,true,Valid)==HudBrowseMath.Hand,"right stick remains inside inventory even when hand up is a left-stick main-panel exit");
        Check(HudBrowseMath.WithSideHand(18,6,HudBrowseMath.Hand,BrowseDirection.Left,true,i=>i==7||i==8)==8,"hand left skips empty cells and takes the highest occupied row's rightmost item");
        Check(HudBrowseMath.WithSideHand(18,6,HudBrowseMath.Hand,BrowseDirection.Left,true,i=>i==0||i==11,11)==11,"runtime hand return follows measured spatial distance when a lower row is closer than a sparse top row");
        Check(HudBrowseMath.WithSideHand(18,6,HudBrowseMath.Outside,BrowseDirection.Right,true,i=>false)==HudBrowseMath.Hand,"hand-only inventory still offers a right-stick entry");
        var points=new[]{new Vector2(10,100),new Vector2(60,100),new Vector2(110,100),new Vector2(10,40),new Vector2(160,125)};
        var entrance=PanelNavigationMath.Entrance(points,false,4);
        Check(entrance.Contains(0)&&entrance.Contains(1)&&entrance.Contains(2)&&entrance.Contains(4),"raised side hand cannot exclude the ordinary first row from upper-panel down navigation");
        Check(PanelNavigationMath.Closest(points,new List<int>{0,1,2,3},points[4])==2,"hand left selects the nearest item spatially rather than the first item in the same row");
        using var assembly=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/bin/Release/TE2_Qol.dll"));
        MethodDefinition Method(string type,string method,int parameters=-1)=>assembly.MainModule.Types.Single(t=>t.Name==type).Methods.Single(m=>m.Name==method&&(parameters<0||m.Parameters.Count==parameters));
        bool Calls(string type,string method,string owner,string name,int parameters=-1)=>Method(type,method,parameters).Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.DeclaringType.Name==owner&&m.Name==name);
        int CallIndex(string method,string owner,string name)=>Method("ItemTooltipDetails",method).Body.Instructions.ToList().FindIndex(i=>i.Operand is MethodReference m&&m.DeclaringType.Name==owner&&m.Name==name);
        Check(CallIndex("Initialize","ItemTooltipDetails","ResolveNativeLayout")>=0&&CallIndex("Initialize","ItemTooltipDetails","ResolveNativeLayout")<CallIndex("Initialize","RectState",".ctor"),"first tooltip resolves native layout before recording baseline rectangles");
        Check(Calls("ItemTooltipDetails","ResolveNativeLayout","Canvas","ForceUpdateCanvases")&&Calls("ItemTooltipDetails","ResolveNativeLayout","LayoutRebuilder","ForceRebuildLayoutImmediate"),"tooltip measurement flushes pending canvas/layout geometry");
        Check(CallIndex("BindCore","ItemTooltipDetails","PrepareLayoutSpace")>=0&&CallIndex("BindCore","ItemTooltipDetails","PrepareLayoutSpace")<CallIndex("BindCore","NativeRecipeSlotStyle","Read"),"first and reused tooltip cards are measured after preparing the final overlay space");
        Check(Calls("ItemTooltipDetails","PrepareLayoutSpace","TooltipNativeSpace","Place")&&Calls("CraftIngredientNames","SetRecipe","TooltipNativeSpace","Place"),"item/nested and crafting tooltips share original native-parent scale before overlay placement");
        var nativeSpace=Method("TooltipNativeSpace","Place").Body.Instructions.ToList();
        int split=nativeSpace.FindIndex(i=>i.Operand is MethodReference m&&m.Name=="SetLocalScaleSplit");
        Check(split>0&&nativeSpace.Take(split).Any(i=>i.Operand is MethodReference m&&m.Name=="SetParent")&&nativeSpace.Skip(split+1).Any(i=>i.Operand is MethodReference m&&m.Name=="SetParent"),"production applies native split scale between restoring the original parent and preserving world scale into the overlay");
        Check(Calls("ItemTooltipDetails","LateUpdate","TooltipLayoutGate","Reconcile")&&Calls("ItemTooltipDetails","SettleInitialLayout","ItemTooltipDetails","RefreshGeometry")&&Calls("ItemTooltipDetails","Release","TooltipLayoutGate","Reset"),"first-display correction runs without navigation and pooled release resets its lifecycle");
        Check(Calls("ItemTooltipDetails","SettleInitialLayout","TooltipLayoutGate","NeedsLayout")&&Calls("ItemTooltipDetails","SettleInitialLayout","ItemTooltipDetails","Position")&&Calls("ItemTooltipDetails","RefreshGeometry","TooltipLayoutGate","RememberLayout"),"settled layout can skip the full rebind and reposition without recalculating content");
        Check(Calls("PlayerViewport","Pixels","CameraManager","GetCameraViewportRects")&&Calls("PlayerViewport","Pixels","CameraManager","GetUsedBindingID")&&!Calls("PlayerViewport","Pixels","Camera","get_pixelRect")&&Calls("PlayerViewport","FromPixels","RectTransformUtility","ScreenPointToLocalPointInRectangle",3),"display bounds resolve the native normalized viewport by player binding and never use overscan render-texture pixels");
        Check(Calls("PlayerViewport","Pixels","PlayerViewport","FromComposite")&&Calls("PlayerViewport","Changed","CameraManager","GetUsedBindingID"),"compositor top-origin rows convert to UI bottom-origin and binding reorder invalidates geometry");
        Check(Calls("NativeInventoryPanels","CalculateSplit","AdaptiveInventoryLayout","Calculate")&&Calls("InventoryPaging","Reflow","NativeInventoryPanels","LayoutBackpack"),"all inventory panels use the adaptive chooser through their shared shell");
        Check(Method("NativeInventoryPanels","CalculateSplit").Body.Instructions.Any(i=>i.Operand is FieldReference f&&f.Name=="_rowBottomInset"),"side candidates receive the native left-content bottom inset from the shared menu shell");
        Check(Method("InventoryPaging","TryGrid").Body.Instructions.Count(i=>i.Operand is MethodReference m&&m.DeclaringType.Name=="NativeInventoryPanels"&&m.Name=="BoundsIn")==3,"desk alignment reads first/second rows and spacing without substituting the last row of a three-row backpack");
        Check(!Calls("NativeInventoryPanels","LayoutBackpack","PlayerViewport","Split")&&!Calls("NativeInventoryPanels","TickMinimaps","PlayerViewport","Split"),"layout and HUD positioning no longer branch on single/split player counts");
        Check(Calls("InventoryPaging","UseNative","Plugin","BackpackCapacity")&&Method("InventoryPaging","UseNative").Body.Instructions.Any(i=>i.OpCode==Mono.Cecil.Cil.OpCodes.Ldc_I4_6),"six-slot panel still takes the original native Populate path before any adaptive panel is generated");
        var hudLayout=Method("NativeInventoryPanels","TickMinimaps").Body.Instructions.ToList();
        int hudLookup=hudLayout.FindIndex(i=>i.Operand is MethodReference m&&m.DeclaringType.Name=="HUDMenuFlow"&&m.Name=="get_Instance");
        Check(hudLookup>0&&hudLayout.Take(hudLookup).Any(i=>i.OpCode==Mono.Cecil.Cil.OpCodes.Ret)&&hudLayout.Take(hudLookup).Any(i=>i.Operand is MethodReference m&&m.Name=="BackpackCapacity"),"six slots return before resolving a HUD/menu shell or selecting an adaptive layout");
        Check(Method("NativeInventoryPanels","LayoutBackpack").Body.Instructions.Any(i=>i.Operand is FieldReference f&&f.Name=="Horizontal")&&Calls("InventoryPaging","SideHand","NativeInventoryPanels","get_Stacked")&&Calls("InventoryPaging","Horizontal","InventoryPaging","SideHand"),"actual selected orientation drives upper/side hand position and cross-panel navigation rather than player count");
        foreach(bool horizontal in new[]{false,true}){
            var view=horizontal?new Rect(960,540,960,540):new Rect(0,0,960,1080);
            var nativeMain=horizontal?new Rect(1060,600,414,405):new Rect(60,100,579.6f,567.34f);
            var nativeMap=horizontal?new Rect(1650,840,178,214):new Rect(665,725,249.2f,300.24f);
            float factor=nativeMain.width/414;
            var selected=new AdaptiveInventoryLayout().Calculate(view,nativeMain,nativeMap,18,16*factor,14*factor,12*factor,24*factor,61*factor,4*factor);
            var lp=Enumerable.Range(0,12).Select(i=>new Vector2(selected.Main.xMin+(i%6+.5f)*selected.Main.width/6,selected.Main.yMax-(i/6+.5f)*selected.Main.height/2)).ToArray();
            var bp=Enumerable.Range(0,18).Select(i=>new Vector2(selected.Backpack.Viewport.xMin+(i%6+.5f)*(selected.Backpack.Cell+selected.Backpack.Gap),selected.Backpack.Viewport.yMax-selected.Backpack.Cell*.5f-i/6*(selected.Backpack.Cell+selected.Backpack.Gap))).Concat(new[]{selected.Backpack.Hand.center}).ToArray();
            var exit=PanelNavigationMath.Edge(lp,selected.Horizontal,selected.Horizontal);
            var entry=PanelNavigationMath.Entrance(bp,selected.Horizontal,18);
            Check(selected.Horizontal==horizontal&&exit.Count==(horizontal?2:6),"side mode uses main rightmost column; below mode uses its bottom row");
            foreach(int from in exit){int to=PanelNavigationMath.Nearest(bp,entry,lp[from],selected.Horizontal);Check(to>=0&&entry.Contains(to),"every main edge item has a nearest backpack/hand destination on the selected axis");}
            Check(horizontal?HudBrowseMath.WithHand(18,6,0,BrowseDirection.Up,true,true,i=>true)==HudBrowseMath.Hand:
                HudBrowseMath.WithSideHand(18,6,5,BrowseDirection.Right,true,i=>true)==HudBrowseMath.Hand,"right-stick hand entry follows the real upper-hand or side-hand placement");
        }
        Check(Calls("NativeInventoryPanels","CalculateSplit","RelativeUiPlacement","PixelBoundsOf")&&Calls("NativeInventoryPanels","LayoutBackpack","RelativeUiPlacement","PlacePixels")&&Calls("NativeInventoryPanels","LayoutBackpack","PlayerViewport","FromPixels"),"menu, HUD minimap and backpack are measured and placed through their own canvas projections in common screen pixels");
        Check(Calls("Plugin","LateUpdate","NativeInventoryPanels","TickMinimaps")&&Calls("NativeInventoryPanels","TickMinimaps","NativeInventoryPanels","CalculateSplit")&&Calls("NativeInventoryPanels","LayoutBackpack","NativeInventoryPanels","CalculateSplit"),"HUD and opened panels use the same canonical map layout even before the first inventory open");
        Check(!Method("NativeInventoryPanels","RestorePosition").Body.Instructions.Any(i=>i.Operand is FieldReference f&&f.Name=="_mapPlacement")&&Calls("NativeInventoryPanels","ResetAll","RelativeUiPlacement","Restore")&&Calls("QolLayoutRefresh","Stop","NativeInventoryPanels","ResetAll"),"closing panels never restores the HUD map; stop restores all native placements");
        Check(Calls("SplitScreenInventory","Prepare","NativeInventoryPanels","PrepareClone")&&Calls("NativeInventoryPanels","PrepareClone","RelativeUiPlacement","Restore"),"native HUD cloning restores map templates before another local player copies them");
        Check(Calls("NativeInventoryPanels","PositionMinimap","RelativeUiPlacement","PlacePositionPixels")&&!Calls("RelativeUiPlacement","PlacePositionPixels","Transform","set_localScale"),"map positioning only translates and never writes a local scale or applies a fit factor");
        Check(!Calls("NativeInventoryPanels","TickMinimaps","GameObject","get_activeInHierarchy")&&Calls("NativeInventoryPanels","TickMinimaps","InGameMenuFlow","GetInventoryMenu"),"HUD positioning can read the native menu shell while all inventory pages are closed");
        Check(Calls("PlayerViewport","CameraFor","Canvas","get_rootCanvas")&&Calls("RelativeUiPlacement","PlacePixels","PlayerViewport","MovePixels")&&Calls("PlayerViewport","MovePixels","RectTransformUtility","ScreenPointToWorldPointInRectangle"),"effective root canvas camera and inverse screen projection control physical displacement");
        Check(Calls("ItemTooltipDetails","Position","PlayerViewport","SafeBounds")&&Calls("ItemTooltipDetails","Position","PlayerViewport","FitTooltip")&&Calls("CraftIngredientNames","PositionAtRecipe","PlayerViewport","SafeBounds"),"item, nested and crafting tooltips share the same per-player bounds and fitting path");
        Check(Calls("PagingPatches","InventoryHidden","InventoryPaging","Hidden")&&Calls("NativeInventoryPanels","RestorePosition","RelativeUiPlacement","Restore"),"closing inventory restores native minimap and main-panel placement");
        Check(Calls("QolLayoutRefresh","Tick","PlayerViewport","Changed")&&Calls("StorageNavigation","Browse","HudBrowseMath","WithSideHand")&&Calls("StorageNavigation","Browse","InventoryPaging","SideHandReturn")&&Calls("StorageNavigation","LateUpdate","InventoryPaging","Horizontal"),"camera-layout changes invalidate geometry and both sticks use actual layout orientation and spatial hand return");
        using var native=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data/Managed/Assembly-CSharp.dll"));
        var overscan=native.MainModule.Types.Single(t=>t.Name=="OverscanCamera").Methods.Single(m=>m.Name=="Build");
        Check(overscan.Body.Instructions.Any(i=>i.Operand is float value&&Math.Abs(value-1.2f)<.001f)&&overscan.Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="set_targetTexture"),"installed game really renders player cameras to a 1.2x overscan texture");
        List<Rect> Rects(string name){
            var code=native.MainModule.Types.Single(t=>t.Name=="CameraManager").Methods.Single(m=>m.Name==name).Body.Instructions;var result=new List<Rect>();
            for(int i=4;i<code.Count;i++)if(code[i].Operand is MethodReference m&&m.DeclaringType.FullName=="UnityEngine.Rect"&&m.Name==".ctor"&&Enumerable.Range(i-4,4).All(j=>code[j].Operand is float))
                result.Add(new Rect((float)code[i-4].Operand,(float)code[i-3].Operand,(float)code[i-2].Operand,(float)code[i-1].Operand));
            return result;
        }
        var composite=Rects("SetCameraViewportRects");var cameraRows=Rects("GameCamerasUpdate");
        Check(composite.Count>=10&&cameraRows.Count>=9&&composite.Contains(new Rect(.5f,0,.5f,.5f))&&cameraRows.Contains(new Rect(.5f,.5f,.5f,.5f)),"installed native compositor and camera layout expose different row origins, not render-texture pixel dimensions");
        Check(composite[4]==new Rect(.5f,0,.5f,.5f)&&cameraRows[3]==new Rect(.5f,.5f,.5f,.5f),"native three-player second binding is compositor y=0 but UI/camera y=.5, matching the transition fixture");
        var hints=Method("ItemActionHints",".ctor").Body.Instructions.ToList();
        int initializeOverrides=hints.FindIndex(i=>i.Operand is FieldReference f&&f.Name=="m_PlatformOverrides"&&i.OpCode==Mono.Cecil.Cil.OpCodes.Stfld);
        Check(initializeOverrides>=0&&hints.Take(initializeOverrides).Any(i=>i.Operand is MethodReference m&&m.Name=="SetActive"),"runtime tooltip labels initialize native platform override storage while inactive, before OnEnable");
        Console.WriteLine(count+" split layout checks passed (viewport/stacking/side hand/navigation/native wiring; no Unity runtime).");
    }
}
