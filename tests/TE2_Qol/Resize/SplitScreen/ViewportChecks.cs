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
    }
}
