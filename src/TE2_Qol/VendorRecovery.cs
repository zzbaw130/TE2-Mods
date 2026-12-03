using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using SaveHelpers;
using UnityEngine;

namespace TE2_Qol
{
    // Repairs native assignments through native functions/RPCs. No custom save or wire data.
    internal static class VendorRecovery
    {
        private sealed class Pending
        {
            internal Vendor Vendor;
            internal int CharacterId,Duration;
            internal ulong? Snapshot;
            internal PhotonMessageInfo Info;
            internal float Since;
        }
        private static readonly FieldInfo Slots=AccessTools.Field(typeof(VendorManager),"m_Vendors"),
            Blocked=AccessTools.Field(typeof(Vendor),"m_BlockUnassign"),
            Assignment=AccessTools.Field(typeof(Vendor),"m_PendingAssignment"),
            Refresh=AccessTools.Field(typeof(Vendor),"m_PendingItemRefresh"),
            Timer=AccessTools.Field(typeof(Vendor),"m_ExpireTimer");
        private static readonly MethodInfo Assign=AccessTools.Method(typeof(VendorManager),"AssignRandomCharacter"),
            ReceiveAssignment=AccessTools.Method(typeof(Vendor),"RPC_AssignCharacter");
        private static readonly Dictionary<Vendor,Pending> Waiting=new Dictionary<Vendor,Pending>();
        private static readonly Dictionary<Vendor,float> Attempts=new Dictionary<Vendor,float>();
        private static VendorManager _manager;
        private static float _nextPending,_readySince=-1f;
        private static bool _dirty=true;
        private static RoutineManager _clock;
        private static RoutineManager.CallbackInGameTimer _fallback;

        internal static void Reset()
        {StopFallback();Waiting.Clear();Attempts.Clear();_manager=null;_nextPending=0f;_readySince=-1f;_dirty=true;}
        internal static void RequestCheck(){_dirty=true;}
        internal static void Requested(Vendor vendor){Attempts[vendor]=Time.realtimeSinceStartup;}
        private static void StopFallback()
        {
            if(_fallback!=null&&_clock!=null)_clock.RemoveCallbackTimer(_fallback);
            _fallback=null;_clock=null;
        }
        private static void ScheduleFallback(bool missing)
        {
            if(!missing){StopFallback();return;}
            if(_fallback!=null)return;
            _clock=RoutineManager.GetInstance();if(_clock==null)return;
            _fallback=_clock.CreateCallbackTimer(0,0,5,delegate{_fallback=null;_clock=null;RequestCheck();},false);
        }
        private static void Observe(VendorManager manager)
        {
            if(_manager==manager)return;
            Reset();_manager=manager;
        }
        internal static bool DelaySnapshot(Vendor vendor,ulong data)
        {
            var bits=new BitField(data);int vendorId=(int)bits.GetUInt(12),characterId=(int)bits.GetUInt(12);
            // Keep native validation of mismatched vendor IDs.
            var view=vendor.GetComponent<T17NetView>();if(view==null||view.viewID!=vendorId)return false;
            Cancel(vendor);
            if(T17NetView.Find<Character>(characterId)!=null)return false;
            Queue(new Pending{Vendor=vendor,CharacterId=characterId,Snapshot=data});return true;
        }
        internal static bool DelayAssignment(Vendor vendor,int characterId,int duration,PhotonMessageInfo info)
        {
            Cancel(vendor);
            if(T17NetView.Find<Character>(characterId)!=null)return false;
            Queue(new Pending{Vendor=vendor,CharacterId=characterId,Duration=duration,Info=info});return true;
        }
        private static void Queue(Pending pending)
        {
            Observe(VendorManager.GetInstance());pending.Since=Time.realtimeSinceStartup;
            Waiting[pending.Vendor]=pending;RequestCheck();
        }
        internal static void Cancel(Vendor vendor){Waiting.Remove(vendor);Attempts.Remove(vendor);}
        internal static void Tick()
        {
            // Fully populated rooms do no periodic pool checks. Native events wake this controller.
            if(!_dirty&&Waiting.Count==0)return;
            var manager=VendorManager.GetInstance();Observe(manager);
            var start=GlobalStart.GetInstance();
            if(manager==null||start==null||start.GetMode()!=GlobalStart.GLOBALSTART_MODE.IN_LEVEL)
            {_readySince=-1f;return;}
            float now=Time.realtimeSinceStartup;
            if(_readySince<0f)_readySince=now;
            try
            {
                // Native loading may have acknowledged an unresolved character. Retry after it exists.
                if(Waiting.Count>0&&now>=_nextPending)
                {
                  _nextPending=now+5f;
                  foreach(var pending in new List<Pending>(Waiting.Values))
                  {
                    var vendor=pending.Vendor;
                    if(vendor==null||now-Math.Max(pending.Since,_readySince)>60f){Waiting.Remove(vendor);RequestCheck();continue;}
                    if(T17NetView.Find<Character>(pending.CharacterId)==null)continue;
                    Waiting.Remove(vendor);
                    if(pending.Snapshot.HasValue)
                    {
                        string error=string.Empty;
                        if(vendor.Deserialize(pending.Snapshot.Value,ref error)&&vendor.GetCharacter()!=null)
                            vendor.GetCharacter().ProcessPins();
                    }
                    else ReceiveAssignment.Invoke(vendor,new object[]{pending.CharacterId,pending.Duration,pending.Info});
                    RequestCheck();
                  }
                }
                if(!T17NetManager.IsMasterClient){_dirty=false;StopFallback();return;}
                if(!_dirty)return;
                if(GamePause.Active
                    ||manager.GetLoadState()!=NetworkLoadable.LOADSTATE.Finished_OK||RoutineManager.GetInstance()==null)return;
                _dirty=false;
                var slots=Slots.GetValue(manager) as Vendor[];if(slots==null)return;
                int target=Math.Min(slots.Length,Math.Max(0,manager.m_MaxVendors)),occupied=0;
                foreach(var vendor in slots)
                    if(vendor!=null&&(vendor.GetCharacter()!=null||Waiting.ContainsKey(vendor)
                        ||Assignment.GetValue(vendor)!=null||AttemptInFlight(vendor,now)))occupied++;
                foreach(var vendor in slots)
                {
                    if(occupied>=target)break;
                    if(vendor==null||vendor.GetCharacter()!=null||Waiting.ContainsKey(vendor)
                        ||AttemptInFlight(vendor,now)
                        ||(bool)Blocked.GetValue(vendor)||Assignment.GetValue(vendor)!=null
                        ||Refresh.GetValue(vendor)!=null||Timer.GetValue(vendor)!=null)continue;
                    // Reserve across asynchronous native RPC delivery; failed candidate searches retry later.
                    Assign.Invoke(manager,new object[]{vendor});occupied++;
                }
                int actual=0;foreach(var vendor in slots)if(vendor!=null&&vendor.GetCharacter()!=null)actual++;
                ScheduleFallback(actual<target);
            }
            catch(Exception e){_dirty=false;ScheduleFallback(true);Plugin.Log.LogWarning("[vendor recovery] "+e.GetBaseException().Message);}
        }
        private static bool AttemptInFlight(Vendor vendor,float now)
        {float since;return Attempts.TryGetValue(vendor,out since)&&now-since<15f;}
    }

