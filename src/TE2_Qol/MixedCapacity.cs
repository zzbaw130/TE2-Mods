using System.Collections.Generic;
using UnityEngine;
namespace TE2_Qol
{
    internal static class MixedCapacity
    {
        private static float _next;
        private static readonly Dictionary<int,ItemContainer> Pending=new Dictionary<int,ItemContainer>();
        internal static void Tick()
        {
            if(!QolPeers.Online||!PhotonNetwork.isMasterClient){Pending.Clear();return;}
            if(Time.realtimeSinceStartup<_next)return;_next=Time.realtimeSinceStartup+.5f;
            if(!QolPeers.HasUnsupported)return;
            var start=GlobalStart.GetInstance();
            if(start==null||start.GetMode()!=GlobalStart.GLOBALSTART_MODE.IN_LEVEL)return;
            var manager=ItemManager.GetInstance();var level=LevelScript.GetInstance();
            if(manager==null||!manager.DataInitialised||level==null||level.m_LevelItemContainer==null)return;
            MultiplayerSession.ForceNativeCapacity();
            foreach(var id in new List<int>(Pending.Keys))
            {var item=T17NetView.Find<Item>(id);if(item==null||item.m_ItemContainer!=Pending[id])Pending.Remove(id);}
            int dropped=0;
            foreach(var container in LiveCapacity.SceneObjects<ItemContainer>())
            {
                bool backpack=ContainerCapacity.IsPlayerBackpack(container),desk=ContainerCapacity.IsPlayerDesk(container);
                if(!backpack&&!desk)continue;
                dropped+=Spill(container,false,backpack?6:12);
                if(desk)dropped+=Spill(container,true,6);
            }
            if(dropped>0){Plugin.Log.LogInfo("[capacity] Native compatibility: dropped "+dropped+" overflow items through native RPCs.");GamePause.Notify(QolText.F("Network.OverflowDropped",dropped));}
        }
        private static int Spill(ItemContainer container,bool hidden,int limit)
        {
            int count=hidden?container.GetHiddenItemCount():container.GetItemCount(),dropped=0;
            // Keep the first native slots. Iterate backwards because native removal mutates the list.
            for(int i=count-1;i>=limit;i--)
            {
                var item=hidden?container.GetHiddenItem(i):container.GetItem(i);
                if(item==null||item.m_NetView==null||Pending.ContainsKey(item.m_NetView.viewID))continue;
                Vector3 position=container.transform.position;
                var owner=container.GetCharacterOwner();if(owner!=null)position=owner.transform.position;
                Vector3 ground;if(NavMeshUtil.GetPositionOnNavMesh(position,out ground))position=ground;
                Pending[item.m_NetView.viewID]=container;
                // Remove without releasing/destroying the item, then use the original host drop handler.
                container.RemoveItemRPC(item,false,RPC_CallContexts.All);
                item.RPC_MASTER_DropItemInLevel(item.m_NetView.viewID,-1,position.x,position.y,position.z);
                dropped++;
            }
            return dropped;
        }
    }
}
