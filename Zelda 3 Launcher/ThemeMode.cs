using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Zelda_3_Launcher
{
    internal enum LauncherMode { Windows, Light, Dark }

    // Light and dark mode. The colours have the same names in both: who paints
    // reads them from Theme every time, so a window already open changes at once
    internal static partial class Theme
    {
        private sealed class Palette
        {
            public Color Back, Side, CardBack, CardBorder, Deep, Input, Hover, Line;
            // FieldBorder: around fields and boxes, none in the dark mode
            public Color FieldBorder;
            // ButtonOff: border of the buttons that cannot be pressed
            public Color ButtonBack, ButtonHover, ButtonDown, ButtonBorder, ButtonOff;
            public Color Heading, Text, Muted, Faint, Warn, Danger, Info, Gold;
            // Accent: switches and lines; AccentLight: texts, links and dots
            public Color Accent, AccentLight;
            // the chosen one of two or more; no border in the dark mode
            public Color Active, ActiveBorder, ActiveText;
            public Color PrimaryTop, PrimaryHover, PrimaryBottom, PrimaryDown, PrimaryText;
            // red buttons (Reset, Restore save): white text in the dark mode, black in the light one
            public Color DangerBack, DangerHover, DangerDown, DangerText;
            public Color Off, Knob, NavSelected, NavHover, NavDot;

            // What a control keeps as its own colour: matched one by one when the mode changes
            public Color[] Backs => new[] { Back, Side, CardBack, Deep, Input };
            public Color[] Fores => new[] { Heading, Text, Muted, Faint, AccentLight, Warn, Danger };
        }

        private static Color Rgb(int rgb) => Color.FromArgb(rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255);

        private static readonly Palette kDark = new()
        {
            Back = Rgb(0x161d2b), Side = Rgb(0x111827), CardBack = Rgb(0x1b2333), CardBorder = Rgb(0x263148),
            Deep = Rgb(0x10161f), Input = Rgb(0x263148), Hover = Rgb(0x243049),
            ButtonBack = Rgb(0x222c3e), ButtonHover = Rgb(0x243049), ButtonDown = Rgb(0x263148), ButtonBorder = Rgb(0x2f3a50), ButtonOff = Rgb(0x2f3a50),
            Line = Rgb(0x222c3e),
            Heading = Rgb(0xffffff), Text = Rgb(0xe8edf5), Muted = Rgb(0x9aa6ba), Faint = Rgb(0x66728a),
            Warn = Rgb(0xf08c3c), Danger = Rgb(0xe56b5d), Info = Rgb(0x5b9cf0), Gold = Rgb(0xf0c040),
            Accent = Rgb(0xf2bf1c), AccentLight = Rgb(0xffd44a),
            Active = Rgb(0xf2bf1c), ActiveText = Rgb(0x2b1e00),
            PrimaryTop = Rgb(0xffd44a), PrimaryHover = Rgb(0xffe078), PrimaryBottom = Rgb(0xdca614), PrimaryDown = Rgb(0xc4920c), PrimaryText = Rgb(0x2b1e00),
            DangerBack = Rgb(0xc62f2f), DangerHover = Rgb(0xd63c3c), DangerDown = Rgb(0xa32424), DangerText = Rgb(0xffffff),
            Off = Rgb(0x33405a), Knob = Rgb(0xc9d2e0), NavSelected = Rgb(0x1f2a3d), NavHover = Rgb(0x182133), NavDot = Rgb(0x3a465c),
        };

        // Warm white and ochre, chosen by the user. The light gold of the dark
        // mode cannot be read on white: texts and links are dark amber (5.3:1 on
        // the panels), the main button has white text on 9A6B00 (4.7:1; on
        // B8860B, used for switches and lines, it would be 3.2:1), the other
        // buttons and the selected entry have dark text on satin gold (8.3:1).
        // Backs and Fores must be all different, or Recolor could not tell them
        // apart: panels, bars and fields differ by one unit
        private static readonly Palette kLight = new()
        {
            Back = Rgb(0xfaf8f5), Side = Rgb(0xefece6), CardBack = Rgb(0xefece7), CardBorder = Rgb(0xd6d0c4),
            Deep = Rgb(0xefece5), Input = Rgb(0xfaf8f4), Hover = Rgb(0xe4ddce), FieldBorder = Rgb(0xd6d0c4),
            ButtonBack = Rgb(0xd4af37), ButtonHover = Rgb(0xe0bf55), ButtonDown = Rgb(0xc39e2a), ButtonBorder = Rgb(0x7a5c00), ButtonOff = Rgb(0xc4bcac),
            Line = Rgb(0xd6d0c4),
            Heading = Rgb(0x1a1a1a), Text = Rgb(0x1a1a1b), Muted = Rgb(0x6e6a63), Faint = Rgb(0x8c867b),
            Warn = Rgb(0xa84a00), Danger = Rgb(0xb93227), Info = Rgb(0x2f6fd0), Gold = Rgb(0x7a5c00),
            Accent = Rgb(0xb8860b), AccentLight = Rgb(0x7a5c00),
            Active = Rgb(0xd4af37), ActiveBorder = Rgb(0x7a5c00), ActiveText = Rgb(0x1a1a1a),
            PrimaryTop = Rgb(0x9a6b00), PrimaryHover = Rgb(0x835b00), PrimaryBottom = Rgb(0x9a6b00), PrimaryDown = Rgb(0x755100), PrimaryText = Rgb(0xffffff),
            DangerBack = Rgb(0xe5483c), DangerHover = Rgb(0xf05a4e), DangerDown = Rgb(0xd43c30), DangerText = Rgb(0x000000),
            Off = Rgb(0xaaa293), Knob = Rgb(0xffffff), NavSelected = Rgb(0xd4af37), NavHover = Rgb(0xe4ddce), NavDot = Rgb(0xb5ad9d),
        };

        private static Palette now = kDark;
        public static bool IsLight => now == kLight;

        // The mode chosen in the settings, kept in launcher_theme.txt next to
        // the launcher; without the file it is the one of Windows
        public static LauncherMode Mode { get; private set; } = LauncherMode.Windows;
        private static string ModePath => Path.Combine(AppContext.BaseDirectory, "launcher_theme.txt");

        public static void Load()
        {
            var mode = LauncherMode.Windows;
            try
            {
                if (File.Exists(ModePath))
                    mode = File.ReadAllText(ModePath).Trim().ToLowerInvariant() switch
                    {
                        "light" => LauncherMode.Light, "dark" => LauncherMode.Dark, _ => LauncherMode.Windows,
                    };
            }
            catch { }
            Choose(mode);
        }

        public static void Save()
        {
            try { File.WriteAllText(ModePath, Mode.ToString().ToLowerInvariant()); } catch { }
        }

        // The mode Windows gives to the apps; dark, as always, when it cannot be read
        private static bool WindowsIsLight
        {
            get
            {
                try
                {
                    return Microsoft.Win32.Registry.GetValue(
                        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                        "AppsUseLightTheme", null) is int v && v != 0;
                }
                catch { return false; }
            }
        }

        // Windows changed its colours (MainForm.WndProc)
        public static void FollowWindows() => Choose(Mode);

        // Shown at once in every open window; kept for the next starts with Save
        public static void Choose(LauncherMode mode)
        {
            Mode = mode;
            var next = mode == LauncherMode.Light || (mode == LauncherMode.Windows && WindowsIsLight) ? kLight : kDark;
            if (next == now) return;
            var old = now;
            now = next;
            foreach (var form in Application.OpenForms.Cast<Form>().ToArray())
            {
                Recolor(form, old, next);
                if (form.IsHandleCreated) SetTitleBar(form, repaint: true);
                form.Invalidate(true);
            }
        }

        private static void Recolor(Control c, Palette from, Palette to)
        {
            Color Swap(Color color, Color[] a, Color[] b)
            {
                int i = Array.FindIndex(a, x => x.ToArgb() == color.ToArgb());
                return i < 0 ? color : b[i];
            }
            // only the colours given to the control itself: the others come from its parent
            bool Own(string name) => TypeDescriptor.GetProperties(c)[name]?.ShouldSerializeValue(c) == true;
            if (Own(nameof(c.BackColor))) c.BackColor = Swap(c.BackColor, from.Backs, to.Backs);
            if (Own(nameof(c.ForeColor))) c.ForeColor = Swap(c.ForeColor, from.Fores, to.Fores);
            if (c is LinkLabel link)
            {
                link.LinkColor = Swap(link.LinkColor, from.Fores, to.Fores);
                link.ActiveLinkColor = Swap(link.ActiveLinkColor, from.Fores, to.Fores);
                link.VisitedLinkColor = Swap(link.VisitedLinkColor, from.Fores, to.Fores);
            }
            if (c is ScrollableControl { AutoScroll: true, IsHandleCreated: true }) SetScrollBars(c);
            foreach (Control child in c.Controls) Recolor(child, from, to);
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string? app, string? idList);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

        // Title bar in the colours of the mode (dark from Windows 10 2004)
        private static void SetTitleBar(Form f, bool repaint = false)
        {
            try
            {
                int dark = IsLight ? 0 : 1;
                if (DwmSetWindowAttribute(f.Handle, 20, ref dark, 4) != 0)
                    DwmSetWindowAttribute(f.Handle, 19, ref dark, 4);
                if (!repaint) return;
                // Windows 10 paints it again only when the window gets or loses the focus
                const int WM_NCACTIVATE = 0x86;
                bool active = Form.ActiveForm == f;
                SendMessage(f.Handle, WM_NCACTIVATE, active ? 0 : 1, 0);
                SendMessage(f.Handle, WM_NCACTIVATE, active ? 1 : 0, 0);
            }
            catch { }
        }

        private static void SetScrollBars(Control c)
        {
            try { SetWindowTheme(c.Handle, IsLight ? "Explorer" : "DarkMode_Explorer", null); } catch { }
        }

        // Scroll bars of Windows (10 1809 and later) in the colours of the mode
        public static void ScrollBars(Control c)
        {
            if (c.IsHandleCreated) SetScrollBars(c);
            c.HandleCreated += (s, e) => SetScrollBars(c);
        }

        public static void Window(Form f)
        {
            f.BackColor = Back;
            f.ForeColor = Text;
            f.Font = Body;
            if (f.IsHandleCreated) SetTitleBar(f);
            f.HandleCreated += (s, e) => SetTitleBar(f);
        }
    }
}
