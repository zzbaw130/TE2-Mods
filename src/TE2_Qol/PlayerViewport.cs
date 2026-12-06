using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    internal static class PlayerViewport
    {
        private static Rect[] _last=new Rect[0];
        private static int[] _lastBindings=new int[0];
        internal static bool Split(Player player)
        {var cameras=CameraManager.GetInstance();return player!=null&&cameras!=null&&cameras.GetUsedCameraCount(false)>1;}
        internal static bool Changed()
        {
            var cameras=CameraManager.GetInstance();var current=cameras!=null?cameras.GetCameraViewportRects():null;
            if(current==null)return false;
            bool changed=current.Length!=_last.Length;
            if(!changed)for(int i=0;i<current.Length;i++)if(current[i]!=_last[i]||(int)cameras.GetUsedBindingID(i)!=_lastBindings[i]){changed=true;break;}
            if(changed){
                _last=(Rect[])current.Clone();_lastBindings=new int[current.Length];
                for(int i=0;i<current.Length;i++)_lastBindings[i]=(int)cameras.GetUsedBindingID(i);
            }
            return changed;
        }
        internal static Rect Pixels(Player player)
        {
            var cameras=CameraManager.GetInstance();
            if(player!=null&&cameras!=null){
                // OverscanCamera renders to a 1.2x texture. Camera.pixelRect is in
                // that texture's pixels, not the final display used by the UI.
                var viewports=cameras.GetCameraViewportRects();
                if(viewports!=null)for(int i=0;i<viewports.Length;i++)
                    if(cameras.GetUsedBindingID(i)==player.m_PlayerCameraManagerBindingID)return DisplayPixels(FromComposite(viewports[i]));
                var camera=cameras.GetCamera(player.m_PlayerCameraManagerBindingID);
                if(camera!=null)return DisplayPixels(camera.rect);
            }
            return new Rect(0,0,Screen.width,Screen.height);
        }
        private static Rect DisplayPixels(Rect normalized)
        {return new Rect(normalized.x*Screen.width,normalized.y*Screen.height,normalized.width*Screen.width,normalized.height*Screen.height);}
        private static Rect FromComposite(Rect rect)
        {
            // CameraManager's fixed rectangles use a top-left origin for the
            // compositor; RectTransformUtility screen points use bottom-left.
            // Half screens conceal this difference; 3/4 player rows do not.
            return new Rect(rect.x,1f-rect.yMax,rect.width,rect.height);
        }
        internal static Camera CameraFor(RectTransform rect)
        {
            var canvas=rect.GetComponentInParent<Canvas>();if(canvas==null)return null;
            canvas=canvas.rootCanvas;
            if(canvas.renderMode==RenderMode.ScreenSpaceOverlay)return null;
            if(canvas.worldCamera!=null)return canvas.worldCamera;
            var raycaster=canvas.GetComponent<GraphicRaycaster>();
            return raycaster!=null?raycaster.eventCamera:canvas.renderMode==RenderMode.WorldSpace?Camera.main:null;
        }
        internal static Rect Bounds(RectTransform space,Player player){return FromPixels(space,Pixels(player));}
        internal static Rect FromPixels(RectTransform space,Rect pixels)
        {return FromPixels(space,pixels,CameraFor(space));}
        internal static Rect FromPixels(RectTransform space,Rect pixels,Camera uiCamera)
        {
            Vector2 min,max;
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(space,new Vector2(pixels.xMin,pixels.yMin),uiCamera,out min)
                &&RectTransformUtility.ScreenPointToLocalPointInRectangle(space,new Vector2(pixels.xMax,pixels.yMax),uiCamera,out max))
                return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
            return space.rect;
        }
        internal static Rect ToPixels(RectTransform space,Rect rect)
        {
            var camera=CameraFor(space);
            var min=RectTransformUtility.WorldToScreenPoint(camera,space.TransformPoint(new Vector3(rect.xMin,rect.yMin,0)));
            var max=RectTransformUtility.WorldToScreenPoint(camera,space.TransformPoint(new Vector3(rect.xMax,rect.yMax,0)));
            return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        internal static Rect ScreenBounds(RectTransform rect){return ToPixels(rect,rect.rect);}
        internal static Rect InSpace(RectTransform space,RectTransform rect){return FromPixels(space,ScreenBounds(rect));}
        internal static void MovePixels(RectTransform target,Vector2 delta)
        {
            if(delta.sqrMagnitude<.0001f)return;
            var camera=CameraFor(target);var pivot=RectTransformUtility.WorldToScreenPoint(camera,target.position);
            Vector3 world;
            if(RectTransformUtility.ScreenPointToWorldPointInRectangle(target,pivot+delta,camera,out world))target.position=world;
        }
        internal static Rect SafeBounds(RectTransform safe,Gamer gamer)
        {
            if(gamer==null||gamer.m_PlayerObject==null)return safe.rect;
            return ViewportGeometry.Intersect(safe.rect,Bounds(safe,gamer.m_PlayerObject));
        }
        internal static void FitTooltip(RectTransform tip,RectTransform safe,Gamer gamer,Vector3 nativeScale)
        {
            // Always start from the native scale, so a wider viewport can grow back.
            Rect bounds=ScreenBounds(tip),area=ToPixels(safe,SafeBounds(safe,gamer));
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
