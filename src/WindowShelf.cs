using System.Collections.Generic;
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using Microsoft.Web.WebView2.WinForms;

public partial class WindowShelf : Form
{

    const int Callback = 0x8051;
    int explorer = RegisterWindowMessage("TaskbarCreated");
    bool registered, busy, test;
    string device;
    int edge = 0;
    WebView2 web = new WebView2();

    Timer timer = new Timer();
    string log = Path.Combine(Path.GetTempPath(), "WindowShelf-check", "result.txt");
    [STAThread]
    static void Main(string[] args)
    {
        SetProcessDpiAwarenessContext(new IntPtr(-4));
        bool first;
        using (var mutex = new System.Threading.Mutex(true, args.Length > 0 && args[0] == "--check" ? "Local\\WindowShelf.Preview" : "Local\\WindowShelf.SingleInstance", out first))
        {
            if (!first)
            {
                if (args.Length > 0)
                {
                    Environment.ExitCode = 2;
                    return;
                }
                var dest = FindWindow(null, "WindowShelf");
                if (dest != IntPtr.Zero)
                    PostMessage(dest, 0x8052, IntPtr.Zero, IntPtr.Zero);
                return;
            }
            Application.EnableVisualStyles();
            Application.Run(new WindowShelf(args.Length > 0 && args[0] == "--check"));
        }
    }
    WindowShelf(bool check)
    {
        test = check;
        Text = "WindowShelf";
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual;
        device = Screen.PrimaryScreen.DeviceName;
        Bounds = new Rectangle(Screen.PrimaryScreen.Bounds.Location, new Size(600, 600));
        BackColor = Color.FromArgb(19, 26, 34);
        ui.Dock = DockStyle.Fill;
        ui.DefaultBackgroundColor = BackColor;
        Controls.Add(ui);
        Controls.Add(web);
        web.Visible = false;
        LoadPrefs();
        watch.Interval = 100;
        watch.Tick += delegate
        {
            Poll();
        };
        timer.Interval = 250;
        timer.Tick += delegate
        {
            timer.Stop();
            Place();
        };
    }

