using System;
using System.Collections.Generic;
namespace TE2_BetterKBM
{
    [Serializable]
    internal sealed class TagSnapshot
    {
        public List<ulong> m_SerializedTags;
        public List<ulong> m_BetterKBMSerializedTags;
    }
    internal static class TagSnapshotCodec
    {
        // The native loader assumes at most one entry per player. Keep that
        // field readable by the unmodified game; our separate field holds the
        // complete ordered pool, including inactive slots required by RPC indices.
        internal static TagSnapshot Build(List<ulong> all)
        {
            var native=new List<ulong>();var owners=new Dictionary<int,int>();
            foreach(ulong raw in all)
            {
                var entry=Tag.GlobalDeserialize(raw);int index;
                if(!owners.TryGetValue(entry.playerID,out index)){owners.Add(entry.playerID,native.Count);native.Add(raw);}
                else if(entry.active&&!Tag.GlobalDeserialize(native[index]).active)native[index]=raw;
            }
            return new TagSnapshot{m_SerializedTags=native,m_BetterKBMSerializedTags=all};
        }
    }
}