    internal static class VendorRecoveryPatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(GlobalStart),"set_m_GlobalStartMode")]
        private static void LevelState(GlobalStart.GLOBALSTART_MODE value)
        {if(value==GlobalStart.GLOBALSTART_MODE.IN_LEVEL)VendorRecovery.RequestCheck();}
        [HarmonyPostfix,HarmonyPatch(typeof(VendorManager),"OnVendorUpdated")]
        private static void Updated(){VendorRecovery.RequestCheck();}
        [HarmonyPostfix,HarmonyPatch(typeof(VendorManager),"OnVendorExpired")]
        private static void Expired(){VendorRecovery.RequestCheck();}
        [HarmonyPostfix,HarmonyPatch(typeof(VendorManager),"RegisterPotentialVendor")]
        private static void CandidateAdded(){VendorRecovery.RequestCheck();}
        [HarmonyPostfix,HarmonyPatch(typeof(VendorManager),"DeserializeBinary")]
        private static void Deserialized(){VendorRecovery.RequestCheck();}
        [HarmonyPostfix,HarmonyPatch(typeof(QuestManager),"RPC_ALL_FreeAcceptedQuest")]
        private static void QuestFreed(){VendorRecovery.RequestCheck();}
        [HarmonyPostfix,HarmonyPatch(typeof(QuestManager),"RPC_ALL_RemoveQuestGiver")]
        private static void QuestRemoved(){VendorRecovery.RequestCheck();}
        [HarmonyPostfix,HarmonyPatch(typeof(T17NetManager),"OnMasterClientSwitched")]
        private static void MasterChanged(){VendorRecovery.RequestCheck();}
        [HarmonyPrefix,HarmonyPatch(typeof(Vendor),"RequestAssignCharacter")]
        private static void Requested(Vendor __instance){VendorRecovery.Requested(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(Vendor),"RPC_SetBlockExternalChanges")]
        private static void Unlocked(bool blocked){if(!blocked)VendorRecovery.RequestCheck();}
        [HarmonyPrefix,HarmonyPatch(typeof(Vendor),"Deserialize")]
        private static bool Restore(Vendor __instance,ulong data,ref bool __result)
        {
            if(!VendorRecovery.DelaySnapshot(__instance,data))return true;
            __result=true;return false;
        }
        [HarmonyPrefix,HarmonyPatch(typeof(Vendor),"RPC_AssignCharacter")]
        private static bool Assigned(Vendor __instance,int characterNetViewID,int duration,PhotonMessageInfo info)
        {return !VendorRecovery.DelayAssignment(__instance,characterNetViewID,duration,info);}
        [HarmonyPrefix,HarmonyPatch(typeof(Vendor),"RPC_UnassignCharacter")]
        private static void Unassigned(Vendor __instance){VendorRecovery.Cancel(__instance);VendorRecovery.RequestCheck();}
        // Native DeserializeBinary dereferences GetCharacter even when Deserialize could not resolve it.
        [HarmonyTranspiler,HarmonyPatch(typeof(VendorManager),"DeserializeBinary")]
        private static IEnumerable<CodeInstruction> Pins(IEnumerable<CodeInstruction> instructions)
        {
            var original=AccessTools.Method(typeof(Character),"ProcessPins");
            var safe=AccessTools.Method(typeof(VendorRecoveryPatches),"ProcessPins");int count=0;
            foreach(var code in instructions)
            {
                if(Equals(code.operand,original)){code.opcode=OpCodes.Call;code.operand=safe;count++;}
                yield return code;
            }
            if(count!=1)throw new InvalidOperationException("Native vendor pin restore changed: "+count);
        }
        private static void ProcessPins(Character character){if(character!=null)character.ProcessPins();}
        [HarmonyPrefix,HarmonyPatch(typeof(GlobalStart),"EndLevel")]
        private static void Leaving(){VendorRecovery.Reset();}
    }
}
