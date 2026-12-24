using System.Collections.Generic;
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using Microsoft.Web.WebView2.WinForms;

public partial class WindowShelf : Form
{

    public class Prefs
    {
        public string display = "", url = "", mode = "9:16";
        public int side = 0, width = 1000, selected = -1;
        public bool remember = true, keys = true, drag = true;
        public List<string> apps = new List<string>();
    }
    Prefs prefs = new Prefs();
    string folder;
    string Config
    {
        get
        {
            return Path.Combine(folder, "settings.xml");
        }
    }
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    NotifyIcon tray = new NotifyIcon();

    bool paused, editing, done, loading;
    int missing;
    List<string> pending = new List<string>();
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr w, int id, int mods, int key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr w, int id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string name);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr w, int msg, IntPtr a, IntPtr b);
    void LoadPrefs()
    {
        folder = test ? Path.GetDirectoryName(log) : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WindowShelf");
        Directory.CreateDirectory(folder);
        try
        {
            using (var f = File.OpenRead(Config))
                prefs = (Prefs)new System.Xml.Serialization.XmlSerializer(typeof(Prefs)).Deserialize(f);
        }
        catch { }
        if (prefs.display != "")
            device = prefs.display;
        edge = prefs.side == 2 ? 2 : 0;
        if (prefs.remember)
            pending.AddRange(prefs.apps);
    }
    // Keep raw titles out of settings. Only unique matches are restored.
    string MatchKey(IntPtr h)
    {
        try
        {
            int p;
            GetWindowThreadProcessId(h, out p);
            using (var proc = System.Diagnostics.Process.GetProcessById(p))
            using (var digest = System.Security.Cryptography.SHA256.Create())
            {
                return Convert.ToBase64String(digest.ComputeHash(System.Text.Encoding.UTF8.GetBytes(proc.ProcessName + "|" + Caption(h))));
            }
        }
        catch
        {
            return "";
        }
    }
    void SavePrefs()
    {
        if (loading || done)
            return;
        try
        {
            prefs.side = edge;
            prefs.apps.Clear();
            prefs.selected = -1;
            if (prefs.remember)
            {
                foreach (var s in slots)
                    if (s.Valid())
                    {
                        string k = MatchKey(s.h);
                        if (k == "")
                            continue;
                        if (s == current)
                            prefs.selected = prefs.apps.Count;
                        prefs.apps.Add(k);
                    }
                prefs.apps.AddRange(pending);
            }
            else
                prefs.url = "";
            using (var f = File.Create(Config + ".tmp"))
                new System.Xml.Serialization.XmlSerializer(typeof(Prefs)).Serialize(f, prefs);
            if (File.Exists(Config))
                File.Replace(Config + ".tmp", Config, null);
            else
                File.Move(Config + ".tmp", Config);
        }
        catch (Exception e)
        {
            Toast("Could not save settings. " + e.Message);
        }
    }
    void Reconnect()
    {
        if (pending.Count == 0 || paused || editing)
            return;
        var matches = new Dictionary<string, IntPtr>();
        EnumWindows(delegate (IntPtr h, IntPtr unused)
        {
            if (Eligible(h) && !test && !slots.Exists(s => s.h == h))
            {
                string k = MatchKey(h);
                if (pending.Contains(k))
                    matches[k] = matches.ContainsKey(k) ? IntPtr.Zero : h;
            }
            return true;
        }, IntPtr.Zero);
        loading = true;
        Slot focus = current;
        foreach (string k in pending.ToArray())
        {
            IntPtr h;
            if (!matches.TryGetValue(k, out h) || h == IntPtr.Zero || pending.FindAll(t => t == k).Count != 1)
                continue;
            Attach(h);
            if (current != null && current.h == h)
            {
                if (prefs.selected == prefs.apps.IndexOf(k))
                    focus = current;
                pending.Remove(k);
            }
        }
        if (current != focus)
            SelectSlot(focus);
        loading = false;
    }

}
