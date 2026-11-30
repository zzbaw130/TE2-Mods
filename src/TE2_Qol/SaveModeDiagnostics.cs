using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using HarmonyLib;

namespace TE2_Qol
{
    // Observe the native entry points without setting modes or handling input.
    internal static class SaveModeDiagnostics
    {
        private static readonly FieldInfo Current=AccessTools.Field(typeof(SaveManager),"m_CurrentSaveMode"),
            Preferred=AccessTools.Field(typeof(SaveManager),"m_UserSelectedSaveMode"),
            Loaded=AccessTools.Field(typeof(SaveManager),"m_bSaveModeLoaded");
        [ThreadStatic] private static int _cycling;
        internal sealed class Snapshot
        {
            internal string Before,Source,Context;
            internal bool Loaded;
        }
        internal static void Install(Harmony harmony)
        {
            try
            {
                var hooks=harmony.CreateClassProcessor(typeof(SaveModeDiagnostics),true).Patch();
                if(hooks==null||hooks.Count!=4)throw new InvalidOperationException("Expected four save mode hooks");
                Plugin.Log.LogInfo("[save-mode] diagnostics enabled: 4 native targets");
            }
            catch(Exception e){Warn(e);}
        }
        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> Targets()
        {
            yield return AccessTools.Method(typeof(SaveManager),"CycleSaveMode");
            yield return AccessTools.PropertySetter(typeof(SaveManager),"CurrentSaveMode");
            yield return AccessTools.Method(typeof(SaveManager),"LoadSaveManagerData");
            yield return AccessTools.Method(typeof(SaveManager),"ResetUIMode");
        }
        [HarmonyPrefix]
        private static void Before(SaveManager __instance,MethodBase __originalMethod,out Snapshot __state)
        {
            __state=null;bool cycle=__originalMethod.Name=="CycleSaveMode";
            if(cycle)_cycling++;
            if(!cycle&&_cycling>0)return; // The outer cycle records the whole transition.
            try
            {
                if(__originalMethod.Name=="LoadSaveManagerData"&&(bool)Loaded.GetValue(__instance))return;
                __state=new Snapshot{Before=Modes(__instance),Loaded=(bool)Loaded.GetValue(__instance)};
                try{__state.Source=Source();}catch(Exception e){__state.Source="unavailable:"+e.GetType().Name;}
                try{__state.Context=Context();}catch(Exception e){__state.Context="context-unavailable:"+e.GetType().Name;}
            }
            catch(Exception e){Warn(e);}
        }
        [HarmonyFinalizer]
        private static void After(SaveManager __instance,MethodBase __originalMethod,Snapshot __state,Exception __exception)
        {
            bool cycle=__originalMethod.Name=="CycleSaveMode";
            if(cycle&&_cycling>0)_cycling--;
            if(__state==null)return;
            try
            {
                string after=Modes(__instance);
                bool firstLoad=__originalMethod.Name=="LoadSaveManagerData"&&!__state.Loaded&&(bool)Loaded.GetValue(__instance);
                if(!cycle&&!firstLoad&&__state.Before==after&&__exception==null)return;
                string line=DateTime.Now.ToString("o",CultureInfo.InvariantCulture)+" [save-mode] entry="+__originalMethod.Name
                    +" before={"+__state.Before+"} after={"+after+"} "+__state.Context
                    +" source="+__state.Source+(__exception!=null?" exception="+__exception.GetType().FullName:string.Empty);
                Plugin.Log.LogInfo(line);
                // LogOutput.log is replaced on restart; preserve this small event
                // history separately so the next launch cannot erase the cause.
                string directory=Path.Combine(Paths.BepInExRootPath,"TE2_ModMenu");
                Directory.CreateDirectory(directory);
                File.AppendAllText(Path.Combine(directory,"save-mode.log"),line+Environment.NewLine,Encoding.UTF8);
            }
            catch(Exception e){Warn(e);}
        }
        private static string Modes(SaveManager manager)
        {return "effective="+manager.CurrentSaveMode+", runtime="+Current.GetValue(manager)+", preference="+Preferred.GetValue(manager);}
        private static string Source()
        {
            var result=new List<string>();var frames=new StackTrace(2,false).GetFrames();
            if(frames!=null)foreach(var frame in frames)
            {
                var method=frame.GetMethod();if(method==null)continue;
                string type=method.DeclaringType!=null?method.DeclaringType.FullName:string.Empty;
                if(type==typeof(SaveModeDiagnostics).FullName||type.StartsWith("HarmonyLib.")||type.StartsWith("MonoMod."))continue;
                result.Add(type+"."+method.Name);if(result.Count==12)break;
            }
            return result.Count>0?string.Join(" <- ",result.ToArray()):"unavailable";
        }
        private static string PathOf(UnityEngine.Transform node)
        {string name=node.name;for(var parent=node.parent;parent!=null;parent=parent.parent)name=parent.name+"/"+name;return name;}
        private static string Context()
        {
            var text=new StringBuilder();var start=GlobalStart.GetInstance();
            text.Append("game=").Append(start!=null?start.GetMode().ToString():"unavailable")
                .Append(" network=").Append(T17NetManager.OfflineMode?"offline":"online")
                .Append(" master=").Append(PhotonNetwork.isMasterClient);
            var systems=T17EventSystemsManager.Instance;
            if(systems!=null)foreach(var gamer in Gamer.GetLocalGamers())
            {
                if(gamer==null)continue;var events=systems.GetEventSystemForGamer(gamer);if(events==null)continue;
                var selected=events.currentSelectedGameObject;var hover=events.GetCurrentPointerOverGameobject();
                text.Append(" ui={selected=").Append(selected!=null?PathOf(selected.transform):"none")
                    .Append(", hover=").Append(hover!=null?PathOf(hover.transform):"none").Append("}");
            }
            return text.ToString();
        }
        private static void Warn(Exception e)
        {if(Plugin.Log!=null)Plugin.Log.LogWarning("[save-mode] diagnostic failed: "+e.GetType().Name+": "+e.Message);}
    }
}
