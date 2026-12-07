using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    internal sealed class TrackingJournalView:MonoBehaviour
    {
        private static readonly List<TrackingJournalView> Active=new List<TrackingJournalView>();
        private void OnEnable(){if(!Active.Contains(this))Active.Add(this);}
        private void OnDisable(){Active.Remove(this);}
        private void OnDestroy(){Active.Remove(this);}
        private JournalFavoursMenu _menu;
        private FavourListItem[] _native;
        private FavourListItem[] _expanded;
        private RectState[] _states;
        private FavourListItem _extra;
        private ObjectiveTree _listedTree;
        private bool _selected;
        private RectTransform _viewport,_content;
        private T17Text _description;
        private ScrollRect _scroll;
        private Vector2 _descriptionSize;
        private bool _layoutExpanded;
        private Rect _listArea;
        internal void RefreshGeometry()
        {
            float scroll=_scroll!=null?_scroll.verticalNormalizedPosition:1f;
            bool selected=_selected;Prepare(true);_selected=selected;
            if(_viewport!=null&&_menu.m_QuestDescriptionText!=null)
                new RectState(_menu.m_QuestDescriptionText.rectTransform).CopyLayoutTo(_viewport);
            _descriptionSize=Vector2.zero;Refresh();
            if(_scroll!=null){Canvas.ForceUpdateCanvases();_scroll.verticalNormalizedPosition=scroll;}
        }
        internal void Stop()
        {
            if(_menu==null)return;
            if(_native!=null)Traverse.Create(_menu).Field("m_FavourListItems").SetValue(_native);
            if(_states!=null)foreach(var state in _states)state.Restore();
            if(_extra!=null)UnityEngine.Object.DestroyImmediate(_extra.gameObject);
            if(_viewport!=null)UnityEngine.Object.DestroyImmediate(_viewport.gameObject);
            if(_menu.m_QuestDescriptionText!=null)_menu.m_QuestDescriptionText.gameObject.SetActive(true);
            if(_menu.m_QuestGiverNameText!=null)_menu.m_QuestGiverNameText.gameObject.SetActive(true);
        }
        internal static TrackingJournalView For(JournalFavoursMenu menu)
        {
            var view=menu.GetComponent<TrackingJournalView>();
            if(view==null){view=menu.gameObject.AddComponent<TrackingJournalView>();view._menu=menu;}
            return view;
        }
        internal void Prepare(bool geometryChanged=false)
        {
            StorageNavigation.Mark(_menu);
            ShowDescription(false);
            if(_native==null)
            {
                _native=Traverse.Create(_menu).Field("m_FavourListItems").GetValue<FavourListItem[]>();
                if(_native==null)
                {
                    _native=_menu.m_FavourListParent.GetComponentsInChildren<FavourListItem>(true);
                    Traverse.Create(_menu).Field("m_FavourListItems").SetValue(_native);
                }
                _states=new RectState[_native.Length];
                for(int i=0;i<_native.Length;i++)_states[i]=new RectState(_native[i].transform as RectTransform);
            }
            if(_native.Length==0)return;
            var tracker=DeskItemTracker.For(_menu.CurrentGamePlayer);
            bool expand=false;
            if(tracker!=null&&tracker.Tree!=null)
            {
                List<ObjectiveTree> trees;ObjectiveManager.GetInstance().GetTrees(_menu.CurrentGamePlayer,out trees,true);
                int count=0;
                if(trees!=null)foreach(var tree in trees)
                    if(tree!=null&&tree.m_bShowInJournal&&tree.MainBranch.GetBranchStatus()!=ObjectiveStatus.Canceled
                        &&tree.MainBranch.GetQuestDescription()!=null&&++count>=_native.Length){expand=true;break;}
            }
            if(!expand)
            {
                if(!_layoutExpanded)return;
                foreach(var state in _states)state.CopyLayoutTo(state.Target);
                if(_extra!=null)_extra.gameObject.SetActive(false);
                _layoutExpanded=false;
                Traverse.Create(_menu).Field("m_FavourListItems").SetValue(_native);return;
            }
            var parent=_native[0].transform.parent as RectTransform;
            if(!geometryChanged&&_layoutExpanded&&_extra!=null&&NativeInventoryPanels.Same(parent.rect,_listArea))return;
            foreach(var state in _states)state.CopyLayoutTo(state.Target);
            if(_extra==null)
            {
                _extra=UnityEngine.Object.Instantiate(_native[_native.Length-1],_native[0].transform.parent);
                _extra.name="TE2_CollectionJournalEntry";
                _expanded=new FavourListItem[_native.Length+1];Array.Copy(_native,_expanded,_native.Length);
                _expanded[_expanded.Length-1]=_extra;
            }
            Rect first=NativeInventoryPanels.BoundsIn(parent,_native[0].transform as RectTransform);
            Rect last=NativeInventoryPanels.BoundsIn(parent,_native[_native.Length-1].transform as RectTransform);
            float span=first.yMax-last.yMin;
            float gap=_native.Length>1?(first.yMin-NativeInventoryPanels.BoundsIn(parent,_native[1].transform as RectTransform).yMax):0f;
            float scale=span/(_expanded.Length*first.height+(_expanded.Length-1)*gap);
            for(int i=0;i<_expanded.Length;i++)
                NativeInventoryPanels.Place(_expanded[i].transform as RectTransform,parent,
                    new Rect(first.xMin,first.yMax-(i+1)*first.height*scale-i*gap*scale,first.width,first.height*scale));
            Traverse.Create(_menu).Field("m_FavourListItems").SetValue(_expanded);
            _listArea=parent.rect;_layoutExpanded=true;
        }
        internal void Populated()
        {
            var tracker=DeskItemTracker.For(_menu.CurrentGamePlayer);_listedTree=tracker!=null?tracker.Tree:null;Refresh();
        }
        internal void Selected(ObjectiveTree tree)
        {
            var tracker=DeskItemTracker.For(_menu.CurrentGamePlayer);
            _selected=tree!=null&&tracker!=null&&tree==tracker.Tree;
            ShowDescription(_selected);
            if(_selected)Render(tracker);
        }
        private void Refresh()
        {
            var tracker=DeskItemTracker.For(_menu.CurrentGamePlayer);var tree=tracker!=null?tracker.Tree:null;
            if(tree!=_listedTree){_menu.PopulateFavourMenuWithData();return;}
            if(tree==null){ShowDescription(false);return;}
            var rows=Traverse.Create(_menu).Field("m_FavourListItems").GetValue<FavourListItem[]>();
            if(rows!=null&&rows.Length>0&&rows[0].m_Title!=null)rows[0].m_Title.text=tracker.Objective.Title;
            if(_selected)Render(tracker);
        }
        private void Render(DeskItemTracker tracker)
        {
            if(tracker==null||tracker.Objective==null)return;
            if(_menu.m_QuestCurrentGoalText!=null)_menu.m_QuestCurrentGoalText.SetNonLocalizedText(tracker.Objective.Summary,false);
            if(_menu.m_QuestRewardText!=null)_menu.m_QuestRewardText.SetNonLocalizedText(QolText.N("Text.Journal.Reward")+QolText.Colon+QolText.N("Text.EquipmentStat.OutfitType.None"),false);
            if(_menu.m_QuestGiverNameText!=null)_menu.m_QuestGiverNameText.gameObject.SetActive(false);
            ShowDescription(true);
            if(_description==null)return;
            string value=tracker.Objective.Description;
            if(_description.text==value&&_descriptionSize==_viewport.rect.size)return;
            _descriptionSize=_viewport.rect.size;
            _description.SetNonLocalizedText(value,false);
            var settings=_description.GetGenerationSettings(new Vector2(_viewport.rect.width,0f));
            float height=_description.cachedTextGeneratorForLayout.GetPreferredHeight(value,settings)/_description.pixelsPerUnit;
            _content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Max(height,_viewport.rect.height));
        }
        private void ShowDescription(bool show)
        {
            if(show&&_viewport==null&&_menu.m_QuestDescriptionText!=null)
            {
                var original=_menu.m_QuestDescriptionText;
                var go=UiFactory.Node("TE2_CollectionDescription",original.transform.parent);
                _viewport=go.transform as RectTransform;new RectState(original.rectTransform).CopyLayoutTo(_viewport);
                UiFactory.Image(go,null,Color.clear,true);go.AddComponent<RectMask2D>();
                _content=UiFactory.Node("Content",_viewport).transform as RectTransform;
                _content.anchorMin=new Vector2(0f,1f);_content.anchorMax=Vector2.one;_content.pivot=new Vector2(0.5f,1f);
                _content.anchoredPosition=Vector2.zero;_content.sizeDelta=Vector2.zero;
                _description=UnityEngine.Object.Instantiate(original,_content);
                _description.name="TE2_CollectionDetails";_description.m_bNeedsLocalization=false;
                _description.text=string.Empty;_description.resizeTextForBestFit=false;
                _description.horizontalOverflow=HorizontalWrapMode.Wrap;_description.verticalOverflow=VerticalWrapMode.Overflow;
                _description.raycastTarget=false;
                var textRect=_description.rectTransform;textRect.anchorMin=Vector2.zero;textRect.anchorMax=Vector2.one;
                textRect.offsetMin=Vector2.zero;textRect.offsetMax=Vector2.zero;textRect.localScale=Vector3.one;
                _scroll=go.AddComponent<ScrollRect>();_scroll.viewport=_viewport;_scroll.content=_content;
                _scroll.horizontal=false;_scroll.vertical=true;_scroll.inertia=false;
                _scroll.movementType=ScrollRect.MovementType.Clamped;_scroll.scrollSensitivity=_description.fontSize*_description.lineSpacing;
            }
            if(_viewport!=null)_viewport.gameObject.SetActive(show);
            if(show&&_menu.m_QuestDescriptionText!=null)_menu.m_QuestDescriptionText.gameObject.SetActive(false);
        }
        internal static void RefreshOpen(Player player,bool repopulate)
        {
            for(int i=Active.Count-1;i>=0;i--)
            {
                var view=Active[i];
                if(view==null)continue;
                if(view._menu==null||view._menu.CurrentGamePlayer!=player||!view.gameObject.activeInHierarchy)continue;
                if(repopulate)view._menu.PopulateFavourMenuWithData();else view.Refresh();
            }
        }
    }
    internal static class TrackingJournalPatches
    {
        // 只向日志本次查询返回的列表追加，不影响随机任务数量判断或任务存档。
        [ThreadStatic] private static Player _journalPlayer;
        [HarmonyPrefix,HarmonyPatch(typeof(JournalFavoursMenu),"PopulateFavourMenuWithData")]
        private static void BeforePopulate(JournalFavoursMenu __instance,out Player __state)
        {
            __state=_journalPlayer;TrackingJournalView.For(__instance).Prepare();_journalPlayer=__instance.CurrentGamePlayer;
        }
        [HarmonyPostfix,HarmonyPatch(typeof(JournalFavoursMenu),"PopulateFavourMenuWithData")]
        private static void AfterPopulate(JournalFavoursMenu __instance)
        {TrackingJournalView.For(__instance).Populated();}
        [HarmonyFinalizer,HarmonyPatch(typeof(JournalFavoursMenu),"PopulateFavourMenuWithData")]
        private static Exception PopulateFinished(Player __state,Exception __exception)
        {_journalPlayer=__state;return __exception;}
        [HarmonyPostfix,HarmonyPatch(typeof(ObjectiveManager),"GetActiveTrees")]
        private static void JournalTrees(Player player,ref List<ObjectiveTree> activeTrees)
        {
            if(_journalPlayer==null||_journalPlayer!=player)return;
            var tracker=DeskItemTracker.For(player);if(tracker==null||tracker.Tree==null)return;
            if(activeTrees==null)activeTrees=new List<ObjectiveTree>();
            activeTrees.Insert(0,tracker.Tree);
        }
        [HarmonyPrefix,HarmonyPatch(typeof(JournalFavoursMenu),"OnCancelButtonClicked")]
        private static bool CancelCollection(JournalFavoursMenu __instance,ObjectiveTree objectiveTree)
        {
            var tracker=DeskItemTracker.For(__instance.CurrentGamePlayer);
            if(tracker==null||objectiveTree==null||tracker.Tree!=objectiveTree)return true;
            Traverse.Create(__instance).Field("m_CancelledFavourItemIndex").SetValue(0);
            tracker.Cancel(true);return false;
        }
        [HarmonyPostfix,HarmonyPatch(typeof(JournalFavoursMenu),"OnButtonSelected")]
        private static void JournalSelected(JournalFavoursMenu __instance,ObjectiveTree objectiveTree)
        {TrackingJournalView.For(__instance).Selected(objectiveTree);}
    }
}
