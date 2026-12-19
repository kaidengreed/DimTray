using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// DimTray v4
// История: v1 - ползунок по ЛКМ; v2 - исправление сборки (build.bat, UTF-8);
//         v3 - меню ПКМ с пресетами 20/40/60/80%, ЛКМ переключает 100% <-> заданное значение;
//         v4 - затемнение поднимается поверх контекстных меню и полноэкранных окон (плеер).
// DimTray: ползунок яркости в трее без DDC/CI.
// Затемняет экран полупрозрачным чёрным окном поверх всего (клики проходят насквозь).

static class Program
{
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main()
    {
        bool created;
        using (var mutex = new Mutex(true, "DimTray_single_instance", out created))
        {
            if (!created) return;
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.Run(new TrayApp());
        }
    }
}

static class Native
{
    public delegate void WinEventProc(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);

    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr hWnd, uint cmd);
    [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint evMin, uint evMax, IntPtr hmod, WinEventProc proc, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);

    public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    public const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10;
    public const uint GW_HWNDPREV = 3;
}

class Overlay : Form
{
    public Overlay(Rectangle bounds)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.Black;
        TopMost = true;
        Bounds = bounds;
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            // LAYERED | TRANSPARENT (клики насквозь) | TOOLWINDOW | NOACTIVATE
            cp.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000;
            return cp;
        }
    }
}

class Popup : Form
{
    public TrackBar Slider;
    Label label;
    public DateTime LastHidden = DateTime.MinValue;

    public Popup(int value, Action<int> onChange)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = Color.FromArgb(44, 44, 44);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10f);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(300, 70);

        label = new Label();
        label.AutoSize = false;
        label.TextAlign = ContentAlignment.MiddleLeft;
        label.SetBounds(16, 8, 268, 24);
        Controls.Add(label);

        Slider = new TrackBar();
        Slider.Minimum = 10;
        Slider.Maximum = 100;
        Slider.TickStyle = TickStyle.None;
        Slider.SmallChange = 1;
        Slider.LargeChange = 10;
        Slider.SetBounds(10, 32, 280, 30);
        Slider.Value = Math.Max(10, Math.Min(100, value));
        Slider.ValueChanged += delegate
        {
            label.Text = "Яркость: " + Slider.Value + "%";
            onChange(Slider.Value);
        };
        Controls.Add(Slider);
        label.Text = "Яркость: " + Slider.Value + "%";

        MouseWheel += delegate(object s, MouseEventArgs e)
        {
            int v = Slider.Value + (e.Delta > 0 ? 5 : -5);
            Slider.Value = Math.Max(Slider.Minimum, Math.Min(Slider.Maximum, v));
        };
        Deactivate += delegate { LastHidden = DateTime.Now; Hide(); };
        Paint += delegate(object s, PaintEventArgs e)
        {
            using (var p = new Pen(Color.FromArgb(90, 90, 90)))
                e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        };
    }
}

class TrayApp : ApplicationContext
{
    const string Version = "v4";
    const string RegPath = @"Software\DimTray";
    const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    NotifyIcon tray;
    Popup popup;
    List<Overlay> overlays = new List<Overlay>();
    List<ToolStripMenuItem> presetItems = new List<ToolStripMenuItem>();
    List<ToolStripMenuItem> targetItems = new List<ToolStripMenuItem>();
    ToolStripMenuItem targetCurrent;
    int brightness = 100;
    int target = 40;   // значение, которое ставит ЛКМ
    List<IntPtr> hooks = new List<IntPtr>();
    Native.WinEventProc hookProc;
    System.Windows.Forms.Timer pollTimer;
    System.Windows.Forms.Timer quickTimer;

