using ExitGames.Client.Photon;

namespace TE2_LanServer;

// Unity normally registers these codes in CustomTypes, T17CustomTypes,
// T17NetManager, FloorManager and PrisonCustomisationManager. The standalone
// relay must preserve their wire representation without constructing game objects.
internal static class NativeCustomTypes
{
    private static readonly object Sync = new();
    private static bool registered;

    internal static void Register()
    {
        lock (Sync)
        {
            if (registered) return;
            Register<Player>(80, b => new Player(b));
            Register<Quaternion>(81, b => new Quaternion(b));
            Register<RpcWrapper>(82, b => new RpcWrapper(b));
            Register<UnsignedLong>(85, b => new UnsignedLong(b));
            Register<Vector3>(86, b => new Vector3(b));
            Register<Vector2>(87, b => new Vector2(b));
            Register<FloorData>(70, b => new FloorData(b));
            Register<Customisation>(67, b => new Customisation(b));
            registered = true;
        }
    }

    private static void Register<T>(byte code, Func<byte[], T> create) where T : Value
    {
        if (!PhotonPeer.RegisterType(typeof(T), code,
            new SerializeStreamMethod((stream, value) =>
            {
                var bytes = ((T)value).Bytes;
                stream.Write(bytes, 0, bytes.Length);
                return checked((short)bytes.Length);
            }),
            new DeserializeStreamMethod((stream, length) =>
            {
                if (length < 0) throw new InvalidDataException("Invalid Photon custom type length.");
                var bytes = new byte[length];
                if (stream.Read(bytes, 0, length) != length) throw new EndOfStreamException();
                return create(bytes);
            })))
            throw new InvalidOperationException("Photon custom type registration conflict: " + code);
    }

    // Separate CLR types also preserve typed custom arrays in Protocol16.
    private abstract class Value(byte[] bytes) { internal readonly byte[] Bytes = bytes; }
    private sealed class Player(byte[] bytes) : Value(bytes);
    private sealed class Quaternion(byte[] bytes) : Value(bytes);
    private sealed class RpcWrapper(byte[] bytes) : Value(bytes);
    private sealed class UnsignedLong(byte[] bytes) : Value(bytes);
    private sealed class Vector3(byte[] bytes) : Value(bytes);
    private sealed class Vector2(byte[] bytes) : Value(bytes);
    private sealed class FloorData(byte[] bytes) : Value(bytes);
    private sealed class Customisation(byte[] bytes) : Value(bytes);
}
