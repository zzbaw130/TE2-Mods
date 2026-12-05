using System.Collections.Generic;
using UnityEngine.UI;

namespace TE2_ModMenu
{
    internal static class BindingListNavigation
    {
        internal static void Rebuild(OptionsControlsMenu menu,IList<T17Button> rows,int focusIndex)
        {
            if(rows.Count==0)return;
            var scroll=menu.m_DesktopPanelScrollView;
            for(int i=0;i<rows.Count;i++){
                var nav=rows[i].navigation;nav.mode=Navigation.Mode.Explicit;
                nav.selectOnUp=i>0?rows[i-1]:scroll.m_TopSelectable;
                nav.selectOnDown=i+1<rows.Count?rows[i+1]:scroll.m_BottomSelectable;
                rows[i].navigation=nav;
            }
            menu.m_TopSelectable=rows[0];
            if(focusIndex<0||menu.CachedEventSystem==null)return;
            if(focusIndex>=rows.Count)focusIndex=rows.Count-1;
            var target=rows[focusIndex];menu.CachedEventSystem.SetSelectedGameObject(null);
            menu.CachedEventSystem.SetSelectedGameObject(target.gameObject);
            scroll.ScrollToEntry(target.gameObject,true);
        }
    }
}
