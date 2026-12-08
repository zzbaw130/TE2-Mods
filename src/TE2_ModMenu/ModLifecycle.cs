using System;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;

namespace TE2_ModMenu
{
    public interface IModLifecycle
    {
        void Start();
        StopResult Stop();
    }

    public sealed class StopResult
    {
        public bool Success {get;private set;}
        public string Reason {get;private set;}
        private StopResult(bool success,string reason){Success=success;Reason=reason??string.Empty;}
        public static StopResult Ok(string reason=""){return new StopResult(true,reason);}
        public static StopResult Failed(string reason){return new StopResult(false,reason);}
    }

    // This controller also guards reentrant clicks and failed/partly started plugins.
    internal sealed class LifecycleState
    {
        internal readonly IModLifecycle Handler;
        internal readonly ConfigEntry<bool> Preference;
        internal bool Running,Busy,Faulted;
        internal string Reason=string.Empty;
        internal LifecycleState(IModLifecycle handler,ConfigEntry<bool> preference){Handler=handler;Preference=preference;}
        internal StopResult Change(bool enabled,bool persist)
        {
            if(Busy)return StopResult.Failed("A lifecycle change is already in progress.");
            if(Running==enabled&&!Faulted)return StopResult.Ok();
            if(enabled&&Faulted)return StopResult.Failed(Reason);
            Busy=true;
            try
            {
                if(enabled)
                {
                    try{Handler.Start();Running=true;}
                    catch(Exception startError)
                    {
                        // Stop must accept partial startup, so resources can be reclaimed.
                        try{var cleanup=Handler.Stop();Faulted=cleanup==null||!cleanup.Success;}
                        catch{Faulted=true;}
                        Running=false;Reason=startError.Message;return StopResult.Failed(Reason);
                    }
                }
                else
                {
                    StopResult stopped;
                    try{stopped=Handler.Stop();}
                    catch(Exception error){Reason=error.Message;Faulted=true;return StopResult.Failed(Reason);}
                    if(stopped==null||!stopped.Success){Reason=stopped==null?"Stop returned no result.":stopped.Reason;return StopResult.Failed(Reason);}
                    Running=false;Faulted=false;Reason=stopped.Reason;
                }
                if(enabled)Reason=string.Empty;
                if(persist)
                {
                    bool save=Preference.ConfigFile.SaveOnConfigSet;Preference.ConfigFile.SaveOnConfigSet=false;
                    try{Preference.Value=enabled;Preference.ConfigFile.Save();}
                    catch(Exception error){Reason="State changed, but the preference could not be saved: "+error.Message;}
                    finally{Preference.ConfigFile.SaveOnConfigSet=save;}
                }
                return StopResult.Ok(Reason);
            }
            finally{Busy=false;}
        }
    }

    internal static class LifecycleControl
    {
        internal static void Attach(Registration owner,IModLifecycle handler,ConfigEntry<bool> preference)
        {
            if(handler==null)throw new ArgumentNullException("handler");
            if(owner.Id==MenuApi.PluginId)throw new InvalidOperationException("ModMenu must remain available.");
            if(owner.Lifecycle!=null)throw new InvalidOperationException("Lifecycle already registered: "+owner.Id);
            if(preference!=null&&!object.ReferenceEquals(preference.ConfigFile,owner.File))throw new ArgumentException("Enabled setting must belong to this mod's ConfigFile.");
            preference=preference??owner.File.Bind("ModMenu","Enabled",true,"Enable this mod. Managed by ModMenu; changes take effect through Start/Stop.");
            owner.Lifecycle=new LifecycleState(handler,preference);
            owner.Metadata[preference.Definition]=new SettingMetadata{Visible=false};
            if(preference.Value)
            {
                var result=Change(owner,true,false);
                if(!result.Success&&Plugin.Log!=null)Plugin.Log.LogError("[lifecycle] "+owner.Id+": "+result.Reason);
            }
            Catalog.Touch();
        }
        internal static bool Enabled(string id)
        {var owner=Catalog.Find(id);return owner==null||owner.Lifecycle==null||(owner.Lifecycle.Running&&!owner.Lifecycle.Faulted);}
        internal static StopResult Change(Registration owner,bool enabled,bool persist=true)
        {
            if(owner==null||owner.Lifecycle==null)return StopResult.Failed("This mod has not registered Start/Stop.");
            if(enabled)
            {
                foreach(var info in Chainloader.PluginInfos.Values)
                    if(info.Metadata.GUID==owner.Id)foreach(var dependency in info.Dependencies)
                        if((dependency.Flags&BepInDependency.DependencyFlags.HardDependency)!=0&&!Enabled(dependency.DependencyGUID))
                            return StopResult.Failed("Enable the required mod first: "+dependency.DependencyGUID);
            }
            else
            {
                foreach(var info in Chainloader.PluginInfos.Values)
                {
                    if(info.Instance==null||info.Metadata.GUID==owner.Id||!Enabled(info.Metadata.GUID))continue;
                    foreach(var dependency in info.Dependencies)
                        if(dependency.DependencyGUID==owner.Id&&(dependency.Flags&BepInDependency.DependencyFlags.HardDependency)!=0)
                            return StopResult.Failed("Required by an enabled mod: "+info.Metadata.Name);
                }
            }
            var result=owner.Lifecycle.Change(enabled,persist);Catalog.Touch();
            if(result.Success){BindingStore.Revision++;InputApi.RefreshBindings();if(KeyboardRuntime.Log!=null&&Rewired.ReInput.isReady)BindingRuntime.RefreshPrompts();}
            return result;
        }
    }
}
