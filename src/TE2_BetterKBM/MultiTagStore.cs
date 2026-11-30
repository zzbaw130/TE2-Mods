using System;
using System.Collections.Generic;
using System.Reflection;
using AUTOGEN_T17Wwise_Enums;
using HarmonyLib;
using UnityEngine;
namespace TE2_BetterKBM
{
    internal static class MultiTagStore
    {
        private static readonly FieldInfo TagsField=AccessTools.Field(typeof(TagManager),"m_PlayerTags"),
            DirtyField=AccessTools.Field(typeof(TagManager),"m_ShouldReserialize"),
            SerialField=AccessTools.Field(typeof(TagManager),"m_IsSerializing"),
            ReadyField=AccessTools.Field(typeof(TagManager),"m_bDictionarysInitialized");
        private static readonly MethodInfo FlushMethod=AccessTools.Method(typeof(TagManager),"UpdateNetPrisonViewData");
        internal static Dictionary<int,Tag[]> Pools(TagManager manager){return (Dictionary<int,Tag[]>)TagsField.GetValue(manager);}
        internal static bool Ready(Player player,out TagManager manager,out Tag[] tags)
        {
            tags=null;manager=TagManager.GetInstance();
            return manager!=null&&player!=null&&player.m_NetView!=null&&(bool)ReadyField.GetValue(manager)
                &&Pools(manager).TryGetValue(player.m_NetView.viewID,out tags)&&tags!=null&&tags.Length>0;
        }
        private static Tag NewTag(Player player)
        {
            var data=PlayerDataManager.GetInstance();var specific=data!=null?data.GetPlayerSpecificStuff(player.m_PlayerNumber):null;
            if(specific==null||specific.tag==null)return null;
            var go=UnityEngine.Object.Instantiate(specific.tag,Vector3.one,Quaternion.identity);
            var tag=go.GetComponent<Tag>();
            if(tag==null||tag.m_NetView==null){UnityEngine.Object.Destroy(go);return null;}
            tag.SetTagActive(false);tag.playerID=player.m_NetView.viewID;return tag;
        }
        private static bool Position(Tag tag,int row,int column,int floor,bool active)
        {
            var floors=FloorManager.GetInstance();Vector3 position;
            if(floors==null||!floors.GetTileCentrePosition(floor,FloorManager.TileSystem_Type.TileSystem_Ground,row,column,out position))return false;
            tag.SetTagActive(false);tag.SetPosition(position);
            var target=floors.FindFloorbyIndex(floor);
            if(target!=null&&target.m_FloorRootObject!=null)tag.transform.parent=target.m_FloorRootObject;
            tag.SetTagActive(active);return true;
        }
        internal static Tag Place(TagManager manager,Player player,int row,int column,int floor,int requestedId,bool active)
        {
            if(player==null||player.m_NetView==null)return null;
            var floors=FloorManager.GetInstance();Vector3 position;
            if(floors==null||!floors.GetTileCentrePosition(floor,FloorManager.TileSystem_Type.TileSystem_Ground,row,column,out position))return null;
            var pools=Pools(manager);Tag[] pool;
            if(!pools.TryGetValue(player.m_NetView.viewID,out pool)||pool==null)pool=new Tag[0];
            int[] ids=new int[pool.Length];bool[] activeSlots=new bool[pool.Length];
            for(int i=0;i<pool.Length;i++){ids[i]=pool[i]!=null&&pool[i].m_NetView!=null?pool[i].m_NetView.viewID:0;activeSlots[i]=pool[i]!=null&&pool[i].gameObject.activeSelf;}
            int index=TagSlotPolicy.Choose(requestedId,ids,activeSlots);
            var tag=index<pool.Length?pool[index]:null;bool created=tag==null;
            if(created)tag=NewTag(player);
            if(tag==null)return null;
            int viewId=requestedId>0?requestedId:tag.m_NetView.viewID;
            if(viewId<=0&&T17NetManager.IsMasterClient)viewId=T17NetManager.AllocateSceneViewID();
            if(viewId<=0){if(created)UnityEngine.Object.Destroy(tag.gameObject);Plugin.Log.LogWarning("[tags] native scene view ID allocation failed");return null;}
            tag.m_NetView.viewID=viewId;tag.playerID=player.m_NetView.viewID;
            if(index==pool.Length){Array.Resize(ref pool,pool.Length+1);pool[index]=tag;}
            else pool[index]=tag;
            pools[player.m_NetView.viewID]=pool;
            if(!Position(tag,row,column,floor,active))return null;
            DirtyField.SetValue(manager,true);return tag;
        }
        // Extended commands keep the native RPC envelope. All mutations are
        // relayed by the master so creation and deletion stay ordered at peers.
        private const int ClearCommand=-1,RemoveCommand=-2;
        private static int TileKey(Tag tag){return (tag.tileFloor<<20)|(tag.tileRow<<10)|tag.tileColumn;}
        internal static void SetFromMaster(TagManager manager,int playerId,int row,int column,int floor)
        {
            if(!T17NetManager.IsMasterClient)return;
            var player=T17NetView.Find<Player>(playerId);if(player==null)return;
            var pools=Pools(manager);Tag[] pool;pools.TryGetValue(playerId,out pool);
            var net=manager.GetComponent<T17NetView>();
            if(floor==ClearCommand&&row==-1&&column==-1)
            {net.RPC("RPC_DeactivateTag",NetTargets.All,new object[]{playerId,-1});return;}
            if(floor==RemoveCommand)
            {
                if(pool!=null)for(int i=0;i<pool.Length;i++)
                {
                    var tag=pool[i];
                    if(tag!=null&&tag.gameObject.activeSelf&&tag.m_NetView.viewID==row&&TileKey(tag)==column)
                    {net.RPC("RPC_DeactivateTag",NetTargets.All,new object[]{playerId,i});break;}
                }
                return;
            }
            if(floor<0)return;
            if(pool!=null)foreach(var existing in pool)
                if(existing!=null&&existing.gameObject.activeSelf&&existing.tileRow==row&&existing.tileColumn==column&&existing.tileFloor==floor)return;
            var placed=Place(manager,player,row,column,floor,-1,true);if(placed==null)return;
            net.RPC("RPC_Others_SetTag",NetTargets.Others,new object[]{playerId,row,column,floor,placed.m_NetView.viewID});
        }
        internal static bool Remove(TagManager manager,Player player,int row,int column,int floor)
        {
            if(player==null||player.m_NetView==null)return false;
            Tag[] pool;if(!Pools(manager).TryGetValue(player.m_NetView.viewID,out pool)||pool==null)return false;
            foreach(var tag in pool)
                if(tag!=null&&tag.gameObject.activeSelf&&tag.tileRow==row&&tag.tileColumn==column&&tag.tileFloor==floor)
                {
                    manager.GetComponent<T17NetView>().RPC("RPC_Master_SetTag",NetTargets.MasterClient,new object[]{player.m_NetView.viewID,tag.m_NetView.viewID,TileKey(tag),RemoveCommand});
                    return true;
                }
            return false;
        }
        internal static void DeactivateAll(TagManager manager,int playerId)
        {
            Tag[] pool;if(!Pools(manager).TryGetValue(playerId,out pool)||pool==null)return;
            foreach(var tag in pool)if(tag!=null)tag.SetTagActive(false);
            DirtyField.SetValue(manager,true);
        }
        internal static bool Toggle(Player player,int row,int column,int floor,bool world)
        {
            TagManager manager;Tag[] pool;if(!Ready(player,out manager,out pool))return false;
            bool removed=manager.RemoveTag(player,row,column,floor);
            bool sent=removed||manager.PlaceTagForPlayer(player,row,column,floor);
            if(sent)
            {
                if(world&&!removed)StatSystem.GetInstance().IncStat(28,1f,player.m_Gamer,string.Empty);
                AudioController.SendEvent(AudioController.SOUND_AREA.SA_INGAME,removed?Events.Play_UI_Tag_Reject:Events.Play_UI_Tag_Select,player.gameObject);
            }
            return sent;
        }
        internal static int Clear(Player player)
        {
            TagManager manager;Tag[] pool;if(!Ready(player,out manager,out pool))return 0;int count=0;
            foreach(var tag in pool)if(tag!=null&&tag.gameObject.activeSelf)count++;
            manager.GetComponent<T17NetView>().RPC("RPC_Master_SetTag",NetTargets.MasterClient,new object[]{player.m_NetView.viewID,-1,-1,ClearCommand});
            if(count>0)AudioController.SendEvent(AudioController.SOUND_AREA.SA_INGAME,Events.Play_UI_Tag_Reject,player.gameObject);
            Plugin.Log.LogInfo("[tags] clear own markers requested; locally known="+count);return count;
        }
        internal static void Flush()
        {
            var manager=TagManager.GetInstance();
            if(manager==null||!T17NetManager.IsMasterClient||!(bool)DirtyField.GetValue(manager)||(bool)SerialField.GetValue(manager))return;
            FlushMethod.Invoke(manager,null);DirtyField.SetValue(manager,false);
        }
        internal static bool Restore(TagManager manager,string data,ref string error)
        {
            if(string.IsNullOrEmpty(data))return true;
            TagSnapshot snapshot;
            try{snapshot=JsonUtility.FromJson<TagSnapshot>(data);}
            catch(Exception e){error+="TagManager: invalid JSON. "+e.Message;return false;}
            if(snapshot==null)return true;
            var entries=snapshot.m_BetterKBMSerializedTags??snapshot.m_SerializedTags;if(entries==null)return true;
            if(!(bool)ReadyField.GetValue(manager))manager.Initialise();
            var grouped=new Dictionary<int,List<Tag.DeserializedTag>>();
            foreach(ulong value in entries)
            {
                var entry=Tag.GlobalDeserialize(value);if(entry.playerID<=0||entry.viewID<=0||T17NetView.Find<Player>(entry.playerID)==null)continue;
                List<Tag.DeserializedTag> list;if(!grouped.TryGetValue(entry.playerID,out list)){list=new List<Tag.DeserializedTag>();grouped.Add(entry.playerID,list);}list.Add(entry);
            }
            SerialField.SetValue(manager,true);
            try
            {
                var pools=Pools(manager);
                foreach(var pool in pools.Values)foreach(var tag in pool)if(tag!=null)tag.SetTagActive(false);
                foreach(var group in grouped)
                {
                    var player=T17NetView.Find<Player>(group.Key);Tag[] old;if(!pools.TryGetValue(group.Key,out old)||old==null)old=new Tag[0];
                    var used=new HashSet<Tag>();var needed=new HashSet<int>();foreach(var entry in group.Value)needed.Add(entry.viewID);
                    var rebuilt=new List<Tag>();
                    foreach(var entry in group.Value)
                    {
                        Tag tag=null;
                        foreach(var candidate in old)if(candidate!=null&&!used.Contains(candidate)&&candidate.m_NetView.viewID==entry.viewID){tag=candidate;break;}
                        if(tag==null)foreach(var candidate in old)if(candidate!=null&&!used.Contains(candidate)&&!needed.Contains(candidate.m_NetView.viewID)){tag=candidate;break;}
                        if(tag==null)tag=NewTag(player);if(tag==null)throw new InvalidOperationException("Native tag prefab unavailable");
                        used.Add(tag);tag.m_NetView.viewID=entry.viewID;tag.playerID=entry.playerID;
                        if(!Position(tag,entry.row,entry.column,entry.floor,entry.active))
                        {tag.SetTagActive(false);if(entry.active)Plugin.Log.LogWarning("[tags restore] skipped invalid marker tile for "+entry.playerID);}
                        rebuilt.Add(tag);
                    }
                    pools[group.Key]=rebuilt.ToArray();
                    foreach(var tag in old)if(tag!=null&&!used.Contains(tag))UnityEngine.Object.Destroy(tag.gameObject);
                }
                DirtyField.SetValue(manager,true);return true;
            }
            catch(Exception e){error+="TagManager: "+e.Message;Plugin.Log.LogError("[tags restore] "+e);return false;}
            finally{SerialField.SetValue(manager,false);}
        }
    }
    internal static class MultiTagPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(TagManager),"RPC_Master_SetTag")]
        private static bool Master(TagManager __instance,int playerID,int row,int column,int floor)
        {MultiTagStore.SetFromMaster(__instance,playerID,row,column,floor);return false;}
        [HarmonyPrefix,HarmonyPatch(typeof(TagManager),"PlaceTag",new[]{typeof(Player),typeof(int),typeof(int),typeof(int),typeof(int),typeof(bool)})]
        private static bool Replica(TagManager __instance,Player player,int row,int column,int floorIndex,int viewID,bool active,ref Tag __result)
        {__result=MultiTagStore.Place(__instance,player,row,column,floorIndex,viewID,active);return false;}
        [HarmonyPrefix,HarmonyPatch(typeof(TagManager),"RemoveTag")]
        private static bool Remove(TagManager __instance,Player player,int row,int column,int floor,ref bool __result)
        {__result=MultiTagStore.Remove(__instance,player,row,column,floor);return false;}
        [HarmonyPrefix,HarmonyPatch(typeof(TagManager),"RPC_DeactivateTag")]
        private static bool Clear(TagManager __instance,int playerID,int index)
        {if(index!=-1)return true;MultiTagStore.DeactivateAll(__instance,playerID);return false;}
        [HarmonyPrefix,HarmonyPatch(typeof(TagManager),"Deserialize")]
        private static bool Restore(TagManager __instance,string data,ref string error,ref bool __result)
        {__result=MultiTagStore.Restore(__instance,data,ref error);return false;}
        [HarmonyPostfix,HarmonyPatch(typeof(TagManager),"Serialize")]
        private static void Serialize(ref string __result)
        {
            var native=JsonUtility.FromJson<TagManager.NetSaveData>(__result);if(native==null||native.m_SerializedTags==null)return;
            var snapshot=TagSnapshotCodec.Build(native.m_SerializedTags);
            if(snapshot.m_SerializedTags.Count!=native.m_SerializedTags.Count)__result=JsonUtility.ToJson(snapshot);
        }
        [HarmonyPostfix,HarmonyPatch(typeof(TagManager),"OnDestroy")]
        private static void EndLevel(){MultiTagInput.Shutdown();}
    }
}
