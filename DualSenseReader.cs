using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace ControllerMouse;

/// <summary>
/// Reads a Sony DualSense (PS5) controller through raw HID (USB report 0x01) and exposes its
/// state in the same <see cref="XInputGamepad"/> shape the mapping engine already uses, so every
/// mouse / keyboard mapping works on the DualSense as well as on an XInput controller.
/// </summary>
internal sealed class DualSenseReader
{
    private const ushort SonyVendorId = 0x054C;
    private const ushort DualSenseProductId = 0x0CE6;

    private const uint GENERIC_READ = 0x80000000;
    private const uint FILE_SHARE_RW = 0x3;
    private const uint OPEN_EXISTING = 3;
    private const uint FILE_FLAG_OVERLAPPED = 0x40000000;
    private const int ERROR_IO_PENDING = 997;

    private const uint DIGCF_PRESENT = 0x2;
    private const uint DIGCF_DEVICEINTERFACE = 0x10;
    private static readonly Guid HidInterfaceGuid = new("4d1e55b2-f16f-11cf-88cb-001111000030");

    private readonly Thread _thread;
    private readonly double _stickBoost;
    private readonly object _sync = new();
    private readonly ConcurrentQueue<string> _swipes = new();

    // Touchpad swipe detection (point 1).
    private bool _touchActive;
    private bool _touchFired;
    private int _touchStartX;
    private int _touchStartY;
    private long _lastSwipeMs;
    private XInputGamepad _latest;
    private volatile bool _connected;
    private volatile bool _running = true;
    private IntPtr _handle = new(-1);

    public bool Connected => _connected;

    /// <summary>Pops the next recognised touchpad swipe ("Up" / "Down" / "Left" / "Right"), if any.</summary>
    public bool TryDequeueSwipe(out string direction) => _swipes.TryDequeue(out direction!);

    public DualSenseReader(double stickBoost)
    {
        _stickBoost = stickBoost;
        _thread = new Thread(Loop) { IsBackground = true, Name = "DualSenseReader" };
        _thread.Start();
    }

    public XInputGamepad GetState()
    {
        lock (_sync)
        {
            return _latest;
        }
    }

    public void Dispose()
    {
        _running = false;
        IntPtr h = _handle;
        if (h != new IntPtr(-1))
        {
            CancelIo(h);
        }
        _thread.Join(800);
    }

    private void Loop()
    {
        while (_running)
        {
            string? path = FindDevicePath();
            if (path == null)
            {
                _connected = false;
                Thread.Sleep(800);
                continue;
            }

            IntPtr h = CreateFileW(path, GENERIC_READ, FILE_SHARE_RW, IntPtr.Zero, OPEN_EXISTING, FILE_FLAG_OVERLAPPED, IntPtr.Zero);
            if (h == new IntPtr(-1))
            {
                _connected = false;
                Thread.Sleep(500);
                continue;
            }

            _handle = h;
            _connected = true;
            IntPtr evt = CreateEventW(IntPtr.Zero, false, false, null);
            var ov = new NativeOverlapped { EventHandle = evt };
            var buf = new byte[64];

            try
            {
                while (_running)
                {
                    ResetEvent(evt);
                    ov.InternalLow = IntPtr.Zero;
                    ov.InternalHigh = IntPtr.Zero;
                    ov.OffsetLow = 0;
                    ov.OffsetHigh = 0;

                    bool ok = ReadFile(h, buf, (uint)buf.Length, out uint read, ref ov);
                    if (ok)
                    {
                        Parse(buf, read);
                        continue;
                    }

                    int err = Marshal.GetLastWin32Error();
                    if (err != ERROR_IO_PENDING)
                    {
                        break; // device removed or I/O error
                    }

                    uint w = WaitForSingleObject(evt, 500);
                    if (w == 0)
                    {
                        if (GetOverlappedResult(h, ref ov, out uint n, false))
                        {
                            Parse(buf, n);
                        }
                    }
                }
            }
            finally
            {
                CancelIo(h);
                CloseHandle(evt);
                CloseHandle(h);
                _handle = new IntPtr(-1);
                _connected = false;
            }

            if (_running)
            {
                Thread.Sleep(300);
            }
        }
    }

