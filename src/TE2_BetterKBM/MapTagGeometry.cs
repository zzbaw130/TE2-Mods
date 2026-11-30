using UnityEngine;
namespace TE2_BetterKBM
{
    internal static class MapTagGeometry
    {
        // Invert the native pin projection, using the displayed UV crop. No
        // assumptions about texture resolution, map centre, zoom or floor size.
        internal static bool TryWorldPosition(Rect area,Rect uv,Vector2 local,Vector2 origin,Vector2 stepX,Vector2 stepY,out Vector2 world)
        {
            world=Vector2.zero;
            float dx=stepX.x-origin.x,dy=stepY.y-origin.y;
            if(area.width<=0||area.height<=0||!area.Contains(local)||dx<=0||dy<=0)return false;
            float x=uv.x+(local.x-area.xMin)/area.width*uv.width;
            float y=uv.y+(local.y-area.yMin)/area.height*uv.height;
            world=new Vector2((x-origin.x)/dx,(y-origin.y)/dy);
            return !float.IsNaN(world.x)&&!float.IsNaN(world.y)&&!float.IsInfinity(world.x)&&!float.IsInfinity(world.y);
        }
    }
}
