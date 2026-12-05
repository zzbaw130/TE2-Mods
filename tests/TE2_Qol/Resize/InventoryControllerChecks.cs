using TE2_Qol;
using UnityEngine;
using Mono.Cecil;

static partial class Program
{
    static void InventoryController()
    {
        foreach(int capacity in new[]{6,7,12,13,24}){
            int columns=HudDisplayPolicy.Columns(capacity);bool Valid(int index)=>true;
            Check(HudBrowseMath.Entry(capacity,columns,BrowseDirection.Left,Valid)==capacity-1,"left enters at the last real slot "+capacity);
            Check(HudBrowseMath.Entry(capacity,columns,BrowseDirection.Right,Valid)==0&&HudBrowseMath.Entry(capacity,columns,BrowseDirection.Down,Valid)==0,"right/down enter at the first slot "+capacity);
            Check(HudBrowseMath.Entry(capacity,columns,BrowseDirection.Up,Valid)==(capacity-1)/columns*columns,"up enters at the first slot of the bottom row "+capacity);
        }
        var occupied=new HashSet<int>{0,4,7,10};bool HasItem(int index)=>occupied.Contains(index);
        Check(HudBrowseMath.Entry(12,6,BrowseDirection.Left,HasItem)==10&&HudBrowseMath.Entry(12,6,BrowseDirection.Up,HasItem)==7,"corner selection uses occupied cells and skips empty trailing slots");
        Check(HudBrowseMath.Entry(12,6,BrowseDirection.Right,_=>false)==-1,"an empty backpack cannot steal focus");
        Check(HudBrowseMath.Move(12,6,5,BrowseDirection.Right,_=>true)==5&&HudBrowseMath.Move(12,6,6,BrowseDirection.Left,_=>true)==6,"grid edges do not wrap into the next row");
        Check(HudBrowseMath.Move(12,6,4,BrowseDirection.Down,HasItem)==10&&HudBrowseMath.Move(12,6,0,BrowseDirection.Right,HasItem)==4,"right stick follows the current row/column and skips empty cells");
        Check(HudBrowseMath.Cycle(12,10,false,HasItem)==0&&HudBrowseMath.Cycle(12,0,true,HasItem)==10,"optional previous/next buttons retain linear cyclic selection");
        Check(HudBrowseMath.Move(12,6,-1,BrowseDirection.Left,HasItem)==10&&HudBrowseMath.Move(12,6,-1,BrowseDirection.Up,HasItem)==7,"workbench focus enters backpack at the same directional occupied corners");
        Check(HudBrowseMath.Move(12,6,0,BrowseDirection.Left,HasItem)==0&&HudBrowseMath.Move(12,6,10,BrowseDirection.Down,HasItem)==10,"right-stick panel navigation stays in the backpack at its outer edges");
        Check(HudBrowseMath.WithHand(12,6,0,BrowseDirection.Left,false,true,HasItem)==HudBrowseMath.Hand&&HudBrowseMath.WithHand(12,6,7,BrowseDirection.Left,false,true,HasItem)==HudBrowseMath.Hand,"each HUD row's leftmost occupied item can enter the hand");
        Check(HudBrowseMath.WithHand(12,6,4,BrowseDirection.Up,true,true,HasItem)==HudBrowseMath.Hand&&HudBrowseMath.WithHand(12,6,7,BrowseDirection.Up,true,true,HasItem)==7,"only the backpack's top row moves up into the hand");
        Check(HudBrowseMath.WithHand(12,6,HudBrowseMath.Hand,BrowseDirection.Right,false,true,HasItem)==0&&HudBrowseMath.WithHand(12,6,HudBrowseMath.Hand,BrowseDirection.Down,true,true,HasItem)==0,"hand selection returns right to HUD items or down to panel items");
        Check(HudBrowseMath.WithHand(12,6,HudBrowseMath.Outside,BrowseDirection.Left,false,true,HasItem)==10&&HudBrowseMath.WithHand(12,6,HudBrowseMath.Outside,BrowseDirection.Up,true,true,HasItem)==7,"initial directional entry remains unchanged after adding a hand node");
        Check(HudBrowseMath.WithHand(12,6,HudBrowseMath.Outside,BrowseDirection.Right,false,true,_=>false)==HudBrowseMath.Hand&&HudBrowseMath.WithHand(12,6,HudBrowseMath.Outside,BrowseDirection.Right,false,false,_=>false)==HudBrowseMath.Outside,"an empty bag can still focus an available hand without inventing a missing node");
        Check(HudBrowseMath.Cycle(12,HudBrowseMath.Hand,true,HasItem)==10&&HudBrowseMath.Cycle(12,HudBrowseMath.Hand,false,HasItem)==0,"optional cycle controls leave the hand at the correct occupied corner");
        var stick=new HudStickRepeat();
        Check(stick.Step(-1,0,0)==BrowseDirection.Left,"the first actual stick push immediately activates browsing");
        Check(stick.Step(-1,0,.1f)==BrowseDirection.None&&stick.Step(-1,0,.31f)==BrowseDirection.Left,"held navigation uses a deliberate initial repeat delay");
        Check(stick.Step(0,1,.32f)==BrowseDirection.Up,"changing stick direction responds immediately");
        stick.Reset(true);Check(stick.Step(0,1,.5f)==BrowseDirection.None,"leaving lock-on/menu navigation waits for neutral before browsing");stick.Step(0,0,.6f);
        Check(stick.Step(0,1,.7f)==BrowseDirection.Up&&stick.Step(.1f,.1f,.8f)==BrowseDirection.None,"neutral rearms the stick and drift stays ignored");
        var cancel=new HudCancelGesture();cancel.Step(true,true,false,.1f,.5f);
        Check(cancel.Step(false,false,true,.1f,.5f)==BrowseCancel.Exit,"a short return release exits without dropping");
        cancel.Step(true,true,false,.1f,.5f);Check(cancel.Step(false,true,false,.41f,.5f)==BrowseCancel.Drop,"long return drops at the player's existing hold threshold");
        Check(cancel.Step(false,true,false,1,.5f)==BrowseCancel.None&&cancel.Step(false,false,true,0,.5f)==BrowseCancel.None,"a completed long press never drops twice or turns into a short exit");
        cancel.Step(true,true,false,.1f,.5f);cancel.Reset();Check(cancel.Step(false,false,true,.1f,.5f)==BrowseCancel.None,"focus loss cancels an unfinished return gesture");
        cancel.Step(true,true,false,.2f,.5f);Check(cancel.Step(true,true,false,.31f,.5f)==BrowseCancel.Drop&&cancel.Step(false,false,true,0,.5f)==BrowseCancel.None,"another down signal during one hold cannot reset or duplicate its long-press action");
        var desk=new[]{new Vector2(0,100),new Vector2(100,100),new Vector2(0,0),new Vector2(100,0)};
        var bag=new[]{new Vector2(200,100),new Vector2(250,100),new Vector2(200,50),new Vector2(250,50),new Vector2(200,0),new Vector2(250,0)};
        var right=PanelNavigationMath.Edge(desk,true,true);var left=PanelNavigationMath.Edge(bag,true,false);
        Check(right.SequenceEqual(new[]{1,3})&&left.SequenceEqual(new[]{0,2,4}),"side-by-side panels use their outside columns");
        Check(PanelNavigationMath.Nearest(bag,left,desk[3],true)==4&&PanelNavigationMath.Nearest(desk,right,bag[0],true)==1,"horizontal crossing picks the nearest row in both directions");
        var lower=new[]{new Vector2(0,-100),new Vector2(100,-100),new Vector2(0,-200)};
        var bottom=PanelNavigationMath.Edge(desk,false,false);var top=PanelNavigationMath.Edge(lower,false,true);
        Check(bottom.SequenceEqual(new[]{2,3})&&PanelNavigationMath.Nearest(lower,top,desk[3],false)==1,"six-slot lower panel connects bottom-to-top at the nearest column");
        Check(PanelNavigationMath.Edge(Array.Empty<Vector2>(),true,true).Count==0,"hidden/empty panels create no navigation links");
        Check(DeskClickRoute.Enabled(true,true,true)&&!DeskClickRoute.Enabled(false,true,true)&&!DeskClickRoute.Enabled(true,false,true),"smart storage respects the option and hidden storage permissions for either activation path");
        Check(DeskClickRoute.Calculate(true,false,true,false,false).IntoHidden&&DeskClickRoute.Calculate(true,false,true,false,true).IntoHidden,"contraband always targets hidden storage even when full");
        Check(!DeskClickRoute.Calculate(true,false,false,false,false).IntoHidden&&DeskClickRoute.Calculate(true,false,false,true,false).IntoHidden&&!DeskClickRoute.Calculate(true,false,false,true,true).IntoHidden,"ordinary items overflow only when visible storage is full and hidden storage has room");
        Check(DeskClickRoute.Calculate(false,true,true,false,false).FromHidden&&!DeskClickRoute.Calculate(false,true,true,false,false).IntoHidden,"retrieving a hidden item retains its actual source compartment");
        using var assembly=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/bin/Release/TE2_Qol.dll"));
        MethodDefinition Method(string type,string name)=>assembly.MainModule.Types.Single(t=>t.Name==type).Methods.Single(m=>m.Name==name);
        bool Calls(string type,string method,string name)=>Method(type,method).Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name==name);
        Check(Calls("HudControllerPatches","Update","IsController")&&Calls("HudControllerPatches","Move","BlocksNavigation"),"controller HUD update and left-stick UI navigation have scoped gates");
        Check(Calls("HudControllerPatches","Buttons","BlocksWorld")&&Calls("HudActionPatches","Interaction","BlocksWorld"),"HUD confirmation consumes UI and world interaction in the same frame");
        Check(Calls("HudControllerBrowser","Tick","ReadRightStick")&&Calls("HudControllerBrowser","Tick","Step"),"HUD browsing uses calibrated right-stick input and explicit gestures");
        var order=Method("HudActionPatches","InputStart").Body.Instructions.Select(i=>i.Operand).OfType<MethodReference>().Where(m=>m.Name=="Advance").ToList();
        Check(order.Count==3&&order[0].DeclaringType.Name=="TooltipControllerBrowser"&&order[1].DeclaringType.Name=="HudControllerBrowser","tooltip consumption prepares before HUD actions and scene input");
        Check(HudBrowseMath.WithHand(6,6,0,BrowseDirection.Left,true,true,_=>true,true)==HudBrowseMath.Hand&&HudBrowseMath.WithHand(6,6,HudBrowseMath.Hand,BrowseDirection.Right,true,true,_=>true,true)==0,"lower backpack uses left/right between first item and hand");
        Check(Calls("TooltipControllerBrowser","Tick","ReadRightStick")&&Calls("TooltipControllerBrowser","Tick","Move")&&Calls("TooltipControllerBrowser","Push","First"),"tooltip browse uses spatial selection and top-left first entry");
        Check(Calls("TooltipControllerBrowser","CancelUp","Blocks")&&Calls("HudInputIsolationPatches","Guard","BlocksWorld")&&Calls("InventoryDiscardInput","HiddenButtonDown","Blocks"),"HUD and tooltip contexts consume cancel, scene keys and hidden-storage activation");
        Check(Calls("ItemTrackingInput","Tick","TrackedItem"),"controller tracking resolves the tooltip cursor before its underlying inventory anchor");
        Check(Calls("StorageNavigation","OnDisable","Hidden")&&Calls("StorageNavigation","Hidden","Restore")&&Calls("StorageNavigation","OnDestroy","Restore"),"cross-panel links restore when pages hide or QoL unloads");
        Check(Calls("StorageNavigation","LateUpdate","Nearest")&&Calls("StorageNavigation","LateUpdate","Edge"),"production navigation uses tested spatial edge matching");
        Check(Calls("StorageNavigation","LateUpdate","ClearBetween"),"layout changes remove obsolete native links between the two panels before reconnecting");
        Check(Calls("StorageNavigation","Browse","ReadRightStick")&&Calls("StorageNavigation","Browse","WithHand")&&Calls("StorageNavigation","Browse","FocusUi"),"all inventory pages use calibrated stick and hand-aware grid math to focus the owning backpack");
        Check(Calls("StorageNavigationPatches","Shown","Mark")&&Calls("StorageNavigationPatches","Recipes","Mark")&&Calls("QolLayoutRefresh","Reflow","Mark"),"generic game-page show, crafting filter and layout changes invalidate shared navigation");
        Check(Calls("HudControllerBrowser","Tick","WithHand")&&Calls("HudControllerBrowser","Select","Slot"),"HUD hand navigation selects the native separate hand slot");
        Check(Calls("ItemTrackingInput","TryResolve","get_TrackingItem")&&Calls("ItemTrackingInput","TryResolve","TrackingItemAt"),"topmost item-detail surfaces and crafting ingredient slots both supply tracking targets");
        Check(!Calls("StorageNavigation","Browse","Write")&&!Calls("StorageNavigation","Browse","Connect"),"right-stick browsing does not rewrite left-stick cross-panel navigation");
        Check(Calls("HudControllerPatches","Prepare","Advance")&&Method("HudControllerPatches","Prepare").Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.DeclaringType.Name=="StorageNavigation"&&m.Name=="Advance"),"workbench navigation prepares before native UI movement and submission");
        var tick=Method("HudControllerBrowser","Tick").Body.Instructions;
        int equip=tick.ToList().FindIndex(i=>i.Operand is string value&&value=="OnItemClicked");
        Check(equip>=0&&tick.Skip(equip).TakeWhile(i=>i.OpCode.Code!=Mono.Cecil.Cil.Code.Ret).Any(i=>i.Operand is MethodReference m&&m.Name=="Exit")&&!tick.Skip(equip).TakeWhile(i=>i.OpCode.Code!=Mono.Cecil.Cil.Code.Ret).Any(i=>i.Operand is MethodReference m&&m.Name=="Select"),"HUD confirmation exits instead of selecting another item");
        int drop=tick.ToList().FindLastIndex(i=>i.Operand is MethodReference m&&m.Name=="DropInventoryItem");
        Check(drop>=0&&tick.Skip(drop).TakeWhile(i=>i.OpCode.Code!=Mono.Cecil.Cil.Code.Ret).Any(i=>i.Operand is MethodReference m&&m.Name=="Exit"),"a completed long drop exits HUD browsing");
        Check(Calls("HudControllerBrowser","Exit","Reset")&&Method("HudControllerBrowser","Tick").Body.Instructions.Any(i=>i.Operand is FieldReference f&&f.Name=="_releaseSubmit"),"HUD exit rearms the sticks and retains confirmation release protection");
        Check(Calls("DeskLeftClick","PointerClick","Activate")&&Calls("StorageSubmitPatches","Submit","Activate"),"mouse click and native confirmation share the validated smart transfer implementation");
        Check(Calls("StorageSubmitPatches","Submit","ShouldSelectableAcceptSubmit")&&!Calls("StorageSubmitPatches","Submit","OnPointerClick")&&!Calls("StorageSubmitPatches","Submit","Invoke"),"submission respects native ownership without generating a second pointer or click event");
        Check(Calls("DeskLeftClick","Activate","Owned")&&Calls("DeskLeftClick","Activate","DoesPlayerOwnQuestItem")&&Calls("DeskLeftClick","Activate","Calculate"),"shared smart transfer retains ownership, quest and destination routing checks");
        using var native=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data/Managed/Assembly-CSharp.dll"));
        var module=native.MainModule.Types.Single(t=>t.FullName=="Rewired.Integration.UnityUI.RewiredStandaloneInputModule");
        Check(module.Methods.Any(m=>m.Name=="GetRawMoveVector")&&module.Methods.Any(m=>m.Name=="SendSubmitEventToSelectedObject"),"installed game exposes the scoped native UI hook targets");
        var player=native.MainModule.Types.Single(t=>t.Name=="Player");
        Check(player.Fields.Any(f=>f.Name=="m_bCharacterTargettingEnabled"),"lock-on priority reads the real native player state");
        var guarded=Method("HudInputIsolationPatches",".cctor").Body.Instructions.Select(i=>i.Operand).OfType<string>().Where(s=>s.StartsWith("Process")).ToList();
        Check(guarded.Count==12&&guarded.All(name=>player.Methods.Any(m=>m.Name==name&&m.ReturnType.FullName=="System.Boolean")),"all twelve HUD input-isolation targets match real boolean player methods");
        var baseMenu=native.MainModule.Types.Single(t=>t.Name=="BaseMenuBehaviour");
        Check(baseMenu.Methods.Single(m=>m.Name=="Update").Body.Instructions.Count(i=>i.Operand is MethodReference m&&m.Name=="GetButtonUp")==1,"menu cancel transpiler matches the real native reader count");
        Check(guarded.Contains("ProcessCloseContainer")&&guarded.Contains("ProcessShowSelfMenu")&&Calls("TooltipControllerPatches","Craft","Blocks"),"HUD cannot open crafting and tooltip B cannot close its underlying container");
        Check(Calls("TooltipControllerBrowser","Tick","ReadRightStick")&&Calls("TooltipControllerPatches","Axis","Navigating")&&Calls("TooltipControllerBrowser","Tick","Resolve"),"right stick navigates tooltips and recipe data-only cells are valid anchors");
        Check(Calls("NativeRecipeSlotStyle","Read","get_highlightedSprite")&&Calls("ItemTooltipCard","SelectController","set_overrideSprite")&&!Calls("ItemTooltipCard","SelectController","AddComponent"),"tooltip cells use the native selection sprite and tint instead of an outline component");
        Check(player.Methods.Single(m=>m.Name=="OwnerFixedUpdate").Body.Instructions.Count(i=>i.Operand is MethodReference m&&m.Name=="GetAxis")==4,"movement isolation matches the four native axis readers without skipping the fixed update");
        Console.WriteLine(count+" inventory controller checks passed (gestures/geometry/IL; no Unity runtime).");
    }
}
