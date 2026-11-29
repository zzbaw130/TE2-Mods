using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
namespace TE2_Qol
{
    internal sealed class DeskItemTracker:MonoBehaviour
    {
        private sealed class TrackedItem
        {
            internal ItemData Data;
            internal CollectionTarget Progress;
            internal TrackingSource Target;
            internal string Name;
            internal readonly ItemTrackingPin Pin=new ItemTrackingPin();
        }
        private Player _player;
        private ItemContainer _inventory;
        private ItemCollectionProgress _progress;
        private ObjectiveTree _tree,_previous;
        private DeskTrackingObjective _objective;
        private ObjectiveTrackerHUD _hud;
        private float _nextInventoryAudit,_nextDeskSync;
        private bool _dirty,_sourcesDirty;
        private int _indexVersion=-1,_hudUsed=-1,_hudCapacity;
        private int _peopleVersion=-1;
        private int _topologyVersion=-1;
        private readonly DeskContentIndex _index=new DeskContentIndex();
        private readonly NpcInventoryIndex _people=new NpcInventoryIndex();
        private readonly List<TrackedItem> _items=new List<TrackedItem>();
        private readonly List<string> _lines=new List<string>();
        private readonly List<string> _hudLines=new List<string>();
        internal ObjectiveTree Tree {get{return _tree;}}
        internal DeskTrackingObjective Objective {get{return _objective;}}
        internal static DeskItemTracker For(Player player){return player!=null?player.GetComponent<DeskItemTracker>():null;}
        internal static void Add(Player player,ItemData item)
        {
            if(player==null||item==null||player.m_Gamer==null||!player.m_Gamer.IsLocal())return;
            var tracker=For(player);
            if(tracker==null){tracker=player.gameObject.AddComponent<DeskItemTracker>();tracker._player=player;}
            tracker.AddTarget(item);
        }
        private void AddTarget(ItemData item)
        {
            if(_tree==null&&!StartCollection())return;
            ScanInventory();
            var target=_progress.Add(item.m_ItemDataID,OwnedIdentities(item.m_ItemDataID));
            var existing=_items.Find(delegate(TrackedItem entry){return entry.Data.m_ItemDataID==item.m_ItemDataID;});
            if(existing==null)_items.Add(new TrackedItem{Data=item,Progress=target});
            SynchronizeSources();_index.RefreshDirty();_people.RefreshDirty();_indexVersion=_index.Version;_peopleVersion=_people.Version;
            Search(true);SelectHud();_dirty=false;_sourcesDirty=false;
            TrackingJournalView.RefreshOpen(_player,false);
        }
        private bool StartCollection()
        {
            _hud=HUDMenuFlow.Instance!=null?HUDMenuFlow.Instance.GetPlayerObjectiveHUD(_player.m_PlayerCameraManagerBindingID):null;
            if(_hud==null){Plugin.Log.LogWarning("[item tracking] native objective HUD unavailable");return false;}
            _progress=new ItemCollectionProgress();_objective=new DeskTrackingObjective(_progress);
            _tree=new ObjectiveTree{m_bIsTrackable=true,m_bShowInJournal=true,m_bShowTrackingPins=false,m_bShowTrackingArrows=false};
            var goal=new ObjectiveGoal{m_Objective=_objective};
            _tree.MainBranch.m_ObjectiveGoals=new List<ObjectiveGoal>{goal};
            _tree.MainBranch.SetBaseInfo(_player,_player);goal.RegisterTokens(_tree);_tree.Initialize();
            _inventory=_player.m_ItemContainer;
            if(_inventory!=null)_inventory.OnItemAddedEvent+=(ItemContainer.ItemContainerAddedHandler)Acquired;
            _player.EquippedItemChangedEvent+=(Character.EquippedItemHandler)Equipped;
            Localization.OnLanguageChanged+=(Localization.LocalizationEvent)LanguageChanged;
            var rows=Traverse.Create(_hud).Field("m_SubGoalList").GetValue<ObjectiveSubGoalHUD[]>();
            _hudCapacity=rows!=null?rows.Length:0;_hudUsed=-1;
            _sourcesDirty=true;_indexVersion=-1;
            _nextDeskSync=Time.unscaledTime+TrackingTopology.DiscoveryInterval;_nextInventoryAudit=Time.unscaledTime+1f;
            return true;
        }
        private void LanguageChanged(){foreach(var entry in _items)entry.Name=null;_sourcesDirty=true;}
        private void SelectHud()
        {
            if(_hud==null||_hud.IsTreeCurrentlyTracked(_tree))return;
            var current=Traverse.Create(_hud).Field("m_ObjectiveTree").GetValue<ObjectiveTree>();
            if(current!=null&&current!=_tree)_previous=current;
            _hud.SetObjectiveTreeToTrack(_tree,true);
        }
        private static void Identities(ItemContainer container,int itemId,List<int> result)
        {
            if(container==null)return;
            for(int i=0;i<container.GetItemCount();i++){var item=container.GetItem(i);if(item!=null&&item.ItemDataID==itemId)result.Add(item.GetInstanceID());}
            for(int i=0;i<container.GetHiddenItemCount();i++){var item=container.GetHiddenItem(i);if(item!=null&&item.ItemDataID==itemId)result.Add(item.GetInstanceID());}
        }
        private List<int> OwnedIdentities(int itemId)
        {
            var result=new List<int>();Identities(_player.m_ItemContainer,itemId,result);
            var equipped=_player.GetEquippedItem();if(equipped!=null&&equipped.ItemDataID==itemId)result.Add(equipped.GetInstanceID());
            var outfit=_player.GetOutFit();if(outfit!=null&&outfit.ItemDataID==itemId)result.Add(outfit.GetInstanceID());
            var desk=_player.GetMyDesk();if(desk!=null)Identities(desk.m_LinkedItemContainer,itemId,result);
            foreach(var menu in UnityEngine.Object.FindObjectsOfType<CraftingMenu>())
            {
                if(menu.CurrentGamePlayer!=_player)continue;
                foreach(var slot in new[]{menu.m_RecipeItemSlot1,menu.m_RecipeItemSlot2,menu.m_RecipeItemSlot3})
                {var item=slot!=null?slot.GetLinkedItem():null;if(item!=null&&item.ItemDataID==itemId)result.Add(item.GetInstanceID());}
            }
            return result;
        }
        private void Acquired(ItemContainer container,Item item,bool hidden){if(container==_inventory)Observe(item);}
        private void Equipped(Character character,Item item){if(character==_player)Observe(item);}
        private void Observe(Item item)
        {if(_progress!=null&&item!=null&&_progress.Observe(item.ItemDataID,item.GetInstanceID()))_dirty=true;}
        private void ScanInventory()
        {
            if(_inventory!=null)
            {
                for(int i=0;i<_inventory.GetItemCount();i++)Observe(_inventory.GetItem(i));
                for(int i=0;i<_inventory.GetHiddenItemCount();i++)Observe(_inventory.GetHiddenItem(i));
            }
            Observe(_player.GetEquippedItem());Observe(_player.GetOutFit());
        }
        private void SynchronizeSources()
        {
            // The desk list changes only with topology. Inventory contents have
            // event subscriptions; NPC movement does not invalidate that index.
            _index.Synchronize(_player,TrackingTopology.Desks);_people.Synchronize();_topologyVersion=TrackingTopology.Version;
        }
        private void Update()
        {
            if(_tree==null)return;
            try
            {
                if(_player==null||_player.m_Gamer==null){Cancel(false);return;}
                float now=Time.unscaledTime;
                if(now>=_nextInventoryAudit){ScanInventory();_index.AuditOne();_people.AuditOne();foreach(var entry in _items)entry.Pin.FollowFloor();_nextInventoryAudit=now+1f;}
                if(now>=_nextDeskSync||_topologyVersion!=TrackingTopology.Version){SynchronizeSources();_nextDeskSync=now+TrackingTopology.DiscoveryInterval;}
                _index.RefreshDirty();_people.RefreshDirty();
                bool refreshTargets=_sourcesDirty||_indexVersion!=_index.Version||_peopleVersion!=_people.Version;
                if(!_dirty&&!refreshTargets)return;
                for(int i=_items.Count-1;i>=0;i--)
                    if(_items[i].Progress.Complete){_items[i].Pin.Dispose();_progress.Retire(_items[i].Data.m_ItemDataID);_items.RemoveAt(i);}
                bool changed=Search(refreshTargets);_indexVersion=_index.Version;_peopleVersion=_people.Version;_tree.EvaluateCurrentGoal();
                if(_progress.Complete){Cancel(true);return;}
                _dirty=false;_sourcesDirty=false;
                if(changed)TrackingJournalView.RefreshOpen(_player,false);
            }
            catch(Exception e){Plugin.Log.LogError("[item tracking] "+e);Cancel(true);}
        }
        private bool Search(bool refreshTargets)
        {
            _lines.Clear();_hudLines.Clear();
            foreach(var entry in _items)
            {
                if(entry.Progress.Complete)continue;
                if(refreshTargets)
                {
                    var desk=_index.Choose(_player,entry.Data.m_ItemDataID,entry.Target!=null?entry.Target.Desk:null);
                    if(desk!=null)
                    {
                        if(entry.Target==null||entry.Target.Desk!=desk)entry.Target=new TrackingSource{Desk=desk,Container=desk.m_LinkedItemContainer};
                    }
                    else entry.Target=_people.Choose(_player,entry.Data.m_ItemDataID,entry.Target);
                }
                var target=entry.Target;
                if(entry.Name==null)
                {
                    string localized;Localization.Get(entry.Data.m_ItemLocalizationTag,out localized,Localization.GameSupportedLanguages.Unset);
                    entry.Name=string.IsNullOrEmpty(localized)||localized==entry.Data.m_ItemLocalizationTag?entry.Data.name:localized;
                }
                string name=entry.Name;
                string location=TrackingSourceLabels.Describe(target);
                string progress=name+" "+entry.Progress.Collected+"/"+entry.Progress.Required;
                _hudLines.Add(progress);
                _lines.Add(progress+" — "+location);
                GameObject anchor=target!=null?(target.Desk!=null?target.Desk.gameObject:target.Character!=null?target.Character.gameObject:null):null;
                entry.Pin.Update(_player,anchor,"收集："+progress+"\n"+location);
            }
            bool changed=_objective.Refresh(_hudLines,_lines);
            if(changed&&_hud!=null&&_hud.IsTreeCurrentlyTracked(_tree))
            {
                if(_hud.m_Title!=null&&_hud.m_Title.text!=_objective.Title){_hud.m_Title.m_bNeedsLocalization=false;_hud.m_Title.text=_objective.Title;}
                int used=System.Math.Min(_lines.Count,_hudCapacity);
                if(used!=_hudUsed){Traverse.Create(_hud).Field("m_ActiveSubGoals").SetValue(used);_hudUsed=used;}
            }
            return changed;
        }
        private static bool CanRestore(ObjectiveTree tree)
        {return tree!=null&&(tree.GetObjectiveStatus==ObjectiveStatus.InActive||tree.GetObjectiveStatus==ObjectiveStatus.InComplete);}
        internal void Cancel(bool restore)
        {
            var tree=_tree;_tree=null;
            if(_inventory!=null)_inventory.OnItemAddedEvent-=(ItemContainer.ItemContainerAddedHandler)Acquired;
            if(_player!=null)_player.EquippedItemChangedEvent-=(Character.EquippedItemHandler)Equipped;
            Localization.OnLanguageChanged-=(Localization.LocalizationEvent)LanguageChanged;
            _index.Dispose();_people.Dispose();
            foreach(var entry in _items)entry.Pin.Dispose();_items.Clear();
            if(tree!=null)tree.isBeingTracked=false;
            if(restore&&_hud!=null&&tree!=null&&_hud.IsTreeCurrentlyTracked(tree))
            {
                if(!CanRestore(_previous)&&ObjectiveManager.GetInstance()!=null)_previous=ObjectiveManager.GetInstance().GetPrisonObjectiveTree(_player);
                _hud.SetObjectiveTreeToTrack(CanRestore(_previous)?_previous:null,true);
            }
            _objective=null;_progress=null;_previous=null;_inventory=null;_hud=null;
            _indexVersion=-1;_peopleVersion=-1;_hudUsed=-1;
            if(tree!=null)TrackingJournalView.RefreshOpen(_player,true);
        }
        private void OnDestroy(){Cancel(false);}
    }
}
