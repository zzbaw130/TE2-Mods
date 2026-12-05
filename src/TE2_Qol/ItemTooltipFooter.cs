using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    // Native legends put both prompts in one narrow horizontal row. Measure full
    // width rows instead, and restore pooled tooltips before their next use.
    internal sealed class ItemTooltipFooter
    {
        private sealed class Row
        {
            internal T17Text Text;internal RectState Container,Label;
            internal HorizontalWrapMode Horizontal;internal VerticalWrapMode Vertical;
            internal TextAnchor Alignment;internal bool BestFit;
            internal ContentSizeFitter Fitter;internal bool FitterEnabled,Hidden,WasActive;
        }
        private readonly List<Row> _rows=new List<Row>();
        private readonly LayoutGroup _group;private readonly bool _groupEnabled;
        private readonly ItemActionHints _hints;
        internal ItemTooltipFooter(T17ItemTooltip tooltip,RectTransform footer)
        {
            _group=footer.GetComponent<LayoutGroup>();_groupEnabled=_group!=null&&_group.enabled;
            foreach(var label in new[]{tooltip.m_PrimaryInputLabel,tooltip.m_SecondaryInputLabel,tooltip.m_CancelInputLabel})
            {
                if(label==null)continue;var fitter=label.GetComponent<ContentSizeFitter>();
                _rows.Add(new Row{Text=label,Container=new RectState(label.transform.parent as RectTransform),Label=new RectState(label.rectTransform),
                    Horizontal=label.horizontalOverflow,Vertical=label.verticalOverflow,Alignment=label.alignment,BestFit=label.resizeTextForBestFit,
                    Fitter=fitter,FitterEnabled=fitter!=null&&fitter.enabled});
            }
            _hints=new ItemActionHints(footer,tooltip.m_PrimaryInputLabel!=null?tooltip.m_PrimaryInputLabel:tooltip.m_ItemName);
        }
        internal bool DeviceChanged(Gamer gamer){return _hints.DeviceChanged(gamer);}
        internal float Measure(float width,float gap,float minimum,Gamer gamer,bool native)
        {
            if(_group!=null)_group.enabled=false;float top=0;
            _rows.Sort(delegate(Row a,Row b){return a.Container.Target.GetSiblingIndex().CompareTo(b.Container.Target.GetSiblingIndex());});
            foreach(var row in _rows)
            {
                if(!native){row.WasActive=row.Container.Target.gameObject.activeSelf;row.Hidden=true;row.Container.Target.gameObject.SetActive(false);}
                var text=row.Text;if(!row.Container.Target.gameObject.activeSelf)continue;
                if(row.Fitter!=null)row.Fitter.enabled=false;
                text.resizeTextForBestFit=false;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;text.alignment=TextAnchor.UpperLeft;
                float height=Mathf.Max(text.fontSize*text.lineSpacing,text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text,text.GetGenerationSettings(new Vector2(width,0)))/text.pixelsPerUnit);
                var rect=row.Container.Target;rect.anchorMin=rect.anchorMax=Vector2.up;rect.pivot=Vector2.up;
                rect.anchoredPosition=new Vector2(0,-top);rect.sizeDelta=new Vector2(width,height);
                var label=text.rectTransform;label.anchorMin=Vector2.zero;label.anchorMax=Vector2.one;label.offsetMin=label.offsetMax=Vector2.zero;
                top+=height+gap;
            }
            top=Mathf.Max(native?minimum:0,top>0?top-gap:0);if(top>0)top+=gap;
            _hints.Place(0,top);return top+_hints.Measure(gamer,width,gap);
        }
        internal void Restore()
        {
            foreach(var row in _rows)
            {
                if(row.Hidden){row.Container.Target.gameObject.SetActive(row.WasActive);row.Hidden=false;}
                row.Container.CopyLayoutTo(row.Container.Target);row.Label.CopyLayoutTo(row.Label.Target);
                row.Text.horizontalOverflow=row.Horizontal;row.Text.verticalOverflow=row.Vertical;row.Text.alignment=row.Alignment;row.Text.resizeTextForBestFit=row.BestFit;
                if(row.Fitter!=null)row.Fitter.enabled=row.FitterEnabled;
            }
            if(_group!=null)_group.enabled=_groupEnabled;
            _hints.Hide();
        }
        internal void Destroy(){Restore();_hints.Destroy();}
    }
}
