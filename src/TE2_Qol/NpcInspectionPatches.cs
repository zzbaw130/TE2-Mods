using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
namespace TE2_Qol
{
    internal static class NpcInspectionPatches
    {
        private static readonly HashSet<Character> Starting=new HashSet<Character>();
        private static readonly FieldInfo TooMany=AccessTools.Field(typeof(TalkInteraction),"m_bTooManyQuests");
        private static readonly FieldInfo Delivered=AccessTools.Field(typeof(TalkInteraction),"m_bDeliveredSomething");
        private static readonly FieldInfo Actor=AccessTools.Field(typeof(BaseInventoryBehaviour),"m_InteractingPlayer");
        [HarmonyPostfix,HarmonyPatch(typeof(TalkInteraction),"AllowedToInteract")]
        private static void AllowInspection(TalkInteraction __instance,Character localCharacter,ref bool __result)
        {
            if(__result||!(localCharacter is Player)||!NpcTalkPages.Human(__instance.m_ThisCharacter))return;
            var npc=__instance.m_ThisCharacter;if(npc.GetIsKnockedOut())return;
            // Let native shop interaction win when there is no native quest talk.
            if(VendorManager.GetInstance()!=null&&VendorManager.GetInstance().IsVendor(npc))return;
            var ai=npc.GetComponent<AICharacter>();if(ai!=null&&ai.IsInCombatState())return;
            __result=true;
        }
        [HarmonyPrefix,HarmonyPatch(typeof(CharacterInventoryInteraction),"OnStartInteraction")]
        private static void InspectingCharacter(CharacterInventoryInteraction __instance,Character localCharacter)
        {
            var npc=__instance.m_ThisCharacter;
            if(npc!=null&&!npc.GetIsKnockedOut())NpcTalkPages.Prepare(localCharacter as Player,npc);
        }
        [HarmonyPrefix,HarmonyPatch(typeof(TalkInteraction),"OnStartInteraction")]
        private static void StartingTalk(TalkInteraction __instance,Character localCharacter,out bool __state)
        {
            __state=NpcTalkPages.Prepare(localCharacter as Player,__instance.m_ThisCharacter);
            if(__state)Starting.Add(__instance.m_ThisCharacter);
        }
        [HarmonyPostfix,HarmonyPatch(typeof(TalkInteraction),"OnStartInteraction")]
        private static void StartedTalk(TalkInteraction __instance,Character localCharacter,bool __state)
        {
            if(!__state||(bool)Delivered.GetValue(__instance)||!(bool)TooMany.GetValue(__instance))return;
            var player=localCharacter as Player;var npc=__instance.m_ThisCharacter;
            var kind=VendorManager.GetInstance()!=null&&VendorManager.GetInstance().IsVendor(npc)?InGameRootMenu.InGameMenuTypeToOpen.ShopInmate
                :npc!=null&&npc.m_CharacterRole==CharacterRole.Guard?InGameRootMenu.InGameMenuTypeToOpen.Guard:InGameRootMenu.InGameMenuTypeToOpen.Inmate;
            if(player!=null&&npc!=null&&player.ViewContainer(npc.m_ItemContainer,kind,0))
                TooMany.SetValue(__instance,false);
        }
        [HarmonyFinalizer,HarmonyPatch(typeof(TalkInteraction),"OnStartInteraction")]
        private static Exception TalkFinished(TalkInteraction __instance,Exception __exception)
        {Starting.Remove(__instance.m_ThisCharacter);return __exception;}
        [HarmonyPrefix,HarmonyPatch(typeof(SpeechManager),"SaySomething",new[]{typeof(Character),typeof(string),typeof(SpeechTone),typeof(float),typeof(int),typeof(int),typeof(bool),typeof(bool)})]
        private static bool SuppressNoQuestMessage(Character speaker,string textID)
        {return textID!="Text.Player.YouSeemTooBusy"||!Starting.Contains(speaker);}

        [HarmonyPrefix,HarmonyPatch(typeof(LootingMenu),"Show")]
        private static void BeforePreview(LootingMenu __instance)
        {var preview=__instance.GetComponent<NativePocketPreview>();if(preview!=null)preview.BeforeShow(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(LootingMenu),"Show")]
        private static void PreviewShown(LootingMenu __instance,bool __result)
        {var preview=__instance.GetComponent<NativePocketPreview>();if(__result&&preview!=null)preview.Shown(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(LootingMenu),"PopulatePocketsWithItemContainer")]
        private static void ProjectPockets(LootingMenu __instance,ItemContainer container)
        {var preview=__instance.GetComponent<NativePocketPreview>();if(preview!=null)preview.Paint(container);}
        [HarmonyPrefix,HarmonyPatch(typeof(LootingMenu),"Update")]
        private static bool PreviewReadOnly(LootingMenu __instance)
        {return __instance.GetComponent<NativePocketPreview>()==null;}
        [HarmonyPrefix,HarmonyPatch(typeof(LootingMenu),"OnItemRemovedEvent")]
        private static bool NotLooting(LootingMenu __instance)
        {return __instance.GetComponent<NativePocketPreview>()==null;}
        private static bool Block(BaseInventoryBehaviour inventory,ref bool result)
        {
            if(inventory.GetComponentInParent<NativePocketPreview>()==null&&!NativePocketPreview.IsOpen(Actor.GetValue(inventory) as Player))return true;
            result=true;return false;
        }
        [HarmonyPrefix,HarmonyPatch(typeof(BaseInventoryBehaviour),"OnItemClicked")]
        private static bool ItemClick(BaseInventoryBehaviour __instance,ref bool __result){return Block(__instance,ref __result);}
        [HarmonyPrefix,HarmonyPatch(typeof(BaseInventoryBehaviour),"OnHiddenItemClicked")]
        private static bool HiddenClick(BaseInventoryBehaviour __instance,ref bool __result){return Block(__instance,ref __result);}
        [HarmonyPrefix,HarmonyPatch(typeof(BaseInventoryBehaviour),"OnEquipedItemClicked")]
        private static bool HeldClick(BaseInventoryBehaviour __instance,ref bool __result){return Block(__instance,ref __result);}

        [HarmonyPrefix,HarmonyPatch(typeof(MapItemTracker),"Deserialize")]
        private static void VisibleSavedDiscovery(ref MapItemTracker.NetSaveData data)
        {data=NpcPocketKnowledge.OrdinarySnapshot(data);}
    }
}
