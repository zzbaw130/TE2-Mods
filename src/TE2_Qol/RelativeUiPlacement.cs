using UnityEngine;
namespace TE2_Qol
{
    // Keep our displacement separate from native camera-count/resolution updates.
    internal sealed class RelativeUiPlacement
    {
        internal readonly RectTransform Target;
        private Vector3 _nativePosition,_nativeScale,_appliedPosition,_appliedScale;
        private bool _applied;
        private readonly Vector3[] _corners=new Vector3[4];
        internal RelativeUiPlacement(RectTransform target){Target=target;Observe();}
        private void Observe()
        {
            if(!_applied||(Target.localPosition-_appliedPosition).sqrMagnitude>.0001f)_nativePosition=Target.localPosition;
            if(!_applied||(Target.localScale-_appliedScale).sqrMagnitude>.0001f)_nativeScale=Target.localScale;
        }
        internal Vector3 NativeScale{get{Observe();return _nativeScale;}}
        internal Rect BoundsOf(RectTransform child,RectTransform space)
        {
            Observe();var matrix=Matrix4x4.TRS(_nativePosition,Target.localRotation,_nativeScale);
            child.GetWorldCorners(_corners);
            Vector2 min=new Vector2(float.MaxValue,float.MaxValue),max=new Vector2(float.MinValue,float.MinValue);
            foreach(var corner in _corners){
                var point=space.InverseTransformPoint(Target.parent.TransformPoint(matrix.MultiplyPoint3x4(Target.InverseTransformPoint(corner))));
                min=Vector2.Min(min,point);max=Vector2.Max(max,point);
            }
            return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        internal Rect PixelBoundsOf(RectTransform child)
        {
            Observe();var matrix=Matrix4x4.TRS(_nativePosition,Target.localRotation,_nativeScale);
            child.GetWorldCorners(_corners);var camera=PlayerViewport.CameraFor(child);
            Vector2 min=new Vector2(float.MaxValue,float.MaxValue),max=new Vector2(float.MinValue,float.MinValue);
            foreach(var corner in _corners){
                var world=Target.parent.TransformPoint(matrix.MultiplyPoint3x4(Target.InverseTransformPoint(corner)));
                var point=RectTransformUtility.WorldToScreenPoint(camera,world);
                min=Vector2.Min(min,point);max=Vector2.Max(max,point);
            }
            return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        internal void PlacePositionPixels(RectTransform child,Rect desired)
        {
            Observe();var actual=PlayerViewport.ScreenBounds(child);
            PlayerViewport.MovePixels(Target,new Vector2(desired.xMin-actual.xMin,desired.yMax-actual.yMax));
            _appliedPosition=Target.localPosition;_appliedScale=Target.localScale;_applied=true;
        }
        internal void PlacePixels(RectTransform child,Rect desired,float scale)
        {
            Observe();var desiredScale=_nativeScale*scale;
            if((Target.localScale-desiredScale).sqrMagnitude>.0001f)Target.localScale=desiredScale;
            var actual=PlayerViewport.ScreenBounds(child);
            float correction=ViewportGeometry.Fit(actual.size,desired.size);
            if(correction<.9999f){Target.localScale*=correction;actual=PlayerViewport.ScreenBounds(child);}
            PlayerViewport.MovePixels(Target,new Vector2(desired.xMin-actual.xMin,desired.yMax-actual.yMax));
            _appliedPosition=Target.localPosition;_appliedScale=Target.localScale;_applied=true;
        }
        internal void Place(RectTransform child,RectTransform space,Rect desired,float scale)
        {
            Observe();var desiredScale=_nativeScale*scale;
            if((Target.localScale-desiredScale).sqrMagnitude>.0001f)Target.localScale=desiredScale;
            Rect actual=NativeInventoryPanels.BoundsIn(space,child);
            var delta=new Vector3(desired.xMin-actual.xMin,desired.yMax-actual.yMax,0);
            if(delta.sqrMagnitude>.0001f)Target.position+=space.TransformVector(delta);
            _appliedPosition=Target.localPosition;_appliedScale=Target.localScale;_applied=true;
        }
        internal void Restore()
        {
            if(!_applied||Target==null){_applied=false;return;}
            Observe();Target.localPosition=_nativePosition;Target.localScale=_nativeScale;_applied=false;
        }
    }
}
