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
        var tip=new GameObject().transform;tip.SetParent(menu,false);tip.localScale=new(1,1,1);
        float early=NativeInventoryPanels.BoundsIn(tip,recipe).width;
        tip.SetParent(overlay,true);tip.localScale=new(1,1,1);
        float settled=NativeInventoryPanels.BoundsIn(tip,recipe).width;
        check(Math.Abs(early-settled)>1,"fixture reproduces different card dimensions when measured before or after overlay placement");
        tip.SetParent(menu,true);tip.localScale=new(1,1,1);
        tip.SetParent(overlay,true);tip.localScale=new(1,1,1);
        check(Math.Abs(NativeInventoryPanels.BoundsIn(tip,recipe).width-settled)<.001f,"preparing final parent and split scale gives first/pool display identical card measurements");
    }
}
