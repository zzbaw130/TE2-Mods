using BepInEx.Configuration;
using Mono.Cecil;
using Rewired;
using TE2_ModMenu;
using UnityEngine;
using UnityEngine.UI;

internal static class BindingViewChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var text=new GameObject("native value spanning whole row").AddComponent<T17Text>();var glyph=new Sprite{rect=new Rect(32,32)};
        var parts=new List<ControllerBindingValue.Part>{new(){Text="A",Glyph=glyph}};
        ControllerBindingValue.Show(text,parts);var images=text.gameObject.GetComponentsInChildren<Image>();var image=images.Single();
        check(text.text=="","native glyph replaces the right-side key name rather than drawing it twice");
        check(image.rectTransform.anchorMin.x==1&&image.rectTransform.anchorMax.x==1&&image.rectTransform.pivot.x==1,"glyph uses the right edge of the native full-width value region");
        check(image.rectTransform.anchoredPosition.x==0&&image.rectTransform.anchoredPosition.y==0,"single glyph aligns to the right-side value position");
        check(image.sprite==glyph&&!image.raycastTarget&&image.preserveAspect,"native glyph preserves aspect and does not intercept row input");
        parts.Add(new(){Text="B",Glyph=glyph});ControllerBindingValue.Show(text,parts);images=text.gameObject.GetComponentsInChildren<Image>();
        check(images.Length==2&&images.All(i=>i.gameObject.activeInHierarchy)&&images[0].rectTransform.anchoredPosition.x!=images[1].rectTransform.anchoredPosition.x,"grouped alternative glyphs occupy separate positions");
        check(text.text=="","multiple native glyphs do not leave ABXY explanation text behind");
        ControllerBindingValue.Show(text,new[]{new ControllerBindingValue.Part{Text="Unknown axis +"}});
        check(text.text=="Unknown axis +"&&images.All(i=>!i.gameObject.activeInHierarchy),"unknown hardware falls back to names and clears old glyphs");
        ControllerBindingValue.Show(text,new[]{new ControllerBindingValue.Part{Text="未绑定"}});
        check(text.text=="未绑定"&&images.All(i=>!i.gameObject.activeInHierarchy),"unbinding removes all previous glyphs");
        ControllerBindingValue.Show(text,new[]{new ControllerBindingValue.Part{Text="A",Glyph=glyph},new ControllerBindingValue.Part{Text="Unknown axis"}});
        check(text.text=="Unknown axis"&&images[0].rectTransform.anchoredPosition.x< -text.preferredWidth,"mixed known and unknown inputs do not overlap their fallback text");

        var menu=new OptionsControlsMenu();var gameRows=Buttons(4);BindingListNavigation.Rebuild(menu,gameRows,0);
        check(menu.CachedEventSystem.currentSelectedGameObject==gameRows[0].gameObject,"initial controller view selects a current live row");
        foreach(var row in gameRows)row.gameObject.SetActive(false);
        var mapRows=Buttons(6);int calls=menu.CachedEventSystem.SelectionCalls;BindingListNavigation.Rebuild(menu,mapRows,0);
        check(menu.CachedEventSystem.SelectionCalls==calls+2&&menu.CachedEventSystem.currentSelectedGameObject==mapRows[0].gameObject,"game-to-map page rebuild clears old selection and selects a new row");
        check(menu.m_TopSelectable==mapRows[0]&&menu.m_DesktopPanelScrollView.LastScrollTarget==mapRows[0].gameObject&&menu.m_DesktopPanelScrollView.SelectAfterScroll,"menu entry point and deferred native scrolling reference the rebuilt page");
        check(mapRows[0].navigation.selectOnDown==mapRows[1]&&mapRows[1].navigation.selectOnUp==mapRows[0],"up/down navigation follows new page rows");
        check(mapRows[0].navigation.selectOnUp==menu.m_DesktopPanelScrollView.m_TopSelectable&&mapRows[5].navigation.selectOnDown==menu.m_DesktopPanelScrollView.m_BottomSelectable,"native control-selector and footer exits remain reachable");
        var miniRows=Buttons(3);BindingListNavigation.Rebuild(menu,miniRows,1);
        check(menu.CachedEventSystem.currentSelectedGameObject==miniRows[1].gameObject,"previous-page header keeps its focus when changing categories");
        BindingListNavigation.Rebuild(menu,miniRows,9);check(menu.CachedEventSystem.currentSelectedGameObject==miniRows[2].gameObject,"shorter replacement page clamps the selected row safely");

        var player=new Rewired.Player{id=50,name="ViewChecks"};var pad=new Joystick{id=50,hardwareIdentifier="view-pad",hardwareTypeGuid=Guid.NewGuid()};
        ReInput.mapping.Actions.AddRange(new[]{new InputAction{id=200,name="UI_Submit"},new InputAction{id=201,name="UI_PutIntoHidden"}});
        var map=new JoystickMap{categoryId=0,layoutId=0,controllerId=pad.id};
        foreach(var pair in new[]{(7,0),(8,0),(9,0),(10,1),(11,1),(4,2),(5,2),(12,3),(200,0),(201,1),(7,3)})map.Elements.Add(new ActionElementMap{actionId=pair.Item1,elementIdentifierId=pair.Item2,elementType=ControllerElementType.Button,axisRange=AxisRange.Positive});
        var rows=ControllerBindingRows.Build<ControllerBindingRow>(player,pad,"游戏",new[]{map});
        var primary=rows.Single(r=>r.Action=="PrimaryInteraction");var secondary=rows.Single(r=>r.Action=="Use");
        check(primary.Visible&&primary.Targets.Count==4,"primary interaction, pickup, open and alternate input collapse into one row");
        check(secondary.Visible&&secondary.Targets.Count==2,"use and secondary interaction share the same simplified row");
        check(rows.Where(r=>r.Visible).Select(r=>r.Action).Order().SequenceEqual(new[]{"PrimaryInteraction","UI_Close","Use"}.Order()),"controller list exposes the compact action set rather than raw UI-submit/hidden/cancel/tertiary rows");
        var chosen=new ControllerBinding{Type=ControllerElementType.Button,Element=4,Range=AxisRange.Positive}.Serialize();var assignments=ControllerBindingRows.Assign(primary,chosen);
        check(assignments.Values.Count(v=>v==chosen)==3&&assignments.Values.Count(v=>v==ControllerBinding.Empty().Serialize())==1,"one group edit updates its three native action aliases and clears the duplicate slot");
        check(ControllerBindingRows.Values(primary,t=>ControllerBindingStore.Read(assignments[t.Id],t.Original,t.Factory)).Count==1,"group display deduplicates aliases and omits cleared alternate slots");
        var cleared=ControllerBindingRows.Assign(primary,ControllerBinding.Empty().Serialize());
        check(ControllerBindingRows.Values(primary,t=>ControllerBindingStore.Read(cleared[t.Id],t.Original,t.Factory)).Count==0,"fully cleared group has no stale native values to render");
        check(ControllerBindingRows.Assign(primary,"native").Values.All(v=>v=="native"),"restoring a group preserves each target's own native default");
        check(rows.Where(r=>r.Visible).Select(r=>r.Action).SequenceEqual(new[]{"PrimaryInteraction","Use","UI_Close"}),"compact controller rows use the keyboard action order");
        var maps=ControllerBindingRows.Build<ControllerBindingRow>(player,pad,"地图",new[]{map});check(!maps.Any(r=>r.Visible),"game-only aliases are not listed on the map page");

        using var assembly=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src/TE2_ModMenu/bin/Release/TE2_ModMenu.dll"));
        bool Calls(string type,string method,string called)=>assembly.MainModule.Types.Single(t=>t.Name==type).Methods.Single(m=>m.Name==method).Body.Instructions.Any(i=>i.Operand is MethodReference r&&r.Name==called);
        check(Calls("BindingEditor","Populate","Rebuild"),"actual page repopulation restores navigation on every category change");
        check(Calls("ControllerBindingEditor","Build","Build"),"actual controller editor uses the exercised compact row builder");
        check(Calls("ControllerBindingEditor","Display","Show"),"actual controller editor uses the exercised right-side glyph renderer");
    }
    private static List<T17Button> Buttons(int count)=>Enumerable.Range(0,count).Select(i=>new GameObject("row "+i).AddComponent<T17Button>()).ToList();
}
