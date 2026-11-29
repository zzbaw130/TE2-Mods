using System;
using System.Collections.Generic;
namespace TE2_Qol
{
    internal sealed class CollectionTarget
    {
        internal readonly int ItemId;
        internal int Required,Collected;
        internal bool Complete {get{return Collected>=Required;}}
        private readonly HashSet<int> _seen=new HashSet<int>();
        internal CollectionTarget(int itemId){ItemId=itemId;}
        internal void Baseline(IEnumerable<int> owned){if(owned!=null)foreach(int key in owned)_seen.Add(key);}
        internal bool Observe(int key)
        {if(!_seen.Add(key)||Complete)return false;Collected++;return true;}
    }
    internal sealed class ItemCollectionProgress
    {
        private readonly Dictionary<int,CollectionTarget> _targets=new Dictionary<int,CollectionTarget>();
        internal int TotalRequired {get;private set;}
        internal int TotalCollected {get;private set;}
        internal bool Complete {get{return TotalRequired>0&&TotalCollected==TotalRequired;}}
        internal CollectionTarget Add(int itemId,IEnumerable<int> alreadyOwned)
        {
            if(TotalRequired==int.MaxValue)throw new InvalidOperationException("收集数量已达到上限。");
            CollectionTarget target;
            if(!_targets.TryGetValue(itemId,out target)){target=new CollectionTarget(itemId);_targets.Add(itemId,target);}
            target.Baseline(alreadyOwned);target.Required++;TotalRequired++;return target;
        }
        internal bool Observe(int itemId,int identity)
        {
            CollectionTarget target;
            if(!_targets.TryGetValue(itemId,out target)||!target.Observe(identity))return false;
            TotalCollected++;return true;
        }
        internal void Retire(int itemId)
        {CollectionTarget target;if(_targets.TryGetValue(itemId,out target)&&target.Complete)_targets.Remove(itemId);}
    }
}
