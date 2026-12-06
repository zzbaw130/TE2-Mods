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
            float mapAndHand=map.height+cell*cellScale+gap*cellScale;
            float scale=ViewportGeometry.Fit(new Vector2(main.x+map.width,Mathf.Max(total,mapAndHand)),viewport.size);
            float unit=Mathf.Max(0f,(viewport.width-(main.x+map.width)*scale)/5f);
            float x=viewport.xMin+unit*2f,top=viewport.yMax-(viewport.height-total*scale)*.5f;
            var result=new SplitBackpackLayout {Scale=scale,MapScale=scale,Main=new Rect(x,top-main.y*scale,main.x*scale,main.y*scale)};
            result.Map=new Rect(result.Main.xMax+unit,map.yMax-map.height*scale,map.width*scale,map.height*scale);
            // Preserve the original minimap top; only the narrow-viewport fallback changes its scale.
            result.Map.y=Mathf.Clamp(result.Map.yMax,viewport.yMin+mapAndHand*scale,viewport.yMax)-result.Map.height;
            float bagTop=result.Main.yMin-verticalGap*scale;
            result.Backpack=BackpackLayout.Calculate(new Rect(x,bagTop-bagHeight*scale,main.x*scale,bagHeight*scale),
                inset*scale,captionInset*scale,captionHeight*scale,capacity,cell*scale,gap*scale);
            var bag=result.Backpack;
            float handTop=bag.Viewport.yMax;
            bag.Hand=new Rect(bag.Frame.xMax+bag.Gap,handTop-bag.Cell,bag.Cell,bag.Cell);
            // The hand must stay aligned with row one. If the right column is
            // exceptionally tall, fit the minimap above it instead of moving the hand.
            float mapTop=Mathf.Clamp(result.Map.yMax,handTop+bag.Gap+Mathf.Min(result.Map.height,viewport.yMax-handTop-bag.Gap),viewport.yMax);
            float mapFit=Mathf.Min(1f,Mathf.Max(0f,mapTop-handTop-bag.Gap)/Mathf.Max(.01f,result.Map.height));
            result.MapScale*=mapFit;
            result.Map=new Rect(result.Map.xMin,mapTop-result.Map.height*mapFit,result.Map.width*mapFit,result.Map.height*mapFit);
            float fittedUnit=Mathf.Max(0f,(viewport.width-result.Main.width-result.Map.width)/5f);
            float dx=viewport.xMin+2f*fittedUnit-result.Main.xMin;
            result.Main.x+=dx;bag.Frame.x+=dx;bag.Title.x+=dx;bag.Viewport.x+=dx;bag.Hand.x+=dx;
            result.Map.x=result.Main.xMax+fittedUnit;
            // The hand lives below the map in the same right-side column.
            if(bag.Hand.xMax>viewport.xMax)bag.Hand.x=viewport.xMax-bag.Hand.width;
            result.Backpack=bag;return result;
        }
    }
}
