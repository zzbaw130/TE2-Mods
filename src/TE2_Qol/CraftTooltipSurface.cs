using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    // 用原生提示框纹理绘制九宫格；边界来自原生标题、材料和按钮区域，保持边框与标题带比例。
    internal sealed class CraftTooltipSurface:MaskableGraphic
    {
        private Sprite _source;
        private Vector4 _caps;
        public override Texture mainTexture{get{return _source!=null?_source.texture:Texture2D.whiteTexture;}}
        internal void Configure(T17Image original,Vector4 insets,float nativeWidth)
        {
            _source=original.sprite;
            float scale=nativeWidth/_source.rect.width;
            _caps=insets/scale;color=original.color;material=original.material;raycastTarget=false;SetAllDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(_source==null)return;
            Rect frame=rectTransform.rect,tex=_source.textureRect;
            float scale=frame.width/_source.rect.width;Vector2 offset=_source.textureRectOffset;
            Rect body=Rect.MinMaxRect(frame.xMin+offset.x*scale,frame.yMin+offset.y*scale,
                frame.xMax-(_source.rect.width-tex.width-offset.x)*scale,
                frame.yMax-(_source.rect.height-tex.height-offset.y)*scale);
            float left=Mathf.Min(_caps.x,tex.width*0.5f),right=Mathf.Min(_caps.z,tex.width*0.5f);
            float bottom=Mathf.Min(_caps.y,tex.height*0.5f),top=Mathf.Min(_caps.w,tex.height-bottom);
            float[] x={body.xMin,body.xMin+left*scale,body.xMax-right*scale,body.xMax};
            float[] y={body.yMin,body.yMin+bottom*scale,body.yMax-top*scale,body.yMax};
            float[] u={tex.xMin,tex.xMin+left,tex.xMax-right,tex.xMax};
            float[] v={tex.yMin,tex.yMin+bottom,tex.yMax-top,tex.yMax};
            for(int row=0;row<3;row++)for(int col=0;col<3;col++)
            {
                int start=vh.currentVertCount;
                vh.AddVert(new Vector3(x[col],y[row]),color,new Vector2(u[col]/_source.texture.width,v[row]/_source.texture.height));
                vh.AddVert(new Vector3(x[col],y[row+1]),color,new Vector2(u[col]/_source.texture.width,v[row+1]/_source.texture.height));
                vh.AddVert(new Vector3(x[col+1],y[row+1]),color,new Vector2(u[col+1]/_source.texture.width,v[row+1]/_source.texture.height));
                vh.AddVert(new Vector3(x[col+1],y[row]),color,new Vector2(u[col+1]/_source.texture.width,v[row]/_source.texture.height));
                vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start+2,start+3,start);
            }
        }
    }
}
