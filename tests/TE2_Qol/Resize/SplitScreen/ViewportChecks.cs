using TE2_Qol;
using UnityEngine;

static class ViewportChecks
{
    internal static void Run(Action<bool,string> check)
    {
        bool Near(float a,float b)=>Math.Abs(a-b)<.002f;
        var canvas=new GameObject().transform;canvas.localPosition=new(960,540,0);canvas.sizeDelta=new(1920,1080);canvas.pivot=new(.5f,.5f);
        var one=new GameObject().AddComponent<Player>();one.m_PlayerCameraManagerBindingID=11;
        var two=new GameObject().AddComponent<Player>();two.m_PlayerCameraManagerBindingID=29;
        var cameras=CameraManager.Current;cameras.Count=2;cameras.Cameras[11]=new(){pixelRect=new(0,0,960,1080)};cameras.Cameras[29]=new(){pixelRect=new(960,0,960,1080)};
        var left=PlayerViewport.Bounds(canvas,one);var right=PlayerViewport.Bounds(canvas,two);
        check(left==new Rect(-960,-540,960,1080)&&right==new Rect(0,-540,960,1080),"camera binding, rather than player list index, determines each viewport and its local-space offset");
        canvas.localScale=new(2,2,1);left=PlayerViewport.Bounds(canvas,one);right=PlayerViewport.Bounds(canvas,two);
        check(left.width==480&&right.xMin==0&&right.width==480,"per-player pixel bounds convert through the actual Canvas hierarchy scale");canvas.localScale=new(1,1,1);
        check(PlayerViewport.Changed()&&!PlayerViewport.Changed(),"viewport polling invalidates exactly once for a new camera arrangement");
        cameras.Cameras[29].pixelRect=new(960,540,960,540);check(PlayerViewport.Changed()&&!PlayerViewport.Changed(),"viewport geometry changes invalidate layout without a resolution change");
        var gamer=new Gamer{m_PlayerObject=two};check(PlayerViewport.SafeBounds(canvas,gamer)==new Rect(0,0,960,540),"tooltips use the intersection belonging to their gamer");
        var tip=new GameObject().transform;tip.SetParent(canvas,false);tip.sizeDelta=new(800,1000);tip.pivot=new(.5f,.5f);
        PlayerViewport.FitTooltip(tip,canvas,gamer,new(1,1,1));check(Near(tip.localScale.x,.54f),"tall tooltip shrinks into its own quarter-screen height");
        PlayerViewport.FitTooltip(tip,canvas,gamer,new(1,1,1));check(Near(tip.localScale.x,.54f),"repeated fitting does not compound tooltip shrinkage");
        cameras.Cameras[29].pixelRect=new(960,0,960,1080);PlayerViewport.FitTooltip(tip,canvas,gamer,new(1,1,1));check(Near(tip.localScale.x,1),"tooltip restores native size when its viewport grows");
        var panel=new GameObject().transform;panel.SetParent(canvas,false);panel.localPosition=new(320,75,0);panel.localScale=new(.5f,.5f,1);
        panel.sizeDelta=new(828,810);panel.pivot=new(.5f,.5f);var placement=new RelativeUiPlacement(panel);
        var original=placement.BoundsOf(panel,canvas);check(Near(original.width,414)&&Near(original.height,405),"placement measures the unmodified native panel size");
        var desired=new Rect(-700,-300,207,202.5f);
        for(int i=0;i<25;i++){
            placement.Place(panel,canvas,desired,.5f);var actual=NativeInventoryPanels.BoundsIn(canvas,panel);
            check(Near(actual.xMin,desired.xMin)&&Near(actual.yMax,desired.yMax)&&Near(actual.width,desired.width),"repeated main-panel placement stays stable without drifting");
            check(placement.BoundsOf(panel,canvas)==original,"our own scale and translation never replace the recorded native basis");
        }
        placement.Restore();check(panel.localPosition==new Vector3(320,75,0)&&panel.localScale==new Vector3(.5f,.5f,1),"closing inventory restores the native main/minimap transform");
        placement.Place(panel,canvas,desired,.5f);panel.localPosition=new(77,88,0);panel.localScale=new(.25f,.25f,1);
        var newNative=placement.BoundsOf(panel,canvas);check(Near(newNative.width,207),"a native split-screen scale update is adopted as the new baseline");
        placement.Place(panel,canvas,new Rect(-200,-150,103.5f,101.25f),.5f);placement.Restore();
        check(panel.localPosition==new Vector3(77,88,0)&&panel.localScale==new Vector3(.25f,.25f,1),"later restore preserves native camera-layout updates instead of restoring a stale full-screen transform");
        cameras.DisplayViewports=new[]{new Rect(0,0,.5f,1),new Rect(.5f,0,.5f,1)};cameras.ActiveBindings=new[]{11,29};
        cameras.Cameras[11].pixelRect=new(0,0,1152,1296);cameras.Cameras[29].pixelRect=new(1152,0,1152,1296);
        check(PlayerViewport.Pixels(one)==new Rect(0,0,960,1080)&&PlayerViewport.Pixels(two)==new Rect(960,0,960,1080),"1920x1080 display halves stay 960 pixels wide despite 2304x1296 player render textures");
        check(PlayerViewport.Bounds(canvas,two)==new Rect(0,-540,960,1080),"overscan cannot enlarge the right player's UI bounds or move its origin to 1152 pixels");
        cameras.DisplayViewports=new[]{new Rect(0,0,.5f,1),new Rect(.5f,0,.5f,.5f),new Rect(.5f,.5f,.5f,.5f)};cameras.ActiveBindings=new[]{29,11,42};
        check(PlayerViewport.Pixels(two)==new Rect(0,0,960,1080)&&PlayerViewport.Pixels(one)==new Rect(960,540,960,540),"native top-origin compositor rectangles map the second active binding to the upper right screen");
        var third=new GameObject().AddComponent<Player>();third.m_PlayerCameraManagerBindingID=42;
        check(PlayerViewport.Pixels(third)==new Rect(960,0,960,540),"display assignment maps the third binding to the lower right even before its render camera is ready");
        Screen.width=1280;Screen.height=720;
        check(PlayerViewport.Pixels(one)==new Rect(640,360,640,360),"display resolution changes rescale the upper viewport independently of render-target dimensions");
        Screen.width=1920;Screen.height=1080;
        SplitTransitions(check);
        cameras.DisplayViewports=null;cameras.ActiveBindings=null;
        CrossCanvas(check);
    }
    private static void SplitTransitions(Action<bool,string> check)
    {
        var cameras=CameraManager.Current;
        var players=new[]{11,29,42,77}.Select(id=>{var p=new GameObject().AddComponent<Player>();p.m_PlayerCameraManagerBindingID=id;return p;}).ToArray();
        foreach(int count in new[]{2,3,4,3,2}){
            cameras.Count=count;cameras.ActiveBindings=new[]{11,29,42,77}.Take(count).ToArray();
            // Exact ordering from CameraManager.SetCameraViewportRects (top origin).
            cameras.DisplayViewports=count==2?new[]{new Rect(0,0,.5f,1),new Rect(.5f,0,.5f,1)}:
                count==3?new[]{new Rect(0,0,.5f,1),new Rect(.5f,0,.5f,.5f),new Rect(.5f,.5f,.5f,.5f)}:
                new[]{new Rect(0,0,.5f,.5f),new Rect(.5f,0,.5f,.5f),new Rect(0,.5f,.5f,.5f),new Rect(.5f,.5f,.5f,.5f)};
            var expected=count==2?new[]{new Rect(0,0,960,1080),new Rect(960,0,960,1080)}:
                count==3?new[]{new Rect(0,0,960,1080),new Rect(960,540,960,540),new Rect(960,0,960,540)}:
                new[]{new Rect(0,540,960,540),new Rect(960,540,960,540),new Rect(0,0,960,540),new Rect(960,0,960,540)};
            check(PlayerViewport.Changed()&&!PlayerViewport.Changed(),"each 2/3/4 player transition invalidates geometry exactly once");
            for(int i=0;i<count;i++){
                var actual=PlayerViewport.Pixels(players[i]);
                check(actual==expected[i],"player binding resolves to the correct top/bottom screen, not merely an in-range quarter");
                foreach(int capacity in new[]{12,18,24}){
                    var layout=SplitBackpackLayout.Calculate(actual,new(actual.xMin+40,actual.yMin+100,579.6f,567.34f),new(actual.xMax-240,actual.yMax-320,220,280),capacity,16,20,12,25,85,5);
                    bool Inside(Rect r)=>r.xMin>=expected[i].xMin-.01f&&r.xMax<=expected[i].xMax+.01f&&r.yMin>=expected[i].yMin-.01f&&r.yMax<=expected[i].yMax+.01f;
                    check(Inside(layout.Main)&&Inside(layout.Map)&&Inside(layout.Backpack.Frame)&&Inside(layout.Backpack.Hand),"main/backpack/map/hand all fit the player's actual row after changing local player count");
                }
            }
        }
        cameras.ActiveBindings=new[]{29,11};
        check(PlayerViewport.Changed()&&!PlayerViewport.Changed()&&PlayerViewport.Pixels(players[0]).xMin==960,"binding reorder invalidates layout even when rectangle values do not change");
    }
    private static void CrossCanvas(Action<bool,string> check,bool sharedCamera=false)
    {
        bool Near(float a,float b)=>Math.Abs(a-b)<.03f;
        bool Inside(Rect v,Rect r)=>r.xMin>=v.xMin-.03f&&r.xMax<=v.xMax+.03f&&r.yMin>=v.yMin-.03f&&r.yMax<=v.yMax+.03f;
        RectTransform Node(RectTransform parent,Vector2 size){var t=new GameObject().transform;t.SetParent(parent,false);t.sizeDelta=size;t.pivot=new(.5f,.5f);return t;}
        var menuCamera=new Camera{PixelsPerWorld=1.2f,WorldOrigin=new(5000,-2000)};
        var hudCamera=sharedCamera?menuCamera:new Camera{PixelsPerWorld=.75f,WorldOrigin=new(-3200,6000)};
        var menuCanvas=new GameObject().AddComponent<Canvas>();menuCanvas.renderMode=RenderMode.ScreenSpaceCamera;menuCanvas.worldCamera=menuCamera;menuCanvas.transform.localPosition=new(5000,-2000,0);
        var hudCanvas=new GameObject().AddComponent<Canvas>();hudCanvas.renderMode=RenderMode.ScreenSpaceCamera;hudCanvas.worldCamera=hudCamera;hudCanvas.transform.localPosition=new(hudCamera.WorldOrigin.x,hudCamera.WorldOrigin.y,0);
        foreach(var viewport in new[]{new Rect(0,0,960,1080),new Rect(960,0,960,1080),new Rect(960,540,960,540)}){
            var menu=Node((RectTransform)menuCanvas.transform,new(828,971.72f));menu.localScale=new(.68f,.68f,1);menu.position=menuCamera.Unproject(new(viewport.xMin+300,viewport.yMin+400),0);
            var main=Node(menu,new(828,810));main.localPosition=new(0,65,0);
            var inventory=Node(menu,new(828,138));inventory.localPosition=new(0,-420,0);
            var frame=Node(inventory,new(828,300));
            var map=Node((RectTransform)hudCanvas.transform,new(356,428.92f));map.localScale=new(.68f,.68f,1);
            map.position=hudCamera.Unproject(new(viewport.xMax-130,viewport.yMax-150),0);
            var menus=new RelativeUiPlacement(menu);var maps=new RelativeUiPlacement(map);
            var menuNative=menus.PixelBoundsOf(main);var mapNative=maps.PixelBoundsOf(map);
            var chooser=new AdaptiveInventoryLayout();
            check(Math.Abs(maps.BoundsOf(map,(RectTransform)menuCanvas.transform).xMin-mapNative.xMin)>(sharedCamera?10:1000),"fixture reproduces the old invalid world-coordinate comparison under shared or separate menu/HUD camera projections");
            foreach(int capacity in new[]{12,18,24,12,18,12}){
                float pixelsPerMenuUnit=menuNative.width/main.rect.width;
                var layout=chooser.Calculate(viewport,menuNative,mapNative,capacity,23.238f*pixelsPerMenuUnit,
                    28*pixelsPerMenuUnit,12*pixelsPerMenuUnit,36*pixelsPerMenuUnit,122*pixelsPerMenuUnit,8*pixelsPerMenuUnit);
                menus.PlacePixels(main,layout.Main,layout.Scale);maps.PlacePositionPixels(map,layout.Map);
                var actualMain=PlayerViewport.ScreenBounds(main);var actualMap=PlayerViewport.ScreenBounds(map);
                check(Inside(viewport,actualMain)&&Inside(viewport,actualMap),"rendered main and minimap remain inside their own half/quarter screen despite different UI cameras and scales");
                check(Near(actualMain.xMin,layout.Main.xMin)&&Near(actualMain.yMax,layout.Main.yMax)&&Near(actualMain.width,layout.Main.width),"actual projected main bounds match the centered pixel layout, including its top edge");
                check(Near(actualMap.xMin,layout.Map.xMin)&&Near(actualMap.yMax,layout.Map.yMax)&&Near(actualMap.width,layout.Map.width),"minimap uses its own inverse camera projection rather than menu-world displacement");
                check(Near(actualMap.width,mapNative.width)&&Near(actualMap.height,mapNative.height),"projected minimap dimensions exactly match original native dimensions under both HUD cameras");
                float retainedMainX=Math.Clamp(menuNative.xMin+(menuNative.width-layout.Main.width)*.5f,viewport.xMin,Math.Max(viewport.xMin,viewport.xMax-layout.Main.width-layout.Backpack.Cell-layout.Backpack.Gap));
                float retainedMapX=Math.Clamp(mapNative.xMin,viewport.xMin,Math.Max(viewport.xMin,viewport.xMax-mapNative.width));
                check(layout.Redistributed||Near(actualMap.xMin,retainedMapX)&&(layout.Horizontal||Near(actualMain.xMin,retainedMainX)),"noncolliding projected maps retain native positions; vertical layout also retains the native main center");
                menus.Restore();var closed=PlayerViewport.ScreenBounds(map);
                var closedLayout=chooser.Calculate(viewport,menus.PixelBoundsOf(main),maps.PixelBoundsOf(map),capacity,23.238f*pixelsPerMenuUnit,
                    28*pixelsPerMenuUnit,12*pixelsPerMenuUnit,36*pixelsPerMenuUnit,122*pixelsPerMenuUnit,8*pixelsPerMenuUnit);
                maps.PlacePositionPixels(map,closedLayout.Map);
                check(Near(closed.xMin,PlayerViewport.ScreenBounds(map).xMin)&&Near(closed.yMax,PlayerViewport.ScreenBounds(map).yMax)&&Near(closedLayout.Map.xMin,layout.Map.xMin),"closing the menu and running HUD placement leaves map pose unchanged");
                menus.PlacePixels(main,layout.Main,layout.Scale);maps.PlacePositionPixels(map,layout.Map);
                check(Near(PlayerViewport.ScreenBounds(map).xMin,closed.xMin)&&Near(PlayerViewport.ScreenBounds(map).yMax,closed.yMax),"reopening keeps the exact HUD map pose without a size/position jump");
                var local=PlayerViewport.FromPixels(frame.parent as RectTransform,layout.Backpack.Frame);frame.pivot=new(0,0);frame.localPosition=new(local.xMin,local.yMin,0);frame.sizeDelta=local.size;
                var actualBag=PlayerViewport.ScreenBounds(frame);
                check(Inside(viewport,actualBag)&&Near(actualBag.xMin,layout.Backpack.Frame.xMin)&&Near(actualBag.yMax,layout.Backpack.Frame.yMax),"backpack pixel rectangles convert back into its transformed inventory hierarchy exactly");
                var hand=Node(inventory,new(1,1));var handArea=PlayerViewport.FromPixels(inventory,layout.Backpack.Hand);
                hand.pivot=new(0,0);hand.localPosition=new(handArea.xMin,handArea.yMin,0);hand.sizeDelta=handArea.size;
                var actualHand=PlayerViewport.ScreenBounds(hand);
                check(Inside(viewport,actualHand)&&Near(actualHand.yMax,layout.Backpack.Hand.yMax)&&Near(actualHand.height,layout.Backpack.Cell),"projected hand follows the selected layout's side or upper position exactly");
                check(Near(menus.PixelBoundsOf(main).width,menuNative.width)&&Near(maps.PixelBoundsOf(map).xMin,mapNative.xMin),"pixel placement does not accumulate offsets in the native basis");
                var translatedAnchor=PlayerViewport.InSpace(inventory,map);var back=PlayerViewport.ToPixels(inventory,translatedAnchor);
                check(Near(back.xMin,actualMap.xMin)&&Near(back.yMax,actualMap.yMax),"cross-canvas tooltip anchors round-trip through screen pixels correctly");
            }
            menus.Restore();maps.Restore();
            check(Near(PlayerViewport.ScreenBounds(main).xMin,menuNative.xMin)&&Near(PlayerViewport.ScreenBounds(map).xMin,mapNative.xMin),"leaving expanded split layout restores both independent canvases");
            map.localPosition=new(100,200,0);map.localScale=new(.4f,.4f,1);var updatedNative=PlayerViewport.ScreenBounds(map);var updatedScale=map.localScale;
            maps.PixelBoundsOf(map);
            maps.PlacePositionPixels(map,new Rect(viewport.xMax-updatedNative.width-20,viewport.yMax-updatedNative.height-20,updatedNative.width,updatedNative.height));
            check(map.localScale==updatedScale&&Near(PlayerViewport.ScreenBounds(map).width,updatedNative.width),"a later native HUD scale update remains exact; our position-only placement never overwrites it");
            maps.Restore();check(Near(PlayerViewport.ScreenBounds(map).xMin,updatedNative.xMin)&&map.localScale==updatedScale,"disabling or leaving expanded split layout restores the latest native map position and size");
        }
        var fallback=new GameObject().AddComponent<Canvas>();fallback.renderMode=RenderMode.WorldSpace;
        fallback.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>().eventCamera=hudCamera;
        var child=Node((RectTransform)fallback.transform,new(100,100));check(PlayerViewport.CameraFor(child)==hudCamera,"world-space canvas without an assigned world camera uses its raycaster camera");
        var nested=child.gameObject.AddComponent<Canvas>();nested.Root=menuCanvas;nested.renderMode=RenderMode.WorldSpace;nested.worldCamera=hudCamera;
        check(PlayerViewport.CameraFor(child)==menuCamera,"nested canvases project through their effective root canvas camera");
        if(!sharedCamera)CrossCanvas(check,true);
    }
}
