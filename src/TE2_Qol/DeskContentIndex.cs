using System.Collections.Generic;
using UnityEngine;
namespace TE2_Qol
{
    internal sealed class DeskContentIndex
    {
        private sealed class Entry
        {
            internal DeskInteraction Desk;
            internal ItemContainer Container;
            internal Character Owner;
            internal string OwnerName;
            internal Vector3 Position;
            internal ItemContainer.ItemContainerChangedEvent Handler;
            internal readonly ItemIdSnapshot Items=new ItemIdSnapshot();
            internal int Seen;
            internal bool Dirty=true;
        }
        private readonly Dictionary<int,Entry> _entries=new Dictionary<int,Entry>();
        private readonly List<int> _stale=new List<int>();
        private readonly List<Entry> _audit=new List<Entry>();
        private readonly List<DeskSearchCandidate> _candidates=new List<DeskSearchCandidate>();
        private int _pass,_auditCursor;
        private bool _hasDirty;
        internal int Version {get;private set;}
        internal void Synchronize(Player player,IList<DeskInteraction> desks=null)
        {
            _pass++;Register(desks??DeskInteraction.GetInmateDesks(),player);
            _stale.Clear();
            foreach(var pair in _entries)if(pair.Value.Seen!=_pass)_stale.Add(pair.Key);
            foreach(int key in _stale){var entry=_entries[key];Unbind(entry);_audit.Remove(entry);_entries.Remove(key);Version++;}
        }
        private void Register(IList<DeskInteraction> desks,Player player)
        {
            if(desks==null)return;
            foreach(var desk in desks)
            {
                if(desk==null||desk.m_LinkedItemContainer==null)continue;
                var container=desk.m_LinkedItemContainer;var owner=desk.GetOwner();
                if(owner is Player||container.GetCharacterOwner() is Player)continue;
                int key=desk.GetInstanceID();Entry entry;
                if(!_entries.TryGetValue(key,out entry))
                {
                    entry=new Entry{Desk=desk};_entries.Add(key,entry);_audit.Add(entry);Version++;
                    Entry captured=entry;
                    entry.Handler=delegate{captured.Dirty=true;_hasDirty=true;};
                }
                if(entry.Container!=container)
                {
                    Unbind(entry);entry.Container=container;container.OnItemsChangedEvent+=entry.Handler;
                    entry.Dirty=true;_hasDirty=true;Version++;
                }
                string name=owner!=null&&owner.m_CharacterCustomisation!=null?owner.m_CharacterCustomisation.m_DisplayName:string.Empty;
                Vector3 position=desk.transform.position;
                if(entry.Owner!=owner||entry.OwnerName!=name||entry.Position!=position)
                {entry.Owner=owner;entry.OwnerName=name;entry.Position=position;Version++;}
                entry.Seen=_pass;
            }
        }
        internal void RefreshDirty()
        {
            if(!_hasDirty)return;_hasDirty=false;
            foreach(var entry in _entries.Values)
            {
                if(!entry.Dirty||entry.Container==null)continue;entry.Dirty=false;
                if(entry.Desk==null||entry.Desk.GetOwner() is Player||entry.Container.GetCharacterOwner() is Player)continue;
                var container=entry.Container;entry.Items.Begin();
                for(int i=0;i<container.GetItemCount();i++){var item=container.GetItem(i);if(item!=null)entry.Items.Add(item.ItemDataID);}
                for(int i=0;i<container.GetHiddenItemCount();i++){var item=container.GetHiddenItem(i);if(item!=null)entry.Items.Add(item.ItemDataID);}
                if(entry.Items.Commit())Version++;
            }
        }
        // 低频轮流核对一个容器，兜底其他模组绕过原生变更事件的情况。
        internal void AuditOne()
        {
            if(_audit.Count==0)return;
            if(_auditCursor>=_audit.Count)_auditCursor=0;
            _audit[_auditCursor++].Dirty=true;_hasDirty=true;
        }
        private static bool Eligible(Entry entry,Player player,int itemId)
        {
            return entry.Desk!=null&&entry.Container!=null
                &&!(entry.Desk.GetOwner() is Player)&&!(entry.Container.GetCharacterOwner() is Player)&&entry.Items.Contains(itemId);
        }
        internal DeskInteraction Choose(Player player,int itemId,DeskInteraction current)
        {
            _candidates.Clear();Vector2 position=player.transform.position;
            foreach(var pair in _entries)
            {
                var entry=pair.Value;
                if(!Eligible(entry,player,itemId))continue;
                bool npc=entry.Owner!=null&&(entry.Owner.m_CharacterRole==CharacterRole.Inmate||entry.Owner.m_CharacterRole==CharacterRole.Guard);
                _candidates.Add(new DeskSearchCandidate{Key=pair.Key,OwnerKey=entry.Owner!=null?entry.Owner.GetInstanceID():0,HasOwner=entry.Owner!=null,Priority=npc?0:1,
                    HasItem=true,DistanceSquared=((Vector2)entry.Position-position).sqrMagnitude});
            }
            int chosen=DeskSearchPolicy.Choose(_candidates,player.GetInstanceID(),current!=null?current.GetInstanceID():0);
            return chosen!=0?_entries[chosen].Desk:null;
        }
        private static void Unbind(Entry entry)
        {if(entry.Container!=null&&entry.Handler!=null)entry.Container.OnItemsChangedEvent-=entry.Handler;}
        internal void Dispose()
        {foreach(var entry in _entries.Values)Unbind(entry);_entries.Clear();_stale.Clear();_audit.Clear();_candidates.Clear();_auditCursor=0;_hasDirty=false;}
    }
}
