using TE2_Qol;
using UnityEngine;

static class JoinDispatchChecks
{
    internal static void Run(Action<bool,string> check)
    {
        // A faithful counterexample: OnDestroy removes the subscription from the
        // field, but the delegate already executing still contains that callback.
        var oldCamera=new CameraManager();var oldSlot=new GameObject().AddComponent<InventoryItem>();bool oldSelected=false;
        oldCamera.OnTargetsUpdated+=()=>Object.DestroyImmediate(oldSlot.gameObject);
        oldSlot.BindTargets(oldCamera);oldCamera.OnTargetsUpdated+=()=>oldSelected=true;
        bool failed=false;try{oldCamera.OnTargetsUpdated();}catch(InvalidOperationException){failed=true;}
        check(failed&&!oldSelected,"immediate destruction reproduces the logged exception and interrupts the selection-menu continuation despite OnDestroy unsubscription");

        foreach(bool hud in new[]{true,false}){
            var root=new GameObject();Component owner=hud?root.AddComponent<PlayerInventoryHUD>():root.AddComponent<PlayerInventoryMenu>();
            int native=hud?6:7;string field=hud?"m_ExpandItemList":"m_InventoryItems";
            TestUi.Populate(owner,native);NativeInventoryState.Capture(owner,root.transform);TestUi.Populate(owner,hud?18:19);
            var extras=TestUi.Slots(owner).Skip(native).ToArray();var camera=new CameraManager();bool selected=false;int originalSlots=0;
            camera.OnTargetsUpdated+=()=>{NativeInventoryState.PrepareClone(owner,field);originalSlots=TestUi.Slots(owner).Length;};
            foreach(var slot in extras)slot.BindTargets(camera);
            camera.OnTargetsUpdated+=()=>selected=true;
            camera.OnTargetsUpdated();
            check(selected,"joining proceeds to selection after the actual production clone preparation runs inside camera target dispatch");
            check(originalSlots==native,"retired slots are excluded immediately, before the source hierarchy is copied");
            check(extras.All(slot=>slot.ResetCalls==1&&!slot.gameObject.Destroyed&&!slot.gameObject.activeInHierarchy&&slot.transform.parent==null),"the captured native callbacks see inactive living objects, not destroyed components");
            check(LiveCapacity.SceneObjects<InventoryItem>().All(slot=>!extras.Contains(slot)),"same-frame capacity/interface enumeration cannot revive slots queued for destruction");
            Object.EndFrame();
            check(extras.All(slot=>slot.gameObject.Destroyed),"retired expanded slots are physically destroyed at the frame boundary");
            int reads=extras.Sum(slot=>slot.ResetCalls);selected=false;camera.OnTargetsUpdated();
            check(selected&&extras.Sum(slot=>slot.ResetCalls)==reads,"OnDestroy unsubscription prevents stale callbacks on later camera changes");
        }

        var page=new GameObject();var pageSlot=new GameObject().AddComponent<InventoryItem>();pageSlot.transform.SetParent(page.transform,false);
        var pageCamera=new CameraManager();bool pageSelection=false;
        pageCamera.OnTargetsUpdated+=()=>InventoryUiLifetime.Retire(page);pageSlot.BindTargets(pageCamera);pageCamera.OnTargetsUpdated+=()=>pageSelection=true;
        pageCamera.OnTargetsUpdated();
        check(pageSelection&&pageSlot.ResetCalls==1&&!pageSlot.gameObject.Destroyed&&!pageSlot.gameObject.activeInHierarchy,"retiring a generated desk page also keeps its descendant callbacks alive through the same dispatch");
        check(InventoryUiLifetime.IsRetiring(pageSlot)&&!LiveCapacity.SceneObjects<InventoryItem>().Contains(pageSlot),"children of a retired page are excluded from same-frame refresh even without a marker on each slot");
        Object.EndFrame();pageSelection=false;pageCamera.OnTargetsUpdated();
        check(pageSelection&&pageSlot.gameObject.Destroyed&&pageSlot.ResetCalls==1,"page descendants unsubscribe when the queued page destruction completes");
    }
}
