using System.Reflection;
using HarmonyLib;

namespace TE2_Qol
{
    internal static class ItemTooltipContext
    {
        private static readonly FieldInfo AttachedGamer=AccessTools.Field(typeof(InventoryItem),"AttachedGamer");
        internal static Gamer Resolve(InventoryItem slot)
        {
            // DeskMenu 不向格子逐个写 AttachedGamer；当前打开菜单的玩家才是可靠上下文。
            for(var node=slot.transform;node!=null;node=node.parent)
            {
                var menu=node.GetComponent<BaseMenuBehaviour>();
                if(menu!=null&&menu.CurrentGamer!=null)return menu.CurrentGamer;
            }
            return AttachedGamer.GetValue(slot) as Gamer;
        }
    }
}
