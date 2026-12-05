using UnityEngine;
namespace TE2_Qol
{
    internal static class TooltipNavigationMath
    {
        internal static int First(Vector2[] points)
        {int best=-1;for(int i=0;i<points.Length;i++)if(best<0||points[i].y>points[best].y+.01f||Mathf.Abs(points[i].y-points[best].y)<.01f&&points[i].x<points[best].x)best=i;return best;}
        internal static int Move(Vector2[] points,int current,BrowseDirection direction)
        {
            if(current<0||current>=points.Length)return First(points);int best=current;float score=float.MaxValue;
            for(int i=0;i<points.Length;i++){
                var delta=points[i]-points[current];float forward=direction==BrowseDirection.Left?-delta.x:direction==BrowseDirection.Right?delta.x:direction==BrowseDirection.Up?delta.y:direction==BrowseDirection.Down?-delta.y:0;
                float cross=direction==BrowseDirection.Left||direction==BrowseDirection.Right?Mathf.Abs(delta.y):Mathf.Abs(delta.x);
                if(forward<=.01f||forward<cross*.5f)continue;float next=forward+cross*3f;if(next<score){score=next;best=i;}
            }return best;
        }
    }
}
