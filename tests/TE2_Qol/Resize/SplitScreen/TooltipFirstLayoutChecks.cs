using TE2_Qol;
using UnityEngine;

static class TooltipFirstLayoutChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var gate=new TooltipLayoutGate();var owner=new object();var item=new object();int passes=0;
        check(!gate.Reconcile(()=>passes++),"unopened tooltip performs no work");
        gate.Open(owner,item);
        check(gate.Reconcile(()=>{
            passes++;gate.Open(owner,item);
            check(!gate.Reconcile(()=>passes++),"internal tooltip rebind cannot recursively rebuild");
        })&&passes==1,"first display automatically reconciles once without changing focus");
        gate.Open(owner,item);
        check(!gate.Reconcile(()=>passes++),"unchanged selection does not rebuild every frame");
        gate.Open(owner,new object());check(gate.Reconcile(()=>passes++)&&passes==2,"same slot with a new item schedules its own correction");
        gate.Open(new object(),item);gate.Reset();
        check(!gate.Reconcile(()=>passes++),"closing before reconciliation cancels stale work");
        gate.Open(owner,item);check(gate.Reconcile(()=>passes++)&&passes==3,"pooled reuse of the same owner/item still gets its first-display pass");
        var second=new TooltipLayoutGate();second.Open(owner,item);gate.Reset();
        check(second.Reconcile(()=>passes++)&&passes==4,"other local player's tooltip lifecycle is independent");
        var layout=new TooltipLayoutGeometry{
            Parent=new object(),Scope=new object(),Player=owner,RecipeSlot=new object(),Font=new object(),
            Version=1,FontSize=16,RootWidth=300,LineSpacing=1,ParentRect=new Rect(0,0,990,565),
            SafeBounds=new Rect(0,0,960,540),RecipeRect=new Rect(0,0,55,55),
            ParentScale=new Vector3(.68f,.68f,1),ScopeScale=new Vector3(1,1,1),RecipeScale=new Vector3(1,1,1),
            RecipeGap=new Vector2(5,5),Language="zh-CN",Primary="OK",Secondary="Move",Cancel="Back",Craft=false
        };
        check(gate.NeedsLayout(layout,layout),"a new pooled view still measures the native layout on first display");
        gate.RememberLayout(layout);gate.Reset();
        check(!gate.NeedsLayout(layout,layout),"same pooled geometry skips the second full bind after reopening");
        var translated=layout;translated.SafeBounds=new Rect(50,18,960,540);
        check(!gate.NeedsLayout(layout,translated),"safe-zone translation only needs repositioning");
        var resized=layout;resized.SafeBounds=new Rect(0,0,480,540);
        check(gate.NeedsLayout(layout,resized),"a split viewport resize before first rendering still triggers full correction");
        var nextPlayer=layout;nextPlayer.Player=new object();
        check(gate.NeedsLayout(nextPlayer,nextPlayer),"recycling into a different player requires a fresh correction");
        var spaced=layout;spaced.RecipeGap=new Vector2(12,5);
        check(gate.NeedsLayout(layout,spaced),"settled recipe slot spacing participates in first-display correction");
        var rescaled=layout;rescaled.ParentScale=new Vector3(.4f,.4f,1);
        check(gate.NeedsLayout(layout,rescaled),"first display still corrects a late native menu scale change");
        var remapped=layout;remapped.Primary="Confirm";
        check(gate.NeedsLayout(remapped,remapped),"a different native prompt can change the footer geometry");

        // Counterexample: the native display parent is still the menu, whereas
        // the final tooltip overlay has a different inherited scale.
        var overlay=new GameObject().transform;
        var menu=new GameObject().transform;menu.SetParent(overlay,false);menu.localScale=new(.4f,.4f,1);
        var recipe=new GameObject().transform;recipe.SetParent(menu,false);recipe.sizeDelta=new(122,122);
        var tip=new GameObject().transform;tip.SetParent(menu,false);tip.localScale=new(1,1,1);tip.sizeDelta=new(300,160);
        float early=NativeInventoryPanels.BoundsIn(tip,recipe).width;
        tip.SetParent(overlay,true);var nativeWorld=PlayerViewport.ScreenBounds(tip);
        check(Math.Abs(NativeInventoryPanels.BoundsIn(tip,recipe).width-early)<.001f,"lifting to overlay must preserve inherited native scale and card measurement");
        tip.localScale=new(1,1,1);
        check(PlayerViewport.ScreenBounds(tip).width>nativeWorld.width*2,"fixture catches the previous bug: resetting overlay local scale enlarges the tooltip");
        var tooltip=tip.gameObject.AddComponent<BaseTooltip>();tip.sizeDelta=new(300,160);
        var label=new GameObject().transform;label.SetParent(tip,false);label.sizeDelta=new(100,24);
        var player= new GameObject().AddComponent<Player>();
        foreach(int count in new[]{1,2,3,4,3,2})foreach(int binding in Enumerable.Range(1,count)){
            CameraManager.Current.Count=count;player.m_PlayerCameraManagerBindingID=binding;
            menu.localScale=count==1?new(1,1,1):count==2||count==3&&binding==1?new(.68f,.68f,1):new(.4f,.4f,1);
            // Original game ordering is the comparison baseline, not a size cap
            // which would allow the wrong large native scale to pass.
            tip.SetParent(menu,false);tooltip.SetCameraBinding(binding);tooltip.SetLocalScaleSplit();
            var expected=PlayerViewport.ScreenBounds(tip);var expectedLabel=PlayerViewport.ScreenBounds(label);
            for(int repeat=0;repeat<3;repeat++){
                tip.localScale=new(.01f,.01f,1); // previous fitted/pool size
                TooltipNativeSpace.Place(tooltip,menu,overlay,player);
                check(tooltip.ScaleParent==menu&&tooltip.Binding==binding,"production helper applies original split scale under the original player's menu");
                check(Math.Abs(PlayerViewport.ScreenBounds(tip).width-expected.width)<.001f&&Math.Abs(PlayerViewport.ScreenBounds(label).height-expectedLabel.height)<.001f,"tooltip and text exactly match native inherited scale across 2/3/4 players and pooled refreshes");
            }
        }
    }
}
