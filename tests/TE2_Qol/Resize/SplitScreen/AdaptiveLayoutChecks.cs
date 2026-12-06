using TE2_Qol;
using UnityEngine;

static class AdaptiveLayoutChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var chooser=new AdaptiveInventoryLayout();
        // Same player moves between a tall half, wide quarter, full screen and
        // a narrow single-player window. Player count is deliberately absent.
        foreach(var shape in new[]{0,1,2,3,1,0})foreach(int count in new[]{12,18,24,18}){
            bool tall=shape==0||shape==3;
            var view=shape==2?new Rect(0,0,1920,1080):tall?new Rect(0,0,960,1080):new Rect(960,540,960,540);
            var main=shape==2?new Rect(400,100,828,810):tall?new Rect(60,100,579.6f,567.34f):new Rect(1060,600,414,405);
            var map=shape==2?new Rect(1510,620,356,428):tall?new Rect(665,725,249.2f,300.24f):new Rect(1650,840,178,214);
            float factor=main.width/414;
            SplitBackpackLayout Calculate()=>chooser.Calculate(view,main,map,count,16*factor,14*factor,12*factor,24*factor,61*factor,4*factor);
            var result=Calculate();
            check(result.Horizontal==!tall,"tall half/narrow window chooses below; wide quarter/full window chooses beside based on fitted sizes");
            check(AdaptiveInventoryLayout.Score(result,view,main.width,14*factor,61*factor,4*factor)>0,"selected candidate fits all four rectangles without panel/map/hand overlap");
            check(Math.Abs(result.Map.width-map.width)<.002f&&Math.Abs(result.Map.height-map.height)<.002f,"automatic orientation never changes the native map dimensions");
            if(result.Horizontal){
                check(result.Main.xMax<=result.Backpack.Frame.xMin&&result.Backpack.Frame.yMax<=result.Map.yMin+.02f&&!result.Backpack.Hand.Overlaps(result.Map),"side layout keeps the panel below the map while allowing the separate hand beside it");
                check(result.Backpack.Hand.yMin>=result.Backpack.Frame.yMax,"side layout hand stays above backpack for existing up/down hand navigation");
                float twoRowsBottom=result.Backpack.Viewport.yMax-2*result.Backpack.Cell-result.Backpack.Gap;
                check(Math.Abs(twoRowsBottom-result.Main.yMin-14*factor*result.Scale)<.01f,"first two backpack rows align with the native left-content bottom, independent of total rows");
                float middle=result.Backpack.Frame.xMin-result.Main.xMax;
                check(Math.Abs(result.Main.xMin-view.xMin-2*middle)<.01f&&Math.Abs(view.xMax-result.Backpack.Frame.xMax-2*middle)<.01f,"equal-width side panels retain original 2:1:2 margins instead of docking to the far map edge");
            }else{
                check(result.Main.yMin>=result.Backpack.Frame.yMax&&Math.Abs(result.Backpack.Hand.yMax-result.Backpack.Viewport.yMax)<.002f,"below layout keeps main above bag and hand beside its first row");
            }
            for(int repeat=0;repeat<3;repeat++){
                var again=Calculate();check(again.Main==result.Main&&again.Map==result.Map&&again.Backpack.Hand==result.Backpack.Hand&&again.Horizontal==result.Horizontal,"HUD/open/close polling returns identical cached geometry and orientation");
            }
            // Native source jitter below one hundredth of a pixel cannot move
            // the HUD map or provoke a layout flip.
            var jitter=main;jitter.x+=.001f;
            var stable=chooser.Calculate(view,jitter,map,count,16*factor,14*factor,12*factor,24*factor,61*factor,4*factor);
            check(stable.Main==result.Main&&stable.Map==result.Map,"subpixel baseline noise does not invalidate a settled orientation");
        }
        check(new AdaptiveInventoryLayout().Calculate(new Rect(),new Rect(),new Rect(),18,16,14,12,24,61,4).Backpack.Cell==0,"unready geometry is deferred rather than cached as a valid layout");
        var stableChoice=new AdaptiveInventoryLayout();
        SplitBackpackLayout At(float height)=>stableChoice.Calculate(new(0,0,960,height),new(60,100,414,405),new(740,height-234,178,214),18,16,14,12,24,61,4);
        check(!At(1080).Horizontal,"initial tall viewport chooses below when both candidates retain native sizes");
        foreach(float height in new[]{1000f,930,870,810,750,700,660})check(!At(height).Horizontal,"small successive shape changes keep a settled orientation while candidate scores remain near equal");
        check(At(520).Horizontal,"a significant readability advantage can still switch the settled mode after resizing");
        var aligned=new AdaptiveInventoryLayout();
        var screen=new Rect(0,0,1920,1080);var left=new Rect(400,240,828,810);var miniMap=new Rect(1510,620,356,428);
        foreach(float nativeBottom in new[]{40f,64f,40f})foreach(int capacity in new[]{12,18,24}){
            var panel=aligned.Calculate(screen,left,miniMap,capacity,32,28,24,48,122,8,nativeBottom);
            check(panel.Horizontal,"full-screen side arrangement remains readable after native row-anchor changes");
            float bottomOfSecond=panel.Backpack.Viewport.yMax-2*panel.Backpack.Cell-panel.Backpack.Gap;
            check(Math.Abs(bottomOfSecond-panel.Main.yMin-nativeBottom*panel.Scale)<.01f,"native content inset, rather than caption/map position or final backpack row, anchors the first two rows");
            check(Math.Abs(panel.Backpack.Viewport.yMin-(bottomOfSecond-(panel.Backpack.Rows-2)*(panel.Backpack.Cell+panel.Backpack.Gap)))<.01f,"third/fourth rows extend below the aligned first two without changing their reference");
        }
    }
}
