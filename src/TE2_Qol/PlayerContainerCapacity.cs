using System.Collections.Generic;

namespace TE2_Qol
{
    internal static class ContainerCapacity
    {
        private static readonly Dictionary<ItemContainer,int> NativeSizes=new Dictionary<ItemContainer,int>();
        private static readonly Dictionary<ItemContainer,int> NativeHiddenSizes=new Dictionary<ItemContainer,int>();
        private static readonly HashSet<ItemContainer> Restoring=new HashSet<ItemContainer>();
        private static readonly Dictionary<ItemContainer,int[]> PendingOwnership=new Dictionary<ItemContainer,int[]>();
        private static int _restoreDepth;
        internal static bool RestoringItems {get{return _restoreDepth>0;}}
        internal static void RestoreNative()
        {
            foreach(var pair in NativeSizes)
            {
                var c=pair.Key;if(c==null||(!IsPlayerBackpack(c)&&!IsPlayerDesk(c)))continue;
                if(IsPlayerDesk(c)){c.m_MaxSize=12;c.m_MaxHiddenSize=6;}
                else{c.m_MaxSize=6;c.m_MaxHiddenSize=NativeHiddenSizes[c];}
            }
        }
        internal static void Remember(ItemContainer c)
        {if(c!=null&&!NativeSizes.ContainsKey(c)){NativeSizes[c]=c.m_MaxSize;NativeHiddenSizes[c]=c.m_MaxHiddenSize;}}
        internal static void Forget(ItemContainer c){NativeSizes.Remove(c);NativeHiddenSizes.Remove(c);Restoring.Remove(c);PendingOwnership.Remove(c);}
        internal static int NativeSize(ItemContainer c){int n;return NativeSizes.TryGetValue(c,out n)?n:CapacityPolicy.Columns;}
        internal static bool IsPlayerBackpack(ItemContainer c)
        {
            if(c==null||(c.m_ContainerType!=ItemContainer.ItemContainerType.Inmate&&c.m_ContainerType!=ItemContainer.ItemContainerType.Guard))return false;
            var owner=c.GetCharacterOwner();
            return owner!=null?owner is Player:c.GetComponent<Player>()!=null;
        }
        internal static bool IsPlayerDesk(ItemContainer c)
        {
            if(c==null)return false;
            var owner=c.GetCharacterOwner();
            if(owner!=null&&!(owner is Player))return false;
            var desk=c.GetDeskInteraction();if(desk==null)desk=c.GetComponent<DeskInteraction>();
            return desk!=null&&(desk.GetOwner() is Player||owner is Player);
        }
        internal static int BackpackTarget(ItemContainer c,int setting){return setting==CapacityPolicy.Columns?NativeSize(c):setting;}
        internal static void SetBackpack(ItemContainer c)
        {if(IsPlayerBackpack(c)){Remember(c);c.m_MaxSize=BackpackTarget(c,Plugin.BackpackCapacity());}}
        internal static void Apply(ItemContainer c)
        {
            if(IsPlayerBackpack(c)){SetBackpack(c);c.m_MaxHiddenSize=NativeHiddenSizes[c];}
            else if(IsPlayerDesk(c)){c.m_MaxSize=Plugin.DrawerCapacity();c.m_MaxHiddenSize=Plugin.HiddenCapacity();}
        }
        internal static void BeginRestore(){_restoreDepth++;}
        internal static void BeginReplicated(ItemContainer target,int incoming)
        {
            BeginRestore();
            if(!IsPlayerBackpack(target)&&!IsPlayerDesk(target))return;
            Remember(target);Restoring.Add(target);
            // These callbacks replay an already accepted transfer, not a new capacity request.
            // Replaying under a newer, smaller limit must not split the peers' item lists.
            incoming=System.Math.Max(1,incoming);
            target.m_MaxSize=System.Math.Max(target.m_MaxSize,target.GetItemCount()+incoming);
            target.m_MaxHiddenSize=System.Math.Max(target.m_MaxHiddenSize,target.GetHiddenItemCount()+incoming);
        }
        internal static void BeforeAdd(ItemContainer c,bool hidden)
        {
            Apply(c);
            if(_restoreDepth==0)return;
            if(!IsPlayerBackpack(c)&&!IsPlayerDesk(c))
            {
                // Some snapshots restore items before room ownership. Preserve the saved
                // list during that narrow phase, then restore native limits for NPC desks.
                var desk=c!=null?c.GetDeskInteraction():null;
                if(c==null||c.GetCharacterOwner()!=null||desk==null||desk.GetOwner()!=null)return;
                if(!PendingOwnership.ContainsKey(c))PendingOwnership[c]=new[]{c.m_MaxSize,c.m_MaxHiddenSize};
            }
            // Preserve pre-existing items even in legacy saves or explicitly shrunken containers.
            // The configured limit is restored afterward; NPC containers are never enlarged.
            Restoring.Add(c);
            if(hidden)c.m_MaxHiddenSize=System.Math.Max(c.m_MaxHiddenSize,c.GetHiddenItemCount()+1);
            else c.m_MaxSize=System.Math.Max(c.m_MaxSize,c.GetItemCount()+1);
        }
        internal static void EndRestore()
        {
            if(_restoreDepth>0)_restoreDepth--;
            if(_restoreDepth!=0)return;
            foreach(var pair in PendingOwnership)
                if(pair.Key!=null){pair.Key.m_MaxSize=pair.Value[0];pair.Key.m_MaxHiddenSize=pair.Value[1];}
            PendingOwnership.Clear();
            foreach(var c in Restoring)if(c!=null)Apply(c);
            Restoring.Clear();
        }
    }
}
