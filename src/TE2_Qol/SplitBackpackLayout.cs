using UnityEngine;
namespace TE2_Qol
{
    internal struct SplitBackpackLayout
    {
        internal Rect Main,Map;
        internal BackpackLayout Backpack;
        internal float Scale;
        internal float MapScale;
        internal static SplitBackpackLayout Calculate(Rect viewport,Vector2 main,Rect map,int capacity,float verticalGap,
            float inset,float captionInset,float captionHeight,float cell,float gap)
        {
            if(viewport.width<=0f||viewport.height<=0f||main.x<=0f||main.y<=0f||cell<=0f)return new SplitBackpackLayout();
            int rows=Mathf.Max(1,(capacity+CapacityPolicy.Columns-1)/CapacityPolicy.Columns);
            float cellScale=Mathf.Min(1f,(main.x-2f*inset)/(CapacityPolicy.Columns*cell+(CapacityPolicy.Columns-1)*gap));
            float bagHeight=inset+captionInset+captionHeight+gap+rows*cell*cellScale+(rows-1)*gap*cellScale;
            float total=main.y+verticalGap+bagHeight;
            // The HUD minimap keeps its native size. Fit only the left stack.
            float scale=Mathf.Min(1f,Mathf.Min(viewport.height/total,
                Mathf.Max(0f,viewport.width-map.width)/main.x));
            for(int attempt=0;attempt<2;attempt++){
                if(scale<=.0001f)return new SplitBackpackLayout();
                float unit=Mathf.Max(0f,(viewport.width-main.x*scale-map.width)/5f);
                float x=viewport.xMin+unit*2f,top=viewport.yMax-(viewport.height-total*scale)*.5f;
                var result=new SplitBackpackLayout {Scale=scale,MapScale=1f,Main=new Rect(x,top-main.y*scale,main.x*scale,main.y*scale)};
                float mapTop=Mathf.Clamp(map.yMax,viewport.yMin+Mathf.Min(map.height,viewport.height),viewport.yMax);
                result.Map=new Rect(result.Main.xMax+unit,mapTop-map.height,map.width,map.height);
                float bagTop=result.Main.yMin-verticalGap*scale;
                result.Backpack=BackpackLayout.Calculate(new Rect(x,bagTop-bagHeight*scale,main.x*scale,bagHeight*scale),
                    inset*scale,captionInset*scale,captionHeight*scale,capacity,cell*scale,gap*scale);
                var bag=result.Backpack;
                float handTop=bag.Viewport.yMax;
                bag.Hand=new Rect(bag.Frame.xMax+bag.Gap,handTop-bag.Cell,bag.Cell,bag.Cell);
                if(attempt==0&&bag.Hand.Overlaps(result.Map)){
                    // Only reserve an entire hand-width middle margin when the
                    // native map really intersects row one, preserving normal sizes.
                    scale=Mathf.Min(scale,Mathf.Max(0f,viewport.width-map.width)/(main.x+5f*(cell+gap)*cellScale));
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
