using TE2_Qol;
using UnityEngine;
using Mono.Cecil;

static partial class Program
{
    static void MapFooter()
    {
        Check(MapLegendLayout.Relevant("Text.Menu.Legend08")&&MapLegendLayout.Relevant("Text.Menu.Legend08_PC"),"both map input-device footers are fitted");
        Check(!MapLegendLayout.Relevant("Text.Menu.KeyTitle")&&!MapLegendLayout.Relevant(null),"other labels retain native typography");
        Vector2 Measure(int size)=>new Vector2(size*60,size*1.2f);
        int font=30;void ApplyFont(int size){font=size;}
        Check(MapLegendLayout.Fit(30,new Vector2(1920,60),ApplyFont,Measure)==30,"a fitting footer retains its native font");
        Check(MapLegendLayout.Fit(30,new Vector2(1280,60),ApplyFont,Measure)==21,"overflow chooses the largest fitting font");
        Check(MapLegendLayout.Fit(30,new Vector2(1920,24),ApplyFont,Measure)==20,"footer also respects available height");
        Check(MapLegendLayout.Fit(30,new Vector2(1920,60),ApplyFont,Measure)==30,"returning to a wider viewport restores the base font");
        Check(MapLegendLayout.Fit(30,new Vector2(1280,60),ApplyFont,s=>new Vector2(s*90,s))==14,"longer translations or key names receive a smaller font");
        // Unity's bitmap generator ignores the requested settings.fontSize;
        // Text.pixelsPerUnit instead reads the component's current font size.
        Vector2 BitmapMeasure(int ignored){float pixelsPerUnit=64f/font;return new Vector2(3840,76.8f)/pixelsPerUnit;}
        Check(MapLegendLayout.Fit(30,new Vector2(1280,60),ApplyFont,BitmapMeasure)==21&&font==21,"bitmap-font measurement applies component size before reading pixelsPerUnit");
        Check(MapLegendLayout.Fit(30,new Vector2(1920,60),ApplyFont,BitmapMeasure)==30&&font==30,"bitmap footer restores the original size when the viewport widens");
        Check(MapLegendLayout.Fit(30,new Vector2(900,60),ApplyFont,BitmapMeasure)==15,"long keyboard hints fit even when the generator ignores font-size overrides");
        const string markup="<color=#fff>名称</color> <quad input name=LB size=40 width=1.4 /> 图例 <quad input name=RB size=32 width=1 />";
        string scaled=MapLegendLayout.ScaleMarkup(markup,32,24);
        Check(scaled==markup.Replace("size=40","size=30").Replace("size=32","size=24"),"inline icons shrink with the font while preserving names, aspect ratios and rich text");
        Check(MapLegendLayout.ScaleSize(40,32,24)==30&&MapLegendLayout.ScaleSize(1,32,1)==1,"image metadata uses the same scale and stays positive");
        Check(MapLegendLayout.ScaleMarkup(markup,32,32)==markup,"native-size glyph markup stays intact");
        Check(MapLegendLayout.ScaleMarkup("[R] 未绑定",32,16)=="[R] 未绑定"&&MapLegendLayout.ScaleMarkup(null,32,16)==null,"fallback keyboard names and unbound text are preserved");
        Check(MapLegendLayout.ScaleMarkup(markup,32,24)==scaled,"repeated fit from native markup does not compound icon shrinkage");
        using var assembly=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/bin/Release/TE2_Qol.dll"));
        TypeDefinition Type(string name)=>assembly.MainModule.Types.Single(t=>t.Name==name);
        MethodDefinition Method(string type,string method)=>Type(type).Methods.Single(m=>m.Name==method);
        bool Calls(string type,string method,string called)=>Method(type,method).Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name==called);
        var measurements=Type("MapLegendFit").NestedTypes.SelectMany(t=>t.Methods).Where(m=>m.HasBody).SelectMany(m=>m.Body.Instructions).Select(i=>i.Operand).OfType<MethodReference>().Select(m=>m.Name).ToList();
        Check(measurements.Contains("GetPreferredWidth")&&measurements.Contains("GetPreferredHeight"),"measurement uses actual font metrics");
        Check(measurements.Contains("set_fontSize")&&measurements.Contains("GetGenerationSettings")&&measurements.Contains("get_pixelsPerUnit"),"fit applies real text size and reads Unity generation settings and pixel scale");
        Check(Method("MapLegendFit",".cctor").Body.Instructions.Any(i=>Equals(i.Operand,"m_MarkedUpString")),"fit reads resolved native markup, including current key names and glyphs");
        Check(Calls("MapLegendFit","BeforeParse","RestoreGlyphs")&&Calls("MapLegendFit","Parsed","ScaleSize"),"native refresh starts from full glyph sizes and updates image sizes with quad markup");
        Check(Calls("MapLegendFit","LateUpdate","Parsed")&&Method("MapLegendFit","OnRectTransformDimensionsChange").Body.Instructions.Any(i=>i.OpCode==Mono.Cecil.Cil.OpCodes.Stfld&&i.Operand is FieldReference f&&f.Name=="_dirty"),"screen and footer changes can trigger fitting");
        Check(Calls("MapLegendFit","LateUpdate","BeforeParse"),"resize measurement resets the native font and glyph baseline before fitting again");
        Check(Calls("MapLegendFit","OnDisable","Restore")&&Calls("MapLegendFit","OnDestroy","Restore")&&Calls("MapLegendFit","Restore","RestoreGlyphs"),"disable and cleanup restore native typography and image sizes");
        Check(Calls("MapLegendPatches","Before","Relevant")&&Calls("MapLegendPatches","After","Relevant"),"both hook stages remain scoped to map legends");
        Check(Calls("MapLegendPatches","Before","Restore")&&Calls("MapLegendFit","LateUpdate","Relevant"),"a shared footer releases map fitting before another menu parses its own legend");
        Console.WriteLine(count+" focused map footer checks passed (layout/IL; no Unity runtime).");
    }
}
