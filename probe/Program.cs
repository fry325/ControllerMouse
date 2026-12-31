using System.Runtime.InteropServices;
using Windows.Gaming.Input;

// Probe tool.
//   Probe.exe [seconds]      -> compare XInput vs Windows.Gaming.Input
//   Probe.exe hid [seconds]  -> open the Xbox HID game controller and dump raw input reports

var mode = args.Length > 0 ? args[0] : "";
if (mode == "hid")
{
    var secs = args.Length > 1 && int.TryParse(args[1], out var s2) ? s2 : 10;
    HidProbe.Run(secs);
    return;
}
if (mode == "ds")
{
    var secs = args.Length > 1 && int.TryParse(args[1], out var s4) ? s4 : 10;
    HidProbe.Run(secs, HidProbe.DualSensePath, changedOnly: true);
    return;
}
if (mode == "desc")
{
    HidProbe.DumpCaps();
    return;
}
if (mode == "live")
{
    var secs = args.Length > 1 && int.TryParse(args[1], out var s3) ? s3 : 10;
    var end = DateTime.Now.AddSeconds(secs);
    Console.WriteLine($"live XInput watch for {secs}s, now {DateTime.Now:HH:mm:ss}");
    var last = "";
    while (DateTime.Now < end)
    {
        var st = new XInputState();
        uint res = XInput.XInputGetState(0, ref st);
        string line = res != 0
            ? $"slot0=0x{res:X}"
            : $"LX={st.Gamepad.sThumbLX,6} LY={st.Gamepad.sThumbLY,6} RX={st.Gamepad.sThumbRX,6} RY={st.Gamepad.sThumbRY,6} LT={st.Gamepad.bLeftTrigger,3} RT={st.Gamepad.bRightTrigger,3} btn=0x{st.Gamepad.wButtons:X4}";
        if (line != last)
        {
            Console.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {line}");
            last = line;
        }
        Thread.Sleep(50);
    }
    return;
}

var seconds = args.Length > 0 && int.TryParse(args[0], out var s) ? s : 10;
var deadline = DateTime.Now.AddSeconds(seconds);

Console.OutputEncoding = System.Text.Encoding.UTF8;

Console.WriteLine("=== Gamepad probe: XInput (xinput1_4.dll) vs Windows.Gaming.Input ===");
Console.WriteLine($"Now: {DateTime.Now:HH:mm:ss}, will watch for {seconds}s. Press buttons / move sticks.\n");

// --- Windows.Gaming.Input ---
void ReportWinRT(string tag)
{
    var pads = Gamepad.Gamepads;
    if (pads.Count == 0)
    {
        Console.WriteLine($"[{tag}] Windows.Gaming.Input: 0 gamepads");
        return;
    }
    foreach (var p in pads)
    {
        var r = p.GetCurrentReading();
        Console.WriteLine($"[{tag}] WinRT Gamepad: " +
                          $"Buttons={r.Buttons} LX={r.LeftThumbstickX:F2} LY={r.LeftThumbstickY:F2} " +
                          $"RX={r.RightThumbstickX:F2} RY={r.RightThumbstickY:F2} " +
                          $"LT={r.LeftTrigger:F2} RT={r.RightTrigger:F2}");
    }
}

void ReportRaw(string tag)
{
    var raws = RawGameController.RawGameControllers;
    foreach (var raw in raws)
    {
        Console.WriteLine($"[{tag}] RawGameController: \"{raw.DisplayName}\" VID=0x{raw.HardwareVendorId:X4} PID=0x{raw.HardwareProductId:X4}");
    }
}

Gamepad.GamepadAdded += (_, g) => Console.WriteLine("[EVENT] GamepadAdded");
Gamepad.GamepadRemoved += (_, g) => Console.WriteLine("[EVENT] GamepadRemoved");

ReportRaw("init");
ReportWinRT("init");

// --- XInput ---
Console.WriteLine();
while (DateTime.Now < deadline)
{
    var tag = DateTime.Now.ToString("HH:mm:ss.fff");

    // XInput slots 0..3
    var xi = "";
    for (uint i = 0; i < 4; i++)
    {
        var state = new XInputState();
        uint res = XInput.XInputGetState(i, ref state);
        xi += res == 0
            ? $"slot{i}=OK(btn=0x{state.Gamepad.wButtons:X4} LX={state.Gamepad.sThumbLX,6} LY={state.Gamepad.sThumbLY,6} RX={state.Gamepad.sThumbRX,6} RY={state.Gamepad.sThumbRY,6} LT={state.Gamepad.bLeftTrigger,3} RT={state.Gamepad.bRightTrigger,3}) "
            : $"slot{i}=0x{res:X} ";
    }
    Console.WriteLine($"[{tag}] XInput: {xi}");
    ReportWinRT(tag);

    Thread.Sleep(500);
}

Console.WriteLine("Done.");

// ---------------- native interop ----------------

static class XInput
{
    [DllImport("xinput1_4.dll")]
    public static extern uint XInputGetState(uint dwUserIndex, ref XInputState pState);
}

