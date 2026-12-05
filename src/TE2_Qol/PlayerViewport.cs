using UnityEngine;
namespace TE2_Qol
{
    internal static class PlayerViewport
    {
        private static Rect[] _last=new Rect[0];
        internal static bool Split(Player player)
        {var cameras=CameraManager.GetInstance();return player!=null&&cameras!=null&&cameras.GetUsedCameraCount(false)>1;}
        internal static bool Changed()
        {
            var cameras=CameraManager.GetInstance();var current=cameras!=null?cameras.GetCameraViewportRects():null;
            if(current==null)return false;
            bool changed=current.Length!=_last.Length;
            if(!changed)for(int i=0;i<current.Length;i++)if(current[i]!=_last[i]){changed=true;break;}
            if(changed)_last=(Rect[])current.Clone();return changed;
        }
        internal static Rect Bounds(RectTransform space,Player player)
        {
            var cameras=CameraManager.GetInstance();var camera=player!=null&&cameras!=null?cameras.GetCamera(player.m_PlayerCameraManagerBindingID):null;
            var pixels=camera!=null?camera.pixelRect:new Rect(0,0,Screen.width,Screen.height);
            Vector2 min,max;var uiCamera=PointerTools.CameraFor(space);
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(space,new Vector2(pixels.xMin,pixels.yMin),uiCamera,out min)
                &&RectTransformUtility.ScreenPointToLocalPointInRectangle(space,new Vector2(pixels.xMax,pixels.yMax),uiCamera,out max))
                return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
            return space.rect;
        }
        internal static Rect SafeBounds(RectTransform safe,Gamer gamer)
        {
            if(gamer==null||gamer.m_PlayerObject==null)return safe.rect;
            return ViewportGeometry.Intersect(safe.rect,Bounds(safe,gamer.m_PlayerObject));
        }
        internal static void FitTooltip(RectTransform tip,RectTransform safe,Gamer gamer,Vector3 nativeScale)
        {
            // Always start from the native scale, so a wider viewport can grow back.
            Rect bounds=NativeInventoryPanels.BoundsIn(safe,tip),area=SafeBounds(safe,gamer);
            float nativeRatio=Mathf.Abs(nativeScale.x)/Mathf.Max(.0001f,Mathf.Abs(tip.localScale.x));
            float scale=ViewportGeometry.Fit(bounds.size*nativeRatio,area.size);
            var desired=nativeScale*scale;
            if((tip.localScale-desired).sqrMagnitude>.0001f)tip.localScale=desired;
        }
    }
    internal static class ViewportGeometry
    {
        internal static Rect Intersect(Rect a,Rect b)
        {
            float left=Mathf.Max(a.xMin,b.xMin),bottom=Mathf.Max(a.yMin,b.yMin);
            float right=Mathf.Min(a.xMax,b.xMax),top=Mathf.Min(a.yMax,b.yMax);
            return right>left&&top>bottom?Rect.MinMaxRect(left,bottom,right,top):b;
        }
        internal static float Fit(Vector2 content,Vector2 available)
        {return Mathf.Min(1f,Mathf.Min(available.x/Mathf.Max(.01f,content.x),available.y/Mathf.Max(.01f,content.y)));}
    }
}
