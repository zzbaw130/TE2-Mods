using TE2_Qol;

internal static class MapPromptChecks
{
    internal static void Run()
    {
        int count=0;
        void Check(bool value,string name){if(!value)throw new Exception(name);count++;}
        foreach(bool chinese in new[]{false,true}){
            string Translate(string key)=>MapTextPolicy.Resolve(key,k=>(chinese?"中文:":"English:")+k,k=>"Native:"+k,chinese);
            string keyboard=MapTextPolicy.Rewrite("Text.Menu.Legend08_PC","old keyboard",Translate);
            string controller=MapTextPolicy.Rewrite("Text.Menu.Legend08","old controller",Translate);
            Check(keyboard==controller,"both device branches use one localized footer");
            foreach(string tag in new[]{"UI_Cancel","ZoomIn","UpAFloor","mod:com.trisoil.esc2tweaks/ToggleNpcNames","mod:com.trisoil.esc2tweaks/ToggleLandmarks","mod:com.trisoil.esc2tweaks/ToggleFocusedNpcName","Tag"})
                Check(controller.Contains("[IN="+tag+"]"),"footer resolves live native/custom binding "+tag);
            Check(MapTextPolicy.Rewrite("Text.Map.KeyTitle","old",Translate)==MapTextPolicy.Rewrite("Text.Map.KeyTitle_PC","old",Translate),"legend title translation covers controller and keyboard");
        }
        Check(MapTextPolicy.Rewrite("Unrelated","original",s=>s)=="original","unrelated native text stays unchanged");
        MapControllerChecks.Run(Check);
        MapLegendHookChecks.Run(Check);
        Console.WriteLine("PASS "+count+" shared map prompt checks");
    }
}
