using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
namespace TE2_Qol
{
 internal static class ModTab
 {
        internal static void RepositionTab(T17TabPanel panel,int index)
        {
            if(index<1||index>=panel.m_Buttons.Length)return;
            var previous=panel.m_Buttons[index-1];var parent=previous.transform.parent as RectTransform;
            Rect area=BoundsIn(parent,previous.transform as RectTransform);
            float gap=index>1?Mathf.Max(0f,area.xMin-BoundsIn(parent,panel.m_Buttons[index-2].transform as RectTransform).xMax):0f;
            var rect=panel.m_Buttons[index].transform as RectTransform;
            rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);
            rect.sizeDelta=area.size;rect.anchoredPosition=new Vector2(area.xMax+gap-parent.rect.xMin,area.yMax-parent.rect.yMax);
        }
        internal static T17Button CloneTab(T17TabPanel panel, T17Button source, int optionsIndex)
        {
            var parent = source.transform.parent as RectTransform;
            Rect sourceBounds = BoundsIn(parent, source.transform as RectTransform);
            float gap = 0f;
            if (optionsIndex > 0)
            {
                Rect previous = BoundsIn(parent, panel.m_Buttons[optionsIndex - 1].transform as RectTransform);
                gap = Mathf.Max(0f, sourceBounds.xMin - previous.xMax);
            }
            var staging = UiFactory.Node("TE2_TabStaging", parent);
            staging.SetActive(false);
            var go = UnityEngine.Object.Instantiate(source.gameObject, staging.transform);
            go.name = "TE2_ModTab";
            go.SetActive(false);
            var button = go.GetComponent<T17Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(delegate { panel.OnTabButtonClicked(button, null); });
            button.OnButtonSelectEvent = new UnityEvent();
            var rect = go.transform as RectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = sourceBounds.size;
            rect.anchoredPosition = new Vector2(sourceBounds.xMax + gap - parent.rect.xMin,
                sourceBounds.yMax - parent.rect.yMax);
            var element = go.GetComponent<LayoutElement>();
            if (element == null) element = go.AddComponent<LayoutElement>();
            element.ignoreLayout = true;
            button.interactable = true;
            go.SetActive(true);
            UnityEngine.Object.DestroyImmediate(staging);
            return button;
        }

        internal static Rect BoundsIn(RectTransform root, RectTransform item)
        {
            var corners = new Vector3[4]; item.GetWorldCorners(corners);
            Vector3 min = root.InverseTransformPoint(corners[0]);
            Vector3 max = root.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        internal static string GetPath(Transform item)
        {
            if (item == null) return "<null>";
            string path = item.name;
            for (Transform parent = item.parent; parent != null; parent = parent.parent)
                path = parent.name + "/" + path;
            return path;
        }

 }
}
