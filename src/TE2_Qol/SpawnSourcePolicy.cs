using System.Collections.Generic;

namespace TE2_Qol
{
    internal sealed class LootGroupDefinition
    {
        internal int Weight;
        internal int[] Items;
    }
    // A possibility index, never the current inventory and never a loot roll.
    internal static class SpawnSourcePolicy
    {
        internal static HashSet<int> Possible(IEnumerable<int> initial,IEnumerable<int> tracked,
            IEnumerable<LootGroupDefinition> groups,int capacity,int draws,bool refresh,
            System.Func<int,bool> allowed,HashSet<int> blocked,IEnumerable<int> guaranteed)
        {
            var result=new HashSet<int>();if(capacity<=0)return result;
            Add(result,initial,allowed,blocked);Add(result,tracked,allowed,null);
            if(refresh&&draws>0&&groups!=null)
            {
                long cumulative=0;
                foreach(var group in groups)
                {
                    if(group==null)continue;
                    long next=cumulative+group.Weight;
                    if(group.Weight>0&&cumulative<100&&next>0)Add(result,group.Items,allowed,blocked);
                    cumulative=next;
                }
            }
            // Native minimum-item top-up can choose any non-full desk, even if
            // the item is absent from that desk's own weighted pools.
            Add(result,guaranteed,allowed,null);return result;
        }
        private static void Add(HashSet<int> result,IEnumerable<int> items,System.Func<int,bool> allowed,HashSet<int> blocked)
        {if(items!=null)foreach(int id in items)if(id>=0&&(allowed==null||allowed(id))&&(blocked==null||!blocked.Contains(id)))result.Add(id);}
    }
}
