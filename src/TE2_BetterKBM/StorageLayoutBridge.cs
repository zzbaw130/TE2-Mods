using TE2_ModMenu;
using System;
using System.Reflection;
namespace TE2_BetterKBM
{
    internal static class StorageLayoutBridge
    {
        private static bool _resolved;
        private static Func<PlayerInventoryMenu,bool> _blockSecondary;
        private static void Resolve()
        {
            if(_resolved)return;_resolved=true;
            foreach(var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type=assembly.GetType("TE2_Qol.StorageUiAccess");if(type==null)continue;
                var secondary=type.GetMethod("BlockBackpackSecondary",BindingFlags.Static|BindingFlags.Public);
                if(secondary!=null)_blockSecondary=(Func<PlayerInventoryMenu,bool>)Delegate.CreateDelegate(typeof(Func<PlayerInventoryMenu,bool>),secondary);
                break;
            }
        }
        internal static bool BlockBackpackSecondary(PlayerInventoryMenu menu)
        {Resolve();return _blockSecondary!=null&&_blockSecondary(menu);}
    }
}
