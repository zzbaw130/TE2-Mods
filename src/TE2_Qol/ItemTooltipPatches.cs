using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine.EventSystems;

namespace TE2_Qol
{
    internal static class ItemTooltipPatches
    {
        private static readonly FieldInfo TooltipField=AccessTools.Field(typeof(InventoryItem),"m_MyTooltip");
        private static T17ItemTooltip Tooltip(InventoryItem slot){return TooltipField.GetValue(slot) as T17ItemTooltip;}
        internal static bool Owns(InventoryItem slot,T17ItemTooltip tooltip){return Tooltip(slot)==tooltip;}

        [HarmonyPostfix,HarmonyPatch(typeof(InventoryItem),"Awake")]
        internal static void InstallHitFilter(InventoryItem __instance)
        {
            var filter=__instance.GetComponent<ItemTooltipUnderlayFilter>();
            if(filter==null)filter=__instance.gameObject.AddComponent<ItemTooltipUnderlayFilter>();
            filter.Initialize(__instance);
        }
        [HarmonyPrefix,HarmonyPatch(typeof(T17Button),"OnPointerExit")]
        private static void PointerExited(PointerEventData eventData)
        {if(eventData!=null)ItemTooltipDetails.ObservePointer(eventData.position);}

        [HarmonyPrefix,HarmonyPatch(typeof(InventoryItem),"DisplayToolTip")]
        private static bool BeforeDisplay(InventoryItem __instance,out bool __state)
        {
            __state=!ItemTooltipDetails.BlocksInventoryHover(__instance);
            if(!__state)return false;
            var tooltip=Tooltip(__instance);var view=tooltip!=null?tooltip.GetComponent<ItemTooltipDetails>():null;
            if(view!=null&&view.CanReuseNative(__instance)){__state=false;return false;}
            if(view!=null){view.Suspended=true;view.RestoreLayout();}
            return true;
        }
        [HarmonyPostfix,HarmonyPatch(typeof(InventoryItem),"DisplayToolTip")]
        private static void Displayed(InventoryItem __instance,bool __state){if(__state)Update(__instance,true);}
        [HarmonyPrefix,HarmonyPatch(typeof(InventoryItem),"UpdateToolTipInfo")]
        private static bool BeforeUpdate(InventoryItem __instance,out bool __state)
        {
            var tooltip=Tooltip(__instance);var view=tooltip!=null?tooltip.GetComponent<ItemTooltipDetails>():null;
            __state=view==null||!view.CanReuseNative(__instance);return __state;
        }
        [HarmonyPostfix,HarmonyPatch(typeof(InventoryItem),"UpdateToolTipInfo")]
        private static void Updated(InventoryItem __instance,bool __state){if(__state)Update(__instance,false);}
        private static void Update(InventoryItem slot,bool display)
        {
            try
            {
                var tooltip=Tooltip(slot);if(tooltip==null||!tooltip.gameObject.activeInHierarchy)return;
                var view=tooltip.GetComponent<ItemTooltipDetails>();
                if(!display&&(view==null||!view.IsOwner(slot)))return;
                var item=ItemTargetData.Resolve(slot);
                if(item==null){if(view!=null)view.Release();return;}
                if(view==null)view=tooltip.gameObject.AddComponent<ItemTooltipDetails>();
                view.Bind(tooltip,slot,item,ItemTooltipContext.Resolve(slot));
            }
            catch(Exception e){Plugin.Log.LogError("[item tooltip] "+e);}
        }
        [HarmonyPrefix,HarmonyPatch(typeof(InventoryItem),"HideToolTip")]
        private static bool Hiding(InventoryItem __instance,T17Button sender)
        {
            var tooltip=Tooltip(__instance);var view=tooltip!=null?tooltip.GetComponent<ItemTooltipDetails>():null;
            return view==null||!view.KeepOnNativeHide();
        }
        [HarmonyPostfix,HarmonyPatch(typeof(T17TooltipManager),"ReleaseTooltip")]
        private static void Released(T17ItemTooltip tooltip)
        {if(tooltip!=null){var view=tooltip.GetComponent<ItemTooltipDetails>();if(view!=null)view.Release();}}

        [HarmonyPostfix,HarmonyPatch(typeof(ItemContainerManager),"AddItemContainer")]
        private static void ContainerAdded(ItemContainer itemContainer){ItemKnowledgeCatalog.ContainerChanged(itemContainer);}
        [HarmonyPostfix,HarmonyPatch(typeof(ItemContainerManager),"RemoveItemContainer")]
        private static void ContainerRemoved(ItemContainer itemContainer){ItemKnowledgeCatalog.ContainerChanged(itemContainer);}
        [HarmonyPostfix,HarmonyPatch(typeof(ItemContainer),"ApplyContainerConfig")]
        private static void ContainerConfigured(ItemContainer __instance){ItemKnowledgeCatalog.ContainerChanged(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(CraftManager),"CreateLiveList")]
        private static void RecipesCreated(){ItemKnowledgeCatalog.Invalidate();}
        [HarmonyPostfix,HarmonyPatch(typeof(CraftManager),"DestroyLiveList")]
        private static void RecipesDestroyed(){ItemKnowledgeCatalog.Stop();TooltipTextMeasurements.Clear();}
        [HarmonyPostfix,HarmonyPatch(typeof(VendorManager),"ApplyConfigData")]
        private static void VendorsConfigured(){ItemKnowledgeCatalog.Invalidate();}
        [HarmonyPostfix,HarmonyPatch(typeof(ItemProcessorBase),"SetInputOutputItemTypes")]
        private static void ProcessorConfigured(){ItemKnowledgeCatalog.Invalidate();}
        [HarmonyPostfix,HarmonyPatch(typeof(MultistageItemConverter),"SetInputOutputItemTypes")]
        private static void ConverterConfigured(){ItemKnowledgeCatalog.Invalidate();}
        [HarmonyPostfix,HarmonyPatch(typeof(CookingJob),"Init")]
        private static void CookingConfigured(){ItemKnowledgeCatalog.Invalidate();}
        [HarmonyPostfix,HarmonyPatch(typeof(InteractiveObjectManager),"AddInteracteractiveObject")]
        private static void InteractionAdded(InteractiveObject interactiveObject)
        {
            if(interactiveObject is FishingInteraction||interactiveObject is MultiStageTransferInteraction)
                ItemKnowledgeCatalog.Invalidate();
        }
        [HarmonyPostfix,HarmonyPatch(typeof(ItemManager),"SpecialInit")]
        private static void ItemDataInitialized(){ItemKnowledgeCatalog.Invalidate();}
        [HarmonyPostfix,HarmonyPatch(typeof(ItemManager),"BuildCreatePool")]
        private static void CustomItemDataInitialized(){ItemKnowledgeCatalog.Invalidate();}
    }
}
