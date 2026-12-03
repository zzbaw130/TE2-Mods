using System;
using HarmonyLib;
using TE2_ModMenu;
using UnityEngine;
namespace TE2_Qol
{
    // Once installed, a clock domain cannot change while objects still hold its deadlines.
    // Keep only these transport/scheduler hooks until the level and pending RPCs are gone.
    internal static class NetworkClockLifetime
    {
        private static Harmony _harmony;
        private static bool _enabled;
        internal static bool CanRelease(bool enabled,bool online,bool serializerAlive,int questions)
        {return !enabled&&!online&&!serializerAlive&&questions==0;}
        internal static float InitialOffset(float nativeNow,float unscaledNow){return nativeNow-unscaledNow;}
        internal static void Acquire()
        {
            _enabled=true;if(_harmony!=null)return;
            PausedNetwork.SetClockOffset(InitialOffset(Time.time,Time.unscaledTime));
            _harmony=new Harmony(Plugin.Id+".network-clocks");
            foreach(var type in new[]{typeof(NetworkClockPatches),typeof(PausedNetworkPatches)})
            {
                var hooks=_harmony.CreateClassProcessor(type,true).Patch();
                if(hooks==null||hooks.Count==0)throw new InvalidOperationException("Missing network clock hooks: "+type.Name);
            }
        }
        internal static void Release(){_enabled=false;Tick();}
        internal static void Tick()
        {
            if(_harmony==null||_enabled)return;
            if(CanRelease(false,NetworkApi.Online,CharacterSerializer.GetInstance()!=null,T17NetView.QuestionNetViews.Count))Shutdown();
        }
        internal static void Shutdown(){_enabled=false;if(_harmony!=null){_harmony.UnpatchSelf();_harmony=null;}}
    }
}
