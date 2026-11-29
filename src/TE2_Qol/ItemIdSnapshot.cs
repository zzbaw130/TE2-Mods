using System.Collections.Generic;
namespace TE2_Qol
{
    // 每个容器共用一份类型索引，不为每种追踪物品重复遍历容器。
    internal sealed class ItemIdSnapshot
    {
        private HashSet<int> _ids=new HashSet<int>(),_next=new HashSet<int>();
        internal bool Contains(int id){return _ids.Contains(id);}
        internal void Begin(){_next.Clear();}
        internal void Add(int id){_next.Add(id);}
        internal bool Commit()
        {
            bool changed=!_ids.SetEquals(_next);
            var previous=_ids;_ids=_next;_next=previous;
            return changed;
        }
    }
    internal static class TrackingPresentation
    {
        internal static bool Same(IList<string> current,IList<string> next)
        {
            if(current.Count!=next.Count)return false;
            for(int i=0;i<current.Count;i++)if(current[i]!=next[i])return false;
            return true;
        }
    }
}
