using System;
using System.Collections.Generic;
using Rewired;
namespace TE2_ModMenu
{
    // Generic input-map composition. Gameplay rules and configuration belong
    // to the registering plugin, not to the key-binding framework.
    internal static class InputInheritance
    {
        private sealed class Registration:IDisposable
        {
            internal string Id,Target,Source;
            internal HashSet<string> Actions;
            internal Func<bool> Enabled;
            internal Func<InGameRootMenu,bool> Available;
            internal bool Warned;
            internal bool Controllers;
            public void Dispose(){if(All.Remove(this))Generation++;}
            internal bool Configured()
            {
                try{return Enabled();}
                catch(Exception e){Report(e);return false;}
            }
            internal bool Active(InGameRootMenu root)
            {
                if(!Configured())return false;
                try{bool active=Available(root);Warned=false;return active;}
                catch(Exception e){Report(e);return false;}
            }
            private void Report(Exception e)
            {if(!Warned){Warned=true;KeyboardRuntime.Log.LogError("[input inheritance] "+Id+": "+e);}}
            internal bool Matches(string category,string action)
            {return Actions.Contains(action)&&BindingPolicy.Include(Source,category,action);}
        }
        private static readonly List<Registration> All=new List<Registration>();
        private static int Generation;
        internal static IDisposable Register(string id,string target,string source,string[] actions,Func<bool> enabled,Func<InGameRootMenu,bool> available,bool controllers=false)
        {
            if(!BindingPolicy.Play(target)||!BindingPolicy.Play(source)||target==source)throw new ArgumentException("Use two distinct playable contexts.");
            if(actions==null||actions.Length==0||enabled==null||available==null)throw new ArgumentException("Actions and activation predicates are required.");
            var names=new HashSet<string>();foreach(string action in actions){if(string.IsNullOrEmpty(action))throw new ArgumentException("Action name required.");names.Add(action);}
            foreach(var other in All)
            {
                if(other.Id==id)throw new InvalidOperationException("Input inheritance already registered: "+id);
                if(other.Target==target&&other.Source!=source)foreach(string action in names)
                    if(other.Actions.Contains(action))throw new InvalidOperationException("Conflicting inheritance source for "+action);
            }
            var entry=new Registration{Id=id,Target=target,Source=source,Actions=names,Enabled=enabled,Available=available,Controllers=controllers};
            All.Add(entry);Generation++;return entry;
        }
        internal static bool Configured(string context,string category,string action)
        {string source;return ConfiguredSource(context,category,action,out source);}
        internal static bool ConfiguredSource(string context,string category,string action,out string source)
        {foreach(var entry in All)if(entry.Target==context&&entry.Matches(category,action)&&entry.Configured()){source=entry.Source;return true;}source=null;return false;}
        internal sealed class Selection
        {
            private List<Registration> _active=new List<Registration>(),_pending=new List<Registration>();
            private int _generation=-1;
            internal int Revision {get;private set;}
            internal void Refresh(InGameRootMenu root,string context)
            {
                _pending.Clear();foreach(var entry in All)if(entry.Target==context&&entry.Active(root))_pending.Add(entry);
                bool changed=_generation!=Generation||_active.Count!=_pending.Count;
                if(!changed)for(int i=0;i<_active.Count;i++)if(_active[i]!=_pending[i]){changed=true;break;}
                if(changed){var old=_active;_active=_pending;_pending=old;_generation=Generation;Revision++;}
                _pending.Clear();
            }
            internal bool Source(string category,string action,out string source,bool controller=false)
            {foreach(var entry in _active)if((!controller||entry.Controllers)&&entry.Matches(category,action)){source=entry.Source;return true;}source=null;return false;}
            internal bool ContainsMap(ControllerMap map,string category,bool controller=false)
            {
                if(_active.Count==0)return false;
                foreach(var element in map.GetElementMaps())
                {var action=ReInput.mapping.GetAction(element.actionId);string source;if(action!=null&&Source(category,action.name,out source,controller))return true;}
                return false;
            }
        }
    }
}
