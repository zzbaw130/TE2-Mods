using System.Text.Json;
using Mono.Cecil;
using TE2_Qol;
using UnityEngine;

static class Program
{
    static int count;
    static readonly int ColorId=Shader.PropertyToID("_Color"),LightId=Shader.PropertyToID("_AmbientLight");
    static readonly Color Red=new(1,0,0),Blue=new(0,0,1),Light=new(.2f,.4f,.6f);
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);count++;}
    static void ColorIs(MeshRenderer renderer,Color expected,string message)
    {
        var c=renderer.Properties.GetVector(ColorId);if(c==Color.clear)c=renderer.sharedMaterial.color;
        var texture=renderer.Properties.GetTexture(Shader.PropertyToID("_MainTex")) as Texture2D??renderer.sharedMaterial.mainTexture as Texture2D;
        if(texture!=null){if(texture.Destroyed)throw new Exception("Destroyed mark texture still applied");c*=(Color)texture.Pixels[0];}
        Check(Math.Abs(c.r-expected.r)<.0041&&Math.Abs(c.g-expected.g)<.0041&&Math.Abs(c.b-expected.b)<.0041&&Math.Abs(c.a-expected.a)<.0001,message);
    }
    static (DeskMenu menu,MeshRenderer renderer) Desk(Player player)
    {
        var renderer=new MeshRenderer();renderer.Properties.SetColor(ColorId,Color.white);renderer.Properties.SetColor(LightId,Light);
        return(new(){CurrentGamePlayer=player,Container=new(){Interaction=new(){Renderers=new[]{renderer}}}},renderer);
    }
    static Camera CameraFor(Player player){var camera=new Camera();CameraManager.Instance.Bindings[camera]=player;return camera;}
    static void Open(DeskMenu menu)=>DeskSearchMarkPatches.Shown(menu,true);
    static void Main()
    {
        Plugin.DeskMarkStrength.Value=75;DeskSearchMarks.Initialize();DeskSearchMarks.Initialize();
        Check(Camera.PreHandlers==1,"Repeated initialization subscribed twice");
        var p1=new Player{m_PlayerNumber=0};var p2=new Player{m_PlayerNumber=1};
        PlayerDataManager.Instance.Data[0]=new(){colour=Red};PlayerDataManager.Instance.Data[1]=new(){colour=Blue};
        var c1=CameraFor(p1);var c2=CameraFor(p2);var unbound=new Camera();
        OwnDeskMarks(p1,p2,c1,c2);
        var (a,ar)=Desk(p1);var (b,br)=Desk(p2);Open(a);Open(b);
        c1.Begin();ColorIs(ar,new(1,.25f,.25f),"Player 1 assigned color");ColorIs(br,Color.white,"Player 2 search leaked into player 1 view");
        Check(ar.Properties.GetVector(LightId)==Light,"Native lighting lost");
        c1.End();ColorIs(ar,Color.white,"Post-render did not restore");
        int readsBeforeCulling=ar.Reads,writesBeforeCulling=ar.Writes;
        ar.enabled=false;c1.Begin();c1.End();
        ar.enabled=true;ar.gameObject.activeInHierarchy=false;c1.Begin();c1.End();
        ar.gameObject.activeInHierarchy=true;ar.gameObject.layer=12;c1.cullingMask=1;c1.Begin();c1.End();
        Check(ar.Reads==readsBeforeCulling&&ar.Writes==writesBeforeCulling,"Invisible meshes still incur material property block work");
        c1.cullingMask=-1;c1.Begin();ColorIs(ar,new(1,.25f,.25f),"Visibility changes must not discard today's mark");c1.End();
        Plugin.DeskMarkStrength.Value=5;c1.Begin();ColorIs(ar,new(1,.95f,.95f),"Minimum nonzero strength");
        Plugin.DeskMarkStrength.Value=50;ColorIs(ar,Color.white,"Strength adjustment did not restore active tint");
        c1.Begin();ColorIs(ar,new(1,.5f,.5f),"Strength adjustment lost current search records");c1.End();
        Plugin.DeskMarkStrength.Value=100;c1.Begin();ColorIs(ar,Red,"Maximum strength");c1.End();
        Plugin.DeskMarkStrength.Value=75;
        c2.Begin();ColorIs(ar,Color.white,"Player 1 search leaked into player 2 view");ColorIs(br,new(.25f,.25f,1),"Player 2 assigned color");c2.End();
        a.CurrentGamePlayer=p2;Open(a);c2.Begin();ColorIs(ar,new(.25f,.25f,1),"Shared desk must use each viewer's color");
        unbound.Begin();ColorIs(ar,Color.white,"Unbound camera inherited tint");unbound.End();c2.End();
        PlayerDataManager.Instance.Data[1].colour=new(0,1,0);c2.Begin();ColorIs(ar,new(.25f,1,.25f),"Assigned color changes were cached incorrectly");c2.End();
        var replacement=new Player{m_PlayerNumber=1};var rc=CameraFor(replacement);rc.Begin();ColorIs(ar,Color.white,"Reused player number inherited another player's marks");rc.End();

        DeskSearchMarks.Clear();a.CurrentGamePlayer=p1;
        DeskSearchMarkPatches.Shown(a,false);c1.Begin();ColorIs(ar,Color.white,"Interrupted/failed open marked desk");c1.End();
        var remote=new Player();remote.m_Gamer.Local=false;a.CurrentGamePlayer=remote;Open(a);a.CurrentGamePlayer=p1;
        c1.Begin();ColorIs(ar,Color.white,"Remote search marked local desk");c1.End();
        a.Container.Desk=false;Open(a);a.Container.Desk=true;
        c1.Begin();ColorIs(ar,Color.white,"Cutlery/non-desk was marked");c1.End();
        Open(a);int writes=ar.Writes;Open(a);c1.Begin();Check(ar.Writes==writes+1,"Duplicate searches duplicate rendering");
        c1.Begin();ColorIs(ar,new(1,.25f,.25f),"Repeated camera begin compounded tint");c1.End();
        DeskSearchMarkPatches.Refresh(4,4);c1.Begin();ColorIs(ar,new(1,.25f,.25f),"Same-day refresh snapshot erased marks");c1.End();
        DeskSearchMarkPatches.Sync(4,4);c1.Begin();ColorIs(ar,new(1,.25f,.25f),"Same-day initial sync erased marks");c1.End();
        DeskSearchMarkPatches.Refresh(5,4);c1.Begin();ColorIs(ar,Color.white,"Daily native refresh did not clear");c1.End();
        Open(a);DeskSearchMarkPatches.Sync(6,5);c1.Begin();ColorIs(ar,Color.white,"Guest refresh sync did not clear");c1.End();
        Open(a);c1.Begin();Plugin.DeskMarkStrength.Value=0;ColorIs(ar,Color.white,"Disabling option failed immediate restore");c1.End();
        Open(a);Plugin.DeskMarkStrength.Value=75;c1.Begin();ColorIs(ar,Color.white,"Disabled search or old records survived re-enable");c1.End();
        Open(a);c1.Begin();DeskSearchMarkPatches.Loading();ColorIs(ar,Color.white,"Load failed to restore active render");c1.End();
        Open(a);DeskSearchMarkPatches.Leaving();c1.Begin();ColorIs(ar,Color.white,"Leaving retained records");c1.End();
        Open(a);Open(b);DeskSearchMarkPatches.DeskDestroyed(a.Container.Interaction);c1.Begin();ColorIs(ar,Color.white,"Destroyed desk retained");c1.End();
        c2.Begin();ColorIs(br,new(.25f,1,.25f),"Removing one desk erased unrelated marks");c2.End();
        Open(a);DeskSearchMarkPatches.PlayerDestroyed(p1);c1.Begin();ColorIs(ar,Color.white,"Destroyed player retained marks");c1.End();
        Open(a);p1.m_Gamer.m_eCharacterSelectionStage=Gamer.CharacterSelectionStage.Selecting;c1.Begin();ColorIs(ar,Color.white,"Selection camera showed marks");c1.End();p1.m_Gamer.m_eCharacterSelectionStage=Gamer.CharacterSelectionStage.EnabledInGame;
        PlayerDataManager.Instance.Data.Remove(0);c1.Begin();ColorIs(ar,Color.white,"Missing assigned color must not guess slot color");c1.End();PlayerDataManager.Instance.Data[0]=new(){colour=Red};

        DeskSearchMarks.Clear();var (custom,cr)=Desk(p1);var original=new Color(.5f,.8f,.2f,.6f);cr.Properties.SetColor(ColorId,original);Open(custom);
        c1.Begin();ColorIs(cr,new(.5f,.2f,.05f,.6f),"Existing color/alpha lost");c1.End();ColorIs(cr,original,"Exact native color not restored");
        DeskSearchMarks.Clear();var (empty,er)=Desk(p1);er.Properties.Values.Clear();er.sharedMaterial.color=new(.5f,.5f,.5f);Open(empty);
        c1.Begin();ColorIs(er,new(.5f,.125f,.125f),"Missing block should use native material color");c1.End();Check(er.Properties.Values.Count==0,"Empty original block was not restored exactly");
        DeskSearchMarks.Clear();var (filtered,fr)=Desk(p1);fr.name="DeskShadow";Open(filtered);c1.Begin();ColorIs(fr,Color.white,"Shadow mesh tinted");c1.End();
        DeskSearchMarks.Clear();fr.name="Desk";fr.sharedMaterial.shader.name="Native/Shadow";Open(filtered);c1.Begin();ColorIs(fr,Color.white,"Shadow material tinted");c1.End();
        DeskSearchMarks.Clear();fr.sharedMaterial.shader.name="Desk";fr.sharedMaterial.SupportsColor=false;Open(filtered);c1.Begin();ColorIs(fr,Color.white,"Unsupported shader touched");c1.End();
        DeskSearchMarks.Clear();Open(a);ar.Destroyed=true;c1.Begin();c1.End();ar.Destroyed=false;
        Check(ar.Properties.GetVector(ColorId)==Color.white,"Destroyed renderer was used");
        c1.Begin();DeskSearchMarks.Shutdown();ColorIs(ar,Color.white,"Shutdown failed to restore");Check(Camera.PreHandlers==0,"Shutdown retained camera callbacks");DeskSearchMarks.Shutdown();
        DeskSearchMarks.Initialize();c1.Begin();ColorIs(ar,Color.white,"Restart retained records");c1.End();DeskSearchMarks.Shutdown();
        Textures(p1,p2);Metadata();Console.WriteLine($"PASS {count} desk mark checks (production logic; Unity boundary simulated, no gameplay).");
    }
    static void OwnDeskMarks(Player owner,Player visitor,Camera ownerCamera,Camera visitorCamera)
    {
        var (menu,renderer)=Desk(owner);
        var desk=menu.Container.Interaction;
        owner.MyDesk=desk;Open(menu);owner.MyDesk=null;
        ownerCamera.Begin();ColorIs(renderer,Color.white,"Opening assigned desk must not create a record even before its owner field is ready");ownerCamera.End();
        desk.Owner=owner;Open(menu);desk.Owner=null;
        ownerCamera.Begin();ColorIs(renderer,Color.white,"Opening owned desk without a cell assignment must not create a record");ownerCamera.End();
        desk.Owner=owner;owner.MyDesk=desk;
        menu.CurrentGamePlayer=visitor;Open(menu);
        visitorCamera.Begin();ColorIs(renderer,new(.25f,.25f,1),"Another player can mark a shared desk");visitorCamera.End();
        ownerCamera.Begin();ColorIs(renderer,Color.white,"Visitor's record leaked to desk owner");ownerCamera.End();
        visitor.MyDesk=desk;
        visitorCamera.Begin();ColorIs(renderer,Color.white,"A desk that becomes the viewer's own must lose its visible mark");visitorCamera.End();
        owner.MyDesk=visitor.MyDesk=null;
        DeskSearchMarks.Clear();
    }
    static void Textures(Player p1,Player p2)
    {
        var brown=new Color32(180,100,30,128);var blue=DeskMarkTextures.Recolor(brown,Blue,100);
        Check(blue.r==0&&blue.g==0&&blue.b==180&&blue.a==128,"Blue must retain texture brightness and exact alpha");
        var red=DeskMarkTextures.Recolor(brown,Red,100);Check(red.r==180&&red.g==0&&red.b==0,"Red and blue retain the same source value");
        var zero=DeskMarkTextures.Recolor(brown,Blue,0);Check(zero.r==brown.r&&zero.g==brown.g&&zero.b==brown.b&&zero.a==brown.a,"Zero recolor retains original pixels");
        var half=DeskMarkTextures.Recolor(brown,Blue,50);Check(half.r==90&&half.g==50&&half.b==105&&half.a==128,"Strength interpolates source and recolored texture");
        var dark=DeskMarkTextures.Recolor(new Color32(90,50,15),Blue,100);Check(dark.b<blue.b,"Texture shading flattened");
        var transparent=DeskMarkTextures.Recolor(new Color32(180,100,30,0),Blue,100);Check(transparent.a==0,"Transparent silhouette changed");
        var source=new Texture2D(1,1,TextureFormat.RGBA32,false){Pixels=new[]{brown}};
        var previous=new RenderTexture();RenderTexture.active=previous;GL.sRGBWrite=false;int reads=RenderTexture.Reads;
        var palette=DeskMarkTextures.For(p1,Blue,100);var first=palette.Get(source);
        Check(RenderTexture.active==previous&&!GL.sRGBWrite,"Readback changed render target or sRGB write state");
        Check(ReferenceEquals(first,palette.Get(source))&&RenderTexture.Reads==reads+1,"Repeated render regenerated texture");
        var other=DeskMarkTextures.For(p2,Red,100).Get(source);Check(!ReferenceEquals(first,other)&&RenderTexture.Reads==reads+1,"Player colors shared a variant or reread source");
        DeskMarkTextures.For(p1,Blue,50);Check(first.Destroyed&&!other.Destroyed,"Style change failed to release only its own variant");
        DeskMarkTextures.Forget(p2);Check(other.Destroyed,"Player exit leaked variant");
        var failure=new Texture2D(1,1,TextureFormat.RGBA32,false);Graphics.FailRead=true;int releases=RenderTexture.Releases;
        try{Check(palette.Get(failure)==null,"Readback failure should retain native texture");Check(palette.Get(failure)==null&&Plugin.Log.Warnings.Count==1,"Failed source should not retry or log every render");}
        finally{Graphics.FailRead=false;}
        Check(RenderTexture.active==previous&&!GL.sRGBWrite&&RenderTexture.Releases==releases+1,"Failed readback leaked render state");
        var last=palette.Get(source);DeskMarkTextures.Clear();Check(last.Destroyed,"Daily/shutdown clear leaked generated texture");
    }
    static void Metadata()
    {
        using var manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/TE2_Qol.modmenu.json")));
        var setting=manifest.RootElement.GetProperty("settings").EnumerateArray().Single(s=>s.GetProperty("key").GetString()=="标记强度");
        Check(setting.GetProperty("default").GetInt32()==0&&!setting.TryGetProperty("recommended",out _)&&setting.GetProperty("min").GetInt32()==0&&setting.GetProperty("max").GetInt32()==100&&setting.GetProperty("step").GetInt32()==5&&setting.GetProperty("scope").GetString()=="local","Local setting defaults");
        using var native=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data/Managed/Assembly-CSharp.dll"));
        using var mod=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/bin/Release/TE2_Qol.dll"));
        var patches=mod.MainModule.GetType("TE2_Qol.DeskSearchMarkPatches").Methods.SelectMany(m=>m.CustomAttributes.Where(a=>a.AttributeType.Name=="HarmonyPatch")).ToArray();
        Check(patches.Length==7,"Built patch count");
        foreach(var attr in patches)
        {
            var type=native.MainModule.GetType(((TypeReference)attr.ConstructorArguments[0].Value).FullName);
            Check(type.Methods.Count(m=>m.Name==(string)attr.ConstructorArguments[1].Value)==1,"Missing/ambiguous native target");
        }
        Check(native.MainModule.GetType("RoutineManager").Fields.Any(f=>f.Name=="m_RefreshedItemContainerDay"&&f.FieldType.FullName=="System.Int32"),"Native refresh epoch injection");
        var calls=mod.MainModule.GetType("TE2_Qol.DeskSearchMarks").Methods.Where(m=>m.HasBody).SelectMany(m=>m.Body.Instructions).Select(i=>i.Operand).OfType<MethodReference>().ToArray();
        Check(!calls.Any(m=>m.Name.Contains("RPC")||m.Name.Contains("SendMessage")||m.Name=="set_color"||m.Name=="get_material"||m.Name.StartsWith("FindObjects")),"Feature must not mutate shared materials, scan scenes or send network messages");
    }
}
