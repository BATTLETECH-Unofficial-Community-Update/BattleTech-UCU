// The Steam ticket (../src/SteamTicket.cs) on macOS and Linux, for an install that replaced the original from Steam: there are no
// original files left to prove, so Steam says who owns the game. It goes through the library UCU's own player uses, which has the
// flat functions and the callback pump of a current Steamworks SDK. A preserved original keeps its file proof and never comes here.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace ReleaseGate
{
    public sealed class SteamTicketData
    {
        public string Hex;
        public string Kind;
    }

    public static class SteamTicket
    {
        const uint AppId = 637090;
        const string Identity = "btucu-unlock";
        const int CbWebApiTicket = 168, NoSteamClient = 2;
#if UCU_LINUX
        const string Library = "BattleTech_Data/Plugins/AnyCPU/libsteam_api.so";
#else
        const string Library = "BattleTech.app/Contents/PlugIns/steam_api.bundle/Contents/MacOS/libsteam_api.dylib";
#endif
        static readonly object Lock = new object();
        static IntPtr _lib;

        [DllImport("libc")] static extern int setenv(string name, string value, int overwrite);

        delegate int InitFlat(IntPtr message);
        delegate void Plain();
        delegate int PipeOf();
        delegate IntPtr UserOf();
        delegate byte LoggedOn(IntPtr user);
        delegate uint TicketForWeb(IntPtr user, [MarshalAs(UnmanagedType.LPUTF8Str)] string identity);
        delegate void CancelTicket(IntPtr user, uint ticket);
        delegate void OnPipe(int pipe);
        delegate byte NextCallback(int pipe, out CallbackMsg msg);

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        struct CallbackMsg { public int User; public int Callback; public IntPtr Param; public int Size; }

        static T Call<T>(string name) where T : Delegate
        {
            IntPtr f;
            if (!NativeLibrary.TryGetExport(_lib, name, out f)) throw new UnlockException("UCU's Steam library has no " + name + ", which this launcher needs. Update the launcher.");
            return Marshal.GetDelegateForFunctionPointer<T>(f);
        }

        /// <summary>Gets a ticket from Steam and runs use with it while it is valid. Throws UnlockException with a message for the player.</summary>
        public static T With<T>(string folder, Func<SteamTicketData, T> use)
        {
            lock (Lock)
            {
                if (_lib == IntPtr.Zero)
                {
                    // The library reads the C environment, which .NET's own SetEnvironmentVariable doesn't change here.
                    setenv("SteamAppId", AppId.ToString(), 1);
                    setenv("SteamGameId", AppId.ToString(), 1);
                    string file = Path.Combine(folder ?? "", Library);
                    if (!File.Exists(file)) throw new UnlockException("UCU's Steam library wasn't found in " + folder + ". Verify BATTLETECH's files in Steam to bring the original back, then replace it again.");
                    try { _lib = NativeLibrary.Load(file); }
                    catch (Exception e) when (e is DllNotFoundException || e is BadImageFormatException) { throw new UnlockException("UCU's Steam library couldn't be loaded: " + e.Message); }
                }
                IntPtr error = Marshal.AllocHGlobal(1024);
                int started;
                try { started = Call<InitFlat>("SteamAPI_InitFlat")(error); }
                finally { Marshal.FreeHGlobal(error); }
                if (started == NoSteamClient) throw new UnlockException("Steam isn't running. Start Steam, sign in to the account that owns BATTLETECH, and try again.");
                if (started != 0) throw new UnlockException("Steam didn't confirm that this Steam account owns BATTLETECH. Sign in to the account that owns it, and try again.");
                try
                {
                    int pipe = Call<PipeOf>("SteamAPI_GetHSteamPipe")();
                    IntPtr user = Call<UserOf>("SteamAPI_SteamUser_v023")();
                    if (user == IntPtr.Zero || Call<LoggedOn>("SteamAPI_ISteamUser_BLoggedOn")(user) == 0) throw new UnlockException("Steam is offline. Connect Steam to the internet, then try again.");
                    Call<Plain>("SteamAPI_ManualDispatch_Init")();
                    var frame = Call<OnPipe>("SteamAPI_ManualDispatch_RunFrame");
                    var next = Call<NextCallback>("SteamAPI_ManualDispatch_GetNextCallback");
                    var free = Call<OnPipe>("SteamAPI_ManualDispatch_FreeLastCallback");
                    var ask = Call<TicketForWeb>("SteamAPI_ISteamUser_GetAuthTicketForWebApi");
                    uint handle = 0;
                    try
                    {
                        var until = DateTime.UtcNow.AddSeconds(15);
                        while (DateTime.UtcNow < until)
                        {
                            // Right after the start Steam may give no handle yet.
                            if (handle == 0) handle = ask(user, Identity);
                            frame(pipe);
                            CallbackMsg m;
                            while (next(pipe, out m) != 0)
                            {
                                string hex = null;
                                try
                                {
                                    if (m.Callback == CbWebApiTicket && handle != 0 && (uint)Marshal.ReadInt32(m.Param) == handle)
                                    {
                                        int result = Marshal.ReadInt32(m.Param, 4), n = Marshal.ReadInt32(m.Param, 8);
                                        if (result != 1 || n <= 0 || n > 2560) throw new UnlockException("Steam refused a sign-in ticket (result " + result + "). Try again.");
                                        var b = new byte[n];
                                        Marshal.Copy(m.Param + 12, b, 0, n);
                                        hex = Gate.Hex(b);
                                    }
                                }
                                finally { free(pipe); }
                                if (hex != null) return use(new SteamTicketData { Hex = hex, Kind = "webapi" });
                            }
                            Thread.Sleep(50);
                        }
                        throw new UnlockException("Steam took too long to give a sign-in ticket. Try again.");
                    }
                    finally { if (handle != 0) Call<CancelTicket>("SteamAPI_ISteamUser_CancelAuthTicket")(user, handle); }
                }
                finally { Call<Plain>("SteamAPI_Shutdown")(); }
            }
        }
    }
}
