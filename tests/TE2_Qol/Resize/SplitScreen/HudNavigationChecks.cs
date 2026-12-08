using TE2_Qol;
using UnityEngine;
using UnityEngine.UI;

static partial class Program
{
    static void HudNavigation()
    {
        foreach(int capacity in new[]{6,12,18})
        {
            var hud=Node<PlayerInventoryHUD>();var root=Node<Canvas>(hud.gameObject);
            hud.m_ExpandParent=root.gameObject;
            InventoryItem Slot(GameObject parent){var slot=Node<InventoryItem>(parent);slot.gameObject.AddComponent<Selectable>();return slot;}
            var native=Enumerable.Range(0,6).Select(_=>Slot(root.gameObject)).ToArray();
            var hand=Slot(hud.gameObject);hud.m_CurrentEquippedItem=hand;
            var other=Slot(hud.gameObject);var otherNav=new Navigation{mode=Navigation.Mode.Automatic,selectOnLeft=native[0].InteractableElement};other.InteractableElement.navigation=otherNav;
            var originals=new Dictionary<Selectable,Navigation>();
            foreach(var slot in native.Append(hand)){
                var nav=new Navigation{mode=Navigation.Mode.Automatic,selectOnLeft=native[0].InteractableElement,selectOnRight=hand.InteractableElement,selectOnUp=other.InteractableElement,selectOnDown=native[5].InteractableElement};
                slot.InteractableElement.navigation=nav;originals.Add(slot.InteractableElement,nav);
            }
            NativeInventoryState.Capture(hud,root.transform);
            var slots=native.Concat(Enumerable.Range(6,capacity-6).Select(_=>Slot(root.gameObject))).ToArray();hud.m_ExpandItemList=slots;
            foreach(var clone in slots.Skip(6))clone.InteractableElement.navigation=originals[native[0].InteractableElement];
            slots[capacity-1].gameObject.SetActive(false);
            HudSlotNavigation.Clear(hud);
            bool Isolated(InventoryItem slot){var n=slot.InteractableElement.navigation;return n.mode==Navigation.Mode.Explicit&&n.selectOnLeft==null&&n.selectOnRight==null&&n.selectOnUp==null&&n.selectOnDown==null;}
            Check(slots.Append(hand).All(Isolated),"all HUD slots, inactive clones and separate hand lose native movement paths, capacity="+capacity);
            Check(ReferenceEquals(hud.m_ExpandItemList,slots)&&ReferenceEquals(hud.m_CurrentEquippedItem,hand),"clearing navigation preserves the polling browser's item identities and indices, capacity="+capacity);
            Check(other.InteractableElement.navigation.Equals(otherNav),"unrelated descendants outside the HUD slot root retain navigation, capacity="+capacity);
            slots[0].InteractableElement.navigation=otherNav;HudSlotNavigation.Clear(hud);
            Check(slots.Append(hand).All(Isolated),"repopulation clears reintroduced links instead of trusting a stale slot cache, capacity="+capacity);
            NativeInventoryState.Restore(hud,"m_ExpandItemList");
            Check(originals.All(pair=>pair.Key.navigation.Equals(pair.Value)),"restore includes hand navigation outside the slot snapshot without overwriting the original baseline, capacity="+capacity);
            Check(hud.m_ExpandItemList.SequenceEqual(native)&&slots.Skip(6).All(s=>!s.gameObject.activeSelf),"restore returns exactly six original slots and hides expansion clones, capacity="+capacity);
            HudSlotNavigation.Clear(hud);NativeInventoryState.PrepareClone(hud,"m_ExpandItemList");
            Check(originals.All(pair=>pair.Key.navigation.Equals(pair.Value))&&root.GetComponentsInChildren<InventoryItem>(true).SequenceEqual(native),"split-screen cloning starts from original slots and hand navigation, capacity="+capacity);
            HudSlotNavigation.Clear(hud);
            Check(native.Append(hand).All(Isolated),"the original screen can resume polling-only HUD navigation after clone preparation, capacity="+capacity);
            NativeInventoryState.Forget(hud);UnityEngine.Object.DestroyImmediate(hud.gameObject);UnityEngine.Object.EndFrame();
        }
        Console.WriteLine(checks+" HUD navigation checks passed (production clearing/snapshots/clone restoration; engine boundary stubs, no Unity runtime).");
    }
}