    private void Parse(byte[] buf, uint len)
    {
        // USB input report: ID 0x01, 64 bytes.
        //   1..4 : LX, LY, RX, RY (0..255, center 128; Y grows downward)
        //   5,6  : L2, R2 analog
        //   8    : low nibble = D-pad (0=N,1=NE,..,7=NW,8=neutral), high nibble = square/cross/circle/triangle
        //   9    : L1 R1 L2 R2 Create Options L3 R3 (bits 0..7)
        //   10   : PS, touchpad click, mute (bits 0..2)
        if (len < 11 || buf[0] != 0x01)
        {
            return;
        }

        byte b0 = buf[8];
        byte b1 = buf[9];
        ushort buttons = 0;

        int dpad = b0 & 0x0F;
        if (dpad == 0 || dpad == 7 || dpad == 1) buttons |= XInputButtons.DPadUp;
        if (dpad == 2 || dpad == 1 || dpad == 3) buttons |= XInputButtons.DPadRight;
        if (dpad == 4 || dpad == 3 || dpad == 5) buttons |= XInputButtons.DPadDown;
        if (dpad == 6 || dpad == 5 || dpad == 7) buttons |= XInputButtons.DPadLeft;

        if ((b0 & 0x10) != 0) buttons |= XInputButtons.X; // square
        if ((b0 & 0x20) != 0) buttons |= XInputButtons.A; // cross
        if ((b0 & 0x40) != 0) buttons |= XInputButtons.B; // circle
        if ((b0 & 0x80) != 0) buttons |= XInputButtons.Y; // triangle

        if ((b1 & 0x01) != 0) buttons |= XInputButtons.LeftShoulder;  // L1
        if ((b1 & 0x02) != 0) buttons |= XInputButtons.RightShoulder; // R1
        if ((b1 & 0x10) != 0) buttons |= XInputButtons.Back;   // Create
        if ((b1 & 0x20) != 0) buttons |= XInputButtons.Start;  // Options
        if ((b1 & 0x40) != 0) buttons |= XInputButtons.LeftThumb;  // L3
        if ((b1 & 0x80) != 0) buttons |= XInputButtons.RightThumb; // R3

        byte b2 = buf[10];
        if ((b2 & 0x02) != 0) buttons |= XInputButtons.Touchpad; // touchpad click
        if ((b2 & 0x04) != 0) buttons |= XInputButtons.Mute;     // mute button
        // b2 bit0 = PS button: not mapped

        // Touchpad point 1: byte 33 = contact id (bit7 set = not touching),
        // bytes 34..36 = x/y packed (x: 0..1919, y: 0..943, y grows downward).
        if (len >= 37)
        {
            bool touching = (buf[33] & 0x80) == 0;
            int tx = buf[34] | ((buf[35] & 0x0F) << 8);
            int ty = (buf[35] >> 4) | (buf[36] << 4);
            UpdateTouch(touching, tx, ty);
        }

        var g = new XInputGamepad
        {
            sThumbLX = ScaleX(buf[1]),
            sThumbLY = ScaleY(buf[2]),
            sThumbRX = ScaleX(buf[3]),
            sThumbRY = ScaleY(buf[4]),
            bLeftTrigger = buf[5],
            bRightTrigger = buf[6],
            wButtons = buttons,
        };

        lock (_sync)
        {
            _latest = g;
        }
    }

    // DualSense stick axes are 0..255 (center 128). A gain above 1.0 makes the stick reach
    // full speed earlier (values saturate at the XInput limit); 1.0 matches the Xbox range.
    private const double AxisUnit = 258;

    private short ScaleX(byte v) => (short)Math.Clamp((v - 128) * AxisUnit * _stickBoost, -32768, 32767);

    private short ScaleY(byte v) => (short)Math.Clamp((128 - v) * AxisUnit * _stickBoost, -32768, 32767);

    private void UpdateTouch(bool touching, int x, int y)
    {
        if (!touching)
        {
            _touchActive = false;
            _touchFired = false;
            return;
        }

        if (!_touchActive)
        {
            _touchActive = true;
            _touchFired = false;
            _touchStartX = x;
            _touchStartY = y;
            return;
        }

        if (_touchFired)
        {
            return;
        }

        int dx = x - _touchStartX;
        int dy = y - _touchStartY;
        int adx = Math.Abs(dx);
        int ady = Math.Abs(dy);

        // Swipe thresholds: ~16% of the pad width (1920) / ~19% of its height (943).
        const int swipeX = 300;
        const int swipeY = 180;
        if (adx < swipeX && ady < swipeY)
        {
            return;
        }

        _touchFired = true;
        string dir = adx >= ady
            ? (dx > 0 ? "Right" : "Left")
            : (dy < 0 ? "Up" : "Down"); // y grows downward, so smaller y = finger moved up

        long now = Environment.TickCount64;
        if (now - _lastSwipeMs >= 250)
        {
            _lastSwipeMs = now;
            _swipes.Enqueue(dir);
        }
    }

