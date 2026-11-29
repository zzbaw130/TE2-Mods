using System.Collections.Generic;
using UnityEngine;
namespace TE2_Qol
{
    // Actual replicated pocket/vendor contents, not random loot tables or possible future stock.
    internal sealed class NpcInventoryIndex
    {
        private sealed class Entry
        {
            internal TrackingSource Source;
            internal ItemContainer.ItemContainerChangedEvent Changed;
            internal readonly ItemIdSnapshot Items=new ItemIdSnapshot();
            internal bool Dirty=true;
            internal int Seen;
        }
        private readonly Dictionary<int,Entry> _entries=new Dictionary<int,Entry>();
        private readonly List<int> _stale=new List<int>();
        private readonly List<Entry> _audit=new List<Entry>();
        private readonly List<DeskSearchCandidate> _choices=new List<DeskSearchCandidate>();
        private int _pass,_cursor;
        private bool _dirty;
        internal int Version {get;private set;}
        internal void Synchronize()
        {
            _pass++;var npc=NPCManager.GetInstance();var vendors=VendorManager.GetInstance();
            if(npc!=null&&npc.m_AICharacters!=null)foreach(var ai in npc.m_AICharacters)
            {
                var character=ai!=null?ai.m_Character:null;
                if(character==null||character is Player)continue;
                var pocket=character.m_ItemContainer;
                if(pocket!=null&&(pocket.m_ContainerType==ItemContainer.ItemContainerType.Inmate||pocket.m_ContainerType==ItemContainer.ItemContainerType.Guard))
                    Register(character,pocket,null,TrackingSourceKind.Pocket);
                if(vendors==null)continue;bool success;var vendor=vendors.GetVendorForCharacter(character,out success);
                if(success&&vendor!=null&&vendor.GetCharacter()==character)
                    Register(character,vendor.GetItemContainer(),vendor,TrackingSourceKind.Vendor);
            }
            _stale.Clear();foreach(var pair in _entries)if(pair.Value.Seen!=_pass)_stale.Add(pair.Key);
            foreach(int key in _stale){var entry=_entries[key];Unbind(entry);_audit.Remove(entry);_entries.Remove(key);Version++;}
        }
        private void Register(Character character,ItemContainer container,Vendor vendor,TrackingSourceKind kind)
        {
            if(container==null||container.GetCharacterOwner() is Player)return;
            int key=container.GetInstanceID();Entry entry;
            if(!_entries.TryGetValue(key,out entry))
            {
                entry=new Entry{Source=new TrackingSource{Character=character,Container=container,Vendor=vendor,Kind=kind}};
                _entries.Add(key,entry);_audit.Add(entry);Entry captured=entry;
                entry.Changed=delegate{captured.Dirty=true;_dirty=true;};container.OnItemsChangedEvent+=entry.Changed;
                _dirty=true;Version++;
            }
            if(entry.Source.Character!=character||entry.Source.Vendor!=vendor||entry.Source.Kind!=kind)
            {entry.Source.Character=character;entry.Source.Vendor=vendor;entry.Source.Kind=kind;entry.Dirty=true;_dirty=true;Version++;}
            entry.Seen=_pass;
        }
        internal void RefreshDirty()
        {
            if(!_dirty)return;_dirty=false;
            foreach(var entry in _entries.Values)
            {
                if(!entry.Dirty)continue;entry.Dirty=false;var c=entry.Source.Container;
                if(c==null||entry.Source.Character==null||entry.Source.Character is Player||c.GetCharacterOwner() is Player)continue;
                entry.Items.Begin();
                for(int i=0;i<c.GetItemCount();i++){var item=c.GetItem(i);if(item!=null)entry.Items.Add(item.ItemDataID);}
                if(entry.Items.Commit())Version++;
            }
        }
        internal void AuditOne()
        {if(_audit.Count==0)return;if(_cursor>=_audit.Count)_cursor=0;_audit[_cursor++].Dirty=true;_dirty=true;}
        internal TrackingSource Choose(Player player,int itemId,TrackingSource current)
        {
            _choices.Clear();Vector2 position=player.transform.position;
            foreach(var pair in _entries)
            {
                var entry=pair.Value;var source=entry.Source;
                if(source.Character==null||source.Character is Player||source.Container==null||source.Container.GetCharacterOwner() is Player||!entry.Items.Contains(itemId))continue;
                if(source.Vendor!=null&&source.Vendor.GetCharacter()!=source.Character)continue;
                _choices.Add(new DeskSearchCandidate{Key=pair.Key,HasItem=true,HasOwner=true,OwnerKey=source.Character.GetInstanceID(),
                    Priority=(int)source.Kind,DistanceSquared=((Vector2)source.Character.transform.position-position).sqrMagnitude});
            }
            int chosen=DeskSearchPolicy.Choose(_choices,player.GetInstanceID(),current!=null&&current.Container!=null?current.Container.GetInstanceID():0);
            return chosen!=0?_entries[chosen].Source:null;
        }
        private static void Unbind(Entry entry)
        {if(entry.Source.Container!=null)entry.Source.Container.OnItemsChangedEvent-=entry.Changed;}
        internal void Dispose()
        {foreach(var entry in _entries.Values)Unbind(entry);_entries.Clear();_audit.Clear();_stale.Clear();_choices.Clear();_dirty=false;_cursor=0;}
    }
}
