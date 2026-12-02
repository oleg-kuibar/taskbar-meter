using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

struct Reading
{
    public readonly string Label, Value;
    public readonly float Load;
    public Reading(string label, string value, float load) { Label = label; Value = value; Load = Math.Max(0f, Math.Min(100f, load)); }
}

class Meter : Form
{
    [StructLayout(LayoutKind.Sequential)]
    struct MemoryStatus { public uint Length, Load; public ulong TotalPhys, AvailPhys, TotalPage, AvailPage, TotalVirtual, AvailVirtual, AvailExtended; }
    struct RECT { public int Left, Top, Right, Bottom; }
    struct POINT { public int X, Y; }
    struct SIZE { public int Cx, Cy; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
    [StructLayout(LayoutKind.Sequential)]
    struct BITMAPINFOHEADER { public uint Size; public int Width, Height; public ushort Planes, BitCount; public uint Compression, SizeImage; public int XPelsPerMeter, YPelsPerMeter; public uint ClrUsed, ClrImportant; }
    [StructLayout(LayoutKind.Sequential)]
    struct APPBARDATA { public int Size; public IntPtr Window; public uint CallbackMessage, Edge; public RECT Rect; public IntPtr Param; }

    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("user32.dll")] static extern IntPtr FindWindow(string className, string title);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out RECT rect);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder name, int max);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr window, IntPtr dc);
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr window, IntPtr dstDc, IntPtr dstPoint, ref SIZE size, IntPtr srcDc, ref POINT srcPoint, int colorKey, ref BLENDFUNCTION blend, int flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
    [DllImport("user32.dll")] static extern bool RegisterShellHookWindow(IntPtr window);
    [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(uint message, ref APPBARDATA data);
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER header, uint usage, out IntPtr bits, IntPtr section, uint offset);

    const int WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8, WS_EX_LAYERED = 0x80000;
    const int WM_NCLBUTTONDOWN = 0xA1, HTCAPTION = 2, ULW_ALPHA = 2, HSHELL_WINDOWCREATED = 1, HSHELL_WINDOWDESTROYED = 2;
    const byte AC_SRC_ALPHA = 1;
    const uint SWP_NOSIZE_NOMOVE_NOACTIVATE = 0x13, ABM_GETSTATE = 4, ABM_GETTASKBARPOS = 5, ABE_TOP = 1, ABE_BOTTOM = 3, ABS_AUTOHIDE = 1;
    static readonly IntPtr HWND_TOPMOST = new IntPtr(-1), DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);
    static readonly int ShellHookMessage = RegisterWindowMessage("SHELLHOOK");
    const string ExplorerAdvancedKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    static readonly TimeSpan SettleDelay = TimeSpan.FromSeconds(1), RescanInterval = TimeSpan.FromSeconds(10);

    const int Gap = 8, Inset = 12, CellWidth = 84, CellGap = 16, MeterWidth = 2 * Inset + 3 * CellWidth + 2 * CellGap;
    const double BarThickness = 4, LabelSize = 11, ValueSize = 13.5;
    static readonly Typeface LabelFace = new Typeface(new FontFamily("Segoe UI Variable Small, Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    static readonly Typeface ValueFace = new Typeface(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    static readonly Brush HitTestable = Frozen(Color.FromArgb(1, 0, 0, 0));
    static readonly Brush LabelBrush = Frozen(Color.FromArgb(150, 255, 255, 255));
    static readonly Brush ValueBrush = Frozen(Colors.White);
    static readonly Pen TrackPen = RoundPen(Color.FromArgb(40, 255, 255, 255));
    static readonly Pen CalmPen = RoundPen(Color.FromRgb(96, 205, 255));
    static readonly Pen BusyPen = RoundPen(Color.FromRgb(255, 196, 0));
    static readonly Pen HotPen = RoundPen(Color.FromRgb(255, 99, 99));

    readonly Timer timer = new Timer { Interval = 1000 };
    readonly Timer autoHideTimer = new Timer { Interval = 100 };
    readonly PerformanceCounterCategory gpuEngines = new PerformanceCounterCategory("GPU Engine");
    double scale = 1;
    Dictionary<string, CounterSample> lastGpuSamples = new Dictionary<string, CounterSample>();
    long lastIdle, lastTotal;
    Reading[] readings;
    RenderTargetBitmap frame;
    string placedLayout;
    DateTime scanAt;
    bool dragged;

    Meter()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ContextMenuStrip = new ContextMenuStrip();
        ContextMenuStrip.Items.Add("Exit", null, delegate { Close(); });
        MouseDown += (sender, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            System.Drawing.Point start = Location;
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, new IntPtr(HTCAPTION), IntPtr.Zero);
            dragged |= Location != start;
        };
        timer.Tick += delegate { UpdateReadings(); };
        autoHideTimer.Tick += delegate { ShowReadings(false); };
    }

    static Brush Frozen(Color color)
    {
        SolidColorBrush brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    static Pen RoundPen(Color color)
    {
        Pen pen = new Pen(Frozen(color), BarThickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        pen.Freeze();
        return pen;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            p.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST | WS_EX_LAYERED;
            return p;
        }
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RegisterShellHookWindow(Handle);
        UpdateReadings();
        timer.Start();
    }

    protected override void WndProc(ref Message m)
    {
        int shellEvent = m.Msg == ShellHookMessage ? m.WParam.ToInt32() : 0;
        DateTime settled = DateTime.UtcNow + SettleDelay;
        if ((shellEvent == HSHELL_WINDOWCREATED || shellEvent == HSHELL_WINDOWDESTROYED) && scanAt > settled) scanAt = settled;
        base.WndProc(ref m);
    }

    bool FollowTaskbar()
    {
        if (dragged) return true;
        IntPtr taskbar = FindWindow("Shell_TrayWnd", null);
        APPBARDATA appBar = new APPBARDATA { Size = Marshal.SizeOf(typeof(APPBARDATA)), Window = taskbar };
        RECT r;
        if (taskbar == IntPtr.Zero || SHAppBarMessage(ABM_GETTASKBARPOS, ref appBar) == IntPtr.Zero || !GetWindowRect(taskbar, out r)) return false;
        autoHideTimer.Enabled = (SHAppBarMessage(ABM_GETSTATE, ref appBar).ToInt64() & ABS_AUTOHIDE) != 0;
        System.Drawing.Rectangle bar = System.Drawing.Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
        bool horizontal = appBar.Edge == ABE_TOP || appBar.Edge == ABE_BOTTOM;
        if (!horizontal || !Screen.FromHandle(taskbar).Bounds.Contains(bar)) return false;

        uint dpi = GetDpiForWindow(taskbar);
        string layout = string.Join(" ", taskbar, bar, dpi, Registry.GetValue(ExplorerAdvancedKey, "TaskbarAl", null));
        DateTime now = DateTime.UtcNow;
        if (layout == placedLayout && now < scanAt) return true;
        scanAt = now + (layout == placedLayout ? RescanInterval : SettleDelay);
        placedLayout = layout;
        scale = dpi / 96.0;
        int width = (int)Math.Ceiling(MeterWidth * scale);
        Bounds = new System.Drawing.Rectangle(FreeSpot(bar, TaskbarButtons(taskbar), width), bar.Top, width, bar.Height);
        return true;
    }

    static List<Rect> TaskbarButtons(IntPtr taskbar)
    {
        List<Rect> buttons = new List<Rect>();
        if (taskbar == IntPtr.Zero) return buttons;
        try
        {
            PropertyCondition isButton = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button);
            foreach (AutomationElement button in AutomationElement.FromHandle(taskbar).FindAll(TreeScope.Descendants, isButton))
            {
                Rect bounds = button.Current.BoundingRectangle;
                if (!bounds.IsEmpty) buttons.Add(bounds);
            }
        }
        catch (ElementNotAvailableException) { }
        return buttons;
    }

    int FreeSpot(System.Drawing.Rectangle bar, List<Rect> buttons, int width)
    {
        double margin = Math.Round(Gap * scale), leftmost = bar.Right;
        foreach (Rect button in buttons) leftmost = Math.Min(leftmost, button.Left);
        if (bar.Left + margin + width + margin <= leftmost) return (int)(bar.Left + margin);

        buttons.Sort((a, b) => b.Right.CompareTo(a.Right));
        double x = bar.Right - margin - width;
        foreach (Rect button in buttons)
        {
            if (button.Left >= x + width + margin) continue;
            if (button.Right + margin <= x) break;
            x = button.Left - margin - width;
        }
        return (int)Math.Max(bar.Left + margin, Math.Floor(x));
    }

    void UpdateReadings()
    {
        readings = new[] { CpuReading(), GpuReading(), RamReading() };
        ShowReadings(true);
    }

    void ShowReadings(bool redraw)
    {
        bool show = FollowTaskbar() && !ForegroundIsFullscreen();
        bool appearing = show && !Visible;
        Visible = show;
        if (!show || !(redraw || appearing)) return;
        SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOSIZE_NOMOVE_NOACTIVATE);
        Render();
        Present();
    }

    Reading CpuReading()
    {
        long idle, kernel, user;
        GetSystemTimes(out idle, out kernel, out user);
        long total = kernel + user;
        long totalDelta = total - lastTotal, idleDelta = idle - lastIdle;
        lastIdle = idle;
        lastTotal = total;
        int load = totalDelta <= 0 ? 0 : (int)Math.Round(100.0 * (totalDelta - idleDelta) / totalDelta);
        return new Reading("CPU", load + "%", load);
    }

    Reading GpuReading()
    {
        InstanceDataCollection samples;
        try { samples = gpuEngines.ReadCategory()["Utilization Percentage"]; }
        catch (Exception) { return new Reading("GPU", "n/a", 0); }
        if (samples == null) return new Reading("GPU", "n/a", 0);

        Dictionary<string, CounterSample> current = new Dictionary<string, CounterSample>();
        Dictionary<string, float> perEngine = new Dictionary<string, float>();
        foreach (InstanceData instance in samples.Values)
        {
            current[instance.InstanceName] = instance.Sample;
            CounterSample previous;
            if (!lastGpuSamples.TryGetValue(instance.InstanceName, out previous)) continue;
            int at = instance.InstanceName.IndexOf("luid_", StringComparison.Ordinal);
            string engine = at < 0 ? instance.InstanceName : instance.InstanceName.Substring(at);
            float sum;
            perEngine.TryGetValue(engine, out sum);
            perEngine[engine] = sum + CounterSample.Calculate(previous, instance.Sample);
        }
        lastGpuSamples = current;

        float busiest = 0;
        foreach (float load in perEngine.Values) busiest = Math.Max(busiest, load);
        int rounded = (int)Math.Round(Math.Min(100f, busiest));
        return new Reading("GPU", rounded + "%", rounded);
    }

    static Reading RamReading()
    {
        MemoryStatus status = new MemoryStatus { Length = (uint)Marshal.SizeOf(typeof(MemoryStatus)) };
        if (!GlobalMemoryStatusEx(ref status)) return new Reading("RAM", "n/a", 0);
        double usedGb = (status.TotalPhys - status.AvailPhys) / 1073741824.0;
        return new Reading("RAM", usedGb.ToString("0.0", CultureInfo.InvariantCulture) + " GB", status.Load);
    }

    bool ForegroundIsFullscreen()
    {
        IntPtr foreground = GetForegroundWindow();
        if (foreground == IntPtr.Zero || foreground == Handle) return false;
        StringBuilder className = new StringBuilder(64);
        GetClassName(foreground, className, className.Capacity);
        string name = className.ToString();
        if (name == "Progman" || name == "WorkerW" || name == "Shell_TrayWnd") return false;
        RECT r;
        if (!GetWindowRect(foreground, out r)) return false;
        System.Drawing.Rectangle screen = Screen.FromHandle(Handle).Bounds;
        return r.Left <= screen.Left && r.Top <= screen.Top && r.Right >= screen.Right && r.Bottom >= screen.Bottom;
    }

    static Pen LoadPen(float load)
    {
        return load < 60 ? CalmPen : load < 85 ? BusyPen : HotPen;
    }

    static FormattedText Typeset(string text, Typeface face, double size, Brush brush)
    {
        return new FormattedText(text, CultureInfo.InvariantCulture, System.Windows.FlowDirection.LeftToRight, face, size, brush, 1.0);
    }

    double Snap(double dips)
    {
        return Math.Round(dips * scale) / scale;
    }

    void Render()
    {
        DrawingVisual visual = new DrawingVisual();
        TextOptions.SetTextFormattingMode(visual, TextFormattingMode.Display);
        TextOptions.SetTextRenderingMode(visual, TextRenderingMode.Grayscale);
        double width = Width / scale, height = Height / scale;
        double baseline = Snap(height / 2 + 1), barY = Snap(height / 2 + 9);
        using (DrawingContext dc = visual.RenderOpen())
        {
            dc.DrawRectangle(HitTestable, null, new Rect(0, 0, width, height));
            for (int i = 0; i < readings.Length; i++)
            {
                Reading reading = readings[i];
                double left = Inset + i * (CellWidth + CellGap);
                FormattedText label = Typeset(reading.Label, LabelFace, LabelSize, LabelBrush);
                FormattedText value = Typeset(reading.Value, ValueFace, ValueSize, ValueBrush);
                dc.DrawText(label, new System.Windows.Point(left, Snap(baseline - label.Baseline)));
                dc.DrawText(value, new System.Windows.Point(Snap(left + CellWidth - value.WidthIncludingTrailingWhitespace), Snap(baseline - value.Baseline)));

                double start = left + BarThickness / 2, end = left + CellWidth - BarThickness / 2;
                dc.DrawLine(TrackPen, new System.Windows.Point(start, barY), new System.Windows.Point(end, barY));
                if (reading.Load >= 1)
                    dc.DrawLine(LoadPen(reading.Load), new System.Windows.Point(start, barY), new System.Windows.Point(start + (end - start) * reading.Load / 100, barY));
            }
        }
        if (frame == null || frame.PixelWidth != Width || frame.PixelHeight != Height || frame.DpiX != 96 * scale)
            frame = new RenderTargetBitmap(Width, Height, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        frame.Clear();
        frame.Render(visual);
    }

    void Present()
    {
        int stride = Width * 4;
        BITMAPINFOHEADER header = new BITMAPINFOHEADER { Size = (uint)Marshal.SizeOf(typeof(BITMAPINFOHEADER)), Width = Width, Height = -Height, Planes = 1, BitCount = 32 };
        IntPtr screenDc = GetDC(IntPtr.Zero);
        IntPtr memoryDc = CreateCompatibleDC(screenDc);
        IntPtr bits;
        IntPtr dib = CreateDIBSection(memoryDc, ref header, 0, out bits, IntPtr.Zero, 0);
        frame.CopyPixels(Int32Rect.Empty, bits, stride * Height, stride);
        IntPtr previous = SelectObject(memoryDc, dib);
        SIZE size = new SIZE { Cx = Width, Cy = Height };
        POINT origin = new POINT();
        BLENDFUNCTION blend = new BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = AC_SRC_ALPHA };
        UpdateLayeredWindow(Handle, screenDc, IntPtr.Zero, ref size, memoryDc, ref origin, 0, ref blend, ULW_ALPHA);
        SelectObject(memoryDc, previous);
        DeleteObject(dib);
        DeleteDC(memoryDc);
        ReleaseDC(IntPtr.Zero, screenDc);
    }

    [STAThread]
    static void Main()
    {
        bool firstInstance;
        using (new System.Threading.Mutex(true, "TaskbarMeter.SingleInstance", out firstInstance))
        {
            if (!firstInstance) return;
            SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.Run(new Meter());
        }
    }
}
