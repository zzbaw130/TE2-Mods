using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    /// <summary>
    /// HUD 快捷栏后处理：原版 PopulateWithItemContainer 照常执行（容器登记、事件订阅、
    /// 手持位刷新都由它负责），跑完之后我们只按绝对索引重填物品并平铺排列普通栏位。
    /// </summary>
    internal static class BackpackHud
    {
        private static readonly HashSet<int> Logged = new HashSet<int>();
        private sealed class Geometry
        {
            internal RectState First,Second;
            internal Vector2 Origin,Pivot,Size;internal Vector3 Scale;internal float Step;
            internal InventoryItem[] WiredSlots;
        }
        private static readonly Dictionary<int,Geometry> Geometries=new Dictionary<int,Geometry>();
        private static bool Flat {get{return HudDisplayPolicy.Flat(Plugin.BackpackCapacity());}}
        internal static int VisibleSlots {get{return Plugin.BackpackCapacity();}}
        internal static void ExpandSlots(Transform root,string tag)
        {
            // Native hotkeys select fixed indices. Only the cloned number label needs replacing.
            SlotExpander.Expand(root,VisibleSlots,tag,slotNumberLabel:"-");
        }
        internal static void Prepare(PlayerInventoryHUD hud)
        {
            if(Plugin.BackpackCapacity()==6){InvalidateNavigation(hud);NativeInventoryState.Restore(hud,"m_ExpandItemList");return;}
            var root=Traverse.Create(hud).Field("m_ExpandParent").GetValue<GameObject>();if(root==null)return;
            var old=root.GetComponentsInChildren<InventoryItem>(true);
            if(old.Length==0)return;
            int id=hud.GetInstanceID();
            if(!Geometries.ContainsKey(id))
            {
                var first=(RectTransform)old[0].transform;
                float step=old.Length>1?((RectTransform)old[1].transform).anchoredPosition.x-first.anchoredPosition.x:0;
                if(step<=0)step=first.rect.width*first.localScale.x;
                Geometries[id]=new Geometry{Origin=first.anchoredPosition,Pivot=first.pivot,Size=first.rect.size,Scale=first.localScale,Step=step,
                    First=new RectState(first),Second=old.Length>1?new RectState(old[1].transform as RectTransform):null};
            }
            ExpandSlots(root.transform,"HUD.live");
            var all=root.GetComponentsInChildren<InventoryItem>(true);
            if(hud.HasPerformedFirstTimeInitialise())
                for(int i=old.Length;i<all.Length;i++)
                {
                    var button=all[i].InteractableElement;if(button==null)continue;
                    button.OnButtonPointerEnter+=(T17Button.T17ButtonDelegate)Delegate.CreateDelegate(typeof(T17Button.T17ButtonDelegate),hud,"OnPointerEnter");
                    button.OnButtonPointerExit+=(T17Button.T17ButtonDelegate)Delegate.CreateDelegate(typeof(T17Button.T17ButtonDelegate),hud,"OnPointerExit");
                    button.m_CanUIReselectDelegate=delegate{return false;};
                }
            var active=new InventoryItem[VisibleSlots];
            for(int i=0;i<all.Length;i++){all[i].gameObject.SetActive(i<active.Length);if(i<active.Length)active[i]=all[i];}
            Traverse.Create(hud).Field("m_ExpandItemList").SetValue(active);
        }

        internal static int AbsoluteIndex(PlayerInventoryHUD hud,int slot)
        {
            if(Plugin.BackpackCapacity()==CapacityPolicy.Columns)return slot;
            var player=hud.CurrentGamePlayer;
            int capacity=player!=null&&player.m_ItemContainer!=null?player.m_ItemContainer.m_MaxSize:Plugin.BackpackCapacity();
            return HudDisplayPolicy.Index(slot,capacity);
        }

        private static void Log(string msg)
        {
            if (Plugin.Verbose.Value)
            {
                Plugin.Log.LogInfo("[hud] " + msg);
            }
        }

        internal static void Adjust(PlayerInventoryHUD hud)
        {
            if (hud == null)
            {
                return;
            }

            if (Plugin.BackpackCapacity() == 6)
            {
                return;
            }
            var items = Traverse.Create(hud).Field("m_ExpandItemList").GetValue<InventoryItem[]>();
            if (items == null || items.Length == 0)
            {
                return;
            }

            var player = hud.CurrentGamePlayer;
            var container = player != null ? player.m_ItemContainer : null;
            if (container == null)
            {
                container = Traverse.Create(hud).Field("m_CurrentContainer").GetValue<ItemContainer>();
            }
            if (container == null)
            {
                return;
            }

            int id = hud.GetInstanceID();
            if (Logged.Add(id))
            {
                var rt = hud.transform as RectTransform;
                Log(string.Format("id={0} '{1}' slots={2} capacity={3} rect={4}",
                    id, Path(hud.transform), items.Length, container.m_MaxSize,
                    rt != null ? rt.rect.width.ToString("F0") + "x" + rt.rect.height.ToString("F0") : "?"));
                LogParents(items[0].transform);
            }

            Refill(hud, items, container);
            Geometry geometry;
            if(!Geometries.TryGetValue(id,out geometry)||!SameSlots(geometry.WiredSlots,items))
            {
                Layout(id,items);
                UiFactory.WireNavigation(items,HudDisplayPolicy.Columns(container.m_MaxSize));
                if(geometry!=null)geometry.WiredSlots=items;
            }
        }

        private static bool SameSlots(InventoryItem[] previous,InventoryItem[] current)
        {
            if(previous==null||previous.Length!=current.Length)return false;
            for(int i=0;i<current.Length;i++)if(previous[i]!=current[i])return false;
            return true;
        }
        internal static void InvalidateNavigation(PlayerInventoryHUD hud)
        {Geometry geometry;if(Geometries.TryGetValue(hud.GetInstanceID(),out geometry))geometry.WiredSlots=null;}

        internal static void RefreshGeometry(PlayerInventoryHUD hud)
        {
            Geometry g;if(!Geometries.TryGetValue(hud.GetInstanceID(),out g)||g.First.Target==null)return;
            g.First.CopyLayoutTo(g.First.Target);if(g.Second!=null&&g.Second.Target!=null)g.Second.CopyLayoutTo(g.Second.Target);
            var first=g.First.Target;g.Origin=first.anchoredPosition;g.Pivot=first.pivot;g.Size=first.rect.size;g.Scale=first.localScale;
            g.Step=g.Second!=null&&g.Second.Target!=null?g.Second.Target.anchoredPosition.x-first.anchoredPosition.x:first.rect.width*first.localScale.x;
            if(g.Step<=0f)g.Step=first.rect.width*first.localScale.x;
            var items=Traverse.Create(hud).Field("m_ExpandItemList").GetValue<InventoryItem[]>();
            if(items!=null&&items.Length>0)Layout(hud.GetInstanceID(),items);
        }
        private static void Layout(int id, InventoryItem[] items)
        {
            var parent = items[0].transform.parent;
            var group = parent.GetComponent<LayoutGroup>();
            if (group != null) group.enabled = false;
            Geometry g;if(!Geometries.TryGetValue(id,out g))return;
            bool flat=Flat;int columns=HudDisplayPolicy.Columns(items.Length);
            float scale=flat?.5f:1f;
            Vector2 origin=g.Origin+new Vector2(g.Size.x*g.Scale.x*g.Pivot.x*(scale-1),g.Size.y*g.Scale.y*(1-g.Pivot.y)*(1-scale));
            float vertical=(g.Size.y*g.Scale.y+(g.Step-g.Size.x*g.Scale.x))*scale;
            for (int i = 0; i < items.Length; i++)
            {
                var rect=(RectTransform)items[i].transform;rect.localScale=g.Scale*scale;
                rect.anchoredPosition=origin+new Vector2((i%columns)*g.Step*scale,-(i/columns)*vertical);
            }

        }

        private static void Refill(PlayerInventoryHUD hud, InventoryItem[] items, ItemContainer container)
        {
            for (int i = 0; i < items.Length; i++)
            {
                var slot = items[i];
                if (slot == null)
                {
                    continue;
                }

                int itemIndex = i;
                Item item = itemIndex < container.m_MaxSize ? container.GetItem(itemIndex) : null;

                if (item != null && item.m_ItemData != null)
                {
                    slot.ResetBackgroundColor();
                    slot.SetItemContentImage(item.m_ItemData.m_ItemUIImage, true, true, false, false, true);
                    slot.SetItem(item);
                }
                else
                {
                    slot.SetItemContentImage(null, true, true, false, false, true);
                    slot.StopSmoke();
                }

                if (slot.InteractableElement != null)
                {
                    slot.InteractableElement.onClick.RemoveAllListeners();
                    // Flat slots use absolute inventory indices for mouse and navigation.
                    int captured = i;
                    slot.InteractableElement.onClick.AddListener(delegate
                    {
                        try
                        {
                            Traverse.Create(hud).Method("OnItemClicked", captured, true).GetValue();
                        }
                        catch (Exception e)
                        {
                            Plugin.Log.LogError("[hud] click failed: " + e);
                        }
                    });
                }
                slot.SetIndexOfRepresentation(i);
            }
        }

        internal static void Destroyed(PlayerInventoryHUD hud){int id=hud.GetInstanceID();Geometries.Remove(id);Logged.Remove(id);}

        private static string Path(Transform t)
        {
            if (t == null)
            {
                return "<null>";
            }
            string p = t.name;
            int guard = 0;
            Transform cur = t.parent;
            while (cur != null && guard++ < 6)
            {
                p = cur.name + "/" + p;
                cur = cur.parent;
            }
            return p;
        }

        private static void LogParents(Transform t)
        {
            if (!Plugin.Verbose.Value)
            {
                return;
            }
            var sb = new System.Text.StringBuilder("slot parents:");
            Transform cur = t;
            int guard = 0;
            while (cur != null && guard++ < 6)
            {
                var rt = cur as RectTransform;
                var lg = cur.GetComponent<LayoutGroup>();
                sb.Append(" → ").Append(cur.name);
                if (rt != null)
                {
                    sb.Append("(").Append(rt.rect.width.ToString("F0")).Append("x").Append(rt.rect.height.ToString("F0")).Append(")");
                }
                if (lg != null)
                {
                    sb.Append("[").Append(lg.GetType().Name).Append(lg.enabled ? "" : ",off").Append("]");
                }
                cur = cur.parent;
            }
            Plugin.Log.LogInfo("[hud] " + sb);
        }
    }
}