[StructLayout(LayoutKind.Sequential)]
struct XInputState
{
    public uint dwPacketNumber;
    public XInputGamepad Gamepad;
}

[StructLayout(LayoutKind.Sequential)]
struct XInputGamepad
{
    public ushort wButtons;
    public byte bLeftTrigger;
    public byte bRightTrigger;
    public short sThumbLX;
    public short sThumbLY;
    public short sThumbRX;
    public short sThumbRY;
}

static class HidProbe
{
    const string HidPath =
        @"\\?\hid#{00001812-0000-1000-8000-00805f9b34fb}_dev_vid&02045e_pid&0b13_rev&0509_0c3526c74bfd#9&2d2ecdf0&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}";

    public const string DualSensePath =
        @"\\?\hid#vid_054c&pid_0ce6&mi_03#7&286b9bb6&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}";

    private static bool _changedOnly;
    private static byte[]? _lastReport;

    const uint GENERIC_READ = 0x80000000;
    const uint FILE_SHARE_RW = 0x3;
    const uint OPEN_EXISTING = 3;
    const uint FILE_FLAG_OVERLAPPED = 0x40000000;
    const int ERROR_IO_PENDING = 997;

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern IntPtr CreateFileW(string name, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr tmpl);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool ReadFile(IntPtr h, byte[] buf, uint toRead, out uint read, ref NativeOverlapped ov);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetOverlappedResult(IntPtr h, ref NativeOverlapped ov, out uint transferred, bool wait);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool CancelIo(IntPtr h);

    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern IntPtr CreateEventW(IntPtr attr, bool manualReset, bool initialState, string? name);
    [DllImport("kernel32.dll")] static extern bool ResetEvent(IntPtr h);

    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(IntPtr h, out IntPtr data);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr data);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr preparsed, byte[] caps);
    [DllImport("hid.dll")] static extern int HidP_GetValueCaps(int reportType, byte[] caps, ref ushort len, IntPtr preparsed);
    [DllImport("hid.dll")] static extern int HidP_GetButtonCaps(int reportType, byte[] caps, ref ushort len, IntPtr preparsed);
    [DllImport("hid.dll")] static extern int HidP_GetUsageValue(int reportType, ushort usagePage, ushort linkCollection, ushort usage, out uint value, IntPtr preparsed, byte[] report, uint reportLen);

    public static void DumpCaps()
    {
        var h = CreateFileW(HidPath, GENERIC_READ, FILE_SHARE_RW, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
        if (h == new IntPtr(-1))
        {
            Console.WriteLine($"CreateFile failed, err={Marshal.GetLastWin32Error()}");
            return;
        }
        if (!HidD_GetPreparsedData(h, out var pre))
        {
            Console.WriteLine($"HidD_GetPreparsedData failed err={Marshal.GetLastWin32Error()}");
            return;
        }

        var caps = new byte[64];
        int st = HidP_GetCaps(pre, caps);
        ushort inLen = BitConverter.ToUInt16(caps, 4);
        int numValCaps = BitConverter.ToUInt16(caps, 48);
        int numBtnCaps = BitConverter.ToUInt16(caps, 46);
        Console.WriteLine($"HidP_GetCaps status=0x{st:X8} InLen={inLen} NumValueCaps={numValCaps} NumButtonCaps={numBtnCaps}");

        // Value caps (input)
        ushort vlen = (ushort)Math.Max(numValCaps, 1);
        var vcaps = new byte[60 * vlen];
        int sv = HidP_GetValueCaps(0, vcaps, ref vlen, pre);
        Console.WriteLine($"HidP_GetValueCaps status=0x{sv:X8} count={vlen}");
        for (int i = 0; i < vlen; i++)
        {
            var c = new byte[60];
            Array.Copy(vcaps, i * 60, c, 0, 60);
            ushort usagePage = BitConverter.ToUInt16(c, 0);
            byte reportId = c[2];
            bool isRange = c[12] != 0;
            ushort bitSize = BitConverter.ToUInt16(c, 18);
            ushort reportCount = BitConverter.ToUInt16(c, 20);
            int logMin = BitConverter.ToInt32(c, 40);
            int logMax = BitConverter.ToInt32(c, 44);
            ushort uMin = BitConverter.ToUInt16(c, 56);
            ushort uMax = BitConverter.ToUInt16(c, 58);
            Console.WriteLine($"  VC[{i}] page=0x{usagePage:X2} reportId={reportId} usageMin/Max=0x{uMin:X2}/0x{uMax:X2} isRange={isRange} bitSize={bitSize} count={reportCount} logMin={logMin} logMax={logMax} absolute={c[15]} null={c[16]} bitField={BitConverter.ToUInt16(c,4)}");
        }

        // Button caps (input)
        ushort blen = (ushort)Math.Max(numBtnCaps, 1);
        var bcaps = new byte[60 * blen];
        int sb = HidP_GetButtonCaps(0, bcaps, ref blen, pre);
        Console.WriteLine($"HidP_GetButtonCaps status=0x{sb:X8} count={blen}");
        for (int i = 0; i < blen; i++)
        {
            var c = new byte[60];
            Array.Copy(bcaps, i * 60, c, 0, 60);
            ushort usagePage = BitConverter.ToUInt16(c, 0);
            byte reportId = c[2];
            bool isRange = c[12] != 0;
            ushort uMin = BitConverter.ToUInt16(c, 56);
            ushort uMax = BitConverter.ToUInt16(c, 58);
            ushort bitField = BitConverter.ToUInt16(c, 4);
            Console.WriteLine($"  BC[{i}] page=0x{usagePage:X2} reportId={reportId} usageMin/Max=0x{uMin:X2}/0x{uMax:X2} isRange={isRange} bitField=0x{bitField:X4}");
        }

        // Probe usages on a few captured reports
        string[] reports =
        {
            "01-a2-7d-a9-7d-f9-83-ac-83-00-00-00-00-00-00-00-00",
            "01-7e-84-7d-80-38-7f-dc-7d-00-00-00-00-00-00-00-00",
            "01-7e-84-7d-80-00-7e-8c-7c-00-00-00-00-00-00-00-00",
        };
        ushort[] usages = { 0x30, 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37, 0x38, 0x39 };
        foreach (var rh in reports)
        {
            var rep = rh.Split('-').Select(x => Convert.ToByte(x, 16)).ToArray();
            Console.Write($"report {rh}: ");
            foreach (var u in usages)
            {
                int r = HidP_GetUsageValue(0, 0x01, 0, u, out uint val, pre, rep, (uint)rep.Length);
                if (r == 0) Console.Write($"U{u:X2}={val} ");
            }
            Console.WriteLine();
        }

        HidD_FreePreparsedData(pre);
        CloseHandle(h);
    }

    public static void Run(int seconds, string? path = null, bool changedOnly = false)
    {
        path ??= HidPath;
        _changedOnly = changedOnly;
        _lastReport = null;
        Console.WriteLine($"HID probe: opening {path}");
        var h = CreateFileW(path, GENERIC_READ, FILE_SHARE_RW, IntPtr.Zero, OPEN_EXISTING, FILE_FLAG_OVERLAPPED, IntPtr.Zero);
        if (h == new IntPtr(-1))
        {
            Console.WriteLine($"CreateFile failed, err={Marshal.GetLastWin32Error()}");
            return;
        }

        if (HidD_GetPreparsedData(h, out var pre))
        {
            var caps = new byte[60];
            int st = HidP_GetCaps(pre, caps);
            ushort usagePage = BitConverter.ToUInt16(caps, 0);
            ushort usage = BitConverter.ToUInt16(caps, 2);
            ushort inLen = BitConverter.ToUInt16(caps, 4);
            ushort outLen = BitConverter.ToUInt16(caps, 6);
            ushort featLen = BitConverter.ToUInt16(caps, 8);
            Console.WriteLine($"HIDP_GetCaps status={st} UsagePage=0x{usagePage:X4} Usage=0x{usage:X4} InLen={inLen} OutLen={outLen} FeatLen={featLen}");
            HidD_FreePreparsedData(pre);
        }

        var evt = CreateEventW(IntPtr.Zero, false, false, null);
        var ov = new NativeOverlapped { EventHandle = evt };
        var buf = new byte[64];
        var end = DateTime.Now.AddSeconds(seconds);
        Console.WriteLine($"Reading input reports for {seconds}s (now {DateTime.Now:HH:mm:ss})...");

        int count = 0;
        while (DateTime.Now < end)
        {
            ResetEvent(evt);
            ov.InternalLow = IntPtr.Zero;
            ov.InternalHigh = IntPtr.Zero;
            ov.OffsetLow = 0;
            ov.OffsetHigh = 0;

            bool ok = ReadFile(h, buf, (uint)buf.Length, out uint read, ref ov);
            if (ok)
            {
                Dump(buf, read, ref count);
                continue;
            }
            int err = Marshal.GetLastWin32Error();
            if (err != ERROR_IO_PENDING)
            {
                Console.WriteLine($"ReadFile error {err}");
                break;
            }
            uint w = WaitForSingleObject(evt, 1000);
            if (w == 0)
            {
                if (GetOverlappedResult(h, ref ov, out uint n, false))
                {
                    Dump(buf, n, ref count);
                }
            }
            else
            {
                CancelIo(h);
                // drain cancelled op
                GetOverlappedResult(h, ref ov, out _, true);
            }
        }
        Console.WriteLine($"Done, got {count} reports.");
        CloseHandle(h);
    }

    static void Dump(byte[] buf, uint n, ref int count)
    {
        count++;
        if (_changedOnly)
        {
            var cur = new byte[n];
            Array.Copy(buf, cur, n);
            if (_lastReport != null && cur.AsSpan().SequenceEqual(_lastReport))
            {
                return;
            }
            _lastReport = cur;
        }
        var hex = BitConverter.ToString(buf, 0, (int)Math.Min(n, 32));
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] report #{count} len={n}: {hex}");
    }
}
