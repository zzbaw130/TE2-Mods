using System;
using HarmonyLib;
using UnityEngine;
using PhotonHash=ExitGames.Client.Photon.Hashtable;

namespace TE2_Qol
{
    internal static class MultiplayerPatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(T17NetRoomGameView),"OnPhotonCustomRoomPropertiesChanged")]
        private static void RoomChanged(){MultiplayerSession.Ensure();}
        [HarmonyPostfix,HarmonyPatch(typeof(T17NetManager),"OnMasterClientSwitched")]
        private static void MasterChanged(){MultiplayerSession.Ensure();}
        [HarmonyPostfix,HarmonyPatch(typeof(T17NetManager),"OnLeftRoom")]
        private static void LeftRoom(){MultiplayerSession.Ensure();}
        [HarmonyPostfix,HarmonyPatch(typeof(T17NetManager),"OnJoinedRoom")]
        private static void JoinedRoom(){MultiplayerSession.Ensure();}

        [HarmonyPrefix,HarmonyPatch(typeof(ItemManager),"SendLoadDataToClientRPC")]
        private static bool SendInventory(ItemManager __instance,PhotonPlayer player)
        {return MultiplayerSession.CanSendItems(__instance,player);}
        [HarmonyPrefix,HarmonyPatch(typeof(ItemManager),"RPC_RequestStateResponce_Yes")]
        private static bool ReceiveInventory(ItemManager __instance,long[] itemData,int[] trackedItemData,PhotonMessageInfo info)
        {return MultiplayerSession.CanReceiveItems(__instance,itemData,trackedItemData,info);}

        [Serializable] private sealed class SnapshotExtension {public string TE2_Qol;}
        [HarmonyPostfix,HarmonyPatch(typeof(ItemManager),"CreateSnapshot")]
        private static void SaveInventory(ref string __result)
        {
            if(string.IsNullOrEmpty(__result))return;
            string extra=JsonUtility.ToJson(new SnapshotExtension{TE2_Qol=MultiplayerSession.SavePayload()});
            int end=__result.LastIndexOf('}');
            if(end>=0)__result=__result.Insert(end,","+extra.Substring(1,extra.Length-2));
        }
        [HarmonyPrefix,HarmonyPatch(typeof(ItemManager),"DeserializeSave")]
        private static void LoadInventory(string serializedData)
        {
            if(string.IsNullOrEmpty(serializedData))return;
            MultiplayerSession.Ensure();
            if(!MultiplayerSession.IsGuest)InventorySnapshotBackup.Capture(serializedData);
            var saved=JsonUtility.FromJson<SnapshotExtension>(serializedData);
            if(saved!=null)MultiplayerSession.RestorePayload(saved.TE2_Qol);
        }
        [HarmonyPrefix,HarmonyPatch(typeof(ItemManager),"DeserializeItems")]
        private static void BeforeItems(out bool __state)
        {MultiplayerSession.Ensure();MultiplayerSession.ApplyContainers();ContainerCapacity.BeginRestore();__state=true;}
        [HarmonyFinalizer,HarmonyPatch(typeof(ItemManager),"DeserializeItems")]
        private static Exception AfterItems(bool __state,Exception __exception)
        {if(__state)ContainerCapacity.EndRestore();return __exception;}
        [HarmonyPrefix,HarmonyPatch(typeof(ItemContainer),"LOCAL_AddItemToContainer")]
        private static void AddToContainer(ItemContainer __instance,bool bHidden)
        {ContainerCapacity.BeforeAdd(__instance,bHidden);}
        [HarmonyPostfix,HarmonyPatch(typeof(PrisonSnapshotIO),"ResetIOData")]
        private static void ResetPrison(){MultiplayerSession.ResetSaveProfile();}
    }

    // NetworkingPeer is internal. Harmony's string attribute uses Type.GetType on this
    // runtime, which does not search Assembly-CSharp and used to abort every save hook.
    // Resolve it from Photon's known assembly; keep packet hooks separate from saving.
    [HarmonyPatch]
    internal static class SendingRpcPatches
    {
        [HarmonyTargetMethod] private static System.Reflection.MethodBase TargetMethod()
        {return typeof(PhotonNetwork).Assembly.GetType("NetworkingPeer",true).GetMethod("OpRaiseEvent",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);}
        [HarmonyPrefix] private static void Sending(byte eventCode,object customEventContent)
        {MultiplayerSession.AttachRpc(eventCode,customEventContent);}
    }
    [HarmonyPatch]
    internal static class ReceivingRpcPatches
    {
        [HarmonyTargetMethod] private static System.Reflection.MethodBase TargetMethod()
        {return typeof(PhotonNetwork).Assembly.GetType("NetworkingPeer",true).GetMethod("ExecuteRpc",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);}
        [HarmonyPrefix] private static bool Receiving(PhotonHash rpcData,PhotonPlayer sender)
        {return MultiplayerSession.ReceiveRpc(rpcData,sender);}
    }

    internal static class ReplicatedInventoryPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(ItemContainer),"RPC_AddItem")]
        private static void Add(ItemContainer __instance,out bool __state)
        {ContainerCapacity.BeginReplicated(__instance,1);__state=true;}
        [HarmonyPrefix,HarmonyPatch(typeof(ItemContainer),"RPC_MoveItemToAnotherContainer")]
        private static void Move(int iItemContainerViewId,out bool __state)
        {ContainerCapacity.BeginReplicated(T17NetView.Find<ItemContainer>(iItemContainerViewId),1);__state=true;}
        [HarmonyPrefix,HarmonyPatch(typeof(ItemContainer),"RPC_MoveItemsToAnotherContainer")]
        private static void MoveMany(int iItemContainerViewId,int[] iItemViewIds,int[] iInToHiddenViewIds,out bool __state)
        {
            ContainerCapacity.BeginReplicated(T17NetView.Find<ItemContainer>(iItemContainerViewId),
                (iItemViewIds!=null?iItemViewIds.Length:0)+(iInToHiddenViewIds!=null?iInToHiddenViewIds.Length:0));__state=true;
        }
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInteraction),"RPC_MoveEquipedItemToContainer")]
        private static void Equipped(int destID,out bool __state)
        {ContainerCapacity.BeginReplicated(T17NetView.Find<ItemContainer>(destID),1);__state=true;}
        [HarmonyPrefix,HarmonyPatch(typeof(ItemManager),"RPC_GiftItems")]
        private static void Gift(int receiverID,int[] itemViewIDs,out bool __state)
        {
            var receiver=T17NetView.Find<Character>(receiverID);
            ContainerCapacity.BeginReplicated(receiver!=null?receiver.m_ItemContainer:null,itemViewIDs!=null?itemViewIDs.Length:1);__state=true;
        }
        [HarmonyFinalizer,HarmonyPatch(typeof(ItemContainer),"RPC_AddItem")]
        private static Exception AddApplied(bool __state,Exception __exception){return Applied(__state,__exception);}
        [HarmonyFinalizer,HarmonyPatch(typeof(ItemContainer),"RPC_MoveItemToAnotherContainer")]
        private static Exception MoveApplied(bool __state,Exception __exception){return Applied(__state,__exception);}
        [HarmonyFinalizer,HarmonyPatch(typeof(ItemContainer),"RPC_MoveItemsToAnotherContainer")]
        private static Exception ManyApplied(bool __state,Exception __exception){return Applied(__state,__exception);}
        [HarmonyFinalizer,HarmonyPatch(typeof(PlayerInteraction),"RPC_MoveEquipedItemToContainer")]
        private static Exception EquippedApplied(bool __state,Exception __exception){return Applied(__state,__exception);}
        [HarmonyFinalizer,HarmonyPatch(typeof(ItemManager),"RPC_GiftItems")]
        private static Exception GiftApplied(bool __state,Exception __exception){return Applied(__state,__exception);}
        private static Exception Applied(bool __state,Exception __exception)
        {if(__state)ContainerCapacity.EndRestore();return __exception;}
    }
}
