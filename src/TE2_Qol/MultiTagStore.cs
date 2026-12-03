using System;
using System.Collections.Generic;
using System.Reflection;
using AUTOGEN_T17Wwise_Enums;
using HarmonyLib;
using UnityEngine;
namespace TE2_Qol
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
        internal static bool Enabled { get { return !CoordinatedStop.Active&&QolPeers.HostSupported; } }
        private static string _pendingSnapshot;
        private static bool _extendedReceived;
        private static readonly Dictionary<int,string> SentSnapshots=new Dictionary<int,string>();
        private static readonly Dictionary<int,string> NativeSnapshots=new Dictionary<int,string>();
        internal static void Command(PhotonPlayer sender,int[] data)
        {
            if(data==null||data.Length!=5||!T17NetManager.IsMasterClient)return;
            var player=T17NetView.Find<Player>(data[1]);
            if(player==null||player.m_NetView==null||sender==null||player.m_NetView.ownerId!=sender.ID)return;
            Execute(player,data[0],data[2],data[3],data[4]);
        }
        private static bool Request(Player player,int operation,int row,int column,int floor)
        {
            if(!Enabled||player==null||player.m_NetView==null)return false;
            if(T17NetManager.IsMasterClient)return Execute(player,operation,row,column,floor);
            return QolPeers.Send(PhotonNetwork.masterClient,3,new[]{operation,player.m_NetView.viewID,row,column,floor});
        }
        private static bool Execute(Player player,int operation,int row,int column,int floor)
        {
            TagManager manager;Tag[] pool;if(!Ready(player,out manager,out pool))return false;
            if(operation==1){DeactivateAll(manager,player.m_NetView.viewID);return true;}
            if(operation!=0||floor<0||row<0||column<0)return false;
            foreach(var tag in pool)
                if(tag!=null&&tag.gameObject.activeSelf&&tag.tileRow==row&&tag.tileColumn==column&&tag.tileFloor==floor)
                {tag.SetTagActive(false);DirtyField.SetValue(manager,true);return true;}
            return Place(manager,player,row,column,floor,-1,true)!=null;
        }
        internal static void SendSnapshots()
        {
            if(!QolPeers.Online||!PhotonNetwork.isMasterClient)return;
            var manager=TagManager.GetInstance();if(manager==null||!(bool)ReadyField.GetValue(manager))return;
            var snapshot=new List<ulong>();
            foreach(var pool in Pools(manager).Values)foreach(var tag in pool)if(tag!=null)snapshot.Add(tag.Serialize());
            var data=TagSnapshotCodec.Build(snapshot);
            string text=JsonUtility.ToJson(data);
            string nativeText=JsonUtility.ToJson(new TagManager.NetSaveData{m_SerializedTags=data.m_SerializedTags});
            foreach(var peer in PhotonNetwork.otherPlayers)
            {
                string previous;
                if(!QolPeers.Supports(peer))
                {
                    SentSnapshots.Remove(peer.ID);
                    if(NativeSnapshots.TryGetValue(peer.ID,out previous)&&previous==nativeText)continue;
                    var net=manager.GetComponent<T17NetView>();
                    foreach(var raw in data.m_SerializedTags)
                    {
                        var entry=Tag.GlobalDeserialize(raw);
                        // Original RPCs, legal slot zero, valid tile/floor and stable native view ID.
                        net.RPC("RPC_DeactivateTag",peer,new object[]{entry.playerID,0});
                        if(entry.active)net.RPC("RPC_Others_SetTag",peer,new object[]{entry.playerID,entry.row,entry.column,entry.floor,entry.viewID});
                    }
                    NativeSnapshots[peer.ID]=nativeText;continue;
                }
                NativeSnapshots.Remove(peer.ID);
                if(SentSnapshots.TryGetValue(peer.ID,out previous)&&previous==text)continue;
                if(QolPeers.Send(peer,4,text))SentSnapshots[peer.ID]=text;
            }
        }
        internal static void ResetNetwork(){SentSnapshots.Clear();NativeSnapshots.Clear();_pendingSnapshot=null;_extendedReceived=false;}
        internal static void Stop()
        {
            var manager=TagManager.GetInstance();
            if(manager!=null&&(bool)ReadyField.GetValue(manager))
            {
                var pools=Pools(manager);
                foreach(int player in new List<int>(pools.Keys))
                {
                    var tags=pools[player];if(tags==null||tags.Length<=1)continue;
                    for(int i=1;i<tags.Length;i++)if(tags[i]!=null){tags[i].SetTagActive(false);UnityEngine.Object.DestroyImmediate(tags[i].gameObject);}
                    pools[player]=new[]{tags[0]};
                }
                DirtyField.SetValue(manager,true);Flush();
            }
            ResetNetwork();
        }
        internal static void InvalidatePeer(int actor){SentSnapshots.Remove(actor);NativeSnapshots.Remove(actor);}
        internal static bool KeepExtended(string text)
        {return _extendedReceived&&QolPeers.Online&&!PhotonNetwork.isMasterClient&&QolPeers.HostSupported
            &&!string.IsNullOrEmpty(text)&&text.IndexOf("m_QolSerializedTags",StringComparison.Ordinal)<0;}
        internal static void ReceiveSnapshot(string text)
        {
            var manager=TagManager.GetInstance();if(manager==null||string.IsNullOrEmpty(text)){_pendingSnapshot=text;return;}
            if(!(bool)ReadyField.GetValue(manager)){_pendingSnapshot=text;return;}
            var data=JsonUtility.FromJson<TagSnapshot>(text);
            if(data==null||data.m_QolSerializedTags==null)return;
            foreach(var entry in data.m_QolSerializedTags)
                if(T17NetView.Find<Player>(Tag.GlobalDeserialize(entry).playerID)==null){_pendingSnapshot=text;return;}
            string error=string.Empty;
            if(!Restore(manager,text,ref error))Plugin.Log.LogWarning(error);else _extendedReceived=true;
        }
        internal static void ApplyPending()
        {if(_pendingSnapshot==null)return;string text=_pendingSnapshot;_pendingSnapshot=null;ReceiveSnapshot(text);}
        internal static string NativeSnapshot(string text)
        {
            if(string.IsNullOrEmpty(text))return text;
            var all=JsonUtility.FromJson<TagSnapshot>(text);
            if(all==null)return text;
            return JsonUtility.ToJson(new TagManager.NetSaveData{m_SerializedTags=all.m_SerializedTags});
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
            bool removed=false;
            foreach(var tag in pool)if(tag!=null&&tag.gameObject.activeSelf&&tag.tileRow==row&&tag.tileColumn==column&&tag.tileFloor==floor){removed=true;break;}
            bool sent=Request(player,0,row,column,floor);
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
            Request(player,1,0,0,0);
            if(count>0)AudioController.SendEvent(AudioController.SOUND_AREA.SA_INGAME,Events.Play_UI_Tag_Reject,player.gameObject);
            Plugin.Log.LogInfo("[tags] clear own markers requested; locally known="+count);return count;
        }
        internal static void Flush()
        {
            var manager=TagManager.GetInstance();
            if(manager==null||!T17NetManager.IsMasterClient||!(bool)DirtyField.GetValue(manager)||(bool)SerialField.GetValue(manager))return;
            FlushMethod.Invoke(manager,null);DirtyField.SetValue(manager,false);SendSnapshots();
        }
        internal static bool Restore(TagManager manager,string data,ref string error)
        {
            if(string.IsNullOrEmpty(data))return true;
            TagSnapshot snapshot;
            try{snapshot=JsonUtility.FromJson<TagSnapshot>(data);}
            catch(Exception e){error+="TagManager: invalid JSON. "+e.Message;return false;}
            if(snapshot==null)return true;
            var entries=snapshot.m_QolSerializedTags??snapshot.m_SerializedTags;if(entries==null)return true;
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
        [HarmonyPrefix,HarmonyPatch(typeof(TagManager),"Deserialize")]
        private static bool Restore(TagManager __instance,string data,ref string error,ref bool __result)
        {__result=MultiTagStore.KeepExtended(data)||MultiTagStore.Restore(__instance,data,ref error);return false;}
        [HarmonyPostfix,HarmonyPatch(typeof(TagManager),"Serialize")]
        private static void Serialize(ref string __result)
        {
            var native=JsonUtility.FromJson<TagManager.NetSaveData>(__result);if(native==null||native.m_SerializedTags==null)return;
            var snapshot=TagSnapshotCodec.Build(native.m_SerializedTags);
            if(snapshot.m_SerializedTags.Count!=native.m_SerializedTags.Count)__result=JsonUtility.ToJson(snapshot);
        }
        [HarmonyPrefix,HarmonyPatch(typeof(NetPrisonViewDetails),"set_PlayerTagData")]
        private static void NativeRoomState(ref string value){value=MultiTagStore.NativeSnapshot(value);}
        [HarmonyPostfix,HarmonyPatch(typeof(TagManager),"OnDestroy")]
        private static void EndLevel(){MultiTagInput.Shutdown();MultiTagStore.ResetNetwork();}
    }
}