    public TrayApp()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(RegPath))
                if (k != null)
                {
                    brightness = Convert.ToInt32(k.GetValue("Brightness", 100));
                    target = Convert.ToInt32(k.GetValue("Target", 40));
                }
        }
        catch { }
        brightness = Math.Max(10, Math.Min(100, brightness));
        target = Math.Max(10, Math.Min(90, target));

        popup = new Popup(brightness, SetBrightness);

        var menu = new ContextMenuStrip();

        var verItem = new ToolStripMenuItem("DimTray " + Version);
        verItem.Enabled = false;
        menu.Items.Add(verItem);
        menu.Items.Add(new ToolStripSeparator());

        var sliderItem = new ToolStripMenuItem("Ползунок яркости...");
        sliderItem.Click += delegate { ShowPopupSoon(); };
        menu.Items.Add(sliderItem);
        menu.Items.Add(new ToolStripSeparator());

        foreach (int v in new int[] { 20, 40, 60, 80, 100 })
        {
            int val = v;
            var it = new ToolStripMenuItem(v == 100 ? "100% (сброс)" : v + "%");
            it.Tag = val;
            it.Click += delegate { SetBrightness(val); };
            presetItems.Add(it);
            menu.Items.Add(it);
        }
        menu.Items.Add(new ToolStripSeparator());

        var targetMenu = new ToolStripMenuItem("Значение для левой кнопки");
        for (int v = 10; v <= 90; v += 10)
        {
            int val = v;
            var it = new ToolStripMenuItem(v + "%");
            it.Tag = val;
            it.Click += delegate { SetTarget(val); };
            targetItems.Add(it);
            targetMenu.DropDownItems.Add(it);
        }
        targetMenu.DropDownItems.Add(new ToolStripSeparator());
        targetCurrent = new ToolStripMenuItem("Взять текущую яркость");
        targetCurrent.Click += delegate { if (brightness < 100) SetTarget(brightness); };
        targetMenu.DropDownItems.Add(targetCurrent);
        menu.Items.Add(targetMenu);

        var auto = new ToolStripMenuItem("Запускать при входе в Windows");
        auto.Click += delegate { SetAutostart(!IsAutostart()); };
        menu.Items.Add(auto);
        menu.Items.Add(new ToolStripSeparator());

        var exit = new ToolStripMenuItem("Выход");
        exit.Click += delegate { Quit(); };
        menu.Items.Add(exit);

        menu.Opening += delegate
        {
            foreach (var it in presetItems) it.Checked = ((int)it.Tag == brightness);
            foreach (var it in targetItems) it.Checked = ((int)it.Tag == target);
            targetCurrent.Text = "Взять текущую яркость (" + brightness + "%)";
            targetCurrent.Enabled = brightness < 100;
            auto.Checked = IsAutostart();
        };

        tray = new NotifyIcon();
        tray.Icon = MakeIcon();
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
        UpdateTooltip();
        tray.MouseUp += delegate(object s, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) ToggleTarget();
        };

        SystemEvents.DisplaySettingsChanged += delegate { RebuildOverlays(); };
        RebuildOverlays();
        InstallHooks();
    }

    // ЛКМ: если экран затемнён - сброс на 100%, если 100% - ставим заданное значение
    void ToggleTarget()
    {
        if (brightness < 100) SetBrightness(100);
        else SetBrightness(target);
    }

    void SetTarget(int value)
    {
        target = Math.Max(10, Math.Min(90, value));
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(RegPath))
                k.SetValue("Target", target);
        }
        catch { }
        UpdateTooltip();
    }

    void UpdateTooltip()
    {
        tray.Text = "DimTray " + Version + ": ЛКМ - " + target + "% / 100%";
    }

    // небольшая задержка, чтобы закрывающееся меню не отняло фокус у ползунка
    void ShowPopupSoon()
    {
        var t = new System.Windows.Forms.Timer();
        t.Interval = 120;
        t.Tick += delegate { t.Stop(); t.Dispose(); ShowPopup(); };
        t.Start();
    }

    void ShowPopup()
    {
        var wa = Screen.PrimaryScreen.WorkingArea;
        popup.Location = new Point(wa.Right - popup.Width - 12, wa.Bottom - popup.Height - 12);
        popup.Show();
        popup.Activate();
    }

    // ---- v4: держим затемнение поверх всех окон ----

    bool IsOurOverlay(IntPtr h)
    {
        foreach (var o in overlays)
            if (o.IsHandleCreated && o.Handle == h) return true;
        return false;
    }

    void RaiseOverlays()
    {
        if (brightness >= 100) return;
        foreach (var o in overlays)
        {
            if (!o.Visible || !o.IsHandleCreated) continue;
            IntPtr h = o.Handle;
            IntPtr prev = Native.GetWindow(h, Native.GW_HWNDPREV);
            while (prev != IntPtr.Zero && IsOurOverlay(prev))
                prev = Native.GetWindow(prev, Native.GW_HWNDPREV);
            if (prev == IntPtr.Zero) continue;   // уже выше всех
            Native.SetWindowPos(h, Native.HWND_TOPMOST, 0, 0, 0, 0,
                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }
    }

    void OnWinEvent(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
    {
        if (ev == 0x8002 && idObject != 0) return;   // OBJECT_SHOW только для окон
        if (IsOurOverlay(hwnd)) return;
        RaiseOverlays();
        quickTimer.Stop();
        quickTimer.Start();                          // повторный подъём, когда окно уже показано
    }

    void InstallHooks()
    {
        hookProc = OnWinEvent;
        // 0x0003 - смена активного окна, 0x0006 - открылось меню, 0x8002 - показано окно
        hooks.Add(Native.SetWinEventHook(0x0003, 0x0003, IntPtr.Zero, hookProc, 0, 0, 0));
        hooks.Add(Native.SetWinEventHook(0x0006, 0x0006, IntPtr.Zero, hookProc, 0, 0, 0));
        hooks.Add(Native.SetWinEventHook(0x8002, 0x8002, IntPtr.Zero, hookProc, 0, 0, 0));

        quickTimer = new System.Windows.Forms.Timer();
        quickTimer.Interval = 40;
        quickTimer.Tick += delegate { quickTimer.Stop(); RaiseOverlays(); };

        pollTimer = new System.Windows.Forms.Timer();
        pollTimer.Interval = 200;
        pollTimer.Tick += delegate { RaiseOverlays(); };
        pollTimer.Start();
    }

    void RebuildOverlays()
    {
        foreach (var o in overlays) { o.Close(); o.Dispose(); }
        overlays.Clear();
        foreach (var s in Screen.AllScreens)
            overlays.Add(new Overlay(s.Bounds));
        Apply();
    }

    void SetBrightness(int value)
    {
        brightness = Math.Max(10, Math.Min(100, value));
        Apply();
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(RegPath))
                k.SetValue("Brightness", brightness);
        }
        catch { }
        if (popup.Slider.Value != brightness) popup.Slider.Value = brightness;
    }

    void Apply()
    {
        double opacity = (100 - brightness) / 100.0;
        foreach (var o in overlays)
        {
            if (brightness >= 100) { o.Hide(); continue; }
            o.Opacity = opacity;
            if (!o.Visible) o.Show();
        }
    }

    bool IsAutostart()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(RunPath))
            return k != null && k.GetValue("DimTray") != null;
    }

    void SetAutostart(bool on)
    {
        using (var k = Registry.CurrentUser.OpenSubKey(RunPath, true))
        {
            if (k == null) return;
            if (on) k.SetValue("DimTray", "\"" + Application.ExecutablePath + "\"");
            else k.DeleteValue("DimTray", false);
        }
    }

    Icon MakeIcon()
    {
        var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Color.White))
                g.FillEllipse(b, 9, 9, 14, 14);
            using (var p = new Pen(Color.White, 2.5f))
            {
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    float x1 = 16 + (float)Math.Cos(a) * 10, y1 = 16 + (float)Math.Sin(a) * 10;
                    float x2 = 16 + (float)Math.Cos(a) * 14, y2 = 16 + (float)Math.Sin(a) * 14;
                    g.DrawLine(p, x1, y1, x2, y2);
                }
            }
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    void Quit()
    {
        if (pollTimer != null) pollTimer.Stop();
        foreach (var h in hooks) Native.UnhookWinEvent(h);
        tray.Visible = false;
        foreach (var o in overlays) o.Close();
        ExitThread();
    }
}