    Bar Data()
    {
        return new Bar { size = Marshal.SizeOf(typeof(Bar)), hwnd = Handle, callback = Callback, edge = edge };
    }
    // Query Explorer before committing an edge reservation. Ignore reentrant notifications.
    void Place()
    {
        if (test)
        {
            Bounds = new Rectangle(Screen.PrimaryScreen.Bounds.Location, new Size(750, 850));
            barHeight = ToolbarHeight;
            RefreshSurface();
            return;
        }
        if (paused || busy || IsDisposed || Disposing)
            return;
        busy = true;
        try
        {
            Bar b = Data();
            if (!registered)
            {
                registered = SHAppBarMessage(0, ref b) != UIntPtr.Zero;
                if (!registered)
                    throw new Exception("Windows could not reserve this edge.");
            }
            Screen target = Array.Find(Screen.AllScreens, s => s.DeviceName == device) ?? Screen.PrimaryScreen;
            device = target.DeviceName;
            Rectangle r = target.Bounds;
            b.left = r.Left;
            b.right = r.Right;
            b.top = r.Top;
            b.bottom = r.Bottom;
            if (edge == 0)
                b.right = b.left + r.Width / 3;
            else
                b.left = b.right - r.Width / 3;
            SHAppBarMessage(2, ref b);
            int dx = 9, dy = 16;
            switch (prefs.mode)
            {
                case "10:16":
                    dx = 10;
                    break;
                case "3:4":
                    dx = 3;
                    dy = 4;
                    break;
                case "2:3":
                    dx = 2;
                    dy = 3;
                    break;
                case "1:1":
                    dx = 1;
                    dy = 1;
                    break;
            }
            int units = (b.bottom - b.top - ToolbarHeight) / dy;
            int width = Math.Min(r.Width * 7 / 10, Math.Max(350, prefs.mode == "Custom width" ? prefs.width : units * dx));
            if (edge == 0)
                b.right = b.left + width;
            else
                b.left = b.right - width;
            Rectangle next = Rectangle.FromLTRB(b.left, b.top, b.right, b.bottom);
            if (Bounds != next || barHeight != next.Height - units * dy || !positioned)
            {
                SHAppBarMessage(3, ref b);
                positioned = true;
                Bounds = Rectangle.FromLTRB(b.left, b.top, b.right, b.bottom);
                barHeight = Height - units * dy;

                RefreshSurface();
                Fit(false);
            }
        }
        finally
        {
            busy = false;
        }
    }
    bool positioned;
    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try
        {
            Place();
            if (!test)
            {
                InitTray();
                ShortcutKeys();
            }
            ui.CreationProperties = new CoreWebView2CreationProperties { UserDataFolder = Path.Combine(folder, "Interface") };
            web.CreationProperties = new CoreWebView2CreationProperties { UserDataFolder = Path.Combine(folder, "Profile") };
            await ui.EnsureCoreWebView2Async(null);
            await web.EnsureCoreWebView2Async(null);
            if (IsDisposed)
                return;
            // Only the embedded UI gets a command bridge. Websites run in a separate profile.
            var core = ui.CoreWebView2;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.NavigationStarting += (o, a) =>
            {
                if (ready || a.Uri != "about:blank" && !a.Uri.StartsWith("data:text/html"))
                    a.Cancel = true;
            };
            core.NewWindowRequested += (o, a) => a.Handled = true;
            core.WebMessageReceived += (o, a) =>
            {
                string raw = a.TryGetWebMessageAsString();
                BeginInvoke((Action)delegate
                {
                    Command(raw);
                });
            };
            web.CoreWebView2.SourceChanged += delegate
            {
                Render();
            };
            if (!test && prefs.remember && prefs.url != "")
                Navigate(prefs.url);
            using (var reader = new StreamReader(typeof(WindowShelf).Assembly.GetManifestResourceStream("Dock.html")))
                ui.NavigateToString(reader.ReadToEnd());
            if (!test)
                Reconnect();
            if (!paused && !test)
                watch.Start();
            if (test)
            {
                await System.Threading.Tasks.Task.Delay(1100);
                if (!ready)
                    throw new Exception("UI did not initialize.");
                await ui.ExecuteScriptAsync("document.querySelector('.hero button').click()");
                await System.Threading.Tasks.Task.Delay(350);
                if (view != "pick")
                    throw new Exception("Window picker failed.");
                OpenSettings();
                await System.Threading.Tasks.Task.Delay(350);
                if (await ui.ExecuteScriptAsync("Boolean(document.querySelector('#ratio'))") != "true")
                    throw new Exception("Settings did not render.");
                Page("web");
                await System.Threading.Tasks.Task.Delay(350);
                var measured = await ui.ExecuteScriptAsync("Math.round(document.querySelector('nav').getBoundingClientRect().bottom*devicePixelRatio)");
                if (Math.Abs(int.Parse(measured) - ToolbarHeight) > 1)
                    throw new Exception("Toolbar mismatch: " + measured);
                File.WriteAllText(log, "PASS toolbar " + measured);
                Close();
            }
        }
        catch (Exception ex)
        {
            if (test)
            {
                Environment.ExitCode = 1;
                File.WriteAllText(log, ex.ToString());
            }
            else if (!IsDisposed)
                MessageBox.Show(ex.Message);
            Close();
        }
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!paused && !test)
            SavePrefs();
        done = true;
        tray.Visible = false;
        tray.Dispose();
        for (int i = 0; i < 5; i++)
            UnregisterHotKey(Handle, 700 + i);
        watch.Stop();
        if (!paused)
            foreach (var s in slots)
                Restore(s);
        timer.Stop();
        if (registered)
        {
            registered = false;
            Bar b = Data();
            SHAppBarMessage(1, ref b);
        }
        base.OnFormClosing(e);
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x8052)
        {
            ResumeDock();
            return;
        }
        if (m.Msg == 0x312)
        {
            switch (m.WParam.ToInt32())
            {
                case 700:
                    Cycle(1);
                    break;
                case 701:
                    Cycle(-1);
                    break;
                case 702:
                    var h = GetForegroundWindow();
                    if (paused)
                        ResumeDock();
                    Attach(h);
                    break;
                case 703:
                    Toggle();
                    break;
                case 704:
                    OpenSettings();
                    break;
            }
            return;
        }
        if (m.Msg == 0x02E0 && registered)
            timer.Start();
        if (m.Msg == explorer && explorer != 0)
        {
            registered = false;
            positioned = false;
            timer.Start();
        }
        if (registered && !busy)
        {
            if ((m.Msg == Callback && m.WParam.ToInt32() == 1) || m.Msg == 126)
                timer.Start();
            if (m.Msg == 6)
            {
                Bar b = Data();
                SHAppBarMessage(6, ref b);
            }
        }
        base.WndProc(ref m);
    }

}
