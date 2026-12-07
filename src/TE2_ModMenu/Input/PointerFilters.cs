using System;
using System.Collections.Generic;
using BepInEx;
using HarmonyLib;
using UnityEngine.EventSystems;
namespace TE2_ModMenu
{
    internal static class PointerFilters
    {
        private sealed class Entry:IDisposable
        {
            internal string Id;internal BaseUnityPlugin Owner;internal int Priority;
            internal Func<T17Button,PointerEventData,bool> Filter;
            public void Dispose(){Entries.Remove(this);}
        }
        private static readonly List<Entry> Entries=new List<Entry>();
        internal static IDisposable Register(BaseUnityPlugin owner,string id,int priority,Func<T17Button,PointerEventData,bool> filter)
        {
            if(owner==null||filter==null)throw new ArgumentNullException("owner/filter");
            string key=owner.Info.Metadata.GUID+"/"+ExternalBindings.Identifier(id);
            if(Entries.Exists(delegate(Entry e){return e.Id==key;}))throw new InvalidOperationException("Pointer filter already registered: "+key);
            var entry=new Entry{Owner=owner,Id=key,Priority=priority,Filter=filter};Entries.Add(entry);
            Entries.Sort(delegate(Entry a,Entry b){int order=b.Priority.CompareTo(a.Priority);return order!=0?order:string.CompareOrdinal(a.Id,b.Id);});return entry;
        }
        internal static bool Process(T17Button button,PointerEventData data)
        {
            foreach(var entry in Entries)
                if(entry.Owner!=null&&entry.Owner.isActiveAndEnabled&&LifecycleControl.Enabled(entry.Owner.Info.Metadata.GUID)&&!entry.Filter(button,data))return false;
            return true;
        }
    }
    internal static class PointerFilterPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(T17Button),"OnPointerClick"),HarmonyPriority(Priority.First)]
        private static bool Click(T17Button __instance,PointerEventData eventData){return InputRouting.PointerAllowed(__instance,eventData)&&PointerFilters.Process(__instance,eventData);}
    }
}
