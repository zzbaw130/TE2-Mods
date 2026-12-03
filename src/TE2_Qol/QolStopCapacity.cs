using System;
using System.Collections.Generic;
using TE2_ModMenu;
using UnityEngine;
namespace TE2_Qol
{
    internal static class QolStopCapacity
    {
        private sealed class Drop {internal ItemContainer Source;internal Item Item;internal bool Hidden;internal Vector3 Position;}
        internal static bool FitsFloor(int floorCount,int floorLimit,int overflow)
        {return overflow==0||(overflow>0&&(long)floorCount+overflow<=floorLimit);}
        internal static StopResult Prepare(out int dropped)
        {
            dropped=0;
            if(QolPeers.Online&&!PhotonNetwork.isMasterClient)return StopResult.Failed(QolText.T("Lifecycle.HostFirst"));
            var start=GlobalStart.GetInstance();
            if(start==null||start.GetMode()!=GlobalStart.GLOBALSTART_MODE.IN_LEVEL)return StopResult.Ok();
            var manager=ItemManager.GetInstance();var level=LevelScript.GetInstance();
            if(manager==null||!manager.DataInitialised||level==null||level.m_LevelItemContainer==null||ContainerCapacity.RestoringItems||MultiplayerSession.Transferring)
                return StopResult.Failed(QolText.T("Lifecycle.Loading"));
            // Do not restore a live native page while it is processing inventory interactions.
            foreach(var menu in LiveCapacity.SceneObjects<GameMenuBehaviour>())
                if(menu.gameObject.activeInHierarchy&&(menu is DeskMenu||menu is CraftingMenu||menu is LootingMenu))
                    return StopResult.Failed(QolText.T("Lifecycle.CloseInventory"));
            foreach(var menu in LiveCapacity.SceneObjects<PlayerInventoryMenu>())
                if(menu.gameObject.activeInHierarchy)return StopResult.Failed(QolText.T("Lifecycle.CloseInventory"));
            var plan=new List<Drop>();
            foreach(var container in LiveCapacity.SceneObjects<ItemContainer>())
            {
                bool pack=ContainerCapacity.IsPlayerBackpack(container),desk=ContainerCapacity.IsPlayerDesk(container);
                if(!pack&&!desk)continue;
                for(int hidden=0;hidden<2;hidden++)
                {
                    if(hidden==1&&!desk)continue;
                    int limit=hidden==1?6:pack?6:12;
                    int count=hidden==1?container.GetHiddenItemCount():container.GetItemCount();
                    for(int i=count-1;i>=limit;i--)
                    {
                        var item=hidden==1?container.GetHiddenItem(i):container.GetItem(i);
                        if(item==null||item.m_NetView==null||item.m_NetView.viewID<=0||container.NetView==null||container.NetView.viewID<=0)
                            return StopResult.Failed(QolText.T("Lifecycle.InvalidItem"));
                        Vector3 origin=container.transform.position;
                        var owner=container.GetCharacterOwner();if(pack&&owner!=null)origin=owner.transform.position;
                        var deskObject=container.GetDeskInteraction();if(desk&&deskObject!=null)origin=deskObject.transform.position;
                        Vector3 ground;
                        // Several items may share native ground space; a small spread helps picking them up.
                        float angle=(count-1-i)*2.399963f;
                        var candidate=origin+new Vector3(Mathf.Cos(angle)*.35f,Mathf.Sin(angle)*.35f,0);
                        if(!NavMeshUtil.GetPositionOnNavMesh(candidate,out ground)&&!NavMeshUtil.GetPositionOnNavMesh(origin,out ground))
                            return StopResult.Failed(QolText.T("Lifecycle.NoGround"));
                        plan.Add(new Drop{Source=container,Item=item,Hidden=hidden==1,Position=ground});
                    }
                }
            }
            if(plan.Count>0&&!T17NetManager.IsMasterClient)return StopResult.Failed(QolText.T("Lifecycle.HostFirst"));
            var floor=level.m_LevelItemContainer;
            if(!FitsFloor(floor.GetItemCount(),floor.m_MaxSize,plan.Count))
                return StopResult.Failed(QolText.F("Lifecycle.GroundFull",plan.Count,Math.Max(0,floor.m_MaxSize-floor.GetItemCount())));
            // Preflight the entire batch before the first native RPC, including the floor's global recycling limit.
            foreach(var drop in plan)
            {
                if(drop.Item==null||drop.Item.m_ItemContainer!=drop.Source)
                    return StopResult.Failed(QolText.T("Lifecycle.ItemsChanged"));
                int before=drop.Hidden?drop.Source.GetHiddenItemCount():drop.Source.GetItemCount();
                drop.Source.RemoveItemRPC(drop.Item,false,RPC_CallContexts.All);
                int after=drop.Hidden?drop.Source.GetHiddenItemCount():drop.Source.GetItemCount();
                if(after!=before-1)return StopResult.Failed(QolText.T("Lifecycle.ItemsChanged"));
                try
                {
                    drop.Item.RPC_MASTER_DropItemInLevel(drop.Item.m_NetView.viewID,-1,drop.Position.x,drop.Position.y,drop.Position.z);
                    if(drop.Item.m_ItemContainer!=floor)throw new InvalidOperationException("Native floor transfer was not completed locally.");
                }
                catch(Exception error)
                {
                    // Restore a detached item to its source; never shrink capacity after an incomplete transfer.
                    if(drop.Item!=null&&drop.Item.m_ItemContainer==null)drop.Source.AddItemRPC(drop.Item,drop.Hidden,RPC_CallContexts.All);
                    Plugin.Log.LogError("[stop overflow] "+error);return StopResult.Failed(QolText.T("Lifecycle.ItemsChanged"));
                }
                dropped++;
            }
            return StopResult.Ok();
        }
    }
}
