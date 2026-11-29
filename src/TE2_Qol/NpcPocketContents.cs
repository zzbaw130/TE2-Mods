using System.Collections.Generic;
namespace TE2_Qol
{
    internal static class NpcPocketContents
    {
        internal static void Read(ItemContainer container,List<Item> items)
        {
            items.Clear();if(container==null)return;
            for(int i=0;i<container.GetItemCount();i++){var item=container.GetItem(i);if(item!=null&&!items.Contains(item))items.Add(item);}
        }
    }
}
