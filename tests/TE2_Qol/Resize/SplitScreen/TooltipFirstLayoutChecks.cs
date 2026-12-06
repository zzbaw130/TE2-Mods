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
