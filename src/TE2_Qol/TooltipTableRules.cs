using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    internal sealed class TooltipTableRules:MaskableGraphic
    {
        private int _rows,_columns;
        private float _line;
        internal void Configure(int rows,int columns,float line,Color tint)
        {_rows=rows;_columns=columns;_line=line;color=tint;raycastTarget=false;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();if(_rows<=0||_columns<=0)return;
            Rect rect=rectTransform.rect;
            for(int column=0;column<=_columns;column++)
            {
                float x=Mathf.Clamp(rect.xMin+rect.width*column/_columns-_line*.5f,rect.xMin,rect.xMax-_line);
                Quad(helper,new Rect(x,rect.yMin,_line,rect.height));
            }
            for(int row=0;row<=_rows;row++)
            {
                float y=Mathf.Clamp(rect.yMin+rect.height*row/_rows-_line*.5f,rect.yMin,rect.yMax-_line);
                Quad(helper,new Rect(rect.xMin,y,rect.width,_line));
            }
        }
        private void Quad(VertexHelper helper,Rect rect)
        {
            int start=helper.currentVertCount;var vertex=UIVertex.simpleVert;vertex.color=color;
            vertex.position=new Vector3(rect.xMin,rect.yMin);helper.AddVert(vertex);
            vertex.position=new Vector3(rect.xMin,rect.yMax);helper.AddVert(vertex);
            vertex.position=new Vector3(rect.xMax,rect.yMax);helper.AddVert(vertex);
            vertex.position=new Vector3(rect.xMax,rect.yMin);helper.AddVert(vertex);
            helper.AddTriangle(start,start+1,start+2);helper.AddTriangle(start,start+2,start+3);
        }
    }
}
