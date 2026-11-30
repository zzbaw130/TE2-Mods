namespace TE2_BetterKBM
{
    internal static class TagSlotPolicy
    {
        // Slot indices are part of the native deletion RPC. Never compact a
        // live pool or replace a different allocated ID when receiving a tag.
        internal static int Choose(int requestedId,int[] ids,bool[] active)
        {
            if(requestedId>0)
            {
                for(int i=0;i<ids.Length;i++)if(ids[i]==requestedId)return i;
                for(int i=0;i<ids.Length;i++)if(ids[i]<=0)return i;
            }
            else for(int i=0;i<active.Length;i++)if(!active[i])return i;
            return ids.Length;
        }
    }
}
