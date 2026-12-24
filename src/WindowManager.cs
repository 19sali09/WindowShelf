using System.Collections.Generic;
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using Microsoft.Web.WebView2.WinForms;

public partial class WindowShelf : Form
{

    class Slot
    {
        public IntPtr h;
        public int pid;
        public Placement saved;
        public string caption = "";
        public bool Valid()
        {
            int p;
            return GetWindowThreadProcessId(h, out p) != 0 && p == pid;
        }
    }
    List<Slot> slots = new List<Slot>();
    Slot current;

    Timer watch = new Timer();
    IntPtr moving;
    bool dragging;
    int ticks;
    string Caption(IntPtr h)
    {
        var b = new System.Text.StringBuilder(256);
        GetWindowText(h, b, 256);
        return b.ToString();
    }
    static readonly int ownProcessId = System.Diagnostics.Process.GetCurrentProcess().Id;
    // Exclude owned dialogs, tool windows, cloaked windows and fixed-size apps.
    bool Eligible(IntPtr h)
    {
        int pid, cloak;
        GetWindowThreadProcessId(h, out pid);
        return h != IntPtr.Zero && pid != ownProcessId && IsWindowVisible(h) &&
          GetWindow(h, 4) == IntPtr.Zero && (GetWindowLong(h, -20) & 128) == 0 && (GetWindowLong(h, -16) & 0x40000) != 0 &&
          (DwmGetWindowAttribute(h, 14, out cloak, 4) != 0 || cloak == 0) && Caption(h).Length > 0;
    }

    void Attach(IntPtr h)
    {
        var prev = slots.Find(s => s.h == h);
        if (prev != null)
        {
            SelectSlot(prev);
            return;
        }
        if (!Eligible(h))
            return;
        Slot s1 = new Slot { h = h, caption = Caption(h) };
        GetWindowThreadProcessId(h, out s1.pid);
        s1.saved.size = Marshal.SizeOf(typeof(Placement));
        if (!GetWindowPlacement(h, ref s1.saved) || !SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, 0x17))
        {
            MessageBox.Show("Windows prevented this window from being moved.");
            return;
        }

        slots.Add(s1);
        SelectSlot(s1);
        if (!loading)
            pending.Remove(MatchKey(h));
    }
    void SelectSlot(Slot s)
    {
        editing = false;
        view = web.Source == null || web.Source.AbsoluteUri == "about:blank" ? "home" : "web";
        if (current != null && current != s && current.Valid())
            ShowWindowAsync(current.h, 7);
        current = s;
        RefreshSurface();
        if (s == null)
        {
            Activate();
            return;
        }
        if (IsIconic(s.h) || IsZoomed(s.h))
            ShowWindowAsync(s.h, 9);
        Fit(true);
        SetForegroundWindow(s.h);
    }
    // DWM returns the visible frame. GetWindowRect includes invisible resize borders.
    void Fit(bool raise)
    {
        if (current == null || !current.Valid())
            return;
        IntPtr h = current.h;
        if (IsIconic(h))
            return;
        if (IsZoomed(h))
        {
            ShowWindowAsync(h, 9);
            return;
        }
        Rect r, f;
        if (!GetWindowRect(h, out r))
            return;
        if (DwmGetWindowAttribute(h, 9, out f, 16) != 0)
            f = r;
        int x = Left + r.l - f.l, y = Top + barHeight + r.t - f.t, w = Width + r.r - f.r + f.l - r.l, hh = Height - barHeight + r.b - f.b + f.t - r.t;
        if (raise || Math.Abs(r.l - x) > 2 || Math.Abs(r.t - y) > 2 || Math.Abs(r.r - r.l - w) > 2 || Math.Abs(r.b - r.t - hh) > 2)
            SetWindowPos(h, IntPtr.Zero, x, y, w, hh, 0x4010 | (raise ? 0 : 4));
    }
    void Restore(Slot s)
    {
        if (s.Valid())
        {
            s.saved.flags |= 4;
            SetWindowPlacement(s.h, ref s.saved);
        }
    }
    void Detach(Slot s)
    {
        slots.Remove(s);
        Restore(s);
        if (current == s)
        {
            current = null;
            SelectSlot(slots.Count == 0 ? null : slots[slots.Count - 1]);
        }
        else
            RefreshSurface();
    }
    // Monitor drags every tick, but only query the foreground GUI during a drag.
    void Poll()
    {
        if (prefs.drag && (MouseButtons & MouseButtons.Left) != 0)
        {
            Gui g = new Gui { size = Marshal.SizeOf(typeof(Gui)) };
            if (GetGUIThreadInfo(0, ref g) && g.move != IntPtr.Zero)
            {
                moving = g.move;
                dragging |= !Bounds.Contains(Cursor.Position);
                return;
            }
        }
        if (moving != IntPtr.Zero && MouseButtons == MouseButtons.None)
        {
            IntPtr h = moving;
            moving = IntPtr.Zero;
            if (prefs.drag && dragging && Bounds.Contains(Cursor.Position))
                Attach(h);
            dragging = false;
        }
        if (++ticks % 3 != 0)
            return;
        // Retry for 90 seconds while startup apps appear.
        if (ticks <= 900 && ticks % 60 == 0 && pending.Count > 0 && current == null)
            Reconnect();
        if (slots.Count == 0)
            return;
        bool removed = false, renamed = false;
        var foreground = GetForegroundWindow();
        Slot selected = null;
        // Walk backwards so closing a window needs no temporary list or per-tick allocations.
        for (int i = slots.Count - 1; i >= 0; i--)
        {
            var slot = slots[i];
            if (!slot.Valid() || !IsWindowVisible(slot.h))
            {
                slots.RemoveAt(i);
                if (current == slot)
                    current = null;
                removed = true;
                continue;
            }
            if (slot.h == foreground)
                selected = slot;
            if (ticks % 15 == 0)
            {
                string title = Caption(slot.h);
                if (title != slot.caption)
                {
                    slot.caption = title;
                    renamed = true;
                }
            }
        }
        if (!editing && selected != null && selected != current && !IsIconic(foreground))
        {
            SelectSlot(selected);
            return;
        }
        if (current != null && IsIconic(current.h))
        {
            current = null;
            removed = true;
        }
        if (removed)
            RefreshSurface();
        else if (renamed && (view == "app" || view == "home"))
            Render();
        Fit(false);
    }


}
