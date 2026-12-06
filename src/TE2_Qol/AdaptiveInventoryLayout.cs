using UnityEngine;
namespace TE2_Qol
{
    // One chooser per native menu shell, shared by HUD and all inventory pages.
    internal sealed class AdaptiveInventoryLayout
    {
        private bool _ready;
        private Rect _viewport,_main,_map;
        private int _capacity;
        private float _verticalGap,_inset,_captionInset,_captionHeight,_cell,_gap,_rowBottomInset;
        private SplitBackpackLayout _last;
        private static bool Near(float a,float b){return Mathf.Abs(a-b)<.01f;}
        private static bool Same(Rect a,Rect b){return Near(a.x,b.x)&&Near(a.y,b.y)&&Near(a.width,b.width)&&Near(a.height,b.height);}
        internal SplitBackpackLayout Calculate(Rect viewport,Rect main,Rect map,int capacity,float verticalGap,
            float inset,float captionInset,float captionHeight,float cell,float gap,float rowBottomInset=-1f)
        {
            if(rowBottomInset<0f)rowBottomInset=inset;
            if(_ready&&Same(viewport,_viewport)&&Same(main,_main)&&Same(map,_map)&&capacity==_capacity
                &&Near(verticalGap,_verticalGap)&&Near(inset,_inset)&&Near(captionInset,_captionInset)
                &&Near(captionHeight,_captionHeight)&&Near(cell,_cell)&&Near(gap,_gap)&&Near(rowBottomInset,_rowBottomInset))return _last;
            var below=SplitBackpackLayout.Calculate(viewport,main,map,capacity,verticalGap,inset,captionInset,captionHeight,cell,gap);
            var beside=Beside(viewport,main,map,capacity,inset,captionInset,captionHeight,cell,gap,rowBottomInset);
            float belowScore=Score(below,viewport,main.width,inset,cell,gap);
            float besideScore=Score(beside,viewport,main.width,inset,cell,gap);
            if(belowScore<0f&&besideScore<0f){_ready=false;return new SplitBackpackLayout();}
            bool horizontal;
            // A small advantage does not justify changing orientation. On first
            // use, equally readable candidates follow the viewport's long axis.
            if(besideScore<0f)horizontal=false;
            else if(belowScore<0f)horizontal=true;
            else if(Mathf.Abs(besideScore-belowScore)<.05f){
                float aspect=viewport.width/viewport.height;
                float oldAspect=_ready?_viewport.width/_viewport.height:aspect;
                bool similarShape=_ready&&Mathf.Abs(aspect-oldAspect)<=Mathf.Max(aspect,oldAspect)*.1f;
                horizontal=similarShape?_last.Horizontal:viewport.width>=viewport.height;
            }
            else horizontal=besideScore>belowScore;
            _last=horizontal?beside:below;
            _viewport=viewport;_main=main;_map=map;_capacity=capacity;
            _verticalGap=verticalGap;_inset=inset;_captionInset=captionInset;_captionHeight=captionHeight;_cell=cell;_gap=gap;_rowBottomInset=rowBottomInset;
            _ready=_last.Backpack.Cell>0f;return _last;
        }
        internal static float Score(SplitBackpackLayout layout,Rect viewport,float mainWidth,float inset,float cell,float gap)
        {
            var bag=layout.Backpack;
            if(bag.Cell<=0f||!Inside(viewport,layout.Main)||!Inside(viewport,layout.Map)||!Inside(viewport,bag.Frame)||!Inside(viewport,bag.Hand)
                ||layout.Main.Overlaps(bag.Frame)||layout.Main.Overlaps(bag.Hand)||layout.Main.Overlaps(layout.Map)
                ||bag.Frame.Overlaps(layout.Map)||bag.Hand.Overlaps(layout.Map))return -1f;
            float nativeCell=cell*Mathf.Min(1f,(mainWidth-2f*inset)/(CapacityPolicy.Columns*cell+(CapacityPolicy.Columns-1)*gap));
            return Mathf.Min(layout.Scale,bag.Cell/Mathf.Max(.01f,nativeCell));
        }
        private static bool Inside(Rect outer,Rect inner)
        {return inner.xMin>=outer.xMin-.02f&&inner.yMin>=outer.yMin-.02f&&inner.xMax<=outer.xMax+.02f&&inner.yMax<=outer.yMax+.02f;}
        internal static SplitBackpackLayout Beside(Rect viewport,Rect main,Rect map,int capacity,
            float inset,float captionInset,float captionHeight,float cell,float gap,float rowBottomInset=-1f)
        {
            if(viewport.width<=0||viewport.height<=0||main.width<=0||main.height<=0||cell<=0)return new SplitBackpackLayout();
            float cellFit=Mathf.Min(1f,(main.width-2f*inset)/(CapacityPolicy.Columns*cell+(CapacityPolicy.Columns-1)*gap));
            if(cellFit<=0f)return new SplitBackpackLayout();
            if(rowBottomInset<0f)rowBottomInset=inset;
            int rows=Mathf.Max(1,(capacity+CapacityPolicy.Columns-1)/CapacityPolicy.Columns);
            float hand=cell*cellFit,spacing=gap*cellFit;
            float bagHeight=inset+captionInset+captionHeight+gap+rows*hand+(rows-1)*spacing;
            map.x=Mathf.Clamp(map.xMin,viewport.xMin,Mathf.Max(viewport.xMin,viewport.xMax-map.width));
            map.y=Mathf.Clamp(map.yMax,viewport.yMin+Mathf.Min(map.height,viewport.height),viewport.yMax)-map.height;
            // Match the original equal-width pair and 2:1:2 outer/middle margins.
            // The first two bag rows align with the native left content bottom;
            // additional rows extend down rather than moving the whole bag down.
            float lower=Mathf.Max(0f,(rows-2)*(hand+spacing)+inset-rowBottomInset);
            float topFromMain=rowBottomInset+2f*hand+spacing+captionInset+captionHeight+gap;
            float scale=Mathf.Min(1f,Mathf.Min(viewport.height/(main.height+lower),viewport.width/(main.width*2f+gap*5f)));
            scale=Mathf.Min(scale,Mathf.Min((map.yMin-viewport.yMin)/(topFromMain+gap+lower),
                (map.xMin-viewport.xMin-viewport.width*.4f)/(main.width*.2f+gap)));
            if(scale<=.0001f)return new SplitBackpackLayout();
            float width=main.width*scale;
            float unit=Mathf.Max(0f,(viewport.width-width*2f)/5f);
            float mainX=viewport.xMin+unit*2f,bagX=mainX+width+unit;
            float minY=viewport.yMin+lower*scale;
            float maxY=Mathf.Min(viewport.yMax-main.height*scale,map.yMin-(topFromMain+gap)*scale);
            float mainY=Mathf.Clamp(main.yMin+(main.height-main.height*scale)*.5f,minY,Mathf.Max(minY,maxY));
            float bagTop=mainY+topFromMain*scale;
            var bag=BackpackLayout.Calculate(new Rect(bagX,bagTop-bagHeight*scale,width,bagHeight*scale),
                inset*scale,captionInset*scale,captionHeight*scale,capacity,cell*scale,gap*scale);
            return new SplitBackpackLayout{Main=new Rect(mainX,mainY,width,main.height*scale),Map=map,Backpack=bag,Scale=scale,MapScale=1f,Horizontal=true};
        }
    }
}
