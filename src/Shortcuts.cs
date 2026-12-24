using System.Collections.Generic;
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using Microsoft.Web.WebView2.WinForms;

public partial class WindowShelf : Form
{

    void ShortcutKeys()
    {
        missing = 0;
        for (int i = 0; i < 5; i++)
        {
            UnregisterHotKey(Handle, 700 + i);
            if (prefs.keys && !RegisterHotKey(Handle, 700 + i, 0x4003, new[] { (int)Keys.Right, (int)Keys.Left, (int)Keys.D, (int)Keys.Space, (int)Keys.Oemcomma }[i]))
                missing++;
        }
    }
    void Cycle(int step)
    {
        if (paused)
            ResumeDock();
        int index = (slots.IndexOf(current) + 1 + step + slots.Count + 1) % (slots.Count + 1);
        SelectSlot(index == 0 ? null : slots[index - 1]);
    }
    void PauseDock()
    {
        if (paused)
            return;
        SavePrefs();
        paused = true;
        watch.Stop();
        timer.Stop();
        foreach (var s in slots)
            Restore(s);
        if (registered)
        {
            registered = false;
            Bar b = Data();
            SHAppBarMessage(1, ref b);
        }
        positioned = false;
        Hide();
    }
    void ResumeDock()
    {
        if (!paused)
        {
            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;
            Activate();
            Fit(true);
            return;
        }
        paused = false;
        Show();
        Place();
        foreach (var s in slots)
            if (s.Valid() && s != current)
                ShowWindowAsync(s.h, 7);
        if (!editing)
            SelectSlot(current);
        watch.Start();
    }
    void Toggle()
    {
        if (paused)
            ResumeDock();
        else
            PauseDock();
    }
    void InitTray()
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        tray.Icon = Icon;
        tray.Text = "WindowShelf";
        tray.DoubleClick += delegate
        {
            Toggle();
        };
        var menu = new ContextMenuStrip();
        var toggle = menu.Items.Add("Pause dock", null, delegate
        {
            Toggle();
        });
        menu.Opening += delegate
        {
            toggle.Text = paused ? "Resume dock" : "Pause dock";
        };
        menu.Items.Add("Next tab", null, delegate
        {
            Cycle(1);
        });
        menu.Items.Add("Settings", null, delegate
        {
            OpenSettings();
        });
        menu.Items.Add("Reconnect saved windows", null, delegate
        {
            ResumeDock();
            SelectSlot(null);
            Reconnect();
        });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit WindowShelf", null, delegate
        {
            Close();
        });
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
    }

}
