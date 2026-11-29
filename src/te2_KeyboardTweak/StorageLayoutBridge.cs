using System;
using System.Reflection;
namespace TE2_KeyboardTweak
{
    internal static class StorageLayoutBridge
    {
        private static bool _resolved;private static MethodInfo _primary;
        private static void Resolve()
        {
            if(_resolved)return;_resolved=true;
            foreach(var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {var type=assembly.GetType("TE2_Qol.StorageUiAccess");if(type==null)continue;_primary=type.GetMethod("Primary",BindingFlags.Static|BindingFlags.Public);break;}
        }
        internal static bool Primary(T17Button button,UnityEngine.EventSystems.PointerEventData data)
        {Resolve();return _primary==null||(bool)_primary.Invoke(null,new object[]{button,data});}
    }
}