    private static string? FindDevicePath()
    {
        Guid guid = HidInterfaceGuid;
        IntPtr set = SetupDiGetClassDevs(ref guid, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
        if (set == new IntPtr(-1))
        {
            return null;
        }

        try
        {
            var ifData = new SP_DEVICE_INTERFACE_DATA { cbSize = (uint)Marshal.SizeOf<SP_DEVICE_INTERFACE_DATA>() };
            for (uint i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref guid, i, ref ifData); i++)
            {
                SetupDiGetDeviceInterfaceDetail(set, ref ifData, IntPtr.Zero, 0, out uint required, IntPtr.Zero);
                if (required == 0)
                {
                    continue;
                }

                IntPtr detail = Marshal.AllocHGlobal((int)required);
                try
                {
                    // cbSize of SP_DEVICE_INTERFACE_DETAIL_DATA_W (the path string starts at offset 4).
                    Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 5);
                    if (!SetupDiGetDeviceInterfaceDetail(set, ref ifData, detail, required, out _, IntPtr.Zero))
                    {
                        continue;
                    }

                    string? path = Marshal.PtrToStringUni(detail + 4);
                    if (path == null ||
                        !path.Contains("vid_054c", StringComparison.OrdinalIgnoreCase) ||
                        !path.Contains("pid_0ce6", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    IntPtr h = CreateFileW(path, 0, FILE_SHARE_RW, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
                    if (h == new IntPtr(-1))
                    {
                        continue;
                    }

                    try
                    {
                        bool isPad = HidD_GetAttributes(h, out HIDD_ATTRIBUTES attr) &&
                                     attr.VendorID == SonyVendorId && attr.ProductID == DualSenseProductId &&
                                     IsGamepadCollection(h);
                        if (isPad)
                        {
                            return path;
                        }
                    }
                    finally
                    {
                        CloseHandle(h);
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(detail);
                }
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(set);
        }

        return null;
    }

    private static bool IsGamepadCollection(IntPtr h)
    {
        if (!HidD_GetPreparsedData(h, out IntPtr pre))
        {
            return false;
        }
        try
        {
            var caps = new byte[64];
            if (HidP_GetCaps(pre, caps) != 0x00110000) // HIDP_STATUS_SUCCESS
            {
                return false;
            }
            ushort usage = BitConverter.ToUInt16(caps, 0);
            ushort usagePage = BitConverter.ToUInt16(caps, 2);
            return usagePage == 0x01 && usage == 0x05; // Generic Desktop / Game Pad
        }
        finally
        {
            HidD_FreePreparsedData(pre);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVICE_INTERFACE_DATA
    {
        public uint cbSize;
        public Guid InterfaceClassGuid;
        public uint Flags;
        public UIntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HIDD_ATTRIBUTES
    {
        public uint Size;
        public ushort VendorID;
        public ushort ProductID;
        public ushort VersionNumber;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateFileW(string name, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr tmpl);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadFile(IntPtr h, byte[] buf, uint toRead, out uint read, ref NativeOverlapped ov);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetOverlappedResult(IntPtr h, ref NativeOverlapped ov, out uint transferred, bool wait);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CancelIo(IntPtr h);

    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] private static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateEventW(IntPtr attr, bool manualReset, bool initialState, string? name);
    [DllImport("kernel32.dll")] private static extern bool ResetEvent(IntPtr h);

    [DllImport("hid.dll")] private static extern bool HidD_GetAttributes(IntPtr h, out HIDD_ATTRIBUTES attr);
    [DllImport("hid.dll")] private static extern bool HidD_GetPreparsedData(IntPtr h, out IntPtr data);
    [DllImport("hid.dll")] private static extern bool HidD_FreePreparsedData(IntPtr data);
    [DllImport("hid.dll")] private static extern int HidP_GetCaps(IntPtr preparsed, byte[] caps);

    [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator, IntPtr hwndParent, uint flags);
    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInterfaces(IntPtr devInfo, IntPtr deviceInfoData, ref Guid interfaceClassGuid, uint memberIndex, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData);
    [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr devInfo, ref SP_DEVICE_INTERFACE_DATA interfaceData, IntPtr detailData, uint detailSize, out uint requiredSize, IntPtr deviceInfoData);
    [DllImport("setupapi.dll")] private static extern bool SetupDiDestroyDeviceInfoList(IntPtr devInfo);
}
