using System;
using System.Collections;
using System.IO;
using System.Reflection;
using ExitGames.Client.Photon;

namespace TES2.LanMod
{
    // Protocol16 normally falls back to byte[] for an unknown custom scalar.
    // A relay must refuse that payload instead of changing its wire type.
    sealed class StrictProtocol16 : Protocol16
    {
        static readonly IDictionary Codecs = (IDictionary)typeof(Protocol).GetField("CodeDict",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        public override object Deserialize(StreamBuffer stream, byte type)
        {
            if (type == 99) // Protocol16 GpType.Custom
            {
                long position = stream.Position;
                int code = stream.ReadByte();
                stream.Position = position;
                if (code < 0 || !Codecs.Contains((byte)code))
                    throw new InvalidDataException("Unregistered Photon custom type: " + code);
            }
            return base.Deserialize(stream, type);
        }
    }
}
