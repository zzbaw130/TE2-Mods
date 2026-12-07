using System.Collections.Generic;
using HarmonyLib;
namespace TE2_Qol
{
    internal static class TrackingTopology
    {
        internal const float DiscoveryInterval=30f;
        internal static int Version{get;private set;}
        private static bool _desksDirty=true;
        private static IList<DeskInteraction> _desks;
        internal static IList<DeskInteraction> Desks
        {get{if(_desksDirty||_desks==null){_desks=LiveCapacity.SceneObjects<DeskInteraction>();_desksDirty=false;}return _desks;}}
        internal static void DesksChanged(){_desksDirty=true;Version++;}
        internal static void PeopleChanged(){Version++;}
    }
    internal static class TrackingTopologyPatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(DeskInteraction),"Init")]
        private static void DeskReady(){TrackingTopology.DesksChanged();}
        [HarmonyPostfix,HarmonyPatch(typeof(DeskInteraction),"OnDestroy")]
        private static void DeskRemoved(){TrackingTopology.DesksChanged();}
        [HarmonyPrefix,HarmonyPatch(typeof(DeskInteraction),"SetOwner")]
        private static void BeforeDeskOwner(DeskInteraction __instance,out Character __state){__state=__instance.GetOwner();}
        [HarmonyPostfix,HarmonyPatch(typeof(DeskInteraction),"SetOwner")]
        private static void DeskOwner(DeskInteraction __instance,Character __state)
        {
            TrackingTopology.PeopleChanged();
            if(__state!=__instance.GetOwner())ItemKnowledgeCatalog.Invalidate();
        }
        [HarmonyPostfix,HarmonyPatch(typeof(VendorManager),"OnVendorUpdated")]
        private static void VendorChanged(){TrackingTopology.PeopleChanged();}
        [HarmonyPostfix,HarmonyPatch(typeof(NPCManager),"Init")]
        private static void PeopleReady(){TrackingTopology.PeopleChanged();}
    }
}
