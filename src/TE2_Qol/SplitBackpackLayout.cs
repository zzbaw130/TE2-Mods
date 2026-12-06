using UnityEngine;
namespace TE2_Qol
{
    internal struct SplitBackpackLayout
    {
        internal Rect Main,Map;
        internal BackpackLayout Backpack;
        internal float Scale;
        internal float MapScale;
        internal bool Redistributed;
        internal bool Horizontal;
        internal static SplitBackpackLayout Calculate(Rect viewport,Rect main,Rect map,int capacity,float verticalGap,
            float inset,float captionInset,float captionHeight,float cell,float gap)
        {
            if(viewport.width<=0f||viewport.height<=0f||main.width<=0f||main.height<=0f||cell<=0f)return new SplitBackpackLayout();
            int rows=Mathf.Max(1,(capacity+CapacityPolicy.Columns-1)/CapacityPolicy.Columns);
            float cellScale=Mathf.Min(1f,(main.width-2f*inset)/(CapacityPolicy.Columns*cell+(CapacityPolicy.Columns-1)*gap));
            float bagHeight=inset+captionInset+captionHeight+gap+rows*cell*cellScale+(rows-1)*gap*cellScale;
            float total=main.height+verticalGap+bagHeight;
            // First lift the original panel vertically, keeping its horizontal
            // center and the native HUD map position. Redistribute only on collision.
            float scale=Mathf.Min(1f,Mathf.Min(viewport.height/total,viewport.width/(main.width+(cell+gap)*cellScale)));
            for(int attempt=0;attempt<3;attempt++){
                if(attempt==1)scale=Mathf.Min(scale,Mathf.Max(0f,viewport.width-map.width)/main.width);
                if(scale<=.0001f)return new SplitBackpackLayout();
                float unit=Mathf.Max(0f,(viewport.width-main.width*scale-map.width)/5f);
                float x=attempt==0?Mathf.Clamp(main.xMin+main.width*(1f-scale)*.5f,viewport.xMin,Mathf.Max(viewport.xMin,viewport.xMax-(main.width+(cell+gap)*cellScale)*scale)):viewport.xMin+unit*2f;
                float top=viewport.yMax-(viewport.height-total*scale)*.5f;
                var result=new SplitBackpackLayout {Scale=scale,MapScale=1f,Redistributed=attempt>0,Main=new Rect(x,top-main.height*scale,main.width*scale,main.height*scale)};
                float mapTop=Mathf.Clamp(map.yMax,viewport.yMin+Mathf.Min(map.height,viewport.height),viewport.yMax);
                float mapX=attempt==0?Mathf.Clamp(map.xMin,viewport.xMin,Mathf.Max(viewport.xMin,viewport.xMax-map.width)):result.Main.xMax+unit;
                result.Map=new Rect(mapX,mapTop-map.height,map.width,map.height);
                float bagTop=result.Main.yMin-verticalGap*scale;
                result.Backpack=BackpackLayout.Calculate(new Rect(x,bagTop-bagHeight*scale,main.width*scale,bagHeight*scale),
                    inset*scale,captionInset*scale,captionHeight*scale,capacity,cell*scale,gap*scale);
                var bag=result.Backpack;
                float handTop=bag.Viewport.yMax;
                bag.Hand=new Rect(bag.Frame.xMax+bag.Gap,handTop-bag.Cell,bag.Cell,bag.Cell);
                if(attempt==0&&(result.Main.Overlaps(result.Map)||bag.Frame.Overlaps(result.Map)||bag.Hand.Overlaps(result.Map)))continue;
                if(attempt==1&&bag.Hand.Overlaps(result.Map)){
                    // Only reserve an entire hand-width middle margin when the
                    // native map really intersects row one, preserving normal sizes.
                    scale=Mathf.Min(scale,Mathf.Max(0f,viewport.width-map.width)/(main.width+5f*(cell+gap)*cellScale));
                    continue;
                }
                // The hand remains beside row one; map size never depends on it.
                if(bag.Hand.xMax>viewport.xMax)bag.Hand.x=viewport.xMax-bag.Hand.width;
                result.Backpack=bag;return result;
            }
            return new SplitBackpackLayout();
        }
    }
}
