using System.Collections.Generic;
namespace TE2_Qol
{
    internal struct DeskSearchCandidate
    {
        internal int Key,OwnerKey,Priority;
        internal bool HasOwner,HasItem;
        internal float DistanceSquared;
    }
    internal static class DeskSearchPolicy
    {
        // 保留仍有物品的目标，避免 NPC 移动或列表重排引起标记来回跳动。
        internal static int Choose(IList<DeskSearchCandidate> desks,int playerKey,int currentKey)
        {
            int result=0,bestPriority=int.MaxValue;float nearest=float.MaxValue;bool retained=false;
            for(int i=0;i<desks.Count;i++)
            {
                var desk=desks[i];
                if((desk.HasOwner&&desk.OwnerKey==playerKey)||!desk.HasItem)continue;
                if(desk.Priority>bestPriority)continue;
                if(desk.Priority<bestPriority){bestPriority=desk.Priority;nearest=float.MaxValue;result=0;retained=false;}
                if(desk.Key==currentKey){result=currentKey;retained=true;continue;}
                if(retained)continue;
                if(desk.DistanceSquared<nearest||(desk.DistanceSquared==nearest&&(result==0||desk.Key<result)))
                {result=desk.Key;nearest=desk.DistanceSquared;}
            }
            return result;
        }
    }
}
