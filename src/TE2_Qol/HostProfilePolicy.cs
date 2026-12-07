using System;
using System.Collections.Generic;
using TE2_ModMenu;
namespace TE2_Qol
{
    // A room's effective values never overwrite the host's saved preferences.
    internal static class HostProfilePolicy
    {
        internal static readonly SessionSettings Native=new SessionSettings(6,12,6,10,1f,1f,false);
        internal static bool CanToggle(bool online,bool master){return !online||master;}
        internal static bool CanRestore(bool announced,IEnumerable<PeerSupport> peers)
        {
            if(!announced)return false;
            foreach(var status in peers)if(status==PeerSupport.Pending)return false;
            return true;
        }
        internal static SessionSettings Effective(SessionSettings saved,bool allSupported,bool unsupported,bool holdNative)
        {
            if(holdNative)return Native;
            if(allSupported)return saved;
            return new SessionSettings(6,unsupported?12:Math.Min(12,saved.Drawer),unsupported?6:Math.Min(6,saved.Hidden),
                saved.Potato,saved.Search,saved.Movement,saved.SharedDesks,saved.DisableFriendlyFire,saved.SleepAcceleration,saved.Training,saved.HeatDecay);
        }
        internal static bool Fits(SessionSettings target,int backpack,int drawer,int hidden)
        {return backpack<=target.Backpack&&drawer<=target.Drawer&&hidden<=target.Hidden;}
    }
}
