using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
namespace TE2_Qol
{
    // Network deadlines and snapshot transport must advance while world time is frozen.
    internal static class PausedNetwork
    {
        private static float _clockOffset;
        internal static void SetClockOffset(float offset){_clockOffset=offset;}
        internal static float Clock(){return Time.unscaledTime+_clockOffset;}
        internal static void Tick()
        {
            if(!GamePause.Active||PhotonNetwork.offlineMode||PhotonNetwork.room==null)return;
            var serializer=CharacterSerializer.GetInstance();
            if(serializer!=null)serializer.ControlledLateUpdate();
        }
    }
    [HarmonyPatch]
    internal static class NetworkClockPatches
    {
        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> Targets()
        {
            yield return AccessTools.Method(typeof(T17NetManager),"Update");
            yield return AccessTools.Method(typeof(T17NetView.RPCWrapper),"ResetTime");
        }
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Clock(IEnumerable<CodeInstruction> instructions)
        {
            var native=AccessTools.PropertyGetter(typeof(Time),"time");var clock=AccessTools.Method(typeof(PausedNetwork),"Clock");int count=0;
            foreach(var code in instructions){if(Equals(code.operand,native)){code.opcode=OpCodes.Call;code.operand=clock;count++;}yield return code;}
            if(count!=1)throw new InvalidOperationException("Native network time reader changed: "+count);
        }
    }
    internal static class PausedNetworkPatches
    {
        [HarmonyTranspiler,HarmonyPatch(typeof(CharacterSerializer),"ControlledLateUpdate")]
        private static IEnumerable<CodeInstruction> SerializationClock(IEnumerable<CodeInstruction> instructions)
        {
            var native=AccessTools.Field(typeof(UpdateManager),"time");var clock=AccessTools.Method(typeof(PausedNetwork),"Clock");int count=0;
            foreach(var code in instructions){if(code.opcode==OpCodes.Ldsfld&&Equals(code.operand,native)){code.opcode=OpCodes.Call;code.operand=clock;count++;}yield return code;}
            if(count!=2)throw new InvalidOperationException("Native serialization schedule changed: "+count);
        }
        [HarmonyPostfix,HarmonyPatch(typeof(NetLoadManagerSync),"RPC_RequestLoadStates")]
        private static void Requested(int playerID)
        {if(GamePause.Active)Plugin.Log.LogInfo("[pause net] native load snapshot sent while paused; player="+playerID);}
    }
}
