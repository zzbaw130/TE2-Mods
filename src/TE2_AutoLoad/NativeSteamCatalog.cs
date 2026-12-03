using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace TE2_AutoLoad
{
    // Uses only the game's existing native SDK. No Unity/game assembly load in the preloader.
    internal sealed class NativeSteamCatalog : ISteamCatalog, IDisposable
    {
        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string path);
        [DllImport("kernel32", CharSet = CharSet.Ansi, ExactSpelling = true)]
        private static extern IntPtr GetProcAddress(IntPtr module, string name);
        [DllImport("kernel32")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FreeLibrary(IntPtr module);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetUser();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private delegate bool BoolCall();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void VoidCall();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate uint UIntCall();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate uint GetItems([Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] ulong[] ids, uint count);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate uint GetState(ulong id);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private delegate bool GetInfo(ulong id, out ulong bytes, IntPtr folder, uint capacity, out uint updated);

        private IntPtr _steam, _wrapper;
        private bool _ownsSession;
        private VoidCall _shutdown;
        private BoolCall _loggedOn;
        private UIntCall _appId, _count;
        private GetItems _items;
        private GetState _state;
        private GetInfo _info;

        internal NativeSteamCatalog(string gameRoot)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT)
                throw new PlatformNotSupportedException("This early Steam adapter currently supports the Windows game SDK only.");
            try
            {
                _steam = Load(Path.Combine(gameRoot, "steam_api.dll"));
                _wrapper = Load(Path.Combine(gameRoot, "TheEscapists2_Data/Plugins/CSteamworks.dll"));
                _shutdown = Bind<VoidCall>("Shutdown");
                if (Bind<GetUser>("GetHSteamUser_")() == 0)
                {
                    if (!Bind<BoolCall>("Init")()) throw new InvalidOperationException("Steam SDK initialization failed. Launch from a logged-on Steam client.");
                    _ownsSession = true;
                }
                _loggedOn = Bind<BoolCall>("ISteamUser_BLoggedOn");
                _appId = Bind<UIntCall>("ISteamUtils_GetAppID");
                _count = Bind<UIntCall>("ISteamUGC_GetNumSubscribedItems");
                _items = Bind<GetItems>("ISteamUGC_GetSubscribedItems");
                _state = Bind<GetState>("ISteamUGC_GetItemState");
                _info = Bind<GetInfo>("ISteamUGC_GetItemInstallInfo");
            }
            catch { Dispose(); throw; }
        }

        private static IntPtr Load(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("The game's existing Steam SDK is missing.", path);
            IntPtr handle = LoadLibrary(path);
            if (handle == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to load the game's Steam SDK.");
            return handle;
        }

        private T Bind<T>(string name) where T : class
        {
            IntPtr address = GetProcAddress(_wrapper, name);
            if (address == IntPtr.Zero) throw new EntryPointNotFoundException(name);
            return (T)(object)Marshal.GetDelegateForFunctionPointer(address, typeof(T));
        }

        public bool LoggedOn { get { return _loggedOn(); } }
        public uint AppId { get { return _appId(); } }
        public uint Count { get { return _count(); } }
        public ulong[] Subscriptions(uint count)
        {
            var ids = new ulong[count];
            if (_items(ids, count) != count) throw new InvalidDataException("Steam returned a partial subscription list.");
            return ids;
        }
        public SteamItem Item(ulong id)
        {
            var item = new SteamItem { State = _state(id) };
            IntPtr buffer = Marshal.AllocHGlobal(4096);
            try
            {
                ulong bytes; uint updated;
                if (_info(id, out bytes, buffer, 4096, out updated))
                {
                    var raw = new byte[4096]; Marshal.Copy(buffer, raw, 0, raw.Length);
                    int length = Array.IndexOf(raw, (byte)0);
                    if (length <= 0) throw new InvalidDataException("Steam returned an invalid install path.");
                    item.Folder = Encoding.UTF8.GetString(raw, 0, length); item.Updated = updated;
                }
                return item;
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }
        public void Dispose()
        {
            if (_ownsSession) { _ownsSession = false; _shutdown(); }
            if (_wrapper != IntPtr.Zero) { FreeLibrary(_wrapper); _wrapper = IntPtr.Zero; }
            if (_steam != IntPtr.Zero) { FreeLibrary(_steam); _steam = IntPtr.Zero; }
        }
    }
}
