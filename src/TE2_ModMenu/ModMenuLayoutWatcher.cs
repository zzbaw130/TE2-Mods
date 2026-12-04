using UnityEngine;

namespace TE2_ModMenu
{
    // Follow native screen notifications and Unity parent-rect changes, then measure
    // after native Update/aspect fitting. Screen size also covers asynchronous SetResolution.
    public sealed class ModMenuLayoutWatcher:MonoBehaviour
    {
        internal T17TabPanel Panel;
        private bool _dirty=true,_refreshing;
        private int _width,_height;
        private void Awake(){QualityManager.PostScreenChangeEvent+=Request;}
        private void OnDestroy(){QualityManager.PostScreenChangeEvent-=Request;}
        private void OnEnable(){Request();}
        private void OnRectTransformDimensionsChange(){Request();}
        internal void Request(){if(!_refreshing)_dirty=true;}
        private void LateUpdate()
        {
            if(Panel==null||_refreshing||(!_dirty&&_width==Screen.width&&_height==Screen.height))return;
            _refreshing=true;
            try
            {
                Canvas.ForceUpdateCanvases();
                ModTab.RefreshLayout(Panel);
            }
            catch(System.Exception e){Plugin.Log.LogWarning("[modmenu layout] "+e);}
            finally{_width=Screen.width;_height=Screen.height;_dirty=false;_refreshing=false;}
        }
    }
}
