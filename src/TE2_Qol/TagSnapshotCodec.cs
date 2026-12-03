using System;
using System.Collections.Generic;
using SaveHelpers;
namespace TE2_Qol
{
    [Serializable]
    internal sealed class TagSnapshot
    {
        public List<ulong> m_SerializedTags;
        public List<ulong> m_QolSerializedTags;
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
                else if(entry.active&&!Tag.GlobalDeserialize(native[index]).active)
                {
                    // The native peer owns one stable view ID per player.
                    var first=Tag.GlobalDeserialize(native[index]);
                    var bits=new BitField();
                    bits.Set(12,(uint)first.viewID);bits.Set(12,(uint)entry.playerID);
                    bits.Set(10,(uint)entry.row);bits.Set(10,(uint)entry.column);bits.Set(4,(uint)entry.floor);bits.Set(1,1U);
                    native[index]=(ulong)bits;
                }
            }
            return new TagSnapshot{m_SerializedTags=native,m_QolSerializedTags=all};
        }
    }
}
