using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_ModMenu
{
    // Dialogs are pooled. Literal labels/layout must not leak into native dialogs.
    internal sealed class BindingDialogView:MonoBehaviour
    {
        private sealed class Label
        {
            internal T17Text Text;internal bool Localize;internal TextStyleState Style;
            internal Label(T17Text text){Text=text;Localize=text.m_bNeedsLocalization;Style=new TextStyleState(text);}
            internal void Restore(){if(Text!=null){Text.m_bNeedsLocalization=Localize;Style.Restore();}}
        }
        private readonly List<Label> _labels=new List<Label>();
        private readonly List<RectState> _rects=new List<RectState>();
        private readonly Dictionary<T17Button,Navigation> _navigation=new Dictionary<T17Button,Navigation>();
        internal static void Configure(T17DialogBox dialog,string title,string message,string confirm,string decline,string cancel)
        {
            var view=dialog.GetComponent<BindingDialogView>();if(view==null)view=dialog.gameObject.AddComponent<BindingDialogView>();view.Restore();
            view.Set(dialog.m_Title,title);view.Set(dialog.m_Message,message);
            var buttons=new List<T17Button>();
            foreach(var button in new[]{dialog.m_ConfirmButton,dialog.m_DeclineButton,dialog.m_CancelButton}){
                if(button==null)continue;view._rects.Add(new RectState((RectTransform)button.transform));view._navigation[button]=button.navigation;
                string text=button==dialog.m_ConfirmButton?confirm:button==dialog.m_DeclineButton?decline:cancel;
                view.Set(button.GetComponentInChildren<T17Text>(true),text??string.Empty);
                if(button.gameObject.activeSelf)buttons.Add(button);
            }
            // Native two-choice prefabs place Decline and Cancel at the same spot.
            if(buttons.Count>1){
                var root=(RectTransform)dialog.transform;var area=MenuGeometry.BoundsIn(root,(RectTransform)buttons[0].transform);
                foreach(var button in buttons){var bounds=MenuGeometry.BoundsIn(root,(RectTransform)button.transform);area=Rect.MinMaxRect(Mathf.Min(area.xMin,bounds.xMin),Mathf.Min(area.yMin,bounds.yMin),Mathf.Max(area.xMax,bounds.xMax),Mathf.Max(area.yMax,bounds.yMax));}
                var columns=BindingDialogLayout.Columns(area,buttons.Count);
                for(int i=0;i<buttons.Count;i++){
                    var target=(RectTransform)buttons[i].transform;var parent=(RectTransform)target.parent;var column=columns[i];
                    Vector3 min=parent.InverseTransformPoint(root.TransformPoint(column.min)),max=parent.InverseTransformPoint(root.TransformPoint(column.max));
                    MenuGeometry.Place(target,parent,Rect.MinMaxRect(min.x,min.y,max.x,max.y));
                    var nav=buttons[i].navigation;nav.mode=Navigation.Mode.Explicit;nav.selectOnLeft=i>0?buttons[i-1]:null;nav.selectOnRight=i+1<buttons.Count?buttons[i+1]:null;nav.selectOnUp=nav.selectOnDown=null;buttons[i].navigation=nav;
                }
            }
            Canvas.ForceUpdateCanvases();foreach(var label in view._labels)NativeTypography.Fit(label.Text,label.Style.FontSize,true);
        }
        private void Set(T17Text text,string value)
        {if(text==null)return;_labels.Add(new Label(text));text.SetNonLocalizedText(value??string.Empty,true);}
        private void Restore()
        {foreach(var rect in _rects)rect.Restore();foreach(var label in _labels)label.Restore();foreach(var pair in _navigation)if(pair.Key!=null)pair.Key.navigation=pair.Value;_rects.Clear();_labels.Clear();_navigation.Clear();}
        private void OnDisable(){Restore();}
    }
}
