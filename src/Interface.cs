using System.Collections.Generic;
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using Microsoft.Web.WebView2.WinForms;

public partial class WindowShelf : Form
{

    WebView2 ui = new WebView2();
    bool ready;
    string view = "home", previous = "home";
    Slot prior;
    // WebView uses CSS pixels. Explorer reserves physical pixels.
    int barHeight = 48;
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
    int ToolbarHeight => Math.Max(32, (int)Math.Ceiling(GetDpiForWindow(Handle) / 3.0));
    List<IntPtr> candidates = new List<IntPtr>();
    Screen[] monitors;
    System.Web.Script.Serialization.JavaScriptSerializer json = new System.Web.Script.Serialization.JavaScriptSerializer();
    void Toast(string text)
    {
        if (ready)
            ui.CoreWebView2.PostWebMessageAsJson(json.Serialize(new
            {
                toast = text
            }));
    }
    bool Startup()
    {
        return Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\" + RunKey, "WindowShelf", null) != null;
    }
    void Render()
    {
        if (!ready || done)
            return;
        if (view != "settings" || monitors == null)
            monitors = Screen.AllScreens;
        int idx = Math.Max(0, Array.FindIndex(monitors, s => s.DeviceName == device));
        var displays = Array.ConvertAll(monitors, s => new { name = "Display " + s.DeviceName.Replace(@"\\.\DISPLAY", "") + "   ·   " + s.Bounds.Width + " × " + s.Bounds.Height + (s.Primary ? "   (Primary)" : ""), w = s.Bounds.Width, h = s.WorkingArea.Height });
        var windows = new List<object>();
        if (view == "pick")
        {
            candidates.Clear();
            EnumWindows(delegate (IntPtr h, IntPtr unused)
            {
                if (Eligible(h) && !test && !slots.Exists(s => s.h == h))
                {
                    int pid;
                    GetWindowThreadProcessId(h, out pid);
                    try
                    {
                        using (var p = System.Diagnostics.Process.GetProcessById(pid))
                        {
                            windows.Add(new
                            {
                                title = Caption(h),
                                app = p.ProcessName
                            });
                            candidates.Add(h);
                        }
                    }
                    catch { }
                }
                return true;
            }, IntPtr.Zero);
        }
        ui.CoreWebView2.PostWebMessageAsJson(json.Serialize(new
        {
            view,
            windows,
            displays,
            screen = idx,
            toolbar = ToolbarHeight,
            side = edge / 2,
            mode = prefs.mode,
            custom = prefs.width,
            width = Width,
            height = Height - barHeight,
            startup = Startup(),
            remember = prefs.remember,
            keys = prefs.keys,
            drag = prefs.drag,
            missing,
            waiting = pending.Count,
            tabs = slots.ConvertAll(s => s.caption),
            index = slots.IndexOf(current),
            url = web.Source == null || web.Source.AbsoluteUri == "about:blank" ? "" : web.Source.AbsoluteUri
        }));
    }
    // Clip the form to its toolbar so external windows keep normal input and focus.
    void RefreshSurface()
    {
        if (current != null)
            view = "app";
        else if (view == "app")
            view = "home";
        editing = view == "settings" || view == "pick";
        web.Bounds = new Rectangle(0, barHeight, Width, Height - barHeight);
        web.Visible = view == "web";
        if (web.Visible)
            web.BringToFront();
        var old = Region;
        Region = current == null ? null : new Region(new Rectangle(0, 0, Width, barHeight));
        if (old != null)
            old.Dispose();
        Render();
    }
    void Page(string name)
    {
        if (!editing)
        {
            previous = view;
            prior = current;
        }
        if (current != null && current.Valid())
            ShowWindowAsync(current.h, 7);
        current = null;
        view = name;
        RefreshSurface();
        Activate();
    }
    void Back()
    {
        if (editing && prior != null && slots.Contains(prior))
            SelectSlot(prior);
        else
            Page(editing && previous == "web" ? "web" : "home");
    }
    void OpenSettings()
    {
        ResumeDock();
        Page("settings");
    }
    void Navigate(string input)
    {
        input = input.Trim();
        if (input == "")
            return;
        Uri url;
        if (File.Exists(input))
            input = new Uri(Path.GetFullPath(input)).AbsoluteUri;
        else if (!input.Contains("://"))
            input = (input.StartsWith("localhost") || input.StartsWith("127.0.0.1") ? "http://" : "https://") + input;
        if (!Uri.TryCreate(input, UriKind.Absolute, out url) || !(url.Scheme == "http" || url.Scheme == "https" || url.IsFile))
        {
            Toast("Enter a valid address or HTML file.");
            return;
        }
        prefs.url = prefs.remember && url.UserInfo == "" ? url.AbsoluteUri : "";
        web.Source = url;
        Page("web");
        web.Focus();
    }
    void Command(string raw)
    {
        try
        {
            var msg = json.Deserialize<Dictionary<string, object>>(raw);
            var data = msg["data"];
            switch ((string)msg["cmd"])
            {
                case "ready":
                    ready = true;
                    RefreshSurface();
                    break;
                case "settings":
                    OpenSettings();
                    break;
                case "pick":
                    Page("pick");
                    break;
                case "home":
                    Page("home");
                    break;
                case "back":
                    Back();
                    break;
                case "web":
                    Page("web");
                    break;
                case "slot":
                    SelectSlot(slots[(int)data]);
                    break;
                case "attach":
                    Attach(candidates[(int)data]);
                    if (current == null)
                    {
                        Render();
                        Toast("Window unavailable. Choose another window.");
                    }
                    break;
                case "release":
                    if (current != null)
                        Detach(current);
                    break;
                case "pause":
                    PauseDock();
                    break;
                case "exit":
                    Close();
                    break;
                case "retry":
                    Reconnect();
                    Render();
                    break;
                case "clear":
                    pending.Clear();
                    SavePrefs();
                    Page("home");
                    Toast("Unmatched windows removed.");
                    break;
                case "url":
                    Navigate((string)data);
                    break;
                case "file":
                    using (var picker = new OpenFileDialog { Filter = "HTML files|*.html;*.htm" })
                        if (picker.ShowDialog(this) == DialogResult.OK)
                            Navigate(picker.FileName);
                    break;
                case "apply":
                    var d = (Dictionary<string, object>)data;
                    if (!test && Startup() != (bool)d["startup"])
                        using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey))
                        {
                            if ((bool)d["startup"])
                                key.SetValue("WindowShelf", "\"" + Application.ExecutablePath + "\"");
                            else
                                key.DeleteValue("WindowShelf", false);
                        }
                    prefs.display = device = monitors[(int)d["screen"]].DeviceName;
                    edge = (int)d["side"] * 2;
                    prefs.width = Convert.ToInt32(d["custom"]);
                    prefs.mode = (string)d["mode"];
                    prefs.keys = (bool)d["keys"];
                    prefs.drag = (bool)d["drag"];
                    prefs.remember = (bool)d["remember"];
                    if (!prefs.remember)
                        pending.Clear();
                    ShortcutKeys();
                    Place();
                    Back();
                    SavePrefs();
                    Toast(missing > 0 ? missing + " shortcuts unavailable." : "Settings applied");
                    break;
            }
        }
        catch (Exception e)
        {
            Toast(e.Message);
        }
    }


}
