using System;
using BepInEx.Configuration;
using UnityEngine;
using TE2_Qol;
using TE2_KeyboardTweak;
namespace TE2_Qol {internal class Plugin {internal static ConfigEntry<int> BackpackSlots=null,DeskHiddenSlots=null,DeskDrawerSlots=null,PotatoReductionSeconds=null;internal static ConfigEntry<bool> CraftHighlight=null,SharePlayerDesks=null,AlwaysHud=null,LeftClickOptimization=null;internal static ConfigEntry<float> CraftOpacity=null,DeskSearchRate=null,MovementRate=null;internal static ConfigEntry<DeskDefaultTab> DefaultDeskTab=null;internal static ConfigEntry<BackpackHudMode> BackpackHudDisplay=null;}}
namespace TE2_Qol
{
    internal static class MultiplayerSession
    {
        internal static bool IsGuest;
        internal static readonly System.Collections.Generic.Dictionary<ConfigEntryBase,object> Effective=new System.Collections.Generic.Dictionary<ConfigEntryBase,object>();
        internal static object SettingValue(ConfigEntryBase entry){object value;return Effective.TryGetValue(entry,out value)?value:entry.BoxedValue;}
        internal static bool IsHostControlled(ConfigEntryBase entry)
        {return object.ReferenceEquals(entry,Plugin.BackpackSlots)||object.ReferenceEquals(entry,Plugin.DeskDrawerSlots)||object.ReferenceEquals(entry,Plugin.DeskHiddenSlots)
            ||object.ReferenceEquals(entry,Plugin.PotatoReductionSeconds)||object.ReferenceEquals(entry,Plugin.DeskSearchRate)||object.ReferenceEquals(entry,Plugin.MovementRate);}
    }
}
class Program
{
    enum Mode{First,Second,Third}
    static int passed;
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);passed++;Console.WriteLine("PASS "+name);}
    static void Near(float actual,float wanted,string name){Check(Math.Abs(actual-wanted)<0.01f,name);}
    static void Main()
    {
        CheckRequestedLayouts();
        CheckMapControls();
        CheckDeskSearch();
        CheckCollectionProgress();
        CheckTrackingIndex();
        CheckExpandedSources();
        CheckNpcKeyDiscovery();
        CheckDeskPages();
        CheckItemKnowledge();
        CheckTooltipPlacement();
        CheckTooltipBridge();
        CheckTooltipAvoidance();
        CheckTooltipProductWindow();
        CheckTooltipDirections();
        CheckTooltipRowTransitions();
        CheckTooltipIntent();
        CheckCraftTooltipIntent();
        CheckNestedTooltipPlacement();
        CheckInteractionTimings();
        CheckSettingsPresets();
        CheckMultiplayerSettings();
        CheckConfigMigration();
        CheckInventoryDiscard();
        foreach(bool own in new[]{false,true})foreach(bool playerDesk in new[]{false,true})foreach(bool share in new[]{false,true})
        {
            Check(PlayerDeskPolicy.HiddenVisible(own,playerDesk,share)==(own||playerDesk&&share),"hidden storage visibility follows own or host shared player desk policy");
            Check(PlayerDeskPolicy.Instant(playerDesk,share)==(playerDesk&&share),"shared instant opening excludes NPC desks");
        }
        foreach(int capacity in new[]{6,12,18,24})
        {
            bool flat=HudDisplayPolicy.Flat(BackpackHudMode.平铺,capacity);
            Check(flat==(capacity>6),"flat mode preserves native capacity six");
            int columns=HudDisplayPolicy.Columns(flat,capacity);
            Check(columns==(capacity>6?capacity/2:6),"flat HUD uses two equal rows");
            for(int slot=0;slot<capacity;slot++)
                Check(HudDisplayPolicy.Index(true,2,slot,capacity)==slot,"flat slot resolves absolute item independently of old page");
            Check(HudDisplayPolicy.Index(true,2,-1,capacity)==-1,"flat HUD preserves held item");
            Check(!HudDisplayPolicy.Flat(BackpackHudMode.分页,capacity),"paged mode remains paged");
        }
        var config=new ConfigFile(System.IO.Path.GetFullPath("_mod_work/MenuChecks/test.cfg"),false);config.SaveOnConfigSet=false;
        var pack=config.Bind("Capacity","Backpack",6);var p=new ModSetting(pack,"Backpack",0);
        Check(!p.IsDirty,"opening a setting does not create pending changes");
        p.Move(1);Check((int)p.Pending==12 && pack.Value==6,"backpack increases by six without committing");
        Check(p.IsDirty,"editing a capacity creates pending changes");
        p.Move(-1);Check(!p.IsDirty,"returning to the saved capacity clears pending changes");p.Move(1);
        p.SetNumber(999);Check((int)p.Pending==18,"backpack upper limit is 18");
        p.SetNumber(-20);Check((int)p.Pending==6,"backpack lower limit is native 6");
        p.SetNumber(11);Check((int)p.ValueToApply()==12,"backpack values are multiples of six");
        p.Defaults();Check((int)p.Pending==6,"backpack default selects native UI");
        var drawer=config.Bind("Capacity","Drawer",12);var d=new ModSetting(drawer,"Drawer",2);
        d.Move(1);Check((int)d.Pending==18 && drawer.Value==12,"worktable capacity is staged in multiples of six");
        d.SetNumber(999);Check((int)d.Pending==24,"worktable upper limit follows native row count");
        d.SetNumber(1);Check((int)d.Pending==0,"worktable can be reduced to zero");
        var hidden=config.Bind("Capacity","Hidden",6);var h=new ModSetting(hidden,"Hidden",1);
        h.Move(1);Check((int)h.Pending==12 && hidden.Value==6,"hidden capacity is staged in multiples of six");
        h.SetNumber(999);Check((int)h.Pending==24,"hidden capacity has the same natural maximum");
        h.SetNumber(-1);Check((int)h.Pending==0,"hidden minimum is zero");
        Check(CapacityPolicy.NativeDesk(12,6),"12 drawer plus 6 hidden uses untouched native desk");
        Check(CapacityPolicy.SplitDesk(18,6)&&CapacityPolicy.SplitDesk(12,12),"two nonzero compartments totaling over eighteen use separate tabs");
        Check(CapacityPolicy.Normalize(60,6,18)==18,"old 60-slot setting migrates to eighteen");
        Check(CapacityPolicy.Normalize(10,6,18)==12,"old ten-slot setting migrates to a multiple of six");
        Check(CapacityPolicy.RequiresShrinkConfirmation(18,24,24,12,24,24),"reducing backpack capacity asks for confirmation");
        Check(CapacityPolicy.RequiresShrinkConfirmation(18,24,24,18,12,24),"reducing worktable capacity asks for confirmation");
        Check(CapacityPolicy.RequiresShrinkConfirmation(18,24,24,18,24,6),"reducing hidden capacity asks for confirmation");
        Check(CapacityPolicy.RequiresShrinkConfirmation(6,24,6,18,12,24),"mixed increase and decrease still asks before applying");
        Check(!CapacityPolicy.RequiresShrinkConfirmation(6,12,6,18,24,24),"capacity increases apply without a shrink dialog");
        Check(!CapacityPolicy.RequiresShrinkConfirmation(18,24,24,18,24,24),"unchanged capacity does not show a dialog");
        CapacityPolicy.DeskMaximum=18;var shorter=new ModSetting(drawer,"Drawer",2);shorter.SetNumber(24);
        Check((int)shorter.Pending==18,"configuration reflects a smaller calculated panel maximum");CapacityPolicy.DeskMaximum=24;
        var enabled=config.Bind("Other","Enabled",true);var b=new ModSetting(enabled,"Enabled");b.Move(1);
        Check((bool)b.Pending==false&&enabled.Value,"generic boolean edits remain staged");
        var mode=config.Bind("Other","Mode",Mode.First);var e=new ModSetting(mode,"Mode");e.Move(-1);
        Check((Mode)e.ValueToApply()==Mode.Third,"generic enum editor remains functional");
        var bound=config.Bind("Other","Bounded",15,new ConfigDescription("",new AcceptableValueRange<int>(10,20)));
        var bounded=new ModSetting(bound,"Bounded");bounded.SetNumber(100);Check((int)bounded.Pending==20,"generic numeric declared range remains respected");
        bounded.Pending=40;bool rejected=false;try{bounded.ValueToApply();}catch(ArgumentException){rejected=true;}
        Check(rejected,"invalid generic values cannot apply");
        var text=config.Bind("Other","Text","original");var t=new ModSetting(text,"Text");t.Text="changed";
        Check(t.IsDirty,"text changes participate in leave confirmation");
        Check((string)t.ValueToApply()=="changed"&&text.Value=="original","generic text edits remain staged");
        t.Reload();Check(!t.IsDirty,"discarding pending text restores the saved value");
        var appearance=config.Bind("Craft","Opacity",CraftOpacityPolicy.Minimum,new ConfigDescription("设为1时，可制作物品使用绿色背景。",new AcceptableValueRange<float>(CraftOpacityPolicy.Minimum,CraftOpacityPolicy.Maximum)));
        var appearanceSetting=new ModSetting(appearance,"制作项不透明度"){Step=CraftOpacityPolicy.Step};
        Check((float)appearanceSetting.Pending==.25f&&!appearanceSetting.IsDirty,"craft opacity defaults to the native faded alpha");
        Check(appearanceSetting.Hint.Contains("绿色背景"),"hover hint describes the opacity setting");
        Near((float)appearanceSetting.Min,.25f,"opacity editor minimum follows native alpha");
        Near((float)appearanceSetting.Max,1,"opacity editor maximum is fully opaque");
        for(int i=0;i<15;i++)appearanceSetting.Move(1);
        Check((float)appearanceSetting.Pending==1&&appearanceSetting.IsDirty&&appearance.Value==.25f,"fifteen increments reach full opacity without applying");
        appearance.Value=(float)appearanceSetting.ValueToApply();appearanceSetting.Reload();Check(!appearanceSetting.IsDirty,"successful opacity apply clears pending changes");
        for(int i=0;i<15;i++)appearanceSetting.Move(-1);
        Near((float)appearanceSetting.Pending,.25f,"decrements return to the native minimum");
        appearanceSetting.Defaults();Check((float)appearanceSetting.Pending==.25f&&appearanceSetting.IsDirty,"restoring defaults selects native opacity and waits for apply");
        appearanceSetting.SetNumber(2);Check((float)appearanceSetting.Pending==1,"opacity editor clamps to the upper limit");
        appearanceSetting.SetNumber(-1);Check((float)appearanceSetting.Pending==.25f,"opacity editor clamps to the native lower limit");
        foreach(float opacity in new[]{.25f,.3f,.5f,.95f,.999f,1f})
        {
            Near(CraftOpacityPolicy.Alpha(opacity,false,false),opacity,"faded recipe follows chosen opacity "+opacity);
            Near(CraftOpacityPolicy.Alpha(opacity,false,true),1,"native unfaded recipe remains opaque at setting "+opacity);
            Near(CraftOpacityPolicy.Alpha(opacity,true,true),opacity,"undiscovered silhouette follows chosen opacity "+opacity);
            foreach(bool highlight in new[]{false,true})
            {
                Check(CraftOpacityPolicy.HighlightEnabled(opacity,highlight)==(opacity==1||highlight),"full opacity overrides the saved highlight choice "+opacity+" / "+highlight);
                Check(CraftOpacityPolicy.Highlight(opacity,highlight,true)==(opacity==1||highlight),"craftable recipe follows effective highlight choice "+opacity+" / "+highlight);
                Check(!CraftOpacityPolicy.Highlight(opacity,highlight,false),"unavailable recipes never receive green background "+opacity+" / "+highlight);
            }
        }
        var highlightEntry=config.Bind("Craft","Highlight",false);
        var highlightSetting=new ModSetting(highlightEntry,"可制作项绿色高亮");
        Check(!(bool)highlightSetting.Pending,"optional highlight starts disabled for native opacity");
        highlightSetting.Move(1);Check((bool)highlightSetting.Pending&&!highlightEntry.Value&&highlightSetting.IsDirty,"highlight selection is staged until apply");
        highlightEntry.Value=(bool)highlightSetting.ValueToApply();highlightSetting.Reload();
        Check(highlightEntry.Value&&!highlightSetting.IsDirty,"applying highlight saves the independent option");
        Check(CraftOpacityPolicy.Highlight(1,false,true),"full opacity forces green even with the switch off");
        Check(!CraftOpacityPolicy.Highlight(.999f,false,true),"slightly lower opacity honors the switch off");
        var area=new Rect(33.6f,47.9f,760.6f,530.8f);var cell=new Vector2(122,122);var gap=new Vector2(6,6);
        var storage=StorageLayout.Calculate(area,cell,gap,24);
        Check(storage.Maximum==24,"actual native desk geometry naturally fits four rows");
        Check(storage.Grid.yMin>=area.yMin && storage.Grid.yMax==area.yMax,"four worktable rows stay inside the original background");
        Check(storage.Cell<=122&&storage.Cell>121,"storage retains native cell size");
        var six=StorageLayout.Calculate(area,cell,gap,6);Near(six.Grid.height,six.Cell,"one hidden row uses one native cell height");
        foreach(float scale in new[]{0.5f,1f,1.5f,2f})
        {
            var a=new Rect(area.x*scale,area.y*scale,area.width*scale,area.height*scale);
            var fit=StorageLayout.Calculate(a,cell*scale,gap*scale,24);
            Check(fit.Maximum==24&&fit.Grid.yMin>=a.yMin-0.01f,"storage row count and borders survive proportional resolution scale "+scale);
            var packArea=new Rect(940*scale,70*scale,868*scale,520*scale);
            var shortened=BackpackLayout.AlignTwoRows(packArea,210*scale,12);
            Near(shortened.yMin,210*scale,"two-row backpack bottom aligns with the left panel at scale "+scale);
            Near(shortened.yMax,packArea.yMax,"two-row backpack retains its top at scale "+scale);
            var two=BackpackLayout.Calculate(shortened,33.6f*scale,18.7f*scale,49.1f*scale,12,122*scale,6*scale);
            Check(two.Rows==2&&two.Viewport.yMin>=two.Frame.yMin,"two-row contents fit inside the shortened frame at scale "+scale);
            Check(BackpackLayout.AlignTwoRows(packArea,210*scale,18).height==packArea.height,"three-row backpack keeps its original height at scale "+scale);
            var layout=BackpackLayout.Calculate(packArea,33.6f*scale,18.7f*scale,49.1f*scale,18,122*scale,6*scale);
            Check(layout.Rows==3&&layout.AvailableRows==3,"backpack fits three rows at scale "+scale);
            Check(layout.Viewport.yMin>=layout.Frame.yMin&&layout.Viewport.yMax<layout.Title.yMin,"backpack stays below title and inside frame at scale "+scale);
            Near(layout.Hand.xMin,layout.Viewport.xMin+(layout.Viewport.width-(6*layout.Cell+5*6*scale))*0.5f,"hand remains aligned to first column at scale "+scale);
        }
        var skin=NativePanelGeometry.Calculate(new Rect(0,0,868,520),new Rect(0,0,414,365),new Rect(962,0,414,350.7071f),Vector2.zero,10.7f,19.6f);
        Check(skin.HeaderFill.yMin<=skin.Body.yMax-skin.Header&&skin.HeaderFill.yMax==skin.TopEdge.yMin,"closed top fills the transparent atlas gap and meets the top edge without overpainting its outer rim");
        Near(skin.Border,10.7f*868/414,"right border thickness derives from native splitter measurement");
        int titleFont=TextLayoutMath.FitFont(36,new Vector2(828,49),false,size=>new Vector2(size*18,size*1.2f));
        Check(titleFont==36,"short desk titles retain their native font size");
        int longTitleFont=TextLayoutMath.FitFont(36,new Vector2(828,49),false,size=>new Vector2(size*25,size*1.2f));
        Check(longTitleFont*25<=828&&longTitleFont*1.2f<=49,"long titles fit completely without horizontal or vertical clipping");
        int tallGlyphFont=TextLayoutMath.FitFont(36,new Vector2(828,49),false,size=>new Vector2(size*18,size*1.8f));
        Check(tallGlyphFont*1.8f<=49,"fallback Chinese glyph height is included when fitting the title");
        var message=new Rect(760,500,500,110);var heading=new Rect(630,660,660,49);
        var yes=new Rect(630,400,300,56);var no=new Rect(980,400,300,56);var icon=new Rect(630,500,112,110);
        var dialogArea=TextLayoutMath.DialogArea(message,heading,yes,no,icon);
        Check(dialogArea.yMin==474&&dialogArea.yMax==642&&dialogArea.xMax==1280,"dialog body expands between native title, icon and buttons using their actual gap");
        int wrapped=TextLayoutMath.FitFont(28,dialogArea.size,true,size=>new Vector2(60*size,(float)Math.Ceiling(60.0*size/dialogArea.width)*size*1.2f));
        Check(wrapped==28,"wrapped confirmation text retains the readable native settings font size");
        int unwrapped=TextLayoutMath.FitFont(28,dialogArea.size,false,size=>new Vector2(60*size,size*1.2f));
        Check(unwrapped<wrapped,"regression fixture reproduces the tiny-font result from an unwrapped paragraph");
        foreach(float scale in new[]{.5f,1.5f,2f})
        {
            Func<Rect,Rect> scaled=r=>new Rect(r.x*scale,r.y*scale,r.width*scale,r.height*scale);
            var scaledArea=TextLayoutMath.DialogArea(scaled(message),scaled(heading),scaled(yes),scaled(no),scaled(icon));
            Near(scaledArea.height,dialogArea.height*scale,"dialog text area follows native geometry at scale "+scale);
        }
        var invalid=TextLayoutMath.DialogArea(message,new Rect(0,0,100,20),yes,no,icon);
        Check(invalid.width==message.width&&invalid.height==message.height,"incomplete dialog geometry keeps the original text rectangle");
        var tipFrame=new Rect(-147,-98,294,196);
        var icons=new[]{new Rect(-116,-38,70,70),new Rect(-35,-38,70,70),new Rect(46,-38,70,70)};
        var footer=new Rect(-115,-82,230,36);
        var tip=CraftTooltipLayout.Calculate(tipFrame,icons,footer,40);
        Check(tip.AddedHeight==48&&tip.Frame.yMin==tipFrame.yMin,"craft tooltip grows upward while preserving its bottom edge");
        Check(tip.Frame.width==tipFrame.width,"craft tooltip keeps the native icon row width");
        for(int i=0;i<icons.Length;i++)
        {
            Check(tip.Labels[i].center.x==icons[i].center.x&&tip.Labels[i].width==icons[i].width,"ingredient label stays centered under native icon "+i);
            Check(tip.Labels[i].yMax<=icons[i].yMin+tip.AddedHeight&&tip.Labels[i].yMin>=tip.Footer.yMax,"ingredient label does not overlap its raised icon or fixed hold-to-craft bar "+i);
        }
        Near(tip.Footer.yMin-tip.Frame.yMin,footer.yMin-tipFrame.yMin,"craft tooltip retains its native bottom border padding");
        var longNames=CraftTooltipLayout.Calculate(tipFrame,icons,footer,80);
        Check(longNames.Frame.height>tip.Frame.height&&longNames.Labels[0].yMin>=longNames.Footer.yMax,"long localized material names get more vertical room");
        Check(longNames.Frame.yMin==tip.Frame.yMin&&longNames.Footer==tip.Footer,"extra name lines leave the bottom anchor and hold-to-craft bar unchanged");
        var repeated=CraftTooltipLayout.Calculate(tipFrame,icons,footer,40);
        Check(repeated.Frame.height==tip.Frame.height,"changing recipes does not accumulate tooltip height");
        var empty=CraftTooltipLayout.Calculate(tipFrame,icons,footer,0);
        Check(empty.AddedHeight==0&&empty.Frame.height==tipFrame.height,"recipes with no label content retain original tooltip dimensions");
        foreach(float scale in new[]{.5f,1.5f,2f})
        {
            Func<Rect,Rect> scaled=r=>new Rect(r.x*scale,r.y*scale,r.width*scale,r.height*scale);
            var scaledTip=CraftTooltipLayout.Calculate(scaled(tipFrame),Array.ConvertAll(icons,r=>scaled(r)),scaled(footer),40*scale);
            Near(scaledTip.Frame.height,tip.Frame.height*scale,"ingredient layout follows native scale "+scale);
        }
        foreach(float scale in new[]{.5f,1f,1.5f,2f})
        {
            var safe=new Rect(0,0,1920*scale,1080*scale);
            var item=new Rect(700*scale,500*scale,70*scale,70*scale);
            var one=CraftTooltipLayout.Place(safe,item,new Vector2(tip.Frame.width*scale,tip.Frame.height*scale));
            var two=CraftTooltipLayout.Place(safe,item,new Vector2(longNames.Frame.width*scale,longNames.Frame.height*scale));
            Near(one.xMin,item.xMax,"craft tooltip starts at actual recipe right edge at scale "+scale);
            Near(one.yMin,item.yMax-item.height*.25f,"craft tooltip overlaps upper quarter of recipe at scale "+scale);
            Check(one.position==two.position&&two.yMax>one.yMax,"wrapped ingredient names only grow upward from the same lower-left anchor at scale "+scale);
            var upper=CraftTooltipLayout.Place(safe,new Rect(1850*scale,1000*scale,70*scale,70*scale),two.size);
            Check(upper.xMin>=safe.xMin&&upper.xMax<=safe.xMax&&upper.yMin>=safe.yMin&&upper.yMax<=safe.yMax,"craft tooltip stays inside screen edges at scale "+scale);
        }
        var offset=CraftTooltipLayout.ClampOffset(new Rect(900,-30,294,244),new Rect(0,0,1080,720));
        Check(offset.x==-114&&offset.y==30,"expanded crafting tooltip moves back inside the screen");
        var noOffset=CraftTooltipLayout.ClampOffset(new Rect(200,200,294,244),new Rect(0,0,1080,720));
        Check(noOffset.x==0&&noOffset.y==0,"a crafting tooltip already inside the screen is not shifted");
        Console.WriteLine("All "+passed+" configuration and layout checks passed.");
    }
    static void CheckItemKnowledge()
    {
        var index=new ItemKnowledgeIndex();
        index.AddRecipe(20,new[]{3,3,4});index.AddRecipe(20,new[]{3,5});index.AddRecipe(21,new[]{3});
        Check(index.Get(20).Recipes.Count==2&&index.Get(20).Recipes[0].Length==3,"alternate ingredient recipes remain distinct and repeated materials are preserved");
        index.AddRecipe(20,new[]{4,3,3});
        Check(index.Get(20).Recipes.Count==2&&index.Get(20).Recipes[0][0]==3,"reordered duplicate recipes collapse while retaining first native order");
        index.AddRecipe(20,new[]{3,4});
        Check(index.Get(20).Recipes.Count==3,"different ingredient quantities are not collapsed");
        index.AddRecipe(21,null);index.AddRecipe(21,new[]{-1});
        Check(index.Get(21).Recipes.Count==1,"missing or invalid ingredient lists cannot add empty recipe rows");
        Check(index.Get(3).Products.Count==2&&index.Get(3).Products[0]==20&&index.Get(3).Products[1]==21,"duplicate ingredients and alternate recipes produce one icon per product");
        Check((index.Get(20).Sources&ItemSource.Craft)!=0,"recipe products receive crafting as a source");
        Check(index.Get(99).Products.Count==0&&index.Get(99).Sources==ItemSource.None,"unmatched items receive no invented recipes or sources");
        index.AddSource(3,ItemSource.InmateDesk);index.AddSource(3,ItemSource.GuardDesk);index.AddSource(3,ItemSource.InmateDesk);
        Check(ItemKnowledgeIndex.Describe(index.Get(3).Sources)=="囚犯工作台、警卫工作台","partial worktable sources are deduplicated without claiming every category");
        index.AddSource(3,ItemSource.Desk);index.AddSource(3,ItemSource.Vendor);
        Check(ItemKnowledgeIndex.Describe(index.Get(3).Sources)=="所有工作台、商人","all native worktable categories collapse to one source label");
        Check(ItemKnowledgeIndex.Describe(ItemSource.None)=="暂无已知来源","missing configuration is described as unknown instead of unobtainable");
        index.AddSource(20,ItemSource.Inmate|ItemSource.Guard);
        Check(ItemKnowledgeIndex.Describe(index.Get(20).Sources)=="制作、囚犯口袋、警卫口袋","crafting and both pocket sources can coexist");
        for(int id=100;id<115;id++)index.AddRecipe(id,new[]{3});
        Check(index.Get(3).Products.Count==17,"large material use lists retain every product");
        foreach(float scale in new[]{.5f,1f,1.5f,2f})
        {
            var frame=new Rect(-142*scale,-42*scale,284*scale,84*scale);
            var nativeSize=new Vector2(70*scale,70*scale);
            var productSize=ItemTooltipLayout.ProductSize(nativeSize,258.8f*scale,20*scale);
            Near(productSize.x,70*scale,"tooltip cells retain actual native crafting slot width at scale "+scale);
            Near(productSize.y,70*scale,"tooltip cells retain actual native crafting slot height at scale "+scale);
            Near(ItemTooltipLayout.ProductSize(nativeSize,388.4f*scale,20*scale).x,70*scale,"wide tooltip does not enlarge native recipe cells at scale "+scale);
            var constrained=ItemTooltipLayout.ProductSize(nativeSize,180*scale,20*scale);
            Check(constrained.x*3+40*scale<=180*scale+.01f&&constrained.x==constrained.y,"narrow tooltip preserves square cells and fits all three columns at scale "+scale);
            var type=new Rect(-127.5f*scale,-11.4f*scale,258.8f*scale,21*scale);
            var footer=new Rect(-127.5f*scale,-32*scale,258.8f*scale,20*scale);
            var layout=ItemTooltipLayout.Calculate(frame,type,footer,7.75f*scale,360*scale,800*scale);
            float reclaimed=18*scale;var header=type;header.y+=reclaimed;
            var compact=ItemTooltipLayout.Calculate(frame,header,footer,7.75f*scale,360*scale,800*scale,reclaimed);
            Near(compact.AddedHeight,layout.AddedHeight-reclaimed,"removing the old category line recovers its native height "+scale);
            Near(compact.Details.yMax,layout.Details.yMax+reclaimed,"sectioned description starts directly below the item name "+scale);
            Near(compact.Details.yMin-compact.Footer.yMax,layout.Details.yMin-layout.Footer.yMax,"header compaction retains content/footer spacing "+scale);
            Near(layout.VisibleHeight,360*scale,"short icon lists show fully at scale "+scale);
            Near(layout.Details.yMax,type.yMin-7.75f*scale,"new details start below native item type at scale "+scale);
            Near(layout.Footer.yMin-(frame.yMin-layout.AddedHeight),footer.yMin-frame.yMin,"native action legend retains its bottom inset at scale "+scale);
            Check(layout.Details.yMin>=layout.Footer.yMax,"product grid stays above the native action legend at scale "+scale);
            var longList=ItemTooltipLayout.Calculate(frame,type,footer,7.75f*scale,1500*scale,800*scale);
            Near(longList.VisibleHeight,800*scale,"long lists use a bounded viewport at scale "+scale);
            Check((17+ItemTooltipLayout.Columns-1)/ItemTooltipLayout.Columns==6,"seventeen products wrap to six rows of three at scale "+scale);
        }
    }
    static void CheckMapControls()
    {
        var names=new MapNameState();
        Check(!names.Visible(1)&&!names.Visible(2),"map names initially preserve native hover mode");
        names.Toggle(1);Check(names.Visible(1)&&!names.Visible(2),"middle click immediately toggles only one NPC");
        names.Toggle(1);Check(!names.Visible(1),"second middle click immediately hides that NPC");
        names.ToggleAll();Check(names.AllVisible&&names.Visible(1)&&names.Visible(2),"NPC name shortcut shows every NPC");
        names.Toggle(1);Check(!names.Visible(1)&&names.Visible(2),"middle click can hide one NPC under show-all mode");
        names.ToggleAll();Check(!names.Visible(1)&&!names.Visible(2),"global shortcut hides names and clears individual overrides");
        names.Toggle(0);Check(!names.Visible(1),"middle click on empty map does nothing");
        names.Toggle(1);names.Toggle(1);Check(!names.AllVisible&&!names.Visible(1),"double middle click no longer changes global name mode");
        names.ToggleAll();names.Reset();Check(!names.AllVisible&&!names.Visible(1),"new level clears prior NPC name state");
        var migrationRoot=System.IO.Path.GetFullPath("_mod_work/MenuChecks/wheel-migration");System.IO.Directory.CreateDirectory(migrationRoot);
        var own=System.IO.Path.Combine(migrationRoot,"keyboard.cfg");var legacy=System.IO.Path.Combine(migrationRoot,"qol.cfg");
        System.IO.File.WriteAllText(own,"[操作]\n随身界面允许移动 = true");System.IO.File.WriteAllText(legacy,"[地图]\n滚轮缩放步长 = 0.7");
        Check(WheelSettingsMigration.ReadLegacy(own,legacy)==.7f,"wheel setting imports the previous QoL value when no keyboard value exists");
        System.IO.File.WriteAllText(own,"[地图]\n滚轮缩放步长 = 0.9");
        Check(!WheelSettingsMigration.ReadLegacy(own,legacy).HasValue,"existing keyboard wheel setting always wins over legacy QoL config");
        System.IO.File.WriteAllText(own,"");System.IO.File.WriteAllText(legacy,"[地图]\n滚轮缩放步长 = NaN");
        Check(!WheelSettingsMigration.ReadLegacy(own,legacy).HasValue,"invalid legacy wheel settings do not poison new config");
        System.IO.File.WriteAllText(legacy,"[地图]\n滚轮缩放步长 = 9");Check(WheelSettingsMigration.ReadLegacy(own,legacy)==2f,"imported wheel value stays within the original accepted range");
        var oldInput=System.IO.Path.Combine(migrationRoot,"te2_KeyboardTweak.cfg");
        System.IO.File.WriteAllText(oldInput,"[操作]\n背包HUD始终显示 = false\n多tab左键优化 = true");
        Check(InputSettingMigration.Read(migrationRoot,"背包HUD始终显示")==false&&InputSettingMigration.Read(migrationRoot,"多tab左键优化")==true,"moving settings back to QoL preserves explicit false and true values");
        Check(!InputSettingMigration.Read(migrationRoot,"不存在").HasValue,"missing migrated setting keeps its declared default");
        Near(MapZoomMath.Apply(3,1,8,1,.5f),3.5f,"wheel-up applies fixed configured zoom step");
        Near(MapZoomMath.Apply(3,1,8,-1,.5f),2.5f,"wheel-down applies inverse step");
        Near(MapZoomMath.Apply(3,1,8,3,.5f),4.5f,"multiple wheel detents in one frame are retained");
        Near(MapZoomMath.Apply(3,1,8,.5f,.5f),3.25f,"high-resolution wheel preserves partial detents");
        Near(MapZoomMath.Apply(7.9f,1,8,1,2),8,"wheel zoom respects native maximum");
        Near(MapZoomMath.Apply(1.1f,1,8,-1,2),1,"wheel zoom respects native minimum");
        Near(MapZoomMath.Apply(3,1,8,0,2),3,"no wheel input leaves native zoom untouched");
        float batched=MapZoomMath.Apply(3,1,8,2,.5f);
        float separate=MapZoomMath.Apply(MapZoomMath.Apply(3,1,8,1,.5f),1,8,1,.5f);
        Near(batched,separate,"zoom distance is independent of frame batching");
    }
    static void CheckDeskPages()
    {
        Check(!CapacityPolicy.SplitDesk(6,12)&&!CapacityPolicy.SplitDesk(12,6),"one work row plus two hidden rows and native layout both use a single page");
        Check(!CapacityPolicy.SplitDesk(0,24)&&!CapacityPolicy.SplitDesk(24,0),"a single nonzero compartment never creates a second tab");
        Check(!CapacityPolicy.SplitDesk(0,0),"zero plus zero retains one empty page");
        foreach(int drawer in new[]{0,6,12,18,24})foreach(int hidden in new[]{0,6,12,18,24})
        {
            bool split=CapacityPolicy.SplitDesk(drawer,hidden);
            Check(split==(drawer>0&&hidden>0&&drawer+hidden>18),"tab count policy for "+drawer+" + "+hidden);
            foreach(float scale in new[]{.5f,1f,1.5f,2f})
            {
                var frame=new Rect(33.6f*scale,-320*scale,760.6f*scale,588*scale);
                var cell=new Vector2(122*scale,122*scale);var gap=new Vector2(6*scale,6*scale);
                if(split)
                {
                    CheckDeskPage(frame,46*scale,cell,gap,drawer,0);
                    CheckDeskPage(frame,46*scale,cell,gap,0,hidden);
                }
                else CheckDeskPage(frame,46*scale,cell,gap,drawer,hidden);
            }
        }
        var combined=DeskPageLayout.Calculate(new Rect(0,0,760.6f,588),46,new Vector2(122,122),new Vector2(6,6),6,12);
        Near(combined.DrawerGrid.height,combined.Cell,"combined six-slot work area occupies exactly one row");
        Near(combined.HiddenGrid.height,combined.Cell*2+6,"combined twelve-slot hidden area occupies two rows");
        Check(combined.DrawerGrid.yMin>combined.HiddenHeader.yMax&&combined.HiddenHeader.yMin>combined.HiddenGrid.yMax,"combined work grid and hidden heading/grid are separated");
        var single=DeskPageLayout.Calculate(new Rect(0,0,760.6f,588),46,new Vector2(122,122),new Vector2(6,6),0,24);
        Near(single.HiddenHeader.yMax,588,"hidden-only page moves its heading to the original first heading position");
        var configuration=new ConfigFile(System.IO.Path.GetFullPath("_mod_work/MenuChecks/desk.cfg"),false);configuration.SaveOnConfigSet=false;
        var preferred=configuration.Bind("Desk","Default",DeskDefaultTab.工作台);var setting=new ModSetting(preferred,"默认工作台tab");setting.Move(1);
        Check((DeskDefaultTab)setting.Pending==DeskDefaultTab.隐藏隔间&&preferred.Value==DeskDefaultTab.工作台,"default workbench tab can select hidden using staged native enum editor");
        var optimize=configuration.Bind("Desk","LeftClick",false);var toggle=new ModSetting(optimize,"多tab左键优化");
        Check(!(bool)toggle.Pending,"multi-tab left click optimization defaults to off");toggle.Move(1);Check((bool)toggle.Pending&&!optimize.Value,"left-click optimization is staged until apply");
        foreach(bool split in new[]{false,true})foreach(bool enabled in new[]{false,true})foreach(bool left in new[]{false,true})
            Check(DeskClickRoute.Enabled(split,enabled,left)==(split&&enabled&&left),"click interception gate split="+split+" enabled="+enabled+" left="+left);
        var bagToWork=DeskClickRoute.Calculate(true,false);Check(!bagToWork.FromHidden&&!bagToWork.IntoHidden,"backpack left click on work tab targets visible desk storage");
        var bagToHidden=DeskClickRoute.Calculate(true,true);Check(!bagToHidden.FromHidden&&bagToHidden.IntoHidden,"backpack left click on hidden tab targets hidden storage");
        var workToBag=DeskClickRoute.Calculate(false,false);Check(!workToBag.FromHidden&&!workToBag.IntoHidden,"work tab left click targets backpack");
        var hiddenToBag=DeskClickRoute.Calculate(false,true);Check(hiddenToBag.FromHidden&&!hiddenToBag.IntoHidden,"hidden tab left click reads hidden storage and targets backpack");
    }
    static void CheckDeskPage(Rect frame,float header,Vector2 cell,Vector2 gap,int drawer,int hidden)
    {
        var page=DeskPageLayout.Calculate(frame,header,cell,gap,drawer,hidden);
        if(drawer==0&&hidden==0){Check(page.DrawerGrid.height==0&&page.HiddenGrid.height==0,"empty page has no phantom grid");return;}
        Check(page.Cell>0&&page.Cell<=cell.x,"page uses a positive cell size bounded by native size");
        foreach(var section in new[]{new {Count=drawer,Header=page.DrawerHeader,Grid=page.DrawerGrid},new {Count=hidden,Header=page.HiddenHeader,Grid=page.HiddenGrid}})
        {
            if(section.Count==0){Check(section.Header.height==0&&section.Grid.height==0,"zero-capacity section has no heading or row");continue;}
            Check(section.Header.yMax<=frame.yMax+.01f&&section.Grid.yMin>=frame.yMin-.01f,"section stays inside original page height at scale "+(cell.x/122));
            Near(section.Header.height,header,"heading height follows native UI scale");
            int rows=(section.Count+5)/6;
            Near(section.Grid.height,rows*page.Cell+(rows-1)*gap.y,"grid height equals its exact row count");
            Check(section.Header.yMin>section.Grid.yMax,"heading does not overlap item grid");
        }
    }
    static void CheckTrackingIndex()
    {
        DeskInteraction.Inmates.Clear();DeskInteraction.Players.Clear();
        var player=new Player{Identity=10000};
        for(int i=0;i<60;i++)
        {
            var owner=new Character{Identity=20000+i};owner.m_CharacterCustomisation.m_DisplayName="NPC "+i;
            var container=new ItemContainer{Owner=owner,m_ContainerType=ItemContainer.ItemContainerType.DeskInmate};
            for(int j=0;j<12;j++)container.Items.Add(new Item{ItemDataID=j});
            container.Hidden.Add(new Item{ItemDataID=99});
            var desk=new DeskInteraction{Identity=i+1,Owner=owner,m_LinkedItemContainer=container};
            desk.transform.position=new Vector3(i+1,0,0);DeskInteraction.Inmates.Add(desk);
        }
        var own=new DeskInteraction{Identity=1000,Owner=player,m_LinkedItemContainer=new ItemContainer{Owner=player}};
        own.m_LinkedItemContainer.Items.Add(new Item{ItemDataID=500});DeskInteraction.Players.Add(own);
        var teammate=new Player{Identity=10001};
        var teammateDesk=new DeskInteraction{Identity=1001,Owner=teammate,m_LinkedItemContainer=new ItemContainer{Owner=teammate}};
        teammateDesk.m_LinkedItemContainer.Items.Add(new Item{ItemDataID=501});teammateDesk.m_LinkedItemContainer.Hidden.Add(new Item{ItemDataID=502});
        DeskInteraction.Players.Add(teammateDesk);DeskInteraction.Inmates.Add(teammateDesk);
        var index=new DeskContentIndex();index.Synchronize(player);index.RefreshDirty();
        System.Func<int> reads=()=>{int count=0;foreach(var desk in DeskInteraction.Inmates)count+=desk.m_LinkedItemContainer.Reads;return count;};
        Check(reads()==60*13,"index reads each desk once when tracking starts");
        Check(index.Choose(player,500,null)==null&&own.m_LinkedItemContainer.Reads==0,"index excludes own desk before reading contents or subscribing");
        Check(index.Choose(player,501,null)==null&&index.Choose(player,502,null)==null&&teammateDesk.m_LinkedItemContainer.Reads==0,
            "tracking excludes teammate desk and hidden items even if registered in the NPC list");
        Check(index.Choose(player,99,null)==DeskInteraction.Inmates[0],"hidden compartment types participate in cached target selection");
        var far=DeskInteraction.Inmates[30];
        Check(index.Choose(player,0,far)==far,"cached selection keeps a valid existing target");
        int initialReads=reads(),version=index.Version;
        for(int frame=0;frame<1000;frame++)
        {
            index.RefreshDirty();
            for(int type=0;type<10;type++)index.Choose(player,type,far);
        }
        Check(reads()==initialReads&&index.Version==version,"1000 idle frames and 10000 target lookups cause zero additional container reads");
        index.Synchronize(player);index.RefreshDirty();
        Check(reads()==initialReads,"registry synchronization does not rescan unchanged desk contents");
        var first=DeskInteraction.Inmates[0].m_LinkedItemContainer;
        first.Items.Clear();first.Hidden.Clear();first.OnItemsChangedEvent();index.RefreshDirty();
        Check(index.Version>version&&index.Choose(player,0,null)==DeskInteraction.Inmates[1],"native removal event invalidates target immediately");
        Check(reads()==initialReads,"a changed empty desk does not cause other desks to be rescanned");
        first.Items.Add(new Item{ItemDataID=777});first.OnItemsChangedEvent();index.RefreshDirty();
        Check(index.Choose(player,777,null)==DeskInteraction.Inmates[0]&&reads()==initialReads+1,"restock event scans only the changed container and exposes a new item type");
        version=index.Version;first.Items.Add(new Item{ItemDataID=777});first.OnItemsChangedEvent();index.RefreshDirty();
        Check(index.Version==version,"same-type quantity changes avoid unnecessary target and HUD refreshes");
        int beforeAudit=reads();index.AuditOne();index.RefreshDirty();
        Check(reads()-beforeAudit==2,"fallback audit examines a single container instead of all desks");
        DeskInteraction.Inmates[0].Owner=player;first.Owner=player;index.Synchronize(player);index.RefreshDirty();
        Check(first.OnItemsChangedEvent==null&&index.Choose(player,777,null)==null,"ownership change to the player unsubscribes and removes the desk target");
        var removed=DeskInteraction.Inmates[1].m_LinkedItemContainer;DeskInteraction.Inmates.RemoveAt(1);index.Synchronize(player);
        Check(removed.OnItemsChangedEvent==null,"removed desk is unsubscribed from the index");
        index.Dispose();bool bound=false;foreach(var desk in DeskInteraction.Inmates)bound|=desk.m_LinkedItemContainer.OnItemsChangedEvent!=null;
        Check(!bound,"canceling or completing tracking releases every desk event subscription");
        Check(TrackingPresentation.Same(new[]{"wood 0/2"},new[]{"wood 0/2"}),"unchanged presentation suppresses repeated native text rebuilding");
        Check(!TrackingPresentation.Same(new[]{"wood 0/2"},new[]{"wood 1/2"}),"pickup progress still requests a UI refresh");
        Check(!TrackingPresentation.Same(new[]{"NPC A"},new[]{"NPC B"}),"changed target owner still refreshes journal detail");
        Check(!TrackingPresentation.Same(new[]{"wood"},new string[0]),"completed target removal still refreshes HUD rows");
        DeskInteraction.Inmates.Clear();DeskInteraction.Players.Clear();
    }
    static void CheckExpandedSources()
    {
        var player=new Player{Identity=9000};
        var npc=new Character{Identity=9001};var guard=new Character{Identity=9002};var teammate=new Player{Identity=9003};
        var pocket=new ItemContainer{Owner=npc,m_ContainerType=ItemContainer.ItemContainerType.Inmate};npc.m_ItemContainer=pocket;
        var guardPocket=new ItemContainer{Owner=guard,m_ContainerType=ItemContainer.ItemContainerType.Guard};guard.m_ItemContainer=guardPocket;
        var friendlyPocket=new ItemContainer{Owner=teammate,m_ContainerType=ItemContainer.ItemContainerType.Inmate};teammate.m_ItemContainer=friendlyPocket;
        pocket.Items.Add(new Item{ItemDataID=11});guardPocket.Hidden.Add(new Item{ItemDataID=99});friendlyPocket.Items.Add(new Item{ItemDataID=999});
        var stock=new ItemContainer{m_ContainerType=ItemContainer.ItemContainerType.Vendor};stock.Items.Add(new Item{ItemDataID=11});stock.Items.Add(new Item{ItemDataID=22});
        var vendor=new Vendor{Character=npc,Container=stock};
        NPCManager.Instance=new NPCManager();NPCManager.Instance.m_AICharacters.AddRange(new[]{new AICharacter{m_Character=npc},new AICharacter{m_Character=guard},new AICharacter{m_Character=teammate}});
        VendorManager.Instance=new VendorManager();VendorManager.Instance.Vendors[npc]=vendor;
        var index=new NpcInventoryIndex();index.Synchronize();index.RefreshDirty();
        Check(index.Choose(player,11,null).Kind==TrackingSourceKind.Pocket,"NPC pocket is preferred over a merchant selling the same item");
        Check(index.Choose(player,22,null).Vendor==vendor,"current merchant stock is a fallback tracking source");
        Check(index.Choose(player,99,null)==null,"hidden NPC keys are not tracking targets");
        Check(index.Choose(player,999,null)==null&&friendlyPocket.Reads==0,"teammate pockets are excluded before inventory reads");
        int reads=pocket.Reads+guardPocket.Reads+stock.Reads,version=index.Version;
        for(int i=0;i<10000;i++){index.RefreshDirty();index.Choose(player,11,null);}
        Check(pocket.Reads+guardPocket.Reads+stock.Reads==reads&&index.Version==version,"10000 idle NPC target queries do not reread inventories");
        pocket.Items.Clear();pocket.OnItemsChangedEvent();index.RefreshDirty();var merchant=index.Choose(player,11,null);
        Check(merchant.Kind==TrackingSourceKind.Vendor,"last pocket item removed retargets a selling merchant");
        pocket.Items.Add(new Item{ItemDataID=11});pocket.OnItemsChangedEvent();index.RefreshDirty();
        Check(index.Choose(player,11,merchant).Kind==TrackingSourceKind.Pocket,"a restocked pocket takes priority over the previous merchant target");
        stock.Items.Clear();stock.OnItemsChangedEvent();index.RefreshDirty();Check(index.Choose(player,22,merchant)==null,"sold-out merchant clears its marker");
        reads=pocket.Reads+guardPocket.Reads+stock.Reads;npc.transform.position=new Vector3(15,0,0);version=index.Version;
        index.Synchronize();index.RefreshDirty();
        Check(index.Version==version&&pocket.Reads+guardPocket.Reads+stock.Reads==reads,"NPC movement neither rereads inventories nor invalidates tracking targets");
        VendorManager.Instance.Vendors.Clear();index.Synchronize();index.RefreshDirty();Check(stock.OnItemsChangedEvent==null,"expired vendor stock is unregistered");
        index.Dispose();Check(pocket.OnItemsChangedEvent==null&&guardPocket.OnItemsChangedEvent==null,"canceling tracking releases NPC inventory subscriptions");
        var shown=new System.Collections.Generic.List<Item>();var shared=new Item{ItemDataID=7};pocket.Items.Clear();pocket.Hidden.Clear();
        pocket.Items.Add(shared);pocket.Hidden.Add(shared);pocket.Hidden.Add(new Item{ItemDataID=8});NpcPocketContents.Read(pocket,shown);
        Check(shown.Count==1&&shown[0]==shared,"read-only pocket preview includes hidden items without duplicate references");
        Check(pocket.Items.Count==1&&pocket.Hidden.Count==2,"inspection projection never moves or deletes pocket items");
        var publicDesk=new DeskInteraction{Identity=101,m_LinkedItemContainer=new ItemContainer()};publicDesk.m_LinkedItemContainer.Items.Add(new Item{ItemDataID=88});
        var npcDesk=new DeskInteraction{Identity=102,Owner=npc,m_LinkedItemContainer=new ItemContainer{Owner=npc,m_ContainerType=ItemContainer.ItemContainerType.Desk}};
        npcDesk.m_LinkedItemContainer.Items.Add(new Item{ItemDataID=88});npcDesk.transform.position=new Vector3(100,0,0);
        var doctor=new Character{Identity=9004,m_CharacterRole=CharacterRole.Medic};
        var doctorDesk=new DeskInteraction{Identity=103,Owner=doctor,m_LinkedItemContainer=new ItemContainer{Owner=doctor}};
        doctorDesk.m_LinkedItemContainer.Items.Add(new Item{ItemDataID=88});doctorDesk.transform.position=new Vector3(20,0,0);
        var all=new[]{publicDesk,npcDesk,doctorDesk};var desks=new DeskContentIndex();desks.Synchronize(player,all);desks.RefreshDirty();
        Check(desks.Choose(player,88,publicDesk)==npcDesk,"NPC desk is preferred over nearer public or medical storage");
        npcDesk.m_LinkedItemContainer.Items.Clear();npcDesk.m_LinkedItemContainer.OnItemsChangedEvent();desks.RefreshDirty();
        Check(desks.Choose(player,88,npcDesk)==publicDesk,"unowned desk remains searchable after NPC stock is exhausted");
        Check(desks.Choose(player,88,doctorDesk)==doctorDesk,"a valid medical desk remains stable among equal-tier sources");
        var target=new TrackingSource{Desk=doctorDesk};Check(target.Desk==doctorDesk,"desk tracking target preserves the native desk reference");
        desks.Dispose();NPCManager.Instance=null;VendorManager.Instance=null;
    }
    static void CheckRequestedLayouts()
    {
        foreach(float scale in new[]{.75f,1f,1.5f,2f})foreach(int drawer in new[]{6,12})
        {
            int hidden=18-drawer;var frame=new Rect(0,0,760*scale,650*scale);float cell=106*scale,bottom=20*scale,header=40*scale;
            var layout=DeskPageLayout.AlignCombined(frame,header,cell,new Vector2(16*scale,16*scale),drawer,hidden,bottom);
            Check(Math.Abs(layout.HiddenGrid.yMin-bottom)<.001f,"combined desk last row aligns with actual backpack bottom at every scale");
            Check(Math.Abs(layout.Cell-cell)<.001f,"combined desk uses backpack cell size");
            float a=layout.DrawerHeader.yMin-layout.DrawerGrid.yMax,b=layout.DrawerGrid.yMin-layout.HiddenHeader.yMax,d=layout.HiddenHeader.yMin-layout.HiddenGrid.yMax;
            Check(Math.Abs(a-b)<.001f&&Math.Abs(b-d)<.001f&&a>=0,"section labels and grids have equal computed spacing");
            Check(layout.DrawerHeader.yMax<=frame.yMax+.001f&&layout.HiddenGrid.yMin>=frame.yMin,"aligned sections remain inside native background");
            Check(Math.Abs(layout.HiddenGrid.height-((hidden/6)*cell+(hidden/6-1)*16*scale))<.001f,"hidden rows match backpack row pitch");
        }
        var safe=new Rect(0,0,1920,1080);var ingredient=new Rect(600,500,70,70);
        foreach(float height in new[]{150f,250f,400f})
        {
            var tip=ItemTooltipPlacement.FromCraftIngredient(safe,ingredient,new Vector2(280,height));
            Check(tip.xMin==ingredient.xMax,"craft material tooltip starts at selected ingredient right edge");
            Check(Math.Abs(tip.yMax-(ingredient.yMin+ingredient.height*.25f))<.001f,"craft material tooltip overlaps ingredient bottom by 25 percent and grows downward");
        }
        Check(BindingDescriptions.Name("ToggleKey",null)=="图例显隐","map key toggle describes its actual legend visibility function");
        Check(BindingDescriptions.Caption("CycleFilter1","开关地图",true,false)=="向下切换图例","map filter name overrides misleading native localization");
        Check(BindingDescriptions.Caption("CycleFilter2","切换筛选2",true,false)=="向上切换图例","reverse map filter uses concise direction name");
        Check(BindingDescriptions.Caption("MoveMap0","地图移动",true,false)=="拖动地图","map mouse drag keeps a clear label");
        Check(BindingDescriptions.Caption("Alternate_Key1","旧名称",true,false)=="小游戏左"&&BindingDescriptions.Caption("Alternate_Key2","旧名称",true,false)=="小游戏右","minigame actions have concise left and right labels");
        Check(!BindingDescriptions.Name("UI_Horizontal",null).Contains("已禁用"),"Navigation is configurable rather than forcibly disabled");
        Check(BindingDescriptions.Name("UnknownAction",null)==null,"unknown untranslated technical action is not exposed in compact controls");
        Check(BindingDescriptions.Name("LocalizedAction","已翻译动作")=="已翻译动作","native translated labels remain available");
        Check(BindingDescriptions.Category("MainMap")=="地图","native mapping categories have contextual labels");
    }
    static void CheckNpcKeyDiscovery()
    {
        var player=new Player{Identity=410,m_MapItemTracker=new MapItemTracker()};
        var npc=new Character{Identity=411};var pocket=new ItemContainer{Owner=npc,m_ContainerType=ItemContainer.ItemContainerType.Guard};npc.m_ItemContainer=pocket;
        var hiddenKey=new Item{ItemDataID=100,Key=true};var hiddenCard=new Item{ItemDataID=101,Keycard=true};var visibleKey=new Item{ItemDataID=102,Key=true};
        pocket.Hidden.AddRange(new[]{hiddenKey,hiddenCard});pocket.Items.Add(visibleKey);
        NpcPocketKnowledge.Reveal(player,npc);
        Check(player.m_MapItemTracker.Viewed==1&&player.m_MapItemTracker.Closed==1,"chat uses native visible-inventory discovery callbacks");
        var shown=new System.Collections.Generic.List<Item>();NpcPocketContents.Read(pocket,shown);
        Check(shown.Count==1&&shown[0]==visibleKey,"internal keys and hidden cards are not exposed");
        Check(pocket.Hidden.Count==2&&pocket.Items.Count==1,"discovery leaves ordinary and hidden data unchanged");
        T17NetView.Views[500]=pocket;var saved=new MapItemTracker.NetSaveData();
        var record=new MapItemTracker.NetSaveData.NetContainerData{viewID=500};record.itemViewIDs.AddRange(new[]{100,101,102});saved.m_SerializedData.Add(record);
        var filtered=NpcPocketKnowledge.OrdinarySnapshot(saved);
        Check(filtered.m_SerializedData.Count==1&&filtered.m_SerializedData[0].itemViewIDs.Count==1&&filtered.m_SerializedData[0].itemViewIDs[0]==102,"old saved map discovery excludes hidden NPC keys");
        Check(record.itemViewIDs.Count==3,"saved discovery projection does not mutate incoming data");
        record.itemViewIDs.Remove(102);Check(NpcPocketKnowledge.OrdinarySnapshot(saved).m_SerializedData.Count==0,"all-hidden legacy discovery is removed before native map restore");T17NetView.Views.Clear();
        var teammate=new Player{Identity=412,m_ItemContainer=new ItemContainer()};NpcPocketKnowledge.Reveal(player,teammate);
        Check(player.m_MapItemTracker.Viewed==1&&!NpcInspectionPolicy.Human(teammate),"discovery excludes player pockets");
        NpcPocketKnowledge.Reveal(player,null);NpcPocketKnowledge.Reveal(null,npc);
        Check(player.m_MapItemTracker.Viewed==1,"missing player or NPC is ignored");
    }
    static void CheckMultiplayerSettings()
    {
        var cfg=new ConfigFile(System.IO.Path.GetFullPath("_mod_work/MenuChecks/multiplayer.cfg"),false);cfg.SaveOnConfigSet=false;
        var previous=Plugin.BackpackSlots;
        Plugin.BackpackSlots=cfg.Bind("Capacity","Backpack",6);
        MultiplayerSession.Effective[Plugin.BackpackSlots]=18;
        MultiplayerSession.IsGuest=true;
        var capacity=new ModSetting(Plugin.BackpackSlots,"背包容量",0);
        Check(capacity.Locked&&(int)capacity.Pending==18&&!capacity.IsDirty,"guest setting displays host value instead of personal default");
        capacity.Move(-1);capacity.SetNumber(6);capacity.Defaults();
        Check((int)capacity.Pending==18&&!QoLSettingsPresets.Stage(capacity,false)&&!QoLSettingsPresets.Stage(capacity,true),"guest sliders and both presets cannot edit shared settings");
        capacity.Pending=6;Check((int)capacity.ValueToApply()==18&&!capacity.IsDirty,"apply path ignores forged pending shared values");
        var local=new ModSetting(cfg.Bind("Map","Zoom",.4f),"地图缩放");local.Move(1);
        Check(!local.Locked&&local.IsDirty,"guest local settings remain editable");
        Check(Plugin.BackpackSlots.Value==6,"guest editing never changes personal capacity file");
        MultiplayerSession.IsGuest=false;capacity.Reload();capacity.Move(-1);
        Check(!capacity.Locked&&(int)capacity.Pending==12&&capacity.IsDirty,"new host can edit the inherited room value");
        MultiplayerSession.Effective.Clear();Plugin.BackpackSlots=previous;
    }
    static void CheckConfigMigration()
    {
        string directory=System.IO.Path.GetFullPath("_mod_work/MenuChecks/migration-"+Guid.NewGuid().ToString("N"));
        string legacy=System.IO.Path.Combine(directory,"com.trisoil.esc2tweaks.cfg");
        string target=ConfigMigration.Prepare(directory,legacy);
        Check(System.IO.Path.GetFileName(target)=="te2qol.cfg","configuration uses the short public filename");
        Check(!System.IO.File.Exists(target),"fresh installation leaves settings creation to normal binding");
        string old="[容量]\n背包格数 = 18\n[角色]\n移动速率 = 1.25\n";
        System.IO.File.WriteAllText(legacy,old);ConfigMigration.Prepare(directory,legacy);
        Check(System.IO.File.ReadAllText(target)==old,"legacy personal settings migrate without altering values");
        Check(System.IO.File.ReadAllText(legacy)==old,"migration preserves the legacy configuration as fallback");
        System.IO.File.WriteAllText(target,"existing personal configuration");ConfigMigration.Prepare(directory,legacy);
        Check(System.IO.File.ReadAllText(target)=="existing personal configuration","existing short-name configuration wins over legacy settings");
        Check(ConfigMigration.Prepare(directory,null)==target,"migration also supports absence of a legacy filename");
    }
    static void CheckInventoryDiscard()
    {
        for(int capacity=6;capacity<=18;capacity+=6)
        for(int page=0;page<capacity/6;page++)
        {
            Check(InventoryDiscardPolicy.HudIndex(page,-1,6,capacity)==-1,"hand selection stays independent of HUD page "+page);
            for(int slot=0;slot<6;slot++)
                Check(InventoryDiscardPolicy.HudIndex(page,slot,6,capacity)==page*6+slot,"HUD selected slot maps to actual item "+page+":"+slot+" capacity "+capacity);
        }
        Check(InventoryDiscardPolicy.HudIndex(1,0,6,12)==6,"second HUD page never drops first-page item zero");
        Check(InventoryDiscardPolicy.HudIndex(2,5,6,18)==17,"third HUD page reaches the last actual inventory item");
        Check(InventoryDiscardPolicy.HudIndex(2,0,6,12)==InventoryDiscardPolicy.Invalid,"stale out-of-capacity page is rejected");
        Check(InventoryDiscardPolicy.HudIndex(0,6,6,18)==InventoryDiscardPolicy.Invalid,"nonexistent visual HUD slot is rejected");
        var hold=new DiscardGesture();
        Check(hold.Step(true,false,true,1,.5f)==DiscardGestureResult.None,"holding without an initial press cannot discard");
        hold.Begin();Check(hold.Step(true,false,true,.2f,.5f)==DiscardGestureResult.None,"short press does not discard");
        Check(hold.Step(false,true,true,0,.5f)==DiscardGestureResult.ShortClick&&!hold.Pressed,"short right click is deferred to release for native hide behavior");
        hold.Begin();hold.Step(true,false,true,.3f,.5f);
        Check(hold.Step(true,false,true,.2f,.5f)==DiscardGestureResult.Drop&&hold.Completed,"native hold duration emits one discard");
        Check(hold.Step(true,false,true,5,.5f)==DiscardGestureResult.None,"holding after discard cannot discard the next shifted item");
        Check(hold.Step(false,true,true,0,.5f)==DiscardGestureResult.None,"release after long hold cannot also hide or transfer an item");
        hold.Begin();hold.Step(true,false,true,.2f,.5f);hold.Step(true,false,false,.1f,.5f);
        Check(hold.Step(true,false,true,1,.5f)==DiscardGestureResult.None&&hold.Cancelled,"leaving the slot or changing its linked item cancels until release");
        Check(hold.Step(false,true,true,0,.5f)==DiscardGestureResult.None,"cancelled gesture cannot perform a short right-click transfer");
        hold.Begin();hold.Step(true,false,true,.1f,.5f);
        Check(hold.Step(false,false,true,0,.5f)==DiscardGestureResult.None&&!hold.Pressed,"lost mouse capture cancels without a synthetic click");
        hold.Begin();hold.Reset();Check(hold.Step(true,false,true,1,.5f)==DiscardGestureResult.None,"closing menu or losing focus cancels its active hold");
        hold.Begin();Check(hold.Step(true,false,true,.25f,1f)==DiscardGestureResult.None,"configured native hold duration is respected");
        Check(hold.Step(true,false,true,.75f,1f)==DiscardGestureResult.Drop,"custom one-second hold completes at the configured threshold");
    }
    static void CheckCollectionProgress()
    {
        var progress=new ItemCollectionProgress();
        Check(!progress.Complete&&progress.TotalRequired==0,"empty collection cannot complete before an item is requested");
        var wood=progress.Add(10,new[]{101,102,103});
        Check(wood.Required==1&&wood.Collected==0,"first middle click creates one new collection goal");
        Check(!progress.Observe(10,101)&&!progress.Observe(10,102)&&!progress.Observe(10,103),"existing inventory, equipment and own-desk identities are not credited");
        var same=progress.Add(10,new[]{101,102,103});
        Check(object.ReferenceEquals(wood,same)&&wood.Required==2,"repeated middle click increments the same type instead of canceling or creating another target");
        var tape=progress.Add(20,new int[0]);
        Check(progress.TotalRequired==3&&tape.Required==1,"different item type adds an independent goal");
        Check(!progress.Observe(99,500),"unrequested item acquisition cannot advance collection progress");
        Check(progress.Observe(10,104)&&wood.Collected==1&&progress.TotalCollected==1,"new matching acquisition advances its type and collection totals");
        Check(!progress.Observe(10,104)&&wood.Collected==1,"duplicate inventory and equipped events cannot count the same item twice");
        Check(!progress.Observe(10,104),"dropping and picking up a previously credited item does not advance progress");
        Check(!wood.Complete&&!progress.Complete,"partial quantity and unfinished second type keep the task active");
        Check(progress.Observe(20,201)&&tape.Complete&&!progress.Complete,"one item type can finish while another remains active");
        progress.Retire(20);
        Check(progress.TotalCollected==2&&progress.TotalRequired==3,"retiring a finished type keeps aggregate completion totals");
        Check(!progress.Observe(20,202),"finished and retired type no longer records additional pickups");
        Check(progress.Observe(10,105)&&wood.Complete&&progress.Complete,"last required acquisition automatically completes the batch");
        Check(!progress.Observe(10,106)&&progress.TotalCollected==progress.TotalRequired,"extra acquisition cannot overfill completion count");
        progress.Retire(10);
        Check(progress.Complete,"cleaning up completed targets does not undo task completion");
        var reopened=progress.Add(10,new[]{104,105,106});
        Check(!progress.Complete&&reopened.Required==1&&reopened.Collected==0,"requesting a retired type starts a new outstanding target without erasing earlier totals");
        Check(!progress.Observe(10,106),"already held surplus items cannot retroactively complete a later request");
        Check(progress.Observe(10,107)&&progress.Complete,"newly acquired item can satisfy a later request");
        var pending=new ItemCollectionProgress();var target=pending.Add(1,new int[0]);
        pending.Observe(1,1);pending.Add(1,new[]{1});
        Check(target.Required==2&&target.Collected==1&&!pending.Complete,"adding quantity before cleanup preserves prior progress and reopens the goal");
        Check(!pending.Observe(1,1)&&pending.Observe(1,2)&&pending.Complete,"reopened quantity still requires a distinct acquisition");
        var many=new ItemCollectionProgress();
        for(int i=0;i<12;i++)many.Add(i,new int[0]);
        for(int i=0;i<11;i++)many.Observe(i,1000+i);
        Check(many.TotalRequired==12&&many.TotalCollected==11&&!many.Complete,"collection supports more types than native HUD rows");
        Check(many.Observe(11,1011)&&many.Complete,"all requested types must finish before aggregate completion");
    }
    static void CheckTooltipProductWindow()
    {
        foreach(float scale in new[]{.5f,1f,1.5f,2f})
        {
            float card=110*scale,gap=20*scale;
            Near(ItemTooltipLayout.ProductHeight(0,card,gap,true),0,"no products create no empty scroll area at scale "+scale);
            foreach(int count in new[]{1,2,3})Near(ItemTooltipLayout.ProductHeight(count,card,gap,true),card,"up to three products show one complete row at scale "+scale);
            float two=2*card+gap;
            foreach(int count in new[]{4,5,6,7,12,19,99})
                Near(ItemTooltipLayout.ProductHeight(count,card,gap,true),two,"craftable viewport never grows beyond two rows, count "+count+" scale "+scale);
            foreach(int count in new[]{7,12,19,99})
            {
                int rows=(count+2)/3;
                float full=ItemTooltipLayout.ProductHeight(count,card,gap,false);
                Near(full-two,(rows-2)*(card+gap),"overflow scrolls by exact complete row increments to the last product at scale "+scale);
            }
        }
    }
    static void CheckTooltipDirections()
    {
        Func<Rect,float,Rect> scale=(r,s)=>new Rect(r.x*s,r.y*s,r.width*s,r.height*s);
        foreach(float s in new[]{.5f,1f,1.5f,2f})
        {
            var safe=scale(new Rect(96,54,1728,972),s);var size=new Vector2(284,300)*s;
            foreach(var direction in new[]{ItemTooltipDirection.UpperLeft,ItemTooltipDirection.LowerRight})
            {
                bool upper=direction==ItemTooltipDirection.UpperLeft;
                var item=scale(upper?new Rect(1600,400,108,108):new Rect(130,650,120,120),s);
                var tip=ItemTooltipPlacement.Fixed(safe,item,size,direction);
                Near(upper?tip.xMax:tip.xMin,upper?item.xMin:item.xMax,"fixed tooltip touches the designated side at scale "+s+" direction "+direction);
                Near(upper?item.yMax-tip.yMin:tip.yMax-item.yMin,item.height*.25f,"fixed tooltip overlaps exactly one quarter of the item height at scale "+s+" direction "+direction);
                var bridge=ItemTooltipPlacement.TransferRegion(item,tip,direction);
                var band=ItemTooltipPlacement.EntryBand(item,direction);
                Near(band.height,item.height*.25f,"entry band remains exactly a quarter of the item height at scale "+s);
                Check(bridge.Overlaps(item)&&bridge.Overlaps(tip),"transfer hit area overlaps both endpoints at scale "+s+" direction "+direction);
                var start=new Vector2(item.center.x,band.center.y);
                var destination=new Vector2(upper?tip.xMax-item.width*.1f:tip.xMin+item.width*.1f,band.center.y);
                var transition=new ItemTooltipTransition();transition.Reset(start);
                for(int i=0;i<=40;i++)
                {
                    var point=start+(destination-start)*(i/40f);
                    Check(transition.Keep(item,tip,direction,point,item.height*.0625f),"quarter-band mouse transfer remains connected at scale "+s+" direction "+direction+" step "+i);
                }
                Check(transition.Keep(item,tip,direction,tip.center,item.height*.0625f),"after valid entry the complete tooltip remains usable at scale "+s);
                // 模拟小的逻辑间隙，空间预判只帮助继续朝提示框移动，反向立即关闭。
                var gapped=tip;float padding=item.height*.0625f;
                gapped.x+=upper?-padding:padding;
                transition.Reset(start);
                var gapPoint=new Vector2((upper?item.xMin:item.xMax)+(upper?-padding*.5f:padding*.5f),band.center.y);
                Check(transition.Keep(item,gapped,direction,gapPoint,padding),"direction prediction bridges a small entry gap at scale "+s);
                var reversed=gapPoint+new Vector2(upper?padding*.25f:-padding*.25f,0);
                Check(!transition.Keep(item,gapped,direction,reversed,padding),"reversing away from tooltip in the gap closes immediately at scale "+s);
                Check(!transition.Keep(item,gapped,direction,reversed,padding),"repeated raycasts cannot revive a rejected transfer at scale "+s);
            }
            var edge=ItemTooltipPlacement.Fixed(safe,scale(new Rect(1700,80,100,100),s),size,ItemTooltipDirection.LowerRight);
            Check(edge.xMin>=safe.xMin&&edge.xMax<=safe.xMax&&edge.yMin>=safe.yMin&&edge.yMax<=safe.yMax,"fixed placement remains inside the safe area at screen edges at scale "+s);
        }
    }
    static void CheckTooltipRowTransitions()
    {
        Func<Rect,float,Rect> scale=(r,s)=>new Rect(r.x*s,r.y*s,r.width*s,r.height*s);
        foreach(float s in new[]{.5f,1f,1.5f,2f})
        {
            var safe=scale(new Rect(0,0,1920,1080),s);
            for(int row=0;row<3;row++)foreach(float height in new[]{180f,360f,520f})
            {
                var item=scale(new Rect(1000,400-row*126,108,108),s);
                var tip=ItemTooltipPlacement.Fixed(safe,item,new Vector2(284,height)*s,ItemTooltipDirection.UpperLeft);
                foreach(float startHeight in new[]{.2f,.5f,.74f,.76f,.9f})
                {
                    var start=new Vector2(item.center.x,item.yMin+item.height*startHeight);
                    var transition=new ItemTooltipTransition();transition.Reset(start);
                    var end=new Vector2(item.xMin-item.width*.1f,start.y);
                    bool expected=startHeight>=.75f;
                    Check(transition.Keep(item,tip,ItemTooltipDirection.UpperLeft,end,item.height*.0625f)==expected,
                        "backpack row "+row+" keeps only upper-quarter left exits at height "+height+" scale "+s+" exit "+startHeight);
                    Check(transition.Keep(item,tip,ItemTooltipDirection.UpperLeft,end,item.height*.0625f)==expected,"entry decision stays stable through repeated raycast filters at scale "+s);
                }
                var wrong=new ItemTooltipTransition();wrong.Reset(item.center);
                var jumping=new Vector2(tip.xMin+1*s,tip.yMin);
                Check(tip.Contains(jumping)&&!wrong.Keep(item,tip,ItemTooltipDirection.UpperLeft,jumping,item.height*.0625f),"landing inside old tooltip after an invalid exit cannot preserve it at scale "+s+" row "+row);
                var valid=new ItemTooltipTransition();var entry=new Vector2(item.center.x,item.yMax-item.height*.125f);valid.Reset(entry);
                Check(valid.Keep(item,tip,ItemTooltipDirection.UpperLeft,new Vector2(tip.xMax-item.width*.1f,entry.y),item.height*.0625f),"valid entry activates tooltip for row "+row+" scale "+s);
                var nextCell=new Vector2(item.xMin-item.width*.5f,item.center.y);
                Check(!valid.Keep(item,tip,ItemTooltipDirection.UpperLeft,nextCell,item.height*.0625f),"moving to an adjacent inventory cell releases the old tooltip immediately at scale "+s);
                var outside=new Vector2(tip.xMin+1*s,item.yMin+1*s);
                Check(!ItemTooltipPlacement.InTransferRegion(item,tip,ItemTooltipDirection.UpperLeft,outside),"empty corner of the transfer bounds remains available to other inventory cells, scale "+s);
            }
            var desk=scale(new Rect(130,650,120,120),s);
            var deskTip=ItemTooltipPlacement.Fixed(safe,desk,new Vector2(284,520)*s,ItemTooltipDirection.LowerRight);
            var neighbor=scale(new Rect(258,650,120,120),s);
            foreach(float level in new[]{.1f,.24f,.26f,.49f,.51f,.9f})
            {
                var crossing=new Vector2(desk.xMax+desk.width*.125f,desk.yMin+desk.height*level);
                var transition=new ItemTooltipTransition();transition.Reset(new Vector2(desk.center.x,crossing.y));
                Check(neighbor.Contains(crossing)&&transition.Keep(desk,deskTip,ItemTooltipDirection.LowerRight,crossing,desk.height*.0625f)==(level<=.25f),
                    "desk neighbor hit is blocked only at lower-quarter exits, source height "+level+" scale "+s);
            }
            var empty=new Vector2(deskTip.xMax-1*s,desk.yMax-1*s);
            Check(!ItemTooltipPlacement.InTransferRegion(desk,deskTip,ItemTooltipDirection.LowerRight,empty),"desk transfer bounding box does not swallow unrelated upper-right cells at scale "+s);
        }
    }
    static void CheckTooltipIntent()
    {
        Func<Rect,float,Rect> scale=(r,s)=>new Rect(r.x*s,r.y*s,r.width*s,r.height*s);
        foreach(float s in new[]{.5f,1f,1.5f,2f})
        {
            var safe=scale(new Rect(0,0,1920,1080),s);
            foreach(var direction in new[]{ItemTooltipDirection.LowerRight,ItemTooltipDirection.UpperLeft})
            {
                bool lower=direction==ItemTooltipDirection.LowerRight;
                var item=scale(lower?new Rect(258,552,120,120):new Rect(1258,300,120,120),s);
                var tip=ItemTooltipPlacement.Fixed(safe,item,new Vector2(284,274)*s,direction);
                var start=lower?new Vector2(296,592)*s:new Vector2(1340,380)*s;
                var finish=lower?new Vector2(411,386)*s:new Vector2(1225,586)*s;
                var state=new ItemTooltipTransition();state.Reset(start);Vector2 outside=new Vector2();bool sawOutside=false;
                for(int step=0;step<=40;step++)
                {
                    var point=start+(finish-start)*(step/40f);
                    Check(state.Keep(item,tip,direction,point,7*s,step),"clear diagonal trend reaches tooltip after crossing the vertical cell edge, direction "+direction+" scale "+s+" step "+step);
                    if(!item.Contains(point)&&!tip.Contains(point)){outside=point;sawOutside=true;}
                }
                Check(sawOutside,"regression path actually leaves both the source cell and tooltip before arriving, direction "+direction);
                Check(state.Keep(item,tip,direction,finish,7*s,50),"tooltip remains usable once entered, direction "+direction);
                var stopped=new ItemTooltipTransition();stopped.Reset(start);
                Check(stopped.Keep(item,tip,direction,outside,7*s,0),"directional prediction holds while crossing the gap, direction "+direction);
                Check(stopped.Keep(item,tip,direction,outside,7*s,0),"same-frame raycasts preserve the same prediction, direction "+direction);
                Check(!stopped.Keep(item,tip,direction,outside,7*s,1),"stopping on another cell cancels speculative retention without a timer, direction "+direction);
                var reversing=new ItemTooltipTransition();reversing.Reset(start);reversing.Keep(item,tip,direction,outside,7*s,0);
                var reversed=outside+(lower?new Vector2(-3,3):new Vector2(3,-3))*s;
                Check(!reversing.Keep(item,tip,direction,reversed,7*s,1),"reversing away from tooltip cancels prediction immediately, direction "+direction);
                var switching=new ItemTooltipTransition();switching.Reset(item.center);
                var horizontal=item.center+new Vector2(lower?item.width:-item.width,0);
                Check(!switching.Keep(item,tip,direction,horizontal,7*s,0),"ordinary horizontal cell browsing does not qualify as diagonal intent, direction "+direction);
                var far=new ItemTooltipTransition();far.Reset(start);
                Check(!far.Keep(item,tip,direction,finish+(lower?new Vector2(700,-200):new Vector2(-700,200))*s,7*s,0),"moving to another inventory panel cannot retain the old tooltip, direction "+direction);
            }
        }
    }
    static void CheckCraftTooltipIntent()
    {
        foreach(float scale in new[]{.5f,1f,1.5f,2f})
        {
            var item=new Rect(300*scale,300*scale,70*scale,70*scale);
            var tip=CraftTooltipLayout.Place(new Rect(0,0,1920*scale,1080*scale),item,new Vector2(284,244)*scale);
            var state=new ItemTooltipTransition();var start=new Vector2(340,355)*scale;state.Reset(start);
            Check(state.Keep(item,tip,ItemTooltipDirection.UpperRight,start,4*scale,0),"craft hover starts inside recipe "+scale);
            Check(state.Keep(item,tip,ItemTooltipDirection.UpperRight,new Vector2(371,358)*scale,4*scale,1),"upper-quarter portal enters craft tooltip without delay "+scale);
            Check(state.Keep(item,tip,ItemTooltipDirection.UpperRight,tip.center,4*scale,2),"materials remain available inside craft tooltip "+scale);
            Check(!state.Keep(item,tip,ItemTooltipDirection.UpperRight,new Vector2(200,250)*scale,4*scale,3),"leaving recipe and tooltip closes immediately "+scale);
            var browsing=new ItemTooltipTransition();browsing.Reset(item.center);
            Check(!browsing.Keep(item,tip,ItemTooltipDirection.UpperRight,new Vector2(375,325)*scale,4*scale,0),"rightward browsing below upper band does not stick "+scale);
            var predictive=new ItemTooltipTransition();predictive.Reset(new Vector2(350,335)*scale);
            var gap=new Vector2(371,348)*scale;
            Check(predictive.Keep(item,tip,ItemTooltipDirection.UpperRight,gap,4*scale,0),"upward-right intent bridges small gap "+scale);
            Check(!predictive.Keep(item,tip,ItemTooltipDirection.UpperRight,gap,4*scale,1),"stationary pointer outside valid areas closes without timer "+scale);
            var reverse=new ItemTooltipTransition();reverse.Reset(new Vector2(350,335)*scale);
            reverse.Keep(item,tip,ItemTooltipDirection.UpperRight,gap,4*scale,0);
            Check(!reverse.Keep(item,tip,ItemTooltipDirection.UpperRight,new Vector2(373,345)*scale,4*scale,1),"turning away ends prediction immediately "+scale);
        }
    }
    static void CheckNestedTooltipPlacement()
    {
        Func<Rect,float,Rect> scale=(r,s)=>new Rect(r.x*s,r.y*s,r.width*s,r.height*s);
        foreach(float s in new[]{.5f,1f,1.5f,2f})
        {
            var item=scale(new Rect(1100,866,70,70),s);
            var left=scale(new Rect(816,616,284,410),s);
            foreach(float level in new[]{.1f,.3f,.5f,.7f,.9f})
            {
                var start=new Vector2(item.center.x,item.yMin+item.height*level);
                var destination=new Vector2(item.xMin-5*s,start.y);
                foreach(var inherited in new[]{ItemTooltipDirection.UpperLeft,ItemTooltipDirection.LowerRight})
                {
                    var state=new ItemTooltipTransition();state.Reset(start);
                    Check(state.Keep(item,left,inherited,destination,4*s,0,true),"actual left-side tooltip accepts the full shared icon edge, height "+level+" scale "+s+" inherited "+inherited);
                    Check(state.Keep(item,left,inherited,left.center,4*s,1,true),"nested tooltip remains navigable after entering at any shared-edge height, scale "+s);
                }
                if(level<.75f)
                {
                    var primary=new ItemTooltipTransition();primary.Reset(start);
                    Check(!primary.Keep(item,left,ItemTooltipDirection.UpperLeft,destination,4*s,0),"primary tooltip still uses its quarter-entry and directional-intent rules, height "+level+" scale "+s);
                }
            }
            var gapped=left;gapped.x-=8*s;
            var gapState=new ItemTooltipTransition();gapState.Reset(item.center);
            var gap=new Vector2(item.xMin-4*s,item.center.y);
            Check(gapState.Keep(item,gapped,ItemTooltipDirection.UpperLeft,gap,4*s,0,true),"nested left-side gap is traversable from the middle of the icon, scale "+s);
            var wrong=new ItemTooltipTransition();wrong.Reset(item.center);
            Check(!wrong.Keep(item,left,ItemTooltipDirection.UpperLeft,new Vector2(item.xMax+10*s,item.center.y),4*s,0,true),"leaving the opposite side releases the nested tooltip, scale "+s);
            var corner=new ItemTooltipTransition();corner.Reset(item.center);
            Check(!corner.Keep(item,left,ItemTooltipDirection.UpperLeft,new Vector2(item.xMax-1*s,left.yMax-1*s),4*s,0,true),"unused corner of nested hit bounds does not retain or block the tooltip, scale "+s);
            var rightItem=scale(new Rect(100,400,70,70),s);var right=scale(new Rect(170,250,284,410),s);
            var rightState=new ItemTooltipTransition();rightState.Reset(rightItem.center);
            Check(rightState.Keep(rightItem,right,ItemTooltipDirection.UpperLeft,new Vector2(rightItem.xMax+5*s,rightItem.center.y),4*s,0,true),"actual right-side tooltip accepts rightward entry despite inherited left placement, scale "+s);
            var verticalItem=scale(new Rect(600,300,70,70),s);
            foreach(bool above in new[]{true,false})
            {
                var vertical=scale(above?new Rect(500,370,284,300):new Rect(500,0,284,300),s);
                var state=new ItemTooltipTransition();state.Reset(verticalItem.center);
                var destination=new Vector2(verticalItem.center.x,above?verticalItem.yMax+5*s:verticalItem.yMin-5*s);
                Check(state.Keep(verticalItem,vertical,ItemTooltipDirection.LowerRight,destination,4*s,0,true),"nested vertical entry follows the actual popup edge, above "+above+" scale "+s);
            }
        }
    }
    static void CheckTooltipAvoidance()
    {
        Func<Rect,float,Rect> scale=(r,s)=>new Rect(r.x*s,r.y*s,r.width*s,r.height*s);
        foreach(float s in new[]{.5f,1f,1.5f,2f})
        {
            var safe=scale(new Rect(0,0,1000,800),s);var anchor=scale(new Rect(200,300,70,70),s);
            var obstacles=new System.Collections.Generic.List<Rect>{scale(new Rect(270,300,284,70),s)};
            var size=new Vector2(284,180)*s;
            var tip=ItemTooltipPlacement.Calculate(safe,anchor,size,Vector2.zero,obstacles);
            Check(!tip.Overlaps(obstacles[0])&&!tip.Overlaps(anchor),"tooltip chooses a clear side instead of covering neighboring inventory cells at scale "+s);
            Near(tip.yMin,anchor.yMax,"tooltip touches the source edge without a mouse transition gap at scale "+s);
            for(int step=0;step<=20;step++)
            {
                var pointer=new Vector2(anchor.center.x,anchor.center.y+(tip.yMin+tip.height*.5f-anchor.center.y)*step/20f);
                Check(anchor.Contains(pointer)||tip.Contains(pointer),"pointer can reach the tooltip continuously without a close timer at scale "+s+" step "+step);
            }
            obstacles.Add(tip);
            var alternative=ItemTooltipPlacement.Calculate(safe,anchor,size,Vector2.zero,obstacles);
            Near(alternative.yMax,anchor.yMin,"tooltip chooses the free lower side when the upper side is also occupied at scale "+s);
            Check(!alternative.Overlaps(obstacles[0])&&!alternative.Overlaps(obstacles[1]),"lower placement preserves both occupied areas at scale "+s);
            var parent=ItemTooltipPlacement.Calculate(safe,anchor,size,Vector2.zero);
            var nestedAnchor=scale(new Rect(280,280,70,70),s);
            var nested=ItemTooltipPlacement.Calculate(safe,nestedAnchor,new Vector2(140,110)*s,Vector2.zero,new[]{parent});
            Near(nested.xMax,nestedAnchor.xMin,"nested placement uses the actual parent item cell, not a distant panel edge at scale "+s);
            Check(!nested.Overlaps(nestedAnchor),"nested tooltip does not cover its triggering item cell at scale "+s);
        }
    }
    static void CheckTooltipBridge()
    {
        Func<Rect,float,Rect> scale=(r,s)=>new Rect(r.x*s,r.y*s,r.width*s,r.height*s);
        foreach(float s in new[]{.5f,1f,1.5f,2f})
        {
            var item=scale(new Rect(130,282,120,120),s);
            var right=scale(new Rect(258,132,284,270),s);
            var bridge=ItemTooltipPlacement.Bridge(item,right);
            Near(bridge.xMin,item.xMax,"input bridge begins at source edge at scale "+s);
            Near(bridge.xMax,right.xMin,"input bridge reaches tooltip edge at scale "+s);
            var neighboringSlot=scale(new Rect(254,282,120,120),s);var crossing=new Vector2(256,350)*s;
            Check(bridge.Contains(crossing)&&neighboringSlot.Contains(crossing)&&!right.Contains(crossing),"input bridge intercepts neighboring slot before the pointer reaches tooltip at scale "+s);
            Check(!bridge.Overlaps(item)&&!bridge.Overlaps(right),"input bridge leaves source and tooltip interior hit areas intact at scale "+s);
            Check(!bridge.Contains(new Vector2(256,410)*s),"bridge does not block unrelated cells beyond source height at scale "+s);
            var left=scale(new Rect(-162,132,284,270),s);
            var leftBridge=ItemTooltipPlacement.Bridge(item,left);
            Near(leftBridge.xMin,left.xMax,"left-side bridge follows flipped tooltip at scale "+s);
            Near(leftBridge.xMax,item.xMin,"left-side bridge reaches source edge at scale "+s);
            var above=scale(new Rect(100,410,284,120),s);
            var topBridge=ItemTooltipPlacement.Bridge(item,above);
            Near(topBridge.yMin,item.yMax,"above bridge begins at source top at scale "+s);
            Near(topBridge.yMax,above.yMin,"above bridge reaches tooltip bottom at scale "+s);
            var below=scale(new Rect(100,154,284,120),s);
            var bottomBridge=ItemTooltipPlacement.Bridge(item,below);
            Near(bottomBridge.yMin,below.yMax,"below bridge begins at tooltip top at scale "+s);
            Near(bottomBridge.yMax,item.yMin,"below bridge reaches source bottom at scale "+s);
        }
        Check(ItemTooltipPlacement.Bridge(new Rect(0,0,100,100),new Rect(50,50,100,100)).size==Vector2.zero,"overlapping fallback needs no extra input bridge");
        Check(ItemTooltipPlacement.Bridge(new Rect(0,0,100,100),new Rect(110,110,100,100)).size==Vector2.zero,"diagonal separation does not create a bridge through unrelated cells");
    }
    static void CheckTooltipPlacement()
    {
        Func<Rect,float,Rect> scale=(r,s)=>new Rect(r.x*s,r.y*s,r.width*s,r.height*s);
        foreach(float s in new[]{.5f,1f,1.5f,2f})
        {
            var safe=scale(new Rect(96,54,1728,972),s);
            foreach(var original in new[]{new Rect(1640,585,108,108),new Rect(130,282,120,120)})
            {
                var item=scale(original,s);var size=new Vector2(284,950)*s;var gap=Vector2.one*8*s;
                var tip=ItemTooltipPlacement.Calculate(safe,item,size,gap);
                Check(tip.xMin>=safe.xMin&&tip.xMax<=safe.xMax&&tip.yMin>=safe.yMin&&tip.yMax<=safe.yMax,"long tooltip stays inside safe area at scale "+s);
                Check(!tip.Overlaps(item),"long tooltip avoids hovered slot at scale "+s);
                Near(original.x>1000?item.xMin-tip.xMax:tip.xMin-item.xMax,gap.x,"tooltip chooses available side with measured gap at scale "+s);
                Check(tip==ItemTooltipPlacement.Calculate(safe,item,size,gap),"repeated placement remains stable at scale "+s);
            }
            var compact=scale(new Rect(0,0,400,400),s);var smallSize=new Vector2(284,120)*s;
            var middle=scale(new Rect(180,200,40,60),s);
            var above=ItemTooltipPlacement.Calculate(compact,middle,smallSize,Vector2.one*8*s);
            Near(above.yMin,middle.yMax+8*s,"tooltip moves above when neither horizontal side fits at scale "+s);
            var top=scale(new Rect(180,330,40,60),s);
            var below=ItemTooltipPlacement.Calculate(compact,top,smallSize,Vector2.one*8*s);
            Near(below.yMax,top.yMin-8*s,"tooltip moves below when above also cannot fit at scale "+s);
        }
        var constrained=ItemTooltipPlacement.Calculate(new Rect(0,0,400,300),new Rect(180,110,40,80),new Vector2(284,280),Vector2.one*8);
        Check(constrained.xMin>=0&&constrained.xMax<=400&&constrained.yMin>=0&&constrained.yMax<=300,"constrained-screen fallback keeps tooltip readable inside screen");
    }
    static void CheckSettingsPresets()
    {
        var config=new ConfigFile(System.IO.Path.GetFullPath("_mod_work/MenuChecks/presets.cfg"),false);config.SaveOnConfigSet=false;
        Plugin.BackpackSlots=config.Bind("Capacity","Backpack",6);
        Plugin.DeskDrawerSlots=config.Bind("Capacity","Drawer",12);
        Plugin.DeskHiddenSlots=config.Bind("Capacity","Hidden",6);
        Plugin.DefaultDeskTab=config.Bind("Desk","DefaultTab",DeskDefaultTab.工作台);
        Plugin.SharePlayerDesks=config.Bind("Multiplayer","SharedDesks",false);
        Plugin.AlwaysHud=config.Bind("UI","AlwaysHud",true);Plugin.LeftClickOptimization=config.Bind("UI","MultiTab",true);
        foreach(var entry in new[]{Plugin.AlwaysHud,Plugin.LeftClickOptimization})
        {var setting=new ModSetting(entry,"QoL UI");Check(QoLSettingsPresets.Stage(setting,true)&&(bool)setting.Pending,"QoL UI recommendation enables the moved setting");Check(QoLSettingsPresets.Stage(setting,false)&&!(bool)setting.Pending,"native preset disables the optional UI behavior");}
        var sharing=new ModSetting(Plugin.SharePlayerDesks,"玩家工作台共享");
        Check(QoLSettingsPresets.Stage(sharing,true)&&(bool)sharing.Pending,"recommended preset enables shared player desks");
        Check(QoLSettingsPresets.Stage(sharing,false)&&!(bool)sharing.Pending,"original preset keeps private player desks");
        Plugin.CraftOpacity=config.Bind("Craft","Opacity",.25f,new ConfigDescription("",new AcceptableValueRange<float>(.25f,1)));
        Plugin.CraftHighlight=config.Bind("Craft","Highlight",false);
        var wheel=config.Bind("地图","滚轮缩放步长",.4f,new ConfigDescription("",new AcceptableValueRange<float>(.1f,2),new System.Collections.Generic.KeyValuePair<string,object>("RecommendedValue",.4f)));
        Plugin.PotatoReductionSeconds=config.Bind("Interaction","Potato",10,new ConfigDescription("",new AcceptableValueRange<int>(10,60)));
        Plugin.DeskSearchRate=config.Bind("Desk","Search",1f,new ConfigDescription("",new AcceptableValueRange<float>(0,1)));
        Plugin.MovementRate=config.Bind("Player","Movement",1f,new ConfigDescription("",new AcceptableValueRange<float>(1,3)));
        var settings=new[]{new ModSetting(Plugin.BackpackSlots,"Backpack",0),new ModSetting(Plugin.DeskDrawerSlots,"Drawer",2),new ModSetting(Plugin.DeskHiddenSlots,"Hidden",1),
            new ModSetting(Plugin.DefaultDeskTab,"Default tab"),new ModSetting(Plugin.CraftOpacity,"Opacity"),
            new ModSetting(Plugin.CraftHighlight,"Highlight"),new ModSetting(wheel,"Zoom"),new ModSetting(Plugin.PotatoReductionSeconds,"Potato"),
            new ModSetting(Plugin.DeskSearchRate,"Search"),new ModSetting(Plugin.MovementRate,"Movement")};
        var original=new object[]{6,12,6,DeskDefaultTab.工作台,.25f,false,.4f,10,1f,1f};
        var recommended=new object[]{12,6,12,DeskDefaultTab.隐藏隔间,.4f,true,.4f,60,.2f,1.25f};
        for(int i=0;i<settings.Length;i++)
        {
            Check(QoLSettingsPresets.Stage(settings[i],true),"recommended preset recognizes setting "+i);
            Check(object.Equals(settings[i].Pending,recommended[i]),"recommended value matches requested setting "+i);
            Check(object.Equals(settings[i].Entry.BoxedValue,original[i])&&settings[i].IsDirty==!object.Equals(original[i],recommended[i]),"recommended preset stays pending and participates in leave confirmation "+i);
        }
        foreach(var setting in settings){setting.Entry.BoxedValue=setting.ValueToApply();setting.Reload();}
        for(int i=0;i<settings.Length;i++)
        {
            Check(QoLSettingsPresets.Stage(settings[i],false)&&object.Equals(settings[i].Pending,original[i]),"original preset restores native setting "+i);
            Check(object.Equals(settings[i].Entry.BoxedValue,recommended[i]),"original preset does not apply or truncate items before confirmation "+i);
        }
        Check(settings[6].Display=="0.4"&&(float)settings[6].Pending==.4f,"original preset preserves the default wheel convenience improvement");
        Near(MapZoomMath.Apply(3,1,8,1,(float)settings[6].Pending),3.4f,"original preset still uses fixed wheel increments");
        Check(CapacityPolicy.RequiresShrinkConfirmation(12,6,12,(int)settings[0].Pending,(int)settings[1].Pending,(int)settings[2].Pending),"applying original preset after recommended capacity requires existing shrink confirmation");
        CapacityPolicy.DeskMaximum=18;
        var small=new ModSetting(Plugin.DeskDrawerSlots,"Smaller panel",2);QoLSettingsPresets.Stage(small,true);
        Check((int)small.Pending==6,"recommended desk capacity remains six on a smaller panel");
        CapacityPolicy.DeskMaximum=24;
        var other=new ModSetting(config.Bind("Other","Unrelated",7),"Another mod");other.SetNumber(9);
        Check(!QoLSettingsPresets.Stage(other,true)&&(int)other.Pending==9,"recommended preset leaves unspecified third-party settings intact");
    }
    static void CheckInteractionTimings()
    {
        var config=new ConfigFile(System.IO.Path.GetFullPath("_mod_work/MenuChecks/timing.cfg"),false);
        config.SaveOnConfigSet=false;
        var potato=config.Bind("Interaction","Potato",InteractionTimingPolicy.PotatoMinimum,
            new ConfigDescription("seconds",new AcceptableValueRange<int>(10,60)));
        var p=new ModSetting(potato,"削土豆时间减少"){Step=InteractionTimingPolicy.PotatoStep};
        Check((int)p.Pending==10&&p.Min==10&&p.Max==60,"potato default and limits use native ten through sixty seconds");
        for(int i=2;i<=6;i++){p.Move(1);Check((int)p.Pending==i*10,"potato step is ten seconds "+i);}
        p.Move(1);Check((int)p.Pending==60&&potato.Value==10,"potato maximum clamps without applying pending changes");
        potato.Value=(int)p.ValueToApply();p.Reload();
        Check(InteractionTimingPolicy.PotatoSeconds(potato.Value)==60&&!p.IsDirty,"applying potato amount immediately changes the next success");
        p.Defaults();Check((int)p.Pending==10&&potato.Value==60,"potato defaults remain pending until applied");
        foreach(int value in new[]{int.MinValue,-1,0,9,10,14,15,25,59,60,999,int.MaxValue})
        {
            int normalized=InteractionTimingPolicy.PotatoSeconds(value);
            Check(normalized>=10&&normalized<=60&&normalized%10==0,"manual potato setting obeys bounds and ten-second steps "+value);
        }
        var desk=config.Bind("Interaction","DeskRate",1f,
            new ConfigDescription("native duration multiplier",new AcceptableValueRange<float>(0,1)));
        var d=new ModSetting(desk,"工作台搜索速率"){Step=InteractionTimingPolicy.DeskStep};
        Check((float)d.Pending==1&&d.Min==0&&d.Max==1,"desk multiplier defaults and is bounded to native one");
        for(int i=9;i>=0;i--){d.Move(-1);Near((float)d.Pending,i*.1f,"desk multiplier changes in tenths "+i);}
        d.Move(-1);Near((float)d.Pending,0,"desk minimum is immediate search");
        Check(desk.Value==1,"changing desk multiplier waits for apply");
        desk.Value=(float)d.ValueToApply();d.Reload();
        Near(InteractionTimingPolicy.DeskSeconds(3,true,desk.Value),0,"applied zero skips all search waiting");
        foreach(float native in new[]{.5f,3f,5f})
        foreach(float rate in new[]{0f,.1f,.5f,1f})
            Near(InteractionTimingPolicy.DeskSeconds(native,true,rate),native*rate,"each desk native duration is scaled independently "+native+" / "+rate);
        Near(InteractionTimingPolicy.DeskSeconds(.5f,false,0),0,"ownerless desks and cutlery accept instant search");
        Near(InteractionTimingPolicy.DeskSeconds(0,true,.5f),0,"an instant native interaction remains instant");
        Near(InteractionTimingPolicy.NormalizeDeskRate(float.NaN),1,"invalid manual float falls back to native setting");
        Near(InteractionTimingPolicy.NormalizeDeskRate(float.PositiveInfinity),1,"infinite search value cannot exceed native maximum");
        Near(InteractionTimingPolicy.NormalizeDeskRate(float.NegativeInfinity),0,"negative search value cannot create a negative duration");
        Near(InteractionTimingPolicy.NormalizeDeskRate(.35f),.35f,"manual fractional multipliers remain proportional");
        d.Defaults();Near((float)d.Pending,1,"desk defaults restore native timing in pending editor");
        var movement=config.Bind("Player","Movement",1f,
            new ConfigDescription("final speed multiplier",new AcceptableValueRange<float>(1,3)));
        var m=new ModSetting(movement,"移动速率"){Step=InteractionTimingPolicy.MovementStep};
        Check((float)m.Pending==1&&m.Min==1&&m.Max==3,"movement defaults to native speed and supports one through three");
        for(int i=1;i<=8;i++){m.Move(1);Near((float)m.Pending,1+i*.25f,"movement increases in quarter-speed steps "+i);}
        m.Move(1);Near((float)m.Pending,3,"movement multiplier clamps to three");
        Check(movement.Value==1,"movement edits stay pending before apply");
        movement.Value=(float)m.ValueToApply();m.Reload();
        Near(InteractionTimingPolicy.MovementSpeed(5+1,movement.Value),18,"movement scales final speed including a prior additive stat bonus");
        Near(InteractionTimingPolicy.MovementSpeed(.4f*(5+1),2),4.8f,"walking fraction and previous bonuses are both scaled");
        Near(InteractionTimingPolicy.MovementSpeed(8,1.25f),10,"dash uses its original selected speed before multiplier");
        Near(InteractionTimingPolicy.MovementSpeed(0,3),0,"standing remains stationary at maximum multiplier");
        Near(InteractionTimingPolicy.MovementSpeed(5,1),5,"default leaves native speed unchanged");
        Near(InteractionTimingPolicy.MovementSpeed(5,float.NaN),5,"invalid manual movement value falls back to native speed");
        Near(InteractionTimingPolicy.NormalizeMovementRate(-1),1,"manual movement value cannot fall below minimum");
        Near(InteractionTimingPolicy.NormalizeMovementRate(4),3,"manual movement value cannot exceed maximum");
        m.Defaults();Near((float)m.Pending,1,"movement defaults restore native speed in pending editor");
    }
    static void CheckDeskSearch()
    {
        var desks=new System.Collections.Generic.List<DeskSearchCandidate>();
        Check(DeskSearchPolicy.Choose(desks,10,0)==0,"no desks produces no target");
        desks.Add(new DeskSearchCandidate{Key=1,OwnerKey=10,HasOwner=true,HasItem=true,DistanceSquared=0});
        Check(DeskSearchPolicy.Choose(desks,10,0)==0,"player-owned desk is excluded even when it contains the requested item");
        Check(DeskSearchPolicy.Choose(desks,10,1)==0,"a previously targeted desk cannot bypass own-desk exclusion");
        desks.Add(new DeskSearchCandidate{Key=2,HasOwner=false,HasItem=true,Priority=1,DistanceSquared=1});
        Check(DeskSearchPolicy.Choose(desks,10,0)==2,"unowned storage participates in secondary desk search");
        desks.Add(new DeskSearchCandidate{Key=3,OwnerKey=20,HasOwner=true,HasItem=false,DistanceSquared=2});
        Check(DeskSearchPolicy.Choose(desks,10,0)==2,"empty NPC storage falls back to matching public storage");
        desks.Add(new DeskSearchCandidate{Key=4,OwnerKey=30,HasOwner=true,HasItem=true,DistanceSquared=20});
        desks.Add(new DeskSearchCandidate{Key=5,OwnerKey=40,HasOwner=true,HasItem=true,DistanceSquared=10});
        Check(DeskSearchPolicy.Choose(desks,10,0)==5,"initial tracking chooses one nearest foreign desk containing the item");
        Check(DeskSearchPolicy.Choose(desks,10,4)==4,"existing valid target remains stable when another matching desk is nearer");
        var emptied=desks[3];emptied.HasItem=false;desks[3]=emptied;
        Check(DeskSearchPolicy.Choose(desks,10,4)==5,"removing the last requested item retargets another matching desk");
        Check(DeskSearchPolicy.Choose(desks,10,99)==5,"a destroyed or unregistered previous desk is replaced");
        emptied=desks[4];emptied.HasItem=false;desks[4]=emptied;
        Check(DeskSearchPolicy.Choose(desks,10,5)==2,"empty NPC storage retargets matching public storage");
        var refilled=desks[2];refilled.HasItem=true;desks[2]=refilled;
        Check(DeskSearchPolicy.Choose(desks,10,0)==3,"later desk restocking makes a missing item trackable");
        desks.Add(new DeskSearchCandidate{Key=6,OwnerKey=50,HasOwner=true,HasItem=true,DistanceSquared=2});
        Check(DeskSearchPolicy.Choose(desks,10,0)==3,"equal-distance candidates use a stable identity tie break");
        Check(desks.Count==6&&desks[0].HasItem,"target selection leaves storage snapshots unchanged");
    }
}
