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
        Check(HudBrowseMath.Move(12,6,0,BrowseDirection.Right,_=>true)==1&&HudBrowseMath.Move(12,6,1,BrowseDirection.Down,_=>true)==7,"visible empty cells have the same grid routes as occupied cells");
        Check(HudBrowseMath.Cycle(12,11,false,_=>true)==0,"an entirely empty backpack can still be browsed and cycled");
        var visible=new HashSet<int>{0,4,7,10};bool IsVisible(int index)=>visible.Contains(index);
        Check(HudBrowseMath.Entry(12,6,BrowseDirection.Left,IsVisible)==10&&HudBrowseMath.Entry(12,6,BrowseDirection.Up,IsVisible)==7,"corner selection skips hidden or missing cells");
        Check(HudBrowseMath.Entry(12,6,BrowseDirection.Right,_=>false)==-1,"a grid without visible cells cannot steal focus");
        Check(HudBrowseMath.Move(12,6,5,BrowseDirection.Right,_=>true)==5&&HudBrowseMath.Move(12,6,6,BrowseDirection.Left,_=>true)==6,"grid edges do not wrap into the next row");
        Check(HudBrowseMath.Move(12,6,4,BrowseDirection.Down,IsVisible)==10&&HudBrowseMath.Move(12,6,0,BrowseDirection.Right,IsVisible)==4,"right stick follows the current row/column and skips hidden cells");
        Check(HudBrowseMath.Cycle(12,10,false,IsVisible)==0&&HudBrowseMath.Cycle(12,0,true,IsVisible)==10,"optional previous/next buttons retain linear cyclic selection");
        Check(HudBrowseMath.Move(12,6,-1,BrowseDirection.Left,IsVisible)==10&&HudBrowseMath.Move(12,6,-1,BrowseDirection.Up,IsVisible)==7,"workbench focus enters backpack at the same directional visible corners");
        Check(HudBrowseMath.Move(12,6,0,BrowseDirection.Left,IsVisible)==0&&HudBrowseMath.Move(12,6,10,BrowseDirection.Down,IsVisible)==10,"right-stick panel navigation stays in the backpack at its outer edges");
        Check(HudBrowseMath.WithHand(12,6,0,BrowseDirection.Left,false,true,IsVisible)==HudBrowseMath.Hand&&HudBrowseMath.WithHand(12,6,7,BrowseDirection.Left,false,true,IsVisible)==HudBrowseMath.Hand,"each HUD row's leftmost visible slot can enter the hand");
        Check(HudBrowseMath.WithHand(12,6,4,BrowseDirection.Up,true,true,IsVisible)==HudBrowseMath.Hand&&HudBrowseMath.WithHand(12,6,7,BrowseDirection.Up,true,true,IsVisible)==7,"only the backpack's top row moves up into the hand");
        Check(HudBrowseMath.WithHand(12,6,HudBrowseMath.Hand,BrowseDirection.Right,false,true,IsVisible)==0&&HudBrowseMath.WithHand(12,6,HudBrowseMath.Hand,BrowseDirection.Down,true,true,IsVisible)==0,"hand selection returns right to HUD slots or down to panel slots");
        Check(HudBrowseMath.WithHand(12,6,HudBrowseMath.Outside,BrowseDirection.Left,false,true,IsVisible)==10&&HudBrowseMath.WithHand(12,6,HudBrowseMath.Outside,BrowseDirection.Up,true,true,IsVisible)==7,"initial directional entry uses visible slots");
        Check(HudBrowseMath.WithHand(12,6,HudBrowseMath.Outside,BrowseDirection.Right,false,true,_=>false)==HudBrowseMath.Hand&&HudBrowseMath.WithHand(12,6,HudBrowseMath.Outside,BrowseDirection.Right,false,false,_=>false)==HudBrowseMath.Outside,"a grid without visible cells can still focus an available hand");
        Check(HudBrowseMath.Cycle(12,HudBrowseMath.Hand,true,IsVisible)==10&&HudBrowseMath.Cycle(12,HudBrowseMath.Hand,false,IsVisible)==0,"optional cycle controls leave the hand at the correct visible corner");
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
        var entries=new[]{new Vector2(200,80),new Vector2(250,80),new Vector2(200,20),new Vector2(300,140)};
        var candidates=PanelNavigationMath.Entrance(entries,true,3);
        Check(candidates.SequenceEqual(new[]{3,0,2}),"side entrance includes the raised hand even when it is not in the ordinary leftmost column");
        Check(PanelNavigationMath.Nearest(entries,candidates,new Vector2(100,140),true)==3,"the top-right self-page cell enters the nearest hand row instead of ordinary backpack slot one");
        Check(PanelNavigationMath.Nearest(entries,candidates,new Vector2(100,20),true)==2,"lower rows keep their nearest ordinary backpack entry");
        Check(PanelNavigationMath.Entrance(new[]{new Vector2(300,140)},true,0).SequenceEqual(new[]{0}),"a hand-only panel still provides a left-stick entrance");
        Check(PanelNavigationMath.Edge(entries,false,true,3).SequenceEqual(new[]{0,1}),"hand-to-backpack downward links exclude the hand itself");
        Check(PanelNavigationMath.Nearest(entries,candidates,new Vector2(100,110),true)==3,"an equal-distance top-row crossing prefers the hand");
        var lower=new[]{new Vector2(0,-100),new Vector2(100,-100),new Vector2(0,-200)};
        var bottom=PanelNavigationMath.Edge(desk,false,false);var top=PanelNavigationMath.Edge(lower,false,true);
        Check(bottom.SequenceEqual(new[]{2,3})&&PanelNavigationMath.Nearest(lower,top,desk[3],false)==1,"six-slot lower panel connects bottom-to-top at the nearest column");
        Check(PanelNavigationMath.Edge(Array.Empty<Vector2>(),true,true).Count==0,"hidden/empty panels create no navigation links");
        Check(DeskClickRoute.Enabled(true,true,true)&&!DeskClickRoute.Enabled(false,true,true)&&!DeskClickRoute.Enabled(true,false,true),"smart storage respects the option and hidden storage permissions for either activation path");
        Check(DeskClickRoute.Calculate(true,false,true,false,false).IntoHidden&&DeskClickRoute.Calculate(true,false,true,true,false).IntoHidden,"contraband prefers hidden storage whenever it has room");
        Check(!DeskClickRoute.Calculate(true,false,true,false,true).IntoHidden,"contraband can go to the drawer if hidden storage is full");
        Check(DeskClickRoute.Calculate(true,false,true,true,true).IntoHidden,"if both sections are full contraband retains the native hidden-storage rejection");
        Check(!DeskClickRoute.Calculate(true,false,false,false,false).IntoHidden&&DeskClickRoute.Calculate(true,false,false,true,false).IntoHidden&&!DeskClickRoute.Calculate(true,false,false,true,true).IntoHidden,"ordinary items overflow only when visible storage is full and hidden storage has room");
        Check(DeskClickRoute.Calculate(false,true,true,false,false).FromHidden&&!DeskClickRoute.Calculate(false,true,true,false,false).IntoHidden,"retrieving a hidden item retains its actual source compartment");
        using var assembly=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/bin/Release/TE2_Qol.dll"));
        MethodDefinition Method(string type,string name)=>assembly.MainModule.Types.Single(t=>t.Name==type).Methods.Single(m=>m.Name==name);
        bool Calls(string type,string method,string name)=>Method(type,method).Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name==name);
        Check(Calls("HudControllerPatches","Update","IsController"),"controller HUD update and left-stick UI navigation have scoped gates");
        Check(Calls("HudControllerBrowser","Tick","ButtonDown")&&Calls("HudItemActions","Tick","ButtonUp"),"HUD business reads routed native phases instead of intercepting world methods");
        Check(Calls("HudControllerBrowser","Tick","ReadRightStick")&&Calls("HudControllerBrowser","Tick","Step"),"HUD browsing uses calibrated right-stick input and explicit gestures");
        var order=Method("HudActionPatches","InputStart").Body.Instructions.Select(i=>i.Operand).OfType<MethodReference>().Where(m=>m.Name=="Advance").ToList();
        Check(order.Count==3&&order[0].DeclaringType.Name=="TooltipControllerBrowser"&&order[1].DeclaringType.Name=="HudControllerBrowser","tooltip consumption prepares before HUD actions and scene input");
        Check(HudBrowseMath.WithHand(6,6,0,BrowseDirection.Left,true,true,_=>true,true)==HudBrowseMath.Hand&&HudBrowseMath.WithHand(6,6,HudBrowseMath.Hand,BrowseDirection.Right,true,true,_=>true,true)==0,"lower backpack uses left/right between first item and hand");
        Check(Calls("TooltipControllerBrowser","Tick","ReadRightStick")&&Calls("TooltipControllerBrowser","Tick","Move")&&Calls("TooltipControllerBrowser","Push","First"),"tooltip browse uses spatial selection and top-left first entry");
        Check(Calls("TooltipControllerBrowser","Select","FocusUi")&&Calls("InventoryDiscardInput","HiddenButtonDown","IsArea"),"tooltip uses normal focus and inventory business checks its operation area");
        Check(Calls("ItemTrackingInput","Tick","TrackedItem"),"controller tracking resolves the tooltip cursor before its underlying inventory anchor");
        Check(Calls("StorageNavigation","OnDisable","Hidden")&&Calls("StorageNavigation","Hidden","Restore")&&Calls("StorageNavigation","OnDestroy","Restore"),"cross-panel links restore when pages hide or QoL unloads");
        Check(Calls("StorageNavigation","BuildDestinations","Nearest")&&Calls("StorageNavigation","BuildDestinations","Edge"),"production navigation uses tested spatial edge matching");
        Check(Calls("StorageNavigation","LateUpdate","SameTargets")&&Calls("StorageNavigation","LateUpdate","BuildDestinations")
            &&!Calls("StorageNavigation","Hidden","BuildDestinations"),"reopened pages compare their selectable slots and positions before rebuilding destinations");
        Check(Calls("StorageNavigation","LateUpdate","ClearBetween"),"layout changes remove obsolete native links between the two panels before reconnecting");
        Check(Calls("StorageNavigation","Browse","ReadRightStick")&&Calls("StorageNavigation","Browse","WithHand")&&Calls("StorageNavigation","Browse","FocusUi"),"all inventory pages use calibrated stick and hand-aware grid math to focus the owning backpack");
        Check(Calls("StorageNavigationPatches","Shown","Mark")&&Calls("StorageNavigationPatches","Recipes","Mark")&&Calls("QolLayoutRefresh","Reflow","Mark"),"generic game-page show, crafting filter and layout changes invalidate shared navigation");
        Check(Calls("HudControllerBrowser","Tick","WithHand")&&Calls("HudControllerBrowser","Select","Slot"),"HUD hand navigation selects the native separate hand slot");
        Check(Calls("HudControllerBrowser","Tick","TryStow")&&Calls("ItemPointerFilter","Click","TryStow")
            &&Calls("HeldItemStow","TryStow","SetEquippedItem"),"gamepad and mouse use the native equip path to stow the HUD hand");
        Check(Calls("StorageSubmitPatches","Submit","Activate")&&Calls("StorageUiAccess","Primary","PointerClick")
            &&!Calls("StorageSubmitPatches","Submit","HandleHandSubmit")&&!Calls("StorageSubmitPatches","Submit","TryStow"),
            "normal storage confirmation and mouse click retain the existing routes");
        Check(Calls("ItemTrackingInput","TryResolve","get_TrackingItem")&&Calls("ItemTrackingInput","TryResolve","TrackingItemAt"),"topmost item-detail surfaces and crafting ingredient slots both supply tracking targets");
        Check(!Calls("StorageNavigation","Browse","Write")&&!Calls("StorageNavigation","Browse","Connect"),"right-stick browsing does not rewrite left-stick cross-panel navigation");
        Check(Calls("HudControllerPatches","Prepare","Advance")&&Method("HudControllerPatches","Prepare").Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.DeclaringType.Name=="StorageNavigation"&&m.Name=="Advance"),"workbench navigation prepares before native UI movement and submission");
        var tick=Method("HudControllerBrowser","Tick").Body.Instructions;
        Check(Calls("BackpackHud","Adjust","Clear")&&!Calls("BackpackHud","Adjust","WireNavigation"),"HUD population clears native direction paths instead of wiring a second browser");
        Check(Calls("InventoryPaging","WireNavigation","WireNavigation"),"open inventory panels retain their original native direction connections");
        Check(tick.Any(i=>i.Operand is MethodReference m&&m.Name=="ReadRightStick")&&tick.Any(i=>i.Operand is MethodReference m&&m.DeclaringType.Name=="HudBrowseMath"&&m.Name=="WithHand")&&tick.Any(i=>i.Operand is MethodReference m&&m.DeclaringType.Name=="HudBrowseMath"&&m.Name=="Cycle"),"right stick and shoulder polling still calculate destinations independently of native navigation links");
        var focus=Method("HudControllerBrowser","Select").Body.Instructions;
        Check(focus.Any(i=>i.Operand is MethodReference m&&m.Name=="FocusUi")&&!tick.Concat(focus).Any(i=>i.Operand is MethodReference m&&(m.Name.StartsWith("FindSelectable")||m.Name=="get_navigation"||m.Name=="OnMove")),"HUD polling directly focuses its computed slot without using direction connections");
        int equip=tick.ToList().FindIndex(i=>i.Operand is string value&&value=="OnItemClicked");
        Check(equip>=0&&tick.Skip(equip).TakeWhile(i=>i.OpCode.Code!=Mono.Cecil.Cil.Code.Ret).Any(i=>i.Operand is MethodReference m&&m.Name=="Exit")&&!tick.Skip(equip).TakeWhile(i=>i.OpCode.Code!=Mono.Cecil.Cil.Code.Ret).Any(i=>i.Operand is MethodReference m&&m.Name=="Select"),"HUD confirmation exits instead of selecting another item");
        int drop=tick.ToList().FindLastIndex(i=>i.Operand is MethodReference m&&m.Name=="DropInventoryItem");
        Check(drop>=0&&tick.Skip(drop).TakeWhile(i=>i.OpCode.Code!=Mono.Cecil.Cil.Code.Ret).Any(i=>i.Operand is MethodReference m&&m.Name=="Exit"),"a completed long drop exits HUD browsing");
        Check(Calls("HudControllerBrowser","Exit","Reset")&&Calls("HudControllerBrowser","Exit","FocusUi"),"HUD exit rearms its business gestures and releases normal UI focus");
        Check(Calls("DeskLeftClick","PointerClick","Activate")&&Calls("StorageSubmitPatches","Submit","Activate"),"mouse click and native confirmation share the validated smart transfer implementation");
        Check(Calls("StorageSubmitPatches","Submit","ShouldSelectableAcceptSubmit")&&!Calls("StorageSubmitPatches","Submit","OnPointerClick")&&!Calls("StorageSubmitPatches","Submit","Invoke"),"submission respects native ownership without generating a second pointer or click event");
        Check(Calls("DeskLeftClick","Activate","Owned")&&Calls("DeskLeftClick","Activate","DoesPlayerOwnQuestItem")&&Calls("DeskLeftClick","Activate","Calculate"),"shared smart transfer retains ownership, quest and destination routing checks");
        Check(Calls("StorageSubmitPatches","Submit","Arm")&&Calls("StorageTransferFocus","LateUpdate","HasSpecificItem")&&Calls("StorageTransferFocus","LateUpdate","GetHiddenItemByViewID")&&Calls("StorageTransferFocus","LateUpdate","FocusUi"),"smart and native submissions share authoritative exact-item focus recovery");
        Check(Calls("ItemTooltipFooter","Measure","Measure")&&Calls("CraftIngredientNames","SetRecipe","Measure"),"item and crafting footers both measure appended hints instead of overwriting native text");
        Check(Calls("ItemActionHints","Measure","Action")&&Calls("ItemActionHints","Measure","SetText")&&Calls("ItemActionHints","Measure","Height")
            &&Calls("ItemPromptLayout","Height","Measure")&&Calls("TooltipTextMeasurements","Measure","GetPreferredHeight"),"additional hints use current bindings, native markup and cached wrapped text measurement");
        Check(Calls("ItemTooltipFooter","Restore","Hide")&&Calls("ItemTooltipDetails","Stop","Destroy")&&Calls("CraftIngredientNames","Stop","Destroy"),"added hint objects hide on pooled release and are removed when QoL stops");
        Check(Calls("ItemTooltipDetails","LateUpdate","DeviceChanged")&&Calls("CraftIngredientNames","LateUpdate","DeviceChanged"),"both tooltip types reflow appended rows when switching device");
        Check(Calls("HudControllerPatches","Update","ConsumesMouse")&&Calls("HudControllerPatches","Update","Advance")&&Calls("HudControllerPatches","Prepare","Advance")&&Calls("InventoryDiscardPatches","HudClick","ConsumesMouse"),"HUD and UI updates prepare quick-use before native equipment processing");
        Check(Calls("StorageNavigation","BuildDestinations","Entrance")&&Calls("ItemActionHints","Measure","PlaceLabel"),"production navigation and additional prompts use the regression-tested entrance and centered row placement");
        var preparation=Method("StorageNavigation","Advance").Body.Instructions.Where(i=>i.Operand is MethodReference).Select(i=>(MethodReference)i.Operand).ToList();
        Check(preparation.FindIndex(m=>m.Name=="LateUpdate")>=0&&preparation.FindIndex(m=>m.Name=="LateUpdate")<preparation.FindIndex(m=>m.Name=="Browse"),"invalidated links rebuild before native UI navigation can read them");
        Check(Calls("InventoryPaging","Apply","RefreshContents")&&Calls("InventoryPaging","RefreshContents","WireNavigation")
            &&Calls("InventoryPaging","WireNavigation","set_selectOnUp"),"backpack content refresh retains layout-aware hand routing when the grid geometry changes");
        Check(!Calls("InventoryPaging","RefreshContents","Bind")&&!Calls("InventoryPaging","RefreshContents","Expand")
            &&Calls("PagingPatches","ClearContents","ClearExpandedContents"),"expanded backpack contents can clear and refill without losing the existing slot callbacks");
        Check(!Calls("NativePocketPreview","Shown","Paint")&&Calls("NpcInspectionPatches","ProjectPockets","Paint")
            &&Calls("NativePocketPreview","Paint","PrepareSlots")&&!Calls("NativePocketPreview","Paint","WireNavigation"),"read-only pocket contents are filled once and reuse their slot layout");
        Check(Calls("HudControllerBrowser","Valid","CanFocus")&&Calls("StorageNavigation","Valid","CanFocus")&&Calls("StorageNavigation","Collect","CanFocus")
            &&!Calls("InventorySlotNavigation","CanFocus","GetLinkedItem"),"HUD and storage focus depend on visible buttons, independent of slot contents");
        Check(Calls("StorageSubmitPatches","Submit","IsEmptyButton")&&Calls("InventorySlotNavigation","Click","IsEmptyButton")
            &&Calls("InventoryDiscardInput","HiddenButtonDown","EmptySelection")&&Calls("HudControllerBrowser","Tick","Owned"),"empty slots can be selected without dispatching item actions");
        Check(!Calls("InventoryPaging","Fill","IsInteractable")&&Calls("BackpackHud","Adjust","SameSlots")
            &&!Calls("NativePocketPreview","Paint","IsInteractable"),"content changes do not request grid navigation rewiring");
        Check(Calls("PagingPatches","Populate","Capture")&&Calls("PagingPatches","RestoreFocus","Restore"),"native and expanded population both preserve focus and normalize unselected hand visuals");
        var markMenu=assembly.MainModule.Types.Single(t=>t.Name=="StorageNavigation").Methods.Single(m=>m.Name=="Mark"&&m.Parameters[0].ParameterType.Name=="GameMenuBehaviour");
        Check(markMenu.Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="Register")&&Calls("StorageNavigation","OnEnable","Register"),"cloned navigation components register their own menu rather than retaining an unregistered shell");
        Check(Calls("LiveCapacity","RefreshInterfaces","BeforeRefresh")&&Calls("LiveCapacity","RefreshInterfaces","AfterRefresh"),"capacity refresh clears stale cross-panel links and rebuilds all open local menus");
        Check(Calls("SplitScreenInventoryPatches","HudBefore","Prepare")&&Calls("SplitScreenInventoryPatches","MenuBefore","Prepare"),"both native split-screen cloning flows normalize their source hierarchy");
        Check(Calls("SplitScreenInventoryPatches","HudFinished","Finished")&&Calls("SplitScreenInventoryPatches","MenuFinished","Finished"),"each cloning flow has its own finalizer to restore the source and new screens");
        Check(Calls("SplitScreenInventory","Prepare","PrepareClone")&&Calls("NativeInventoryState","PrepareClone","Retire"),"expanded slots leave the hierarchy before cloning without destroying a native object inside camera event dispatch");
        Check(!Calls("DeskTabs","PrepareClone","SetMenuBodies"),"removing generated clone pages never hides or switches unrelated crafting/self pages");
        Check(Calls("InventoryUiLifetime","Retire","Destroy")&&!Calls("InventoryUiLifetime","Retire","DestroyImmediate")&&Calls("InventoryUiLifetime","Retire","SetParent"),"retired UI leaves the copy hierarchy immediately but native destruction waits until the frame boundary");
        Check(Calls("DeskLayout","TrimCloneSlots","Retire")&&Calls("DeskTabs","PrepareClone","Retire")&&Calls("InventoryPaging","ResetAll","Retire"),"all expanded slots, generated desk pages and backpack shells share event-safe retirement");
        Check(Calls("MultiTagInput","CanWorld","AllowsWorld")&&Calls("GameplayInputContext","AllowsWorld","IsArea"),"custom multitags use the framework operation area");
        using(var ui=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data/Managed/UnityEngine.UI.dll"))){
            var selectable=ui.MainModule.Types.Single(t=>t.Name=="Selectable");
            var clear=selectable.Methods.Single(m=>m.Name=="InstantClearState");
            var updateState=selectable.Methods.Single(m=>m.Name=="UpdateSelectionState");
            var transition=selectable.Methods.Single(m=>m.Name=="InternalEvaluateAndTransitionToSelectionState");
            Check(clear.Parameters.Count==0,"the game's UI exposes the native visual reset without synthesized deselection events");
            Check(updateState.Parameters.Count==1&&updateState.Parameters[0].ParameterType.Name=="BaseEventData"&&transition.Parameters.Count==1&&transition.Parameters[0].ParameterType.MetadataType==MetadataType.Boolean,"selection recomputation and repaint match the actual native UI signatures");
            Check(!clear.Body.Instructions.Any(i=>i.OpCode.Code==Mono.Cecil.Cil.Code.Stfld&&i.Operand is FieldReference f&&f.Name=="m_CurrentSelectionState"),"native InstantClearState really leaves the cached selection enum untouched");
            Check(updateState.Body.Instructions.Any(i=>i.OpCode.Code==Mono.Cecil.Cil.Code.Stfld&&i.Operand is FieldReference f&&f.Name=="m_CurrentSelectionState")&&transition.Body.Instructions.Any(i=>i.Operand is FieldReference f&&f.Name=="m_CurrentSelectionState"),"native recomputation resets the same cached state that later property refreshes paint");
        }
        using var native=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data/Managed/Assembly-CSharp.dll"));
        var module=native.MainModule.Types.Single(t=>t.FullName=="Rewired.Integration.UnityUI.RewiredStandaloneInputModule");
        Check(module.Methods.Any(m=>m.Name=="GetRawMoveVector")&&module.Methods.Any(m=>m.Name=="SendSubmitEventToSelectedObject"),"installed game exposes the scoped native UI hook targets");
        var player=native.MainModule.Types.Single(t=>t.Name=="Player");
        Check(player.Fields.Any(f=>f.Name=="m_bCharacterTargettingEnabled"),"lock-on priority reads the real native player state");
        var baseMenu=native.MainModule.Types.Single(t=>t.Name=="BaseMenuBehaviour");
        var nativeSlot=native.MainModule.Types.Single(t=>t.Name=="InventoryItem");
        Check(nativeSlot.Methods.Single(m=>m.Name=="Start").Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="Combine")&&nativeSlot.Methods.Single(m=>m.Name=="OnDestroy").Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="Remove"),"installed native inventory items subscribe at Start and unsubscribe during OnDestroy");
        Check(nativeSlot.Methods.Single(m=>m.Name=="ResetTooltip").Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="get_isActiveAndEnabled"),"native stale callbacks access exactly the destroyed behaviour property reported in the join log");
        foreach(var type in new[]{"HUDMenuFlow","InGameMenuFlow"})
            Check(native.MainModule.Types.Single(t=>t.Name==type).Methods.Any(m=>m.Name=="CheckMenuInstances"&&m.Parameters.Count==0),"split-screen hook matches installed native flow "+type);
        Check(baseMenu.Methods.Single(m=>m.Name=="Update").Body.Instructions.Count(i=>i.Operand is MethodReference m&&m.Name=="GetButtonUp")==1,"menu cancel transpiler matches the real native reader count");
        Check(!assembly.MainModule.Types.Any(t=>t.Name=="HudInputIsolationPatches"||t.Name=="TooltipControllerPatches"),"native area interception belongs to ModMenu instead of QoL");
        Check(Calls("TooltipControllerBrowser","Tick","ReadRightStick")&&Calls("TooltipControllerBrowser","Tick","Resolve"),"right stick navigates tooltips and recipe data-only cells are valid anchors");
        Check(Calls("NativeRecipeSlotStyle","Read","get_highlightedSprite")&&Calls("ItemTooltipCard","SelectController","set_overrideSprite")&&!Calls("ItemTooltipCard","SelectController","AddComponent"),"tooltip cells use the native selection sprite and tint instead of an outline component");
        Check(player.Methods.Single(m=>m.Name=="OwnerFixedUpdate").Body.Instructions.Count(i=>i.Operand is MethodReference m&&m.Name=="GetAxis")==4,"movement isolation matches the four native axis readers without skipping the fixed update");
        Console.WriteLine(count+" inventory controller checks passed (gestures/geometry/IL; no Unity runtime).");
    }
}
