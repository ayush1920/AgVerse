using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AgVerse
{
    public enum FontWeight
    {
        Regular = 400,
        Medium = 500,
        SemiBold = 600,
        Bold = 700
    }

    public enum ButtonVariant
    {
        Luminous,
        Secondary,
        DangerTint,
        Ghost,
        GhostDanger,
        Pill,
        PillActive,
        PillAlert
    }

    public enum ThemeMode
    {
        Dark,
        Light
    }

    public sealed record GlassPalette(
        Color Backdrop,
        Color Shell,
        Color Sidebar,
        Color MenuSurface,
        Color Control,
        Color ControlHover,
        Color Border,
        Color BorderHover,
        Color Hairline,
        Color RowDivider,
        Color SelectedRow,
        Color SelectedRowBorder,
        Color RowHover,
        Color FooterBg,
        Color TextHi,
        Color TextMid,
        Color TextLo,
        Color LinkBlue,
        Color CtaBg,
        Color CtaBgHover,
        Color CtaBorder,
        Color CtaBorderHover,
        Color CtaInk,
        Color CtaDisabledBg,
        Color CtaDisabledBorder,
        Color CtaDisabledFg,
        Color GhostHover,
        Color PillBg,
        Color PillHover,
        Color PillActiveBg,
        Color PillActiveBorder,
        Color PillAlertHover,
        Color DisabledBg,
        Color DisabledFg,
        Color BadgeChipBg,
        Color BadgeChipLuminousBg,
        Color DefaultGreen,
        Color Live,
        Color LiveBg,
        Color LiveBorder,
        Color Warn,
        Color WarnBg,
        Color WarnBorder,
        Color WarnAlertFg,
        Color Info,
        Color InfoBg,
        Color InfoBorder,
        Color Error,
        Color ErrorBg,
        Color ErrorBorder,
        Color DangerBg,
        Color DangerHover,
        Color DangerBorder,
        Color DangerBorderHover,
        Color DangerFg,
        Color DangerFgHover,
        Color SwitchOffTrack,
        Color SwitchDisabledTrack,
        Color SwitchThumb,
        Color SwitchDisabledThumb,
        Color CheckGlyph,
        Color CheckDisabledBg,
        Color FocusRing
    );

    public static class GlassTheme
    {
        public static readonly GlassPalette DarkPalette = new(
            Backdrop: Color.FromArgb(13, 15, 19),                  // #0D0F13
            Shell: Color.FromArgb(17, 19, 23),                     // #111317
            Sidebar: Color.FromArgb(22, 24, 29),                   // #16181D
            MenuSurface: Color.FromArgb(24, 26, 32),               // #181A20
            Control: Color.FromArgb(26, 29, 35),                   // #1A1D23
            ControlHover: Color.FromArgb(37, 41, 49),              // #252931
            Border: Color.FromArgb(44, 48, 57),                    // #2C3039
            BorderHover: Color.FromArgb(66, 72, 85),               // #424855
            Hairline: Color.FromArgb(36, 40, 48),                  // #242830
            RowDivider: Color.FromArgb(28, 31, 38),
            SelectedRow: Color.FromArgb(33, 38, 48),               // #212630
            SelectedRowBorder: Color.FromArgb(50, 56, 68),         // #323844
            RowHover: Color.FromArgb(29, 32, 39),                  // #1D2027
            FooterBg: Color.FromArgb(15, 17, 21),                  // #0F1115
            TextHi: Color.FromArgb(243, 244, 246),                 // #F3F4F6
            TextMid: Color.FromArgb(161, 167, 179),                // #A1A7B3
            TextLo: Color.FromArgb(134, 141, 154),                 // #868D9A
            LinkBlue: Color.FromArgb(125, 179, 250),               // #7DB3FA
            CtaBg: Color.FromArgb(243, 244, 246),                  // #F3F4F6
            CtaBgHover: Color.FromArgb(255, 255, 255),             // #FFFFFF
            CtaBorder: Color.FromArgb(243, 244, 246),
            CtaBorderHover: Color.White,
            CtaInk: Color.FromArgb(17, 19, 23),                    // #111317
            CtaDisabledBg: Color.FromArgb(90, 94, 102),
            CtaDisabledBorder: Color.FromArgb(90, 94, 102),
            CtaDisabledFg: Color.FromArgb(24, 26, 30),
            GhostHover: Color.FromArgb(34, 38, 46),
            PillBg: Color.FromArgb(22, 24, 29),
            PillHover: Color.FromArgb(34, 38, 46),
            PillActiveBg: Color.FromArgb(46, 51, 61),
            PillActiveBorder: Color.FromArgb(84, 90, 104),
            PillAlertHover: Color.FromArgb(58, 46, 23),
            DisabledBg: Color.FromArgb(22, 24, 29),
            DisabledFg: Color.FromArgb(100, 105, 115),
            BadgeChipBg: Color.FromArgb(42, 46, 56),
            BadgeChipLuminousBg: Color.FromArgb(30, 0, 0, 0),
            DefaultGreen: Color.FromArgb(134, 239, 172),
            Live: Color.FromArgb(52, 211, 153),
            LiveBg: Color.FromArgb(19, 43, 36),
            LiveBorder: Color.FromArgb(34, 84, 68),
            Warn: Color.FromArgb(245, 158, 11),
            WarnBg: Color.FromArgb(43, 35, 20),
            WarnBorder: Color.FromArgb(90, 69, 28),
            WarnAlertFg: Color.FromArgb(252, 211, 77),
            Info: Color.FromArgb(56, 189, 248),
            InfoBg: Color.FromArgb(19, 37, 51),
            InfoBorder: Color.FromArgb(33, 74, 102),
            Error: Color.FromArgb(248, 113, 113),
            ErrorBg: Color.FromArgb(47, 23, 27),
            ErrorBorder: Color.FromArgb(94, 40, 47),
            DangerBg: Color.FromArgb(42, 22, 28),
            DangerHover: Color.FromArgb(61, 28, 36),
            DangerBorder: Color.FromArgb(94, 37, 50),
            DangerBorderHover: Color.FromArgb(130, 48, 66),
            DangerFg: Color.FromArgb(248, 113, 113),
            DangerFgHover: Color.FromArgb(254, 178, 178),
            SwitchOffTrack: Color.FromArgb(58, 62, 72),
            SwitchDisabledTrack: Color.FromArgb(44, 47, 54),
            SwitchThumb: Color.White,
            SwitchDisabledThumb: Color.FromArgb(180, 183, 190),
            CheckGlyph: Color.FromArgb(11, 12, 16),
            CheckDisabledBg: Color.FromArgb(62, 120, 98),
            FocusRing: Color.FromArgb(180, 147, 197, 253)
        );

        // Native Windows Light Palette (Canvas #FFFFFF, Sidebar #F4F5F7, Border #E2E5E9, Primary #17191D, Secondary #667085)
        public static readonly GlassPalette LightPalette = new(
            Backdrop: Color.FromArgb(238, 240, 243),               // #EEF0F3
            Shell: Color.FromArgb(255, 255, 255),                  // #FFFFFF
            Sidebar: Color.FromArgb(244, 245, 247),                // #F4F5F7
            MenuSurface: Color.FromArgb(255, 255, 255),            // #FFFFFF
            Control: Color.FromArgb(255, 255, 255),                // #FFFFFF flat outlined control
            ControlHover: Color.FromArgb(244, 245, 247),           // #F4F5F7
            Border: Color.FromArgb(226, 229, 233),                 // #E2E5E9
            BorderHover: Color.FromArgb(200, 205, 214),            // #C8CDD6
            Hairline: Color.FromArgb(226, 229, 233),               // #E2E5E9
            RowDivider: Color.FromArgb(237, 239, 242),
            SelectedRow: Color.FromArgb(230, 236, 244),            // #E6ECF4 subtle slate tint
            SelectedRowBorder: Color.FromArgb(214, 223, 236),      // #D6DFEC
            RowHover: Color.FromArgb(235, 238, 243),               // #EBEEF3
            FooterBg: Color.FromArgb(248, 249, 251),               // #F8F9FB
            TextHi: Color.FromArgb(23, 25, 29),                    // #17191D
            TextMid: Color.FromArgb(102, 112, 133),                // #667085
            TextLo: Color.FromArgb(102, 112, 133),                 // #667085
            LinkBlue: Color.FromArgb(29, 78, 216),                 // #1D4ED8
            CtaBg: Color.FromArgb(23, 25, 29),                     // #17191D single solid primary CTA
            CtaBgHover: Color.FromArgb(42, 46, 54),                // #2A2E36
            CtaBorder: Color.FromArgb(23, 25, 29),
            CtaBorderHover: Color.FromArgb(42, 46, 54),
            CtaInk: Color.FromArgb(255, 255, 255),                 // #FFFFFF
            CtaDisabledBg: Color.FromArgb(197, 203, 214),
            CtaDisabledBorder: Color.FromArgb(184, 191, 204),
            CtaDisabledFg: Color.FromArgb(255, 255, 255),
            GhostHover: Color.FromArgb(235, 238, 243),
            PillBg: Color.FromArgb(255, 255, 255),
            PillHover: Color.FromArgb(244, 245, 247),
            PillActiveBg: Color.FromArgb(230, 236, 244),
            PillActiveBorder: Color.FromArgb(186, 197, 216),
            PillAlertHover: Color.FromArgb(254, 243, 199),
            DisabledBg: Color.FromArgb(244, 245, 247),
            DisabledFg: Color.FromArgb(152, 162, 179),
            BadgeChipBg: Color.FromArgb(235, 238, 243),
            BadgeChipLuminousBg: Color.FromArgb(46, 255, 255, 255),
            DefaultGreen: Color.FromArgb(23, 25, 29),              // #17191D restrained (star indicates default)
            Live: Color.FromArgb(5, 150, 105),                     // #059669
            LiveBg: Color.FromArgb(236, 253, 245),
            LiveBorder: Color.FromArgb(167, 243, 208),
            Warn: Color.FromArgb(180, 83, 9),                      // #B45309
            WarnBg: Color.FromArgb(255, 251, 235),
            WarnBorder: Color.FromArgb(252, 211, 77),
            WarnAlertFg: Color.FromArgb(146, 64, 14),
            Info: Color.FromArgb(3, 105, 161),                     // #0369A1
            InfoBg: Color.FromArgb(240, 249, 255),
            InfoBorder: Color.FromArgb(186, 230, 253),
            Error: Color.FromArgb(220, 38, 38),                    // #DC2626
            ErrorBg: Color.FromArgb(254, 242, 242),
            ErrorBorder: Color.FromArgb(254, 202, 202),
            DangerBg: Color.FromArgb(255, 241, 242),
            DangerHover: Color.FromArgb(255, 228, 230),
            DangerBorder: Color.FromArgb(254, 205, 211),
            DangerBorderHover: Color.FromArgb(251, 164, 175),
            DangerFg: Color.FromArgb(190, 18, 60),
            DangerFgHover: Color.FromArgb(159, 18, 57),
            SwitchOffTrack: Color.FromArgb(208, 213, 221),
            SwitchDisabledTrack: Color.FromArgb(226, 229, 233),
            SwitchThumb: Color.White,
            SwitchDisabledThumb: Color.FromArgb(244, 245, 247),
            CheckGlyph: Color.White,
            CheckDisabledBg: Color.FromArgb(110, 200, 166),
            FocusRing: Color.FromArgb(160, 29, 78, 216)
        );

        public static ThemeMode Mode { get; private set; } = ThemeMode.Dark;
        public static bool IsDark => Mode == ThemeMode.Dark;
        public static GlassPalette Current { get; private set; } = DarkPalette;
        public static event Action<GlassPalette, GlassPalette>? ThemeChanged;

        // Active Semantic Tokens (updated synchronously when SetMode runs)
        public static Color Backdrop => Current.Backdrop;
        public static Color Shell => Current.Shell;
        public static Color Sidebar => Current.Sidebar;
        public static Color MenuSurface => Current.MenuSurface;
        public static Color Control => Current.Control;
        public static Color ControlHover => Current.ControlHover;
        public static Color Border => Current.Border;
        public static Color BorderHover => Current.BorderHover;
        public static Color Hairline => Current.Hairline;
        public static Color RowDivider => Current.RowDivider;
        public static Color SelectedRow => Current.SelectedRow;
        public static Color SelectedRowBorder => Current.SelectedRowBorder;
        public static Color RowHover => Current.RowHover;
        public static Color FooterBg => Current.FooterBg;
        public static Color TextHi => Current.TextHi;
        public static Color TextMid => Current.TextMid;
        public static Color TextLo => Current.TextLo;
        public static Color LinkBlue => Current.LinkBlue;
        public static Color CtaBg => Current.CtaBg;
        public static Color CtaBgHover => Current.CtaBgHover;
        public static Color CtaBorder => Current.CtaBorder;
        public static Color CtaBorderHover => Current.CtaBorderHover;
        public static Color CtaInk => Current.CtaInk;
        public static Color CtaDisabledBg => Current.CtaDisabledBg;
        public static Color CtaDisabledBorder => Current.CtaDisabledBorder;
        public static Color CtaDisabledFg => Current.CtaDisabledFg;
        public static Color GhostHover => Current.GhostHover;
        public static Color PillBg => Current.PillBg;
        public static Color PillHover => Current.PillHover;
        public static Color PillActiveBg => Current.PillActiveBg;
        public static Color PillActiveBorder => Current.PillActiveBorder;
        public static Color PillAlertHover => Current.PillAlertHover;
        public static Color DisabledBg => Current.DisabledBg;
        public static Color DisabledFg => Current.DisabledFg;
        public static Color BadgeChipBg => Current.BadgeChipBg;
        public static Color BadgeChipLuminousBg => Current.BadgeChipLuminousBg;
        public static Color DefaultGreen => Current.DefaultGreen;
        public static Color Live => Current.Live;
        public static Color LiveBg => Current.LiveBg;
        public static Color LiveBorder => Current.LiveBorder;
        public static Color Warn => Current.Warn;
        public static Color WarnBg => Current.WarnBg;
        public static Color WarnBorder => Current.WarnBorder;
        public static Color WarnAlertFg => Current.WarnAlertFg;
        public static Color Info => Current.Info;
        public static Color InfoBg => Current.InfoBg;
        public static Color InfoBorder => Current.InfoBorder;
        public static Color Error => Current.Error;
        public static Color ErrorBg => Current.ErrorBg;
        public static Color ErrorBorder => Current.ErrorBorder;
        public static Color DangerBg => Current.DangerBg;
        public static Color DangerHover => Current.DangerHover;
        public static Color DangerBorder => Current.DangerBorder;
        public static Color DangerBorderHover => Current.DangerBorderHover;
        public static Color DangerFg => Current.DangerFg;
        public static Color DangerFgHover => Current.DangerFgHover;
        public static Color SwitchOffTrack => Current.SwitchOffTrack;
        public static Color SwitchDisabledTrack => Current.SwitchDisabledTrack;
        public static Color SwitchThumb => Current.SwitchThumb;
        public static Color SwitchDisabledThumb => Current.SwitchDisabledThumb;
        public static Color CheckGlyph => Current.CheckGlyph;
        public static Color CheckDisabledBg => Current.CheckDisabledBg;
        public static Color FocusRing => Current.FocusRing;

        public static void SetMode(ThemeMode mode)
        {
            if (Mode == mode) return;
            var prev = Current;
            Mode = mode;
            Current = mode == ThemeMode.Light ? LightPalette : DarkPalette;
            ThemeChanged?.Invoke(prev, Current);
        }

        public static void ApplyThemeTree(Control root, GlassPalette prev, GlassPalette next)
        {
            if (root == null) return;

            // Primary tokens are registered first via TryAdd so shared Light hexes (e.g. Shell & MenuSurface both #FFFFFF)
            // always map back to the primary surface (Shell) instead of getting overwritten.
            var map = new Dictionary<int, Color>();
            map.TryAdd(prev.Shell.ToArgb(), next.Shell);
            map.TryAdd(prev.Sidebar.ToArgb(), next.Sidebar);
            map.TryAdd(prev.FooterBg.ToArgb(), next.FooterBg);
            map.TryAdd(prev.Backdrop.ToArgb(), next.Backdrop);
            map.TryAdd(prev.Control.ToArgb(), next.Control);
            map.TryAdd(prev.ControlHover.ToArgb(), next.ControlHover);
            map.TryAdd(prev.MenuSurface.ToArgb(), next.MenuSurface);
            map.TryAdd(prev.TextHi.ToArgb(), next.TextHi);
            map.TryAdd(prev.TextMid.ToArgb(), next.TextMid);
            map.TryAdd(prev.TextLo.ToArgb(), next.TextLo);
            map.TryAdd(prev.LinkBlue.ToArgb(), next.LinkBlue);
            map.TryAdd(prev.DefaultGreen.ToArgb(), next.DefaultGreen);
            map.TryAdd(prev.Live.ToArgb(), next.Live);
            map.TryAdd(prev.Warn.ToArgb(), next.Warn);
            map.TryAdd(prev.WarnAlertFg.ToArgb(), next.WarnAlertFg);
            map.TryAdd(prev.Info.ToArgb(), next.Info);
            map.TryAdd(prev.Error.ToArgb(), next.Error);
            map.TryAdd(prev.DangerFg.ToArgb(), next.DangerFg);

            void Walk(Control c)
            {
                if (c.BackColor != Color.Transparent && map.TryGetValue(c.BackColor.ToArgb(), out var newBg))
                    c.BackColor = newBg;
                if (map.TryGetValue(c.ForeColor.ToArgb(), out var newFg))
                    c.ForeColor = newFg;

                if (c is LinkLabel ll)
                {
                    ll.LinkColor = next.LinkBlue;
                    ll.VisitedLinkColor = next.LinkBlue;
                    ll.ActiveLinkColor = next.TextHi;
                }
                else if (c is GlassTextBox gtb)
                {
                    gtb.InnerTextBox.BackColor = next.Control;
                    gtb.InnerTextBox.ForeColor = next.TextHi;
                }
                else if (c is GlassComboBox gcb)
                {
                    gcb.BackColor = next.Control;
                    gcb.ForeColor = next.TextHi;
                }
                else if (c is ListView lv)
                {
                    lv.BackColor = next.Shell;
                    lv.ForeColor = next.TextHi;
                    UpdateScrollbarThemeNow(lv);
                }
                else if (c is ScrollableControl sc && sc.AutoScroll)
                {
                    UpdateScrollbarThemeNow(sc);
                }

                if (c.ContextMenuStrip != null)
                {
                    c.ContextMenuStrip.Invalidate(true);
                }

                c.Invalidate();
                foreach (Control child in c.Controls)
                    Walk(child);
            }

            if (root is Form f)
                UpdateTitleBarNow(f);

            Walk(root);
            root.Invalidate(true);
        }

        // Font System: Embedded IBM Plex Sans (400/500/600/700) & JetBrains Mono (400/500)
        // Registered via AddFontMemResourceEx (GDI / TextRenderer + native controls) + PrivateFontCollection (GDI+)
        [DllImport("gdi32.dll")]
        private static extern IntPtr AddFontMemResourceEx(IntPtr pbFont, uint cbFont, IntPtr pdv, [In] ref uint pcFonts);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForSystem();

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        private static readonly PrivateFontCollection _embeddedFonts = new();
        private static readonly List<IntPtr> _fontMemoryHandles = new();
        private static readonly object _fontCacheLock = new();
        private static readonly Dictionary<(string Family, float SizePt, FontStyle Style), Font> _fontCache = new();
        private static readonly bool _hasEmbeddedUiFont;
        private static readonly bool _hasEmbeddedMonoFont;
        private static readonly string _uiRegularFamily;
        private static readonly string _uiMediumFamily;
        private static readonly string _uiSemiBoldFamily;
        private static readonly string _monoRegularFamily;
        private static readonly string _monoMediumFamily;

        static GlassTheme()
        {
            string[] resources =
            {
                "IBMPlexSans-Regular.ttf",
                "IBMPlexSans-Medium.ttf",
                "IBMPlexSans-SemiBold.ttf",
                "IBMPlexSans-Bold.ttf",
                "JetBrainsMono-Regular.ttf",
                "JetBrainsMono-Medium.ttf"
            };

            try
            {
                var asm = typeof(GlassTheme).Assembly;
                var allNames = asm.GetManifestResourceNames();
                foreach (string resSuffix in resources)
                {
                    string? match = allNames.FirstOrDefault(n => n.EndsWith(resSuffix, StringComparison.OrdinalIgnoreCase));
                    if (match == null) continue;
                    using var stream = asm.GetManifestResourceStream(match);
                    if (stream == null) continue;
                    byte[] data = new byte[stream.Length];
                    int read = 0;
                    while (read < data.Length)
                    {
                        int n = stream.Read(data, read, data.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    IntPtr ptr = Marshal.AllocCoTaskMem(data.Length);
                    try
                    {
                        Marshal.Copy(data, 0, ptr, data.Length);
                        uint count = 0;
                        IntPtr handle = AddFontMemResourceEx(ptr, (uint)data.Length, IntPtr.Zero, ref count);
                        if (handle != IntPtr.Zero)
                            _fontMemoryHandles.Add(handle);
                        _embeddedFonts.AddMemoryFont(ptr, data.Length);
                    }
                    finally
                    {
                        Marshal.FreeCoTaskMem(ptr);
                    }
                }
            }
            catch { }

            var loaded = new HashSet<string>(_embeddedFonts.Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);
            _hasEmbeddedUiFont = loaded.Contains("IBM Plex Sans");
            _hasEmbeddedMonoFont = loaded.Contains("JetBrains Mono");

            // Prefer native Windows Segoe UI Variable Text (falls back to Segoe UI on Win10, IBM Plex Sans if missing)
            string nativeUi = ResolveInstalledFont("Segoe UI Variable Text", "Segoe UI Variable Display", "Segoe UI", "");
            if (!string.IsNullOrEmpty(nativeUi))
            {
                _hasEmbeddedUiFont = false;
                _uiRegularFamily = nativeUi;
                _uiMediumFamily = ResolveInstalledFont("Segoe UI Variable Text Semibold", "Segoe UI Semibold", nativeUi);
                _uiSemiBoldFamily = ResolveInstalledFont("Segoe UI Variable Text Semibold", "Segoe UI Semibold", nativeUi);
            }
            else if (_hasEmbeddedUiFont)
            {
                _uiRegularFamily = "IBM Plex Sans";
                _uiMediumFamily = loaded.Contains("IBM Plex Sans Medm") ? "IBM Plex Sans Medm" : "IBM Plex Sans";
                _uiSemiBoldFamily = loaded.Contains("IBM Plex Sans SmBld") ? "IBM Plex Sans SmBld" : "IBM Plex Sans";
            }
            else
            {
                _uiRegularFamily = "Segoe UI";
                _uiMediumFamily = "Segoe UI Semibold";
                _uiSemiBoldFamily = "Segoe UI Semibold";
            }

            if (_hasEmbeddedMonoFont)
            {
                _monoRegularFamily = "JetBrains Mono";
                _monoMediumFamily = loaded.Contains("JetBrains Mono Medium") ? "JetBrains Mono Medium" : "JetBrains Mono";
            }
            else
            {
                string fb = ResolveInstalledFont("Cascadia Mono", "Consolas");
                _monoRegularFamily = fb;
                _monoMediumFamily = fb;
            }
        }

        private static string ResolveInstalledFont(params string[] candidates)
        {
            try
            {
                using var families = new InstalledFontCollection();
                var names = new HashSet<string>(families.Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);
                foreach (var c in candidates)
                {
                    if (names.Contains(c)) return c;
                }
            }
            catch { }
            return candidates[^1];
        }

        public static Font CreateUiFont(float sizePt, FontStyle style = FontStyle.Regular)
        {
            if ((style & FontStyle.Bold) == FontStyle.Bold)
                return CreateUiFont(sizePt, FontWeight.SemiBold, style & ~FontStyle.Bold);
            return CreateUiFont(sizePt, FontWeight.Regular, style);
        }

        public static Font CreateUiFont(float sizePt, FontWeight weight, FontStyle extraStyle = FontStyle.Regular)
        {
            string family = weight switch
            {
                FontWeight.Medium => _uiMediumFamily,
                FontWeight.SemiBold => _uiSemiBoldFamily,
                FontWeight.Bold => _uiRegularFamily,
                _ => _uiRegularFamily
            };
            FontStyle style = extraStyle;
            if (weight == FontWeight.Bold || (weight == FontWeight.SemiBold && family.Equals(_uiRegularFamily, StringComparison.OrdinalIgnoreCase)))
                style |= FontStyle.Bold;

            return CreateFreshFont(family, sizePt, style);
        }

        public static Font CreateMonoFont(float sizePt, FontStyle style = FontStyle.Regular)
        {
            bool bold = (style & FontStyle.Bold) == FontStyle.Bold;
            return CreateMonoFont(sizePt, bold ? FontWeight.Medium : FontWeight.Regular, style & ~FontStyle.Bold);
        }

        public static Font CreateMonoFont(float sizePt, FontWeight weight, FontStyle extraStyle = FontStyle.Regular)
        {
            string family = weight >= FontWeight.Medium ? _monoMediumFamily : _monoRegularFamily;
            return CreateFreshFont(family, sizePt, extraStyle);
        }

        private static Font CreateFreshFont(string family, float sizePt, FontStyle style)
        {
            try
            {
                if (_hasEmbeddedUiFont && family.StartsWith("IBM Plex Sans", StringComparison.OrdinalIgnoreCase))
                {
                    var pf = _embeddedFonts.Families.FirstOrDefault(f => f.Name.Equals(family, StringComparison.OrdinalIgnoreCase));
                    if (pf != null) return new Font(pf, sizePt, style, GraphicsUnit.Point);
                }
                if (_hasEmbeddedMonoFont && family.StartsWith("JetBrains Mono", StringComparison.OrdinalIgnoreCase))
                {
                    var pf = _embeddedFonts.Families.FirstOrDefault(f => f.Name.Equals(family, StringComparison.OrdinalIgnoreCase));
                    if (pf != null) return new Font(pf, sizePt, style, GraphicsUnit.Point);
                }
            }
            catch { }
            return new Font(family, sizePt, style, GraphicsUnit.Point);
        }

        /// <summary>Cached non-disposable fonts for OnPaint hot paths (never wrap in `using`!).</summary>
        public static Font GetCachedUiFont(float sizePt, FontWeight weight = FontWeight.Regular, FontStyle extraStyle = FontStyle.Regular)
        {
            string family = weight switch
            {
                FontWeight.Medium => _uiMediumFamily,
                FontWeight.SemiBold => _uiSemiBoldFamily,
                FontWeight.Bold => _uiRegularFamily,
                _ => _uiRegularFamily
            };
            FontStyle style = extraStyle;
            if (weight == FontWeight.Bold || (weight == FontWeight.SemiBold && family.Equals(_uiRegularFamily, StringComparison.OrdinalIgnoreCase)))
                style |= FontStyle.Bold;

            var key = (family, sizePt, style);
            lock (_fontCacheLock)
            {
                if (!_fontCache.TryGetValue(key, out var f))
                {
                    f = CreateFreshFont(family, sizePt, style);
                    _fontCache[key] = f;
                }
                return f;
            }
        }

        public static Font GetCachedMonoFont(float sizePt, FontWeight weight = FontWeight.Regular)
        {
            string family = weight >= FontWeight.Medium ? _monoMediumFamily : _monoRegularFamily;
            var key = (family, sizePt, FontStyle.Regular);
            lock (_fontCacheLock)
            {
                if (!_fontCache.TryGetValue(key, out var f))
                {
                    f = CreateFreshFont(family, sizePt, FontStyle.Regular);
                    _fontCache[key] = f;
                }
                return f;
            }
        }

        /// <summary>Native Windows developer utility typography scale (Segoe UI Variable + JetBrains Mono for identifiers/paths).</summary>
        public static class TypeScale
        {
            public static Font Hero => CreateUiFont(19.5f, FontWeight.SemiBold);      // ~26px / 600
            public static Font MetricValue => CreateUiFont(13.5f, FontWeight.SemiBold); // ~18px / 600
            public static Font Title => CreateUiFont(10.5f, FontWeight.SemiBold);     // ~14px / 600
            public static Font Section => CreateUiFont(10.5f, FontWeight.SemiBold);   // ~14px / 600
            public static Font Body => CreateUiFont(9.75f, FontWeight.Regular);       // ~13px / 400
            public static Font BodyMedium => CreateUiFont(9.75f, FontWeight.Medium);  // ~13px / 500
            public static Font Button => CreateUiFont(9.0f, FontWeight.Medium);       // ~12px / 500
            public static Font ButtonCta => CreateUiFont(9.0f, FontWeight.SemiBold);  // ~12px / 600
            public static Font Label => CreateUiFont(9.0f, FontWeight.Regular);       // ~12px / 400
            public static Font Caption => CreateUiFont(9.0f, FontWeight.Regular);     // ~12px / 400
            public static Font CaptionMedium => CreateUiFont(9.0f, FontWeight.Medium);// ~12px / 500
            public static Font Mono => CreateMonoFont(8.75f, FontWeight.Regular);
            public static Font MonoMedium => CreateMonoFont(8.75f, FontWeight.Medium);
            public static Font MonoSmall => CreateMonoFont(8.25f, FontWeight.Regular);
        }

        private static Icon? _cachedAppIcon;
        private static Bitmap? _cachedAppIconBitmap;

        public static Icon? LoadAppIcon()
        {
            if (_cachedAppIcon != null)
            {
                try { return (Icon)_cachedAppIcon.Clone(); } catch { _cachedAppIcon = null; }
            }
            try
            {
                var asm = typeof(GlassTheme).Assembly;
                var resName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("icon.ico", StringComparison.OrdinalIgnoreCase));
                if (resName != null)
                {
                    using var stream = asm.GetManifestResourceStream(resName);
                    if (stream != null)
                    {
                        _cachedAppIcon = new Icon(stream);
                        return (Icon)_cachedAppIcon.Clone();
                    }
                }
            }
            catch { }

            string[] candidates =
            {
                Path.Combine(AntigravityCore.BaseDir, "icon.ico"),
                Path.Combine(AntigravityCore.BaseDir, "..", "..", "icon.ico"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icon.ico")
            };
            foreach (string path in candidates)
            {
                if (File.Exists(path))
                {
                    try
                    {
                        _cachedAppIcon = new Icon(path);
                        return (Icon)_cachedAppIcon.Clone();
                    }
                    catch { }
                }
            }
            return null;
        }

        public static void DrawAppIcon(Graphics g, Rectangle bounds, Icon? iconOverride = null)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            try
            {
                if (_cachedAppIconBitmap == null)
                {
                    if (_cachedAppIcon == null)
                    {
                        using var tmp = LoadAppIcon();
                        if (tmp != null)
                        {
                            using var large = new Icon(tmp, new Size(48, 48));
                            _cachedAppIconBitmap = large.ToBitmap();
                        }
                    }
                    else
                    {
                        using var large = new Icon(_cachedAppIcon, new Size(48, 48));
                        _cachedAppIconBitmap = large.ToBitmap();
                    }
                }

                var prevInterp = g.InterpolationMode;
                var prevSmooth = g.SmoothingMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                if (_cachedAppIconBitmap != null)
                {
                    g.DrawImage(_cachedAppIconBitmap, bounds);
                }
                else if (iconOverride != null)
                {
                    using var bmp = iconOverride.ToBitmap();
                    g.DrawImage(bmp, bounds);
                }
                g.InterpolationMode = prevInterp;
                g.SmoothingMode = prevSmooth;
            }
            catch { }
        }

        public static int GetStartupDpi(Control? c = null)
        {
            try
            {
                if (c != null && c.IsHandleCreated)
                {
                    uint wd = GetDpiForWindow(c.Handle);
                    if (wd >= 72 && wd <= 480) return (int)wd;
                }
                if (c != null && c.DeviceDpi > 0) return c.DeviceDpi;
                uint sd = GetDpiForSystem();
                if (sd >= 72 && sd <= 480) return (int)sd;
            }
            catch { }
            return 96;
        }

        public static int Dpi(Control? c, int px)
        {
            float dpi = GetStartupDpi(c);
            return (int)Math.Round(px * (dpi / 96.0f));
        }

        /// <summary>Scales a form's initial and minimum window bounds using true monitor DPI, clamped cleanly to WorkingArea.</summary>
        public static void ApplyScaledWindowBounds(Form form, int logicalW, int logicalH, int minLogicalW, int minLogicalH)
        {
            if (form == null) return;
            int dpi = GetStartupDpi(form);
            float scale = dpi / 96.0f;
            var area = Screen.FromPoint(Cursor.Position).WorkingArea;

            int minW = Math.Min((int)Math.Round(minLogicalW * scale), Math.Max(400, area.Width - 24));
            int minH = Math.Min((int)Math.Round(minLogicalH * scale), Math.Max(400, area.Height - 24));
            int targetW = Math.Min((int)Math.Round(logicalW * scale), Math.Max(minW, area.Width - 28));
            int targetH = Math.Min((int)Math.Round(logicalH * scale), Math.Max(minH, area.Height - 28));

            form.MinimumSize = new Size(minW, minH);
            form.Size = new Size(targetW, targetH);
        }

        // DWM Dark Title Bar & Win11 Rounded Corners
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWCP_ROUND = 2;
        private const int DWMWCP_ROUNDSMALL = 3;

        [StructLayout(LayoutKind.Sequential)]
        internal struct MARGINS
        {
            public int Left;
            public int Right;
            public int Top;
            public int Bottom;
        }

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS margins);

        [DllImport("user32.dll")]
        internal static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        internal static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        internal static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        internal static extern bool IsZoomed(IntPtr hWnd);

        internal const int WM_NCCALCSIZE = 0x0083;
        internal const int WM_NCHITTEST = 0x0084;
        internal const int WM_NCLBUTTONDOWN = 0x00A1;
        internal const int WM_MOUSEMOVE = 0x0200;
        internal const int WM_LBUTTONDOWN = 0x0201;
        internal const int HTCAPTION = 2;
        internal const int HTLEFT = 10;
        internal const int HTRIGHT = 11;
        internal const int HTTOP = 12;
        internal const int HTTOPLEFT = 13;
        internal const int HTTOPRIGHT = 14;
        internal const int HTBOTTOM = 15;
        internal const int HTBOTTOMLEFT = 16;
        internal const int HTBOTTOMRIGHT = 17;
        internal const uint SWP_NOSIZE = 0x0001;
        internal const uint SWP_NOMOVE = 0x0002;
        internal const uint SWP_NOZORDER = 0x0004;
        internal const uint SWP_NOACTIVATE = 0x0010;
        internal const uint SWP_FRAMECHANGED = 0x0020;

        internal static bool IsWindows11OrLater => Environment.OSVersion.Version.Build >= 22000;

        private static int ColorToColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);

        public static Color ResolveOpaqueParentBackColor(Control? control)
        {
            var cur = control?.Parent;
            while (cur != null)
            {
                if (cur.BackColor != Color.Transparent && cur.BackColor.A == 255)
                    return cur.BackColor;
                cur = cur.Parent;
            }
            return Shell;
        }

        internal static void ApplyRoundedWindowCorners(IntPtr hwnd, bool small = true)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int pref = small ? DWMWCP_ROUNDSMALL : DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int));
            }
            catch { }
        }

        internal static void ApplyFramelessWindowFrame(Form form)
        {
            if (form == null || !form.IsHandleCreated) return;
            try
            {
                ApplyRoundedWindowCorners(form.Handle, small: false);
                UpdateTitleBarNow(form);
                var margins = new MARGINS { Left = 0, Right = 0, Top = 0, Bottom = 1 };
                DwmExtendFrameIntoClientArea(form.Handle, ref margins);
                SetWindowPos(form.Handle, IntPtr.Zero, 0, 0, 0, 0,
                    SWP_FRAMECHANGED | SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
            }
            catch { }
        }

        public static void AttachHeaderDrag(Control control, Form targetForm)
        {
            if (control == null || targetForm == null) return;
            control.MouseDown += (_, e) =>
            {
                if (e.Button != MouseButtons.Left || e.Clicks > 1) return;
                if (targetForm.WindowState == FormWindowState.Normal)
                {
                    Point formPt = targetForm.PointToClient(control.PointToScreen(e.Location));
                    int edge = Dpi(targetForm, 4);
                    if (formPt.Y <= edge)
                    {
                        int ht = HTTOP;
                        if (formPt.X <= Dpi(targetForm, 10)) ht = HTTOPLEFT;
                        else if (formPt.X >= targetForm.ClientSize.Width - Dpi(targetForm, 10)) ht = HTTOPRIGHT;
                        ReleaseCapture();
                        SendMessage(targetForm.Handle, WM_NCLBUTTONDOWN, new IntPtr(ht), IntPtr.Zero);
                        return;
                    }
                }
                ReleaseCapture();
                SendMessage(targetForm.Handle, WM_NCLBUTTONDOWN, new IntPtr(HTCAPTION), IntPtr.Zero);
            };
            control.DoubleClick += (_, _) =>
            {
                if (!targetForm.MaximizeBox) return;
                targetForm.WindowState = targetForm.WindowState == FormWindowState.Maximized
                    ? FormWindowState.Normal
                    : FormWindowState.Maximized;
            };
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string? pszSubAppName, string? pszSubIdList);

        public static void UpdateTitleBarNow(Form form)
        {
            if (form == null || !form.IsHandleCreated) return;
            try
            {
                int useDark = IsDark ? 1 : 0;
                int hr = DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int));
                if (hr != 0)
                {
                    DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref useDark, sizeof(int));
                }
                if (form is GlassForm)
                {
                    int borderColor = ColorToColorRef(Border);
                    DwmSetWindowAttribute(form.Handle, DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));
                }
            }
            catch { }
        }

        public static void UpdateScrollbarThemeNow(Control control)
        {
            if (control == null || !control.IsHandleCreated) return;
            try { SetWindowTheme(control.Handle, IsDark ? "DarkMode_Explorer" : "Explorer", null); } catch { }
        }

        public static void ApplyDarkTitleBar(Form form)
        {
            if (form == null) return;
            if (form.IsHandleCreated)
                UpdateTitleBarNow(form);
            form.HandleCreated += (_, _) => UpdateTitleBarNow(form);
        }

        public static void ApplyDarkScrollbars(Control control)
        {
            if (control == null) return;
            if (control.IsHandleCreated)
                UpdateScrollbarThemeNow(control);
            control.HandleCreated += (_, _) => UpdateScrollbarThemeNow(control);
        }

        public static void EnableDoubleBuffer(Control control)
        {
            if (control == null) return;
            try
            {
                typeof(Control)
                    .GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(control, true, null);
            }
            catch { }
        }

        public static GraphicsPath CreateRoundedRectPath(Rectangle bounds, int radius) =>
            CreateRoundedRectPath(new RectangleF(bounds.X, bounds.Y, bounds.Width, bounds.Height), radius);

        public static GraphicsPath CreateRoundedRectPath(RectangleF bounds, float radius)
        {
            var path = new GraphicsPath();
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return path;

            float d = Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height));
            if (d <= 0.5f)
            {
                path.AddRectangle(bounds);
                return path;
            }

            var arc = new RectangleF(bounds.X, bounds.Y, d, d);
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - d;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - d;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void DrawStatusDotAndText(
            Graphics g,
            Rectangle bounds,
            Color dotColor,
            string text,
            Font font,
            Color textColor,
            int dotSize = 6,
            int gap = 6,
            bool rightAlign = false)
        {
            var prevMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Size textSize = string.IsNullOrEmpty(text)
                ? Size.Empty
                : TextRenderer.MeasureText(g, text, font, new Size(int.MaxValue, bounds.Height), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            int totalWidth = dotSize + (string.IsNullOrEmpty(text) ? 0 : gap + textSize.Width);
            int startX = rightAlign ? Math.Max(bounds.Left, bounds.Right - totalWidth) : bounds.Left;
            int dotY = bounds.Top + (bounds.Height - dotSize) / 2;

            using (var b = new SolidBrush(dotColor))
            {
                g.FillEllipse(b, startX, dotY, dotSize, dotSize);
            }

            if (!string.IsNullOrEmpty(text))
            {
                var textRect = new Rectangle(
                    startX + dotSize + gap,
                    bounds.Top,
                    Math.Max(0, bounds.Right - (startX + dotSize + gap)),
                    bounds.Height);

                TextRenderer.DrawText(
                    g,
                    text,
                    font,
                    textRect,
                    textColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            g.SmoothingMode = prevMode;
        }

        public static void DrawStatusPill(
            Graphics g,
            Rectangle bounds,
            Color dotColor,
            Color bgColor,
            Color borderColor,
            string text,
            Font font,
            Color textColor,
            int dotSize = 6)
        {
            var prevMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = new RectangleF(bounds.X, bounds.Y, Math.Max(1, bounds.Width - 1), Math.Max(1, bounds.Height - 1));
            float radius = rect.Height / 2f;
            using (var path = CreateRoundedRectPath(rect, radius))
            using (var bg = new SolidBrush(bgColor))
            using (var pen = new Pen(borderColor, 1f))
            {
                g.FillPath(bg, path);
                g.DrawPath(pen, path);
            }

            int padX = Math.Max(8, bounds.Height / 3);
            var inner = new Rectangle(bounds.X + padX, bounds.Y, Math.Max(0, bounds.Width - padX * 2), bounds.Height);
            DrawStatusDotAndText(g, inner, dotColor, text, font, textColor, dotSize, Math.Max(5, dotSize));

            g.SmoothingMode = prevMode;
        }

        // Dark ListView Styling Helper
        public sealed class DarkListViewOptions
        {
            public Func<ListViewItem, int, (bool UseDot, Color DotColor, Color TextColor, bool UseMono)>? SubItemStyle { get; init; }
            public Func<ListViewItem, int, (Color DotColor, Color BgColor, Color BorderColor, Color TextColor)?>? SubItemPill { get; init; }
            public Func<ListViewItem, Color>? ItemNameColor { get; init; }
            public Func<int, HorizontalAlignment>? ColumnAlignment { get; init; }
            public Func<int, bool>? ColumnPathEllipsis { get; init; }
            public Func<int, string?>? SortIndicator { get; init; }
            public int RowHeight { get; init; } = 30;
            public Func<ListViewItem?>? GetHoveredItem { get; init; }
        }

        private const int WM_PAINT = 0x000F;

        public static void ApplyDarkListView(ListView lv, DarkListViewOptions? options = null)
        {
            if (lv == null) return;
            options ??= new DarkListViewOptions();

            lv.OwnerDraw = true;
            lv.BorderStyle = BorderStyle.None;
            lv.GridLines = false;
            lv.FullRowSelect = true;
            lv.HideSelection = false;
            lv.BackColor = Shell;
            lv.ForeColor = TextHi;
            EnableDoubleBuffer(lv);
            ApplyDarkScrollbars(lv);

            // Enforce crisp row height via small ImageList if in Details view
            if (lv.View == View.Details && lv.SmallImageList == null)
            {
                int rowH = Dpi(lv, options.RowHeight);
                var spacer = new ImageList { ImageSize = new Size(1, Math.Max(18, rowH)), ColorDepth = ColorDepth.Depth32Bit };
                lv.SmallImageList = spacer;
            }

            lv.DrawColumnHeader += (s, e) =>
            {
                if (e.Bounds.Width <= 0 || e.Bounds.Height <= 0) return;
                using var bg = new SolidBrush(Sidebar);
                e.Graphics.FillRectangle(bg, e.Bounds);

                using var borderPen = new Pen(Hairline, 1f);
                e.Graphics.DrawLine(borderPen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

                string headerText = e.Header?.Text ?? "";
                string? sortGlyph = options.SortIndicator?.Invoke(e.ColumnIndex);
                if (!string.IsNullOrEmpty(sortGlyph))
                    headerText = $"{headerText} {sortGlyph}";

                var align = options.ColumnAlignment?.Invoke(e.ColumnIndex) ?? e.Header?.TextAlign ?? HorizontalAlignment.Left;
                var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
                flags |= align == HorizontalAlignment.Right ? TextFormatFlags.Right : TextFormatFlags.Left;

                int pad = Dpi(lv, 10);
                var textBounds = new Rectangle(e.Bounds.Left + pad, e.Bounds.Top, Math.Max(0, e.Bounds.Width - pad * 2), e.Bounds.Height - 1);
                var hdrFont = GetCachedUiFont(8.25f, FontWeight.Medium);
                TextRenderer.DrawText(e.Graphics, headerText, hdrFont, textBounds, TextLo, flags);
            };

            lv.DrawItem += (s, e) =>
            {
                if (lv.View != View.Details)
                    e.DrawDefault = true;
            };

            lv.DrawSubItem += (s, e) =>
            {
                if (e.Item == null || e.Bounds.Width <= 0 || e.Bounds.Height <= 0) return;

                bool isSelected = e.Item.Selected;
                bool isHovered = options.GetHoveredItem?.Invoke() == e.Item;
                Color rowBg = isSelected ? SelectedRow : (isHovered ? RowHover : Shell);

                using (var bg = new SolidBrush(rowBg))
                    e.Graphics.FillRectangle(bg, e.Bounds);

                // Row bottom hairline
                using (var div = new Pen(RowDivider, 1f))
                    e.Graphics.DrawLine(div, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

                // Selected row subtle top/bottom border highlight
                if (isSelected)
                {
                    using var selPen = new Pen(SelectedRowBorder, 1f);
                    e.Graphics.DrawLine(selPen, e.Bounds.Left, e.Bounds.Top, e.Bounds.Right, e.Bounds.Top);
                    e.Graphics.DrawLine(selPen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                }

                int padX = Dpi(lv, 10);
                var contentBounds = new Rectangle(
                    e.Bounds.Left + padX,
                    e.Bounds.Top,
                    Math.Max(0, e.Bounds.Width - padX * 2),
                    e.Bounds.Height - 1);

                // Custom dark checkbox on column 0 when CheckBoxes = true
                if (e.ColumnIndex == 0 && lv.CheckBoxes)
                {
                    int boxSize = Dpi(lv, 14);
                    int boxX = contentBounds.Left;
                    int boxY = contentBounds.Top + (contentBounds.Height - boxSize) / 2;
                    var boxRect = new Rectangle(boxX, boxY, boxSize, boxSize);

                    var prevSmooth = e.Graphics.SmoothingMode;
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var path = CreateRoundedRectPath(boxRect, Dpi(lv, 3)))
                    {
                        if (e.Item.Checked)
                        {
                            using var fill = new SolidBrush(Live);
                            e.Graphics.FillPath(fill, path);
                            using var chkPen = new Pen(CheckGlyph, Math.Max(1.6f, Dpi(lv, 2) * 0.9f))
                            {
                                StartCap = LineCap.Round,
                                EndCap = LineCap.Round,
                                LineJoin = LineJoin.Round
                            };
                            e.Graphics.DrawLines(chkPen, new[]
                            {
                                new PointF(boxX + boxSize * 0.24f, boxY + boxSize * 0.54f),
                                new PointF(boxX + boxSize * 0.44f, boxY + boxSize * 0.74f),
                                new PointF(boxX + boxSize * 0.78f, boxY + boxSize * 0.30f)
                            });
                        }
                        else
                        {
                            using var fill = new SolidBrush(Control);
                            using var border = new Pen(BorderHover, 1f);
                            e.Graphics.FillPath(fill, path);
                            e.Graphics.DrawPath(border, path);
                        }
                    }
                    e.Graphics.SmoothingMode = prevSmooth;

                    int gap = Dpi(lv, 8);
                    contentBounds = new Rectangle(
                        boxX + boxSize + gap,
                        contentBounds.Top,
                        Math.Max(0, contentBounds.Right - (boxX + boxSize + gap)),
                        contentBounds.Height);
                }

                string cellText = e.SubItem?.Text ?? "";
                var pill = options.SubItemPill?.Invoke(e.Item, e.ColumnIndex);
                if (pill.HasValue)
                {
                    var p = pill.Value;
                    var pillFont = GetCachedUiFont(8.0f, FontWeight.Medium);
                    int dotSz = Dpi(lv, 5);
                    var textSz = TextRenderer.MeasureText(e.Graphics, cellText, pillFont, new Size(int.MaxValue, contentBounds.Height), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    int pillH = Math.Min(Dpi(lv, 20), Math.Max(Dpi(lv, 17), contentBounds.Height - Dpi(lv, 6)));
                    int pillW = Math.Min(contentBounds.Width, textSz.Width + dotSz + Dpi(lv, 21));
                    int pillY = contentBounds.Top + (contentBounds.Height - pillH) / 2;
                    DrawStatusPill(e.Graphics, new Rectangle(contentBounds.Left, pillY, pillW, pillH), p.DotColor, p.BgColor, p.BorderColor, cellText, pillFont, p.TextColor, dotSz);
                    return;
                }

                var style = options.SubItemStyle?.Invoke(e.Item, e.ColumnIndex);
                bool useDot = style?.UseDot ?? false;
                Color dotColor = style?.DotColor ?? Live;
                Color textColor = style?.TextColor ?? (e.ColumnIndex == 0 && options.ItemNameColor != null
                    ? options.ItemNameColor(e.Item)
                    : (e.ColumnIndex == 0 ? TextHi : TextMid));
                bool useMono = style?.UseMono ?? false;

                Font drawFont = useMono
                    ? GetCachedMonoFont(8.25f, FontWeight.Regular)
                    : (e.ColumnIndex == 0 ? GetCachedUiFont(9.0f, FontWeight.Medium) : GetCachedUiFont(8.75f, FontWeight.Regular));

                if (useDot)
                {
                    DrawStatusDotAndText(g: e.Graphics, bounds: contentBounds, dotColor: dotColor, text: cellText, font: drawFont, textColor: textColor, dotSize: Dpi(lv, 6), gap: Dpi(lv, 6));
                }
                else
                {
                    var align = options.ColumnAlignment?.Invoke(e.ColumnIndex) ?? e.Header?.TextAlign ?? HorizontalAlignment.Left;
                    bool usePathEllipsis = options.ColumnPathEllipsis?.Invoke(e.ColumnIndex) ?? false;
                    var flags = TextFormatFlags.VerticalCenter | (usePathEllipsis ? TextFormatFlags.PathEllipsis : TextFormatFlags.EndEllipsis) | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
                    flags |= align == HorizontalAlignment.Right ? TextFormatFlags.Right : TextFormatFlags.Left;
                    TextRenderer.DrawText(e.Graphics, cellText, drawFont, contentBounds, textColor, flags);
                }
            };
        }
    }

    public sealed class GlassListView : ListView
    {
        private ListViewItem? _hoveredItem;
        private const int WM_PAINT = 0x000F;
        private const int LVM_GETHEADER = 0x101F;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        public ListViewItem? HoveredItem => _hoveredItem;

        public GlassListView()
        {
            DoubleBuffered = true;
            BorderStyle = BorderStyle.None;
            BackColor = GlassTheme.Shell;
            ForeColor = GlassTheme.TextHi;
            FullRowSelect = true;
            GridLines = false;
            HideSelection = false;
            // Keep ListView.Font on a system GDI font: assigning a PrivateFontCollection Font
            // suppresses WinForms DrawColumnHeader (DCH=0) and renders a white SysHeader32.
            // All header/cell text is still owner-drawn with embedded IBM Plex Sans / JetBrains Mono.
            Font = SystemFonts.MessageBoxFont;
        }

        private const int WM_PRINTCLIENT = 0x0318;

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if ((m.Msg == WM_PAINT || m.Msg == WM_PRINTCLIENT) && View == View.Details)
            {
                try
                {
                    int emptyTop = 0;
                    if (Items.Count > 0)
                    {
                        emptyTop = Items[Items.Count - 1].Bounds.Bottom;
                    }
                    else
                    {
                        IntPtr hHeader = SendMessage(Handle, LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero);
                        if (hHeader != IntPtr.Zero && GetWindowRect(hHeader, out var hr))
                            emptyTop = Math.Max(0, hr.Bottom - hr.Top);
                    }

                    if (emptyTop < ClientSize.Height && ClientSize.Width > 0)
                    {
                        using var g = Graphics.FromHwnd(Handle);
                        using var b = new SolidBrush(GlassTheme.Shell);
                        g.FillRectangle(b, 0, Math.Max(0, emptyTop), ClientSize.Width, ClientSize.Height - Math.Max(0, emptyTop));
                    }
                }
                catch { }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var hit = HitTest(e.Location);
            if (!ReferenceEquals(hit.Item, _hoveredItem))
            {
                var prev = _hoveredItem;
                _hoveredItem = hit.Item;
                if (prev != null)
                {
                    try { Invalidate(prev.Bounds); } catch { }
                }
                if (_hoveredItem != null)
                {
                    try { Invalidate(_hoveredItem.Bounds); } catch { }
                }
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoveredItem != null)
            {
                var prev = _hoveredItem;
                _hoveredItem = null;
                try { Invalidate(prev.Bounds); } catch { }
            }
        }
    }

    public sealed class GlassButton : Button
    {
        private ButtonVariant _variant = ButtonVariant.Secondary;
        private bool _isHovered;
        private bool _isPressed;
        private int _cornerRadius = 7;
        private Action<Graphics, Rectangle, Color>? _iconPainter;
        private string? _badgeText;

        public GlassButton()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);

            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            BackColor = Color.Transparent;
            ForeColor = GlassTheme.TextHi;
            Cursor = Cursors.Hand;
            Font = GlassTheme.TypeScale.Button;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public ButtonVariant Variant
        {
            get => _variant;
            set
            {
                if (_variant != value)
                {
                    _variant = value;
                    if (_variant == ButtonVariant.Luminous)
                        Font = GlassTheme.TypeScale.ButtonCta;
                    Invalidate();
                }
            }
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int CornerRadius
        {
            get => _cornerRadius;
            set { _cornerRadius = Math.Max(0, value); Invalidate(); }
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Action<Graphics, Rectangle, Color>? IconPainter
        {
            get => _iconPainter;
            set { _iconPainter = value; Invalidate(); }
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string? BadgeText
        {
            get => _badgeText;
            set { _badgeText = value; Invalidate(); }
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Color? DotColor { get; set; }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            _isPressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            base.OnMouseDown(mevent);
            if (mevent.Button == MouseButtons.Left)
            {
                _isPressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            base.OnMouseUp(mevent);
            _isPressed = false;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        private (Color bg, Color border, Color fg) ResolvePalette()
        {
            bool hot = Enabled && (_isHovered || _isPressed);
            var (bg, border, fg) = _variant switch
            {
                ButtonVariant.Luminous => (
                    hot ? GlassTheme.CtaBgHover : GlassTheme.CtaBg,
                    hot ? GlassTheme.CtaBorderHover : GlassTheme.CtaBorder,
                    GlassTheme.CtaInk),
                ButtonVariant.DangerTint => (
                    hot ? GlassTheme.DangerHover : GlassTheme.DangerBg,
                    hot ? GlassTheme.DangerBorderHover : GlassTheme.DangerBorder,
                    GlassTheme.DangerFg),
                ButtonVariant.Ghost => (
                    hot ? GlassTheme.GhostHover : Color.Transparent,
                    Color.Transparent,
                    hot ? GlassTheme.TextHi : GlassTheme.TextMid),
                ButtonVariant.GhostDanger => (
                    hot ? GlassTheme.DangerBg : Color.Transparent,
                    Color.Transparent,
                    hot ? GlassTheme.DangerFgHover : GlassTheme.DangerFg),
                ButtonVariant.Pill => (
                    hot ? GlassTheme.PillHover : GlassTheme.PillBg,
                    hot ? GlassTheme.BorderHover : GlassTheme.Border,
                    hot ? GlassTheme.TextHi : GlassTheme.TextMid),
                ButtonVariant.PillActive => (
                    GlassTheme.PillActiveBg,
                    GlassTheme.PillActiveBorder,
                    GlassTheme.TextHi),
                ButtonVariant.PillAlert => (
                    hot ? GlassTheme.PillAlertHover : GlassTheme.WarnBg,
                    GlassTheme.WarnBorder,
                    GlassTheme.WarnAlertFg),
                _ => (
                    hot ? GlassTheme.ControlHover : GlassTheme.Control,
                    hot ? GlassTheme.BorderHover : GlassTheme.Border,
                    GlassTheme.TextHi)
            };

            if (!Enabled)
            {
                if (_variant == ButtonVariant.Luminous)
                {
                    bg = GlassTheme.CtaDisabledBg;
                    border = GlassTheme.CtaDisabledBorder;
                    fg = GlassTheme.CtaDisabledFg;
                }
                else
                {
                    if (bg != Color.Transparent)
                        bg = GlassTheme.DisabledBg;
                    if (border != Color.Transparent)
                        border = GlassTheme.Hairline;
                    fg = GlassTheme.DisabledFg;
                }
            }

            return (bg, border, fg);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            var g = pevent.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color parentBg = GlassTheme.ResolveOpaqueParentBackColor(this);
            // Clear BEFORE enabling AntiAlias so (0,y)/(x,0) never blend with stale pixels (prevents L-shaped seam)
            g.SmoothingMode = SmoothingMode.None;
            g.Clear(parentBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var (bg, border, fg) = ResolvePalette();
            float radius = (_variant is ButtonVariant.Pill or ButtonVariant.PillActive or ButtonVariant.PillAlert)
                ? (Height - 2) / 2f
                : GlassTheme.Dpi(this, _cornerRadius);

            var rect = new RectangleF(0.5f, 0.5f, Math.Max(1, Width - 1.5f), Math.Max(1, Height - 1.5f));
            using (var path = GlassTheme.CreateRoundedRectPath(rect, radius))
            {
                if (bg != Color.Transparent)
                {
                    using var fill = new SolidBrush(bg);
                    g.FillPath(fill, path);
                }
                if (border != Color.Transparent)
                {
                    using var pen = new Pen(border, 1f);
                    g.DrawPath(pen, path);
                }
            }

            if (Focused && ShowFocusCues)
            {
                var focusRect = new RectangleF(2f, 2f, Math.Max(1, Width - 4.5f), Math.Max(1, Height - 4.5f));
                using var focusPath = GlassTheme.CreateRoundedRectPath(focusRect, Math.Max(2f, radius - 1.5f));
                using var focusPen = new Pen(GlassTheme.FocusRing, 1.4f);
                g.DrawPath(focusPen, focusPath);
            }

            bool hasText = !string.IsNullOrEmpty(Text);
            int iconSize = GlassTheme.Dpi(this, hasText ? 14 : 15);
            int gap = GlassTheme.Dpi(this, 6);
            bool hasIcon = _iconPainter != null;
            bool hasDot = DotColor.HasValue;
            int dotSize = GlassTheme.Dpi(this, 6);
            bool hasBadge = !string.IsNullOrEmpty(_badgeText);

            Size textSize = hasText
                ? TextRenderer.MeasureText(g, Text, Font, new Size(int.MaxValue, Height), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix)
                : Size.Empty;

            Font? badgeFont = hasBadge ? GlassTheme.GetCachedMonoFont(7.75f, FontWeight.Medium) : null;
            Size badgeSize = hasBadge && badgeFont != null
                ? TextRenderer.MeasureText(g, _badgeText, badgeFont, new Size(int.MaxValue, Height), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix)
                : Size.Empty;

            int badgePadX = hasBadge ? GlassTheme.Dpi(this, 6) : 0;
            int badgePillW = hasBadge ? badgeSize.Width + badgePadX * 2 : 0;
            int contentWidth = 0;
            if (hasDot) contentWidth += dotSize + (hasText || hasBadge ? gap : 0);
            if (hasIcon) contentWidth += iconSize + (hasText || hasBadge ? gap : 0);
            if (hasText) contentWidth += textSize.Width;
            if (hasBadge) contentWidth += (hasText ? gap : 0) + badgePillW;

            int x = Math.Max(GlassTheme.Dpi(this, 6), (Width - contentWidth) / 2);

            if (hasDot)
            {
                int dy = (Height - dotSize) / 2;
                using var db = new SolidBrush(Enabled ? DotColor!.Value : Color.FromArgb(100, DotColor!.Value));
                g.FillEllipse(db, x, dy, dotSize, dotSize);
                x += dotSize + gap;
            }

            if (hasIcon)
            {
                int iy = (Height - iconSize) / 2;
                _iconPainter!.Invoke(g, new Rectangle(x, iy, iconSize, iconSize), fg);
                x += iconSize + gap;
            }

            if (hasText)
            {
                int maxTextW = Math.Max(0, Width - x - (hasBadge ? badgePillW + gap : 0) - GlassTheme.Dpi(this, 4));
                var textRect = new Rectangle(x, 0, Math.Min(textSize.Width + 2, maxTextW), Height);
                TextRenderer.DrawText(
                    g,
                    Text,
                    Font,
                    textRect,
                    fg,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                x += textSize.Width + gap;
            }

            if (hasBadge && badgeFont != null)
            {
                int badgeH = Math.Min(Height - GlassTheme.Dpi(this, 10), Math.Max(GlassTheme.Dpi(this, 18), badgeSize.Height + GlassTheme.Dpi(this, 4)));
                int badgeY = (Height - badgeH) / 2;
                var pillRect = new RectangleF(x, badgeY, badgePillW, badgeH);
                Color pillBg = _variant == ButtonVariant.Luminous ? GlassTheme.BadgeChipLuminousBg : GlassTheme.BadgeChipBg;
                Color badgeColor = _variant == ButtonVariant.Luminous ? GlassTheme.CtaInk : GlassTheme.TextMid;
                if (!Enabled) badgeColor = fg;
                using (var pp = GlassTheme.CreateRoundedRectPath(pillRect, badgeH / 2f))
                using (var pb = new SolidBrush(pillBg))
                    g.FillPath(pb, pp);

                var badgeRect = new Rectangle(x, badgeY, badgePillW, badgeH);
                TextRenderer.DrawText(
                    g,
                    _badgeText,
                    badgeFont,
                    badgeRect,
                    badgeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }
    }

    public sealed class GlassToggleSwitch : Control
    {
        private bool _checked;
        private bool _visuallyDisabled;

        public event EventHandler? CheckedChanged;
        public event EventHandler? DisabledClickAttempted;

        public GlassToggleSwitch()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable |
                ControlStyles.StandardClick,
                true);

            AccessibleRole = AccessibleRole.CheckButton;
            Cursor = Cursors.Hand;
            TabStop = true;
            BackColor = GlassTheme.Shell;
            Size = new Size(32, 18);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent) { }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool Checked
        {
            get => _checked;
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    CheckedChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool VisuallyDisabled
        {
            get => _visuallyDisabled;
            set
            {
                if (_visuallyDisabled != value)
                {
                    _visuallyDisabled = value;
                    Cursor = (Enabled && !_visuallyDisabled) ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int w = GlassTheme.Dpi(this, 30);
            int h = GlassTheme.Dpi(this, 17);
            if (Width < w || Height < h)
                Size = new Size(w, h);
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!Enabled) return;
            if (_visuallyDisabled)
            {
                Focus();
                DisabledClickAttempted?.Invoke(this, EventArgs.Empty);
                return;
            }
            Focus();
            Checked = !Checked;
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData == Keys.Space || keyData == Keys.Return || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Return))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                if (_visuallyDisabled)
                {
                    DisabledClickAttempted?.Invoke(this, EventArgs.Empty);
                    return;
                }
                Checked = !Checked;
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = (Enabled && !_visuallyDisabled) ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;

            Color parentBg = GlassTheme.ResolveOpaqueParentBackColor(this);
            g.SmoothingMode = SmoothingMode.None;
            g.Clear(parentBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int w = GlassTheme.Dpi(this, 30);
            int h = GlassTheme.Dpi(this, 17);
            int x = (Width - w) / 2;
            int y = (Height - h) / 2;

            bool active = Enabled && !_visuallyDisabled;
            var trackRect = new RectangleF(x + 0.5f, y + 0.5f, w - 1f, h - 1f);
            Color trackColor = !active
                ? GlassTheme.SwitchDisabledTrack
                : (_checked ? GlassTheme.Live : GlassTheme.SwitchOffTrack);

            using (var path = GlassTheme.CreateRoundedRectPath(trackRect, (h - 1f) / 2f))
            using (var brush = new SolidBrush(trackColor))
            {
                g.FillPath(brush, path);
            }

            int pad = Math.Max(2, GlassTheme.Dpi(this, 2));
            int thumbSize = h - pad * 2;
            int thumbX = _checked ? (x + w - pad - thumbSize) : (x + pad);
            int thumbY = y + pad;
            Color thumbColor = active ? GlassTheme.SwitchThumb : GlassTheme.SwitchDisabledThumb;
            using (var thumbBrush = new SolidBrush(thumbColor))
            {
                g.FillEllipse(thumbBrush, thumbX, thumbY, thumbSize, thumbSize);
            }
            if (!GlassTheme.IsDark && active)
            {
                using var thumbBorder = new Pen(Color.FromArgb(38, 17, 19, 24), 1f);
                g.DrawEllipse(thumbBorder, thumbX, thumbY, thumbSize, thumbSize);
            }

            if (Focused && ShowFocusCues)
            {
                var focusRect = new RectangleF(x - 1.5f, y - 1.5f, w + 2.5f, h + 2.5f);
                using var fp = GlassTheme.CreateRoundedRectPath(focusRect, (h + 2.5f) / 2f);
                using var pen = new Pen(GlassTheme.FocusRing, 1.3f);
                g.DrawPath(pen, fp);
            }
        }
    }

    public sealed class GlassCheckBox : Control
    {
        private bool _checked;
        private bool _hovered;

        public event EventHandler? CheckedChanged;

        public GlassCheckBox()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable |
                ControlStyles.StandardClick,
                true);

            AccessibleRole = AccessibleRole.CheckButton;
            Cursor = Cursors.Hand;
            TabStop = true;
            BackColor = GlassTheme.Shell;
            ForeColor = GlassTheme.TextHi;
            Font = GlassTheme.TypeScale.Body;
            AutoSize = true;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool Checked
        {
            get => _checked;
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    CheckedChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int box = GlassTheme.Dpi(this, 14);
            int gap = GlassTheme.Dpi(this, 8);
            var sz = string.IsNullOrEmpty(Text)
                ? Size.Empty
                : TextRenderer.MeasureText(Text, Font, new Size(int.MaxValue, 0), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int h = Math.Max(GlassTheme.Dpi(this, 20), Math.Max(box + 4, sz.Height + 4));
            int w = box + (sz.Width > 0 ? gap + sz.Width : 0) + GlassTheme.Dpi(this, 4);
            return new Size(w, h);
        }

        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            if (AutoSize)
            {
                var pref = GetPreferredSize(Size.Empty);
                width = pref.Width;
                height = pref.Height;
            }
            base.SetBoundsCore(x, y, width, height, specified);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            if (AutoSize) Size = GetPreferredSize(Size.Empty);
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (AutoSize) Size = GetPreferredSize(Size.Empty);
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (Enabled) { Focus(); Checked = !Checked; }
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData == Keys.Space || keyData == Keys.Return || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Return))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                Checked = !Checked;
            }
        }

        protected override void OnPaintBackground(PaintEventArgs pevent) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color parentBg = GlassTheme.ResolveOpaqueParentBackColor(this);
            g.SmoothingMode = SmoothingMode.None;
            g.Clear(parentBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int box = GlassTheme.Dpi(this, 14);
            int bx = 1;
            int by = (Height - box) / 2;
            var boxRect = new RectangleF(bx, by, box, box);

            using (var path = GlassTheme.CreateRoundedRectPath(boxRect, GlassTheme.Dpi(this, 3)))
            {
                if (_checked)
                {
                    using var fill = new SolidBrush(Enabled ? GlassTheme.Live : GlassTheme.CheckDisabledBg);
                    g.FillPath(fill, path);
                    using var chkPen = new Pen(GlassTheme.CheckGlyph, Math.Max(1.6f, GlassTheme.Dpi(this, 2) * 0.9f))
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round,
                        LineJoin = LineJoin.Round
                    };
                    g.DrawLines(chkPen, new[]
                    {
                        new PointF(bx + box * 0.24f, by + box * 0.54f),
                        new PointF(bx + box * 0.44f, by + box * 0.74f),
                        new PointF(bx + box * 0.78f, by + box * 0.30f)
                    });
                }
                else
                {
                    using var fill = new SolidBrush(_hovered && Enabled ? GlassTheme.ControlHover : GlassTheme.Control);
                    using var border = new Pen(Focused ? GlassTheme.FocusRing : (_hovered ? GlassTheme.TextLo : GlassTheme.BorderHover), 1f);
                    g.FillPath(fill, path);
                    g.DrawPath(border, path);
                }
            }

            if (!string.IsNullOrEmpty(Text))
            {
                int gap = GlassTheme.Dpi(this, 8);
                var textRect = new Rectangle(bx + box + gap, 0, Math.Max(0, Width - (bx + box + gap)), Height);
                TextRenderer.DrawText(
                    g,
                    Text,
                    Font,
                    textRect,
                    Enabled ? ForeColor : GlassTheme.TextLo,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }
    }

    public sealed class GlassComboBox : ComboBox
    {
        private bool _isHovered;
        private bool _popupOpen;
        private bool _keyboardFocused;
        private long _lastPopupCloseTick;
        private ToolStripDropDown? _popup;
        private PopupListControl? _popupList;

        private const int WM_PAINT = 0x000F;
        private const int WM_NCPAINT = 0x0085;
        private const int WM_ERASEBKGND = 0x0014;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONDBLCLK = 0x0203;
        private const int CB_SHOWDROPDOWN = 0x014F;
        private const int WS_BORDER = 0x00800000;
        private const int WS_EX_CLIENTEDGE = 0x00000200;

        [StructLayout(LayoutKind.Sequential)]
        private struct PAINTSTRUCT
        {
            public IntPtr hdc;
            public bool fErase;
            public int rcLeft, rcTop, rcRight, rcBottom;
            public bool fRestore;
            public bool fIncUpdate;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] rgbReserved;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr BeginPaint(IntPtr hWnd, out PAINTSTRUCT lpPaint);

        [DllImport("user32.dll")]
        private static extern bool EndPaint(IntPtr hWnd, ref PAINTSTRUCT lpPaint);

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.Style &= ~WS_BORDER;
                cp.ExStyle &= ~WS_EX_CLIENTEDGE;
                return cp;
            }
        }

        public GlassComboBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            BackColor = GlassTheme.Control;
            ForeColor = GlassTheme.TextHi;
            Font = GlassTheme.TypeScale.Button;
            Cursor = Cursors.Hand;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ItemHeight = Math.Max(GlassTheme.Dpi(this, 22), Font.Height + GlassTheme.Dpi(this, 6));
            // Clear any leftover clip region so anti-aliased rounded border draws smoothly against Parent.BackColor
            if (Region != null)
            {
                var old = Region;
                Region = null;
                old.Dispose();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            _keyboardFocused = Control.MouseButtons == MouseButtons.None;
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            _keyboardFocused = false;
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.F4 || (e.Alt && (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up))))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                ToggleCustomPopup();
                return;
            }
            if (e.KeyCode == Keys.Tab || e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
            {
                _keyboardFocused = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            // Fallback only if native list ever paints; real popup is rendered via PopupListControl
            if (e.Index < 0 || e.Index >= Items.Count) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using var b = new SolidBrush(selected ? GlassTheme.ControlHover : GlassTheme.MenuSurface);
            e.Graphics.FillRectangle(b, e.Bounds);
            string text = GetItemText(Items[e.Index]) ?? "";
            int pad = GlassTheme.Dpi(this, 10);
            var textRect = new Rectangle(e.Bounds.Left + pad, e.Bounds.Top, Math.Max(0, e.Bounds.Width - pad * 2), e.Bounds.Height);
            TextRenderer.DrawText(
                e.Graphics,
                text,
                Font,
                textRect,
                Enabled ? GlassTheme.TextHi : GlassTheme.TextLo,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_LBUTTONDOWN || m.Msg == WM_LBUTTONDBLCLK)
            {
                if (Enabled)
                {
                    _keyboardFocused = false;
                    Focus();
                    ToggleCustomPopup();
                }
                return;
            }

            if (m.Msg == CB_SHOWDROPDOWN)
            {
                if (m.WParam != IntPtr.Zero) OpenCustomPopup();
                else CloseCustomPopup();
                return;
            }

            if (m.Msg == WM_NCPAINT)
            {
                m.Result = IntPtr.Zero;
                return;
            }

            if (m.Msg == WM_ERASEBKGND)
            {
                m.Result = (IntPtr)1;
                return;
            }

            if (m.Msg == WM_PAINT)
            {
                IntPtr hdc = BeginPaint(Handle, out var ps);
                try
                {
                    using var g = Graphics.FromHdc(hdc);
                    PaintClosedBox(g);
                }
                finally
                {
                    EndPaint(Handle, ref ps);
                }
                return;
            }

            base.WndProc(ref m);
        }

        public void OpenCustomPopup()
        {
            if (!Enabled || !IsHandleCreated || Items.Count == 0 || _popupOpen) return;
            // Avoid immediate reopen when user clicks the trigger button to dismiss an open popup
            if (Environment.TickCount64 - _lastPopupCloseTick < 140) return;

            var items = new string[Items.Count];
            for (int i = 0; i < Items.Count; i++)
                items[i] = GetItemText(Items[i]) ?? "";

            int rowH = GlassTheme.Dpi(this, 30);
            int pad = GlassTheme.Dpi(this, 4);
            int maxRows = Math.Min(items.Length, 10);
            int listW = Math.Max(Width, GlassTheme.Dpi(this, 104));
            int listH = maxRows * rowH + pad * 2;

            var list = new PopupListControl(this, items, SelectedIndex, rowH, pad)
            {
                Size = new Size(listW, listH)
            };

            var host = new ToolStripControlHost(list)
            {
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                AutoSize = false,
                Size = new Size(listW, listH)
            };

            var popup = new RoundedDropDown
            {
                AutoSize = false,
                Size = new Size(listW, listH),
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = GlassTheme.MenuSurface,
                DropShadowEnabled = true
            };
            popup.Items.Add(host);

            list.ItemChosen += idx =>
            {
                if (idx >= 0 && idx < Items.Count && idx != SelectedIndex)
                {
                    SelectedIndex = idx;
                }
                CloseCustomPopup();
            };
            list.CancelRequested += () => CloseCustomPopup();

            popup.Closed += (_, _) =>
            {
                _popupOpen = false;
                _lastPopupCloseTick = Environment.TickCount64;
                _popup = null;
                _popupList = null;
                if (!IsDisposed) Invalidate();
            };

            _popup = popup;
            _popupList = list;
            _popupOpen = true;
            Invalidate();

            // Place 4px below trigger; flip above if near bottom of screen
            var screenPt = PointToScreen(new Point(0, Height + GlassTheme.Dpi(this, 4)));
            var area = Screen.FromControl(this).WorkingArea;
            if (screenPt.Y + listH > area.Bottom)
            {
                screenPt.Y = PointToScreen(new Point(0, -listH - GlassTheme.Dpi(this, 4))).Y;
            }
            if (screenPt.X + listW > area.Right)
            {
                screenPt.X = Math.Max(area.Left, area.Right - listW);
            }

            popup.Show(screenPt);
            GlassTheme.ApplyRoundedWindowCorners(popup.Handle, small: false);
            list.Focus();
        }

        public void CloseCustomPopup()
        {
            if (_popup != null)
            {
                try { _popup.Close(ToolStripDropDownCloseReason.ItemClicked); } catch { }
            }
        }

        private void ToggleCustomPopup()
        {
            if (_popupOpen) CloseCustomPopup();
            else OpenCustomPopup();
        }

        private void PaintClosedBox(Graphics g)
        {
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color parentBg = GlassTheme.ResolveOpaqueParentBackColor(this);
            g.SmoothingMode = SmoothingMode.None;
            g.Clear(parentBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            bool hot = Enabled && (_isHovered || _popupOpen);
            Color bg = Enabled
                ? (_popupOpen ? GlassTheme.ControlHover : (hot ? GlassTheme.ControlHover : GlassTheme.Control))
                : GlassTheme.DisabledBg;

            // Calm hairline border: NEVER draw a harsh white FocusRing on click
            Color border = _popupOpen
                ? GlassTheme.BorderHover
                : (hot ? GlassTheme.BorderHover : (_keyboardFocused && Focused ? GlassTheme.BorderHover : GlassTheme.Border));
            Color fg = Enabled ? GlassTheme.TextHi : GlassTheme.TextLo;

            float radius = GlassTheme.Dpi(this, 7);
            var rect = new RectangleF(0.5f, 0.5f, Math.Max(1, Width - 1.5f), Math.Max(1, Height - 1.5f));
            using (var path = GlassTheme.CreateRoundedRectPath(rect, radius))
            using (var fill = new SolidBrush(bg))
            using (var pen = new Pen(border, 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }

            int chevronArea = GlassTheme.Dpi(this, 30);
            int padLeft = GlassTheme.Dpi(this, 10);
            string display = SelectedIndex >= 0 && SelectedIndex < Items.Count
                ? (GetItemText(Items[SelectedIndex]) ?? "")
                : "";

            var textRect = new Rectangle(padLeft, 0, Math.Max(0, Width - padLeft - chevronArea), Height);
            TextRenderer.DrawText(
                g,
                display,
                Font,
                textRect,
                fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            int chevSize = GlassTheme.Dpi(this, 12);
            int chevX = Width - GlassTheme.Dpi(this, 10) - chevSize;
            int chevY = (Height - chevSize) / 2;
            var chevColor = Enabled ? (hot ? GlassTheme.TextHi : GlassTheme.TextMid) : GlassTheme.TextLo;
            if (_popupOpen)
                GlassIcons.ChevronUp(g, new Rectangle(chevX, chevY, chevSize, chevSize), chevColor);
            else
                GlassIcons.ChevronDown(g, new Rectangle(chevX, chevY, chevSize, chevSize), chevColor);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                CloseCustomPopup();
                _popupList?.Dispose();
                _popup?.Dispose();
            }
            base.Dispose(disposing);
        }

        private sealed class RoundedDropDown : ToolStripDropDown
        {
            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                GlassTheme.ApplyRoundedWindowCorners(Handle, small: false);
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                using var b = new SolidBrush(GlassTheme.MenuSurface);
                e.Graphics.FillRectangle(b, ClientRectangle);
            }
        }

        private sealed class PopupListControl : Control
        {
            private readonly GlassComboBox _owner;
            private readonly string[] _items;
            private readonly int _selectedIndex;
            private readonly int _rowHeight;
            private readonly int _pad;
            private int _hotIndex;

            public event Action<int>? ItemChosen;
            public event Action? CancelRequested;

            public PopupListControl(GlassComboBox owner, string[] items, int selectedIndex, int rowHeight, int pad)
            {
                SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.Selectable,
                    true);

                _owner = owner;
                _items = items;
                _selectedIndex = selectedIndex;
                _rowHeight = rowHeight;
                _pad = pad;
                _hotIndex = selectedIndex >= 0 ? selectedIndex : 0;
                BackColor = GlassTheme.MenuSurface;
                ForeColor = GlassTheme.TextHi;
                Font = owner.Font;
                Cursor = Cursors.Hand;
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int idx = (e.Y - _pad) / _rowHeight;
                if (idx >= 0 && idx < _items.Length && idx != _hotIndex)
                {
                    _hotIndex = idx;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                Invalidate();
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                if (e.Button != MouseButtons.Left) return;
                int idx = (e.Y - _pad) / _rowHeight;
                if (idx >= 0 && idx < _items.Length)
                    ItemChosen?.Invoke(idx);
            }

            protected override bool IsInputKey(Keys keyData) =>
                keyData is Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.Return or Keys.Escape || base.IsInputKey(keyData);

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if (e.KeyCode == Keys.Escape)
                {
                    e.Handled = true;
                    CancelRequested?.Invoke();
                }
                else if (e.KeyCode == Keys.Return || e.KeyCode == Keys.Space)
                {
                    e.Handled = true;
                    ItemChosen?.Invoke(_hotIndex);
                }
                else if (e.KeyCode == Keys.Down)
                {
                    e.Handled = true;
                    if (_hotIndex < _items.Length - 1) { _hotIndex++; Invalidate(); }
                }
                else if (e.KeyCode == Keys.Up)
                {
                    e.Handled = true;
                    if (_hotIndex > 0) { _hotIndex--; Invalidate(); }
                }
                else if (e.KeyCode == Keys.Home)
                {
                    e.Handled = true;
                    _hotIndex = 0; Invalidate();
                }
                else if (e.KeyCode == Keys.End)
                {
                    e.Handled = true;
                    _hotIndex = Math.Max(0, _items.Length - 1); Invalidate();
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                g.SmoothingMode = SmoothingMode.None;
                g.Clear(GlassTheme.MenuSurface);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                int r = GlassTheme.Dpi(_owner, 5);
                int outerR = GlassTheme.Dpi(_owner, 8);
                int checkSize = GlassTheme.Dpi(_owner, 12);
                int textPadX = GlassTheme.Dpi(_owner, 10);

                for (int i = 0; i < _items.Length; i++)
                {
                    bool isHot = i == _hotIndex;
                    bool isSel = i == _selectedIndex;
                    var rowRect = new Rectangle(_pad, _pad + i * _rowHeight, Math.Max(1, Width - _pad * 2), _rowHeight);

                    if (isHot)
                    {
                        using var rp = GlassTheme.CreateRoundedRectPath(rowRect, r);
                        using var rb = new SolidBrush(GlassTheme.ControlHover);
                        g.FillPath(rb, rp);
                    }

                    var itemFont = isSel ? GlassTheme.GetCachedUiFont(8.75f, FontWeight.SemiBold) : GlassTheme.GetCachedUiFont(8.75f, FontWeight.Regular);
                    Color fg = isHot || isSel ? GlassTheme.TextHi : GlassTheme.TextMid;

                    var textRect = new Rectangle(
                        rowRect.Left + textPadX,
                        rowRect.Top,
                        Math.Max(0, rowRect.Width - textPadX * 2 - (isSel ? checkSize + GlassTheme.Dpi(_owner, 6) : 0)),
                        rowRect.Height);

                    TextRenderer.DrawText(
                        g,
                        _items[i],
                        itemFont,
                        textRect,
                        fg,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                    if (isSel)
                    {
                        int cx = rowRect.Right - textPadX - checkSize;
                        int cy = rowRect.Top + (rowRect.Height - checkSize) / 2;
                        using var chkPen = new Pen(GlassTheme.Live, Math.Max(1.5f, GlassTheme.Dpi(_owner, 2) * 0.85f))
                        {
                            StartCap = LineCap.Round,
                            EndCap = LineCap.Round,
                            LineJoin = LineJoin.Round
                        };
                        g.DrawLines(chkPen, new[]
                        {
                            new PointF(cx + checkSize * 0.16f, cy + checkSize * 0.54f),
                            new PointF(cx + checkSize * 0.42f, cy + checkSize * 0.78f),
                            new PointF(cx + checkSize * 0.84f, cy + checkSize * 0.24f)
                        });
                    }
                }

                // Crisp single hairline border around the rounded popup (zero harsh blue!)
                var borderRect = new RectangleF(0.5f, 0.5f, Math.Max(1, Width - 1.5f), Math.Max(1, Height - 1.5f));
                using var bp = GlassTheme.CreateRoundedRectPath(borderRect, outerR);
                using var pen = new Pen(GlassTheme.Border, 1f);
                g.DrawPath(pen, bp);
            }
        }
    }

    public sealed class GlassTextBox : Panel
    {
        private readonly TextBox _inner;
        private Action<Graphics, Rectangle, Color>? _leadingIcon;
        private int _cornerRadius = 7;

        public GlassTextBox()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            _inner = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = GlassTheme.Control,
                ForeColor = GlassTheme.TextHi,
                Font = GlassTheme.TypeScale.Body,
                Dock = DockStyle.Fill
            };
            _inner.GotFocus += (_, _) => Invalidate();
            _inner.LostFocus += (_, _) => Invalidate();
            _inner.MouseEnter += (_, _) => Invalidate();
            _inner.MouseLeave += (_, _) => Invalidate();
            _inner.TextChanged += (_, e) => TextChanged?.Invoke(this, e);
            _inner.KeyDown += (_, e) => KeyDown?.Invoke(this, e);
            _inner.KeyPress += (_, e) => KeyPress?.Invoke(this, e);
            Controls.Add(_inner);

            BackColor = GlassTheme.Shell;
            Height = 28;
            UpdateInnerPadding();
        }

        public TextBox InnerTextBox => _inner;

        public new event EventHandler? TextChanged;
        public new event KeyEventHandler? KeyDown;
        public new event KeyPressEventHandler? KeyPress;

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        [System.Diagnostics.CodeAnalysis.AllowNull]
        public override string Text
        {
            get => _inner.Text;
            set => _inner.Text = value ?? "";
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string PlaceholderText
        {
            get => _inner.PlaceholderText;
            set => _inner.PlaceholderText = value ?? "";
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool UseMonospace
        {
            get => _inner.Font.FontFamily.Name.Contains("Mono", StringComparison.OrdinalIgnoreCase) ||
                   _inner.Font.FontFamily.Name.Equals("Consolas", StringComparison.OrdinalIgnoreCase);
            set
            {
                _inner.Font = value ? GlassTheme.TypeScale.Mono : GlassTheme.TypeScale.Body;
                UpdateInnerPadding();
            }
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Action<Graphics, Rectangle, Color>? LeadingIcon
        {
            get => _leadingIcon;
            set
            {
                _leadingIcon = value;
                UpdateInnerPadding();
                Invalidate();
            }
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int CornerRadius
        {
            get => _cornerRadius;
            set { _cornerRadius = Math.Max(0, value); Invalidate(); }
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool ReadOnly
        {
            get => _inner.ReadOnly;
            set => _inner.ReadOnly = value;
        }

        public new bool Focus() => _inner.Focus();
        public void SelectAll() => _inner.SelectAll();

        private void UpdateInnerPadding()
        {
            if (_inner == null) return;
            int left = _leadingIcon != null ? GlassTheme.Dpi(this, 28) : GlassTheme.Dpi(this, 10);
            int right = GlassTheme.Dpi(this, 8);
            int textH = _inner.PreferredHeight;
            int top = Math.Max(2, (Height - textH) / 2);
            Padding = new Padding(left, top, right, Math.Max(2, Height - top - textH));
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            UpdateInnerPadding();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            _inner.Focus();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;

            Color parentBg = GlassTheme.ResolveOpaqueParentBackColor(this);
            g.SmoothingMode = SmoothingMode.None;
            g.Clear(parentBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color border = (_inner != null && _inner.Focused) ? GlassTheme.BorderHover : GlassTheme.Border;
            var rect = new RectangleF(0.5f, 0.5f, Math.Max(1, Width - 1.5f), Math.Max(1, Height - 1.5f));
            using (var path = GlassTheme.CreateRoundedRectPath(rect, GlassTheme.Dpi(this, _cornerRadius)))
            using (var fill = new SolidBrush(GlassTheme.Control))
            using (var pen = new Pen(border, 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }

            if (_leadingIcon != null)
            {
                int icoSize = GlassTheme.Dpi(this, 13);
                int ix = GlassTheme.Dpi(this, 9);
                int iy = (Height - icoSize) / 2;
                _leadingIcon(g, new Rectangle(ix, iy, icoSize, icoSize), GlassTheme.TextLo);
            }
        }
    }

    public sealed class GlassMenuRenderer : ToolStripProfessionalRenderer
    {
        public GlassMenuRenderer() : base(new GlassMenuColorTable())
        {
            RoundedEdges = true;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using var bg = new SolidBrush(GlassTheme.MenuSurface);
            e.Graphics.FillRectangle(bg, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip.IsHandleCreated)
                GlassTheme.ApplyRoundedWindowCorners(e.ToolStrip.Handle, small: false);
            using var pen = new Pen(GlassTheme.Border, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var itemRect = new Rectangle(4, 1, Math.Max(0, e.Item.Width - 8), Math.Max(0, e.Item.Height - 2));
            if (e.Item.Selected && e.Item.Enabled)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var path = GlassTheme.CreateRoundedRectPath(itemRect, 5);
                using var bg = new SolidBrush(GlassTheme.ControlHover);
                e.Graphics.FillPath(bg, path);
            }
            else
            {
                using var bg = new SolidBrush(GlassTheme.MenuSurface);
                e.Graphics.FillRectangle(bg, e.Item.ContentRectangle);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (!e.Item.Enabled)
            {
                e.TextColor = GlassTheme.TextLo;
            }
            else if (e.Item.ForeColor != SystemColors.ControlText && e.Item.ForeColor != Color.Black && e.Item.ForeColor != Color.Empty)
            {
                e.TextColor = e.Item.ForeColor;
            }
            else
            {
                e.TextColor = GlassTheme.TextHi;
            }
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using var pen = new Pen(GlassTheme.Hairline, 1f);
            e.Graphics.DrawLine(pen, 8, y, Math.Max(8, e.Item.Width - 8), y);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            using var bg = new SolidBrush(GlassTheme.MenuSurface);
            e.Graphics.FillRectangle(bg, e.AffectedBounds);
        }
    }

    internal sealed class GlassMenuColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder => GlassTheme.Border;
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuItemSelected => GlassTheme.ControlHover;
        public override Color MenuItemSelectedGradientBegin => GlassTheme.ControlHover;
        public override Color MenuItemSelectedGradientEnd => GlassTheme.ControlHover;
        public override Color MenuItemPressedGradientBegin => GlassTheme.ControlHover;
        public override Color MenuItemPressedGradientEnd => GlassTheme.ControlHover;
        public override Color MenuStripGradientBegin => GlassTheme.MenuSurface;
        public override Color MenuStripGradientEnd => GlassTheme.MenuSurface;
        public override Color ToolStripDropDownBackground => GlassTheme.MenuSurface;
        public override Color ImageMarginGradientBegin => GlassTheme.MenuSurface;
        public override Color ImageMarginGradientMiddle => GlassTheme.MenuSurface;
        public override Color ImageMarginGradientEnd => GlassTheme.MenuSurface;
        public override Color SeparatorDark => GlassTheme.Hairline;
        public override Color SeparatorLight => GlassTheme.Hairline;
    }

    public static class GlassIcons
    {
        private static Pen CreateStrokePen(Color color, float width) =>
            new Pen(color, width)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

        private static RectangleF FitRect(Rectangle b) =>
            new RectangleF(b.X + b.Width * 0.06f, b.Y + b.Height * 0.06f, b.Width * 0.88f, b.Height * 0.88f);

        private static float StrokeWidth(Rectangle b, float factor = 1.5f) =>
            Math.Max(1.25f, b.Width / 16f * factor);

        public static void Signal(Graphics g, Rectangle b, Color c)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float sw = StrokeWidth(b, 1.45f);
            float cx = b.X + b.Width / 2f;
            float cy = b.Y + b.Height / 2f;
            float dotR = Math.Max(1.5f, b.Width * 0.09f);

            using (var dotBrush = new SolidBrush(c))
                g.FillEllipse(dotBrush, cx - dotR, cy - dotR, dotR * 2f, dotR * 2f);

            using var pen = CreateStrokePen(c, sw);
            float r1 = b.Width * 0.25f;
            float r2 = b.Width * 0.43f;
            g.DrawArc(pen, cx - r1, cy - r1, r1 * 2, r1 * 2, 135, 90);
            g.DrawArc(pen, cx - r1, cy - r1, r1 * 2, r1 * 2, -45, 90);
            g.DrawArc(pen, cx - r2, cy - r2, r2 * 2, r2 * 2, 135, 90);
            g.DrawArc(pen, cx - r2, cy - r2, r2 * 2, r2 * 2, -45, 90);
            g.SmoothingMode = prev;
        }

        /// <summary>4x supersampled 24x24 Lucide vector renderer for razor-sharp icons at any Windows DPI.</summary>
        private static void DrawSupersampled24(Graphics target, Rectangle bounds, Color color, float stroke24, Action<Graphics, Pen> draw)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            int side = Math.Max(bounds.Width, bounds.Height);
            int ss = Math.Clamp(side * 4, 64, 160);

            using var bmp = new Bitmap(ss, ss, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;

                float scale = ss / 24f;
                g.ScaleTransform(scale, scale);

                using var pen = CreateStrokePen(color, stroke24);
                draw(g, pen);
            }

            var prevInterp = target.InterpolationMode;
            var prevSmooth = target.SmoothingMode;
            target.InterpolationMode = InterpolationMode.HighQualityBicubic;
            target.SmoothingMode = SmoothingMode.HighQuality;
            target.DrawImage(bmp, bounds);
            target.InterpolationMode = prevInterp;
            target.SmoothingMode = prevSmooth;
        }

        public static void SyncArrows(Graphics g, Rectangle b, Color c)
        {
            // Exact Lucide refresh-cw 24x24 geometry (4x supersampled)
            DrawSupersampled24(g, b, c, 2.05f, (ig, pen) =>
            {
                // Top arc: from 180° (left) clockwise through top to ~325° (upper-right)
                ig.DrawArc(pen, 3f, 3f, 18f, 18f, 180f, 145f);
                // Upper-right arrowhead
                ig.DrawLines(pen, new[]
                {
                    new PointF(20.6f, 3.2f),
                    new PointF(20.6f, 8.2f),
                    new PointF(15.6f, 8.2f)
                });
                // Bottom arc: from 0° (right) clockwise through bottom to ~145° (lower-left)
                ig.DrawArc(pen, 3f, 3f, 18f, 18f, 0f, 145f);
                // Lower-left arrowhead
                ig.DrawLines(pen, new[]
                {
                    new PointF(3.4f, 20.8f),
                    new PointF(3.4f, 15.8f),
                    new PointF(8.4f, 15.8f)
                });
            });
        }

        public static void Refresh(Graphics g, Rectangle b, Color c) => SyncArrows(g, b, c);

        public static void Plus(Graphics g, Rectangle b, Color c)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float sw = StrokeWidth(b, 1.6f);
            float cx = b.X + b.Width / 2f;
            float cy = b.Y + b.Height / 2f;
            float half = b.Width * 0.31f;
            using var pen = CreateStrokePen(c, sw);
            g.DrawLine(pen, cx, cy - half, cx, cy + half);
            g.DrawLine(pen, cx - half, cy, cx + half, cy);
            g.SmoothingMode = prev;
        }

        public static void Pencil(Graphics g, Rectangle b, Color c)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float sw = StrokeWidth(b, 1.45f);
            var r = FitRect(b);
            using var pen = CreateStrokePen(c, sw);
            var pts = new[]
            {
                new PointF(r.X + r.Width * 0.72f, r.Y + r.Height * 0.12f),
                new PointF(r.X + r.Width * 0.88f, r.Y + r.Height * 0.28f),
                new PointF(r.X + r.Width * 0.32f, r.Y + r.Height * 0.84f),
                new PointF(r.X + r.Width * 0.10f, r.Y + r.Height * 0.90f),
                new PointF(r.X + r.Width * 0.16f, r.Y + r.Height * 0.68f),
            };
            g.DrawPolygon(pen, pts);
            g.SmoothingMode = prev;
        }

        public static void Star(Graphics g, Rectangle b, Color c, bool filled = false)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = b.X + b.Width / 2f;
            float cy = b.Y + b.Height / 2f;
            float outerR = b.Width * 0.44f;
            float innerR = outerR * 0.44f;
            var pts = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double angle = -Math.PI / 2.0 + i * Math.PI / 5.0;
                float radius = (i % 2 == 0) ? outerR : innerR;
                pts[i] = new PointF(cx + (float)(Math.Cos(angle) * radius), cy + (float)(Math.Sin(angle) * radius));
            }
            if (filled)
            {
                using var fill = new SolidBrush(c);
                g.FillPolygon(fill, pts);
            }
            else
            {
                using var pen = CreateStrokePen(c, StrokeWidth(b, 1.4f));
                g.DrawPolygon(pen, pts);
            }
            g.SmoothingMode = prev;
        }

        public static void Copy(Graphics g, Rectangle b, Color c)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float sw = StrokeWidth(b, 1.4f);
            var r = FitRect(b);
            using var pen = CreateStrokePen(c, sw);
            var front = new RectangleF(r.X + r.Width * 0.34f, r.Y + r.Height * 0.34f, r.Width * 0.56f, r.Height * 0.56f);
            using (var fp = GlassTheme.CreateRoundedRectPath(front, Math.Max(1.2f, r.Width * 0.08f)))
                g.DrawPath(pen, fp);

            g.DrawLines(pen, new[]
            {
                new PointF(r.X + r.Width * 0.24f, r.Y + r.Height * 0.68f),
                new PointF(r.X + r.Width * 0.12f, r.Y + r.Height * 0.68f),
                new PointF(r.X + r.Width * 0.12f, r.Y + r.Height * 0.12f),
                new PointF(r.X + r.Width * 0.68f, r.Y + r.Height * 0.12f),
                new PointF(r.X + r.Width * 0.68f, r.Y + r.Height * 0.24f)
            });
            g.SmoothingMode = prev;
        }

        public static void Play(Graphics g, Rectangle b, Color c)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = FitRect(b);
            var pts = new[]
            {
                new PointF(r.X + r.Width * 0.26f, r.Y + r.Height * 0.15f),
                new PointF(r.X + r.Width * 0.84f, r.Y + r.Height * 0.50f),
                new PointF(r.X + r.Width * 0.26f, r.Y + r.Height * 0.85f)
            };
            using var brush = new SolidBrush(c);
            g.FillPolygon(brush, pts);
            g.SmoothingMode = prev;
        }

        public static void Stop(Graphics g, Rectangle b, Color c)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = FitRect(b);
            var sq = new RectangleF(r.X + r.Width * 0.20f, r.Y + r.Height * 0.20f, r.Width * 0.60f, r.Height * 0.60f);
            using var path = GlassTheme.CreateRoundedRectPath(sq, Math.Max(1.2f, r.Width * 0.10f));
            using var brush = new SolidBrush(c);
            g.FillPath(brush, path);
            g.SmoothingMode = prev;
        }

        public static void Monitor(Graphics g, Rectangle b, Color c)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float sw = StrokeWidth(b, 1.4f);
            var r = FitRect(b);
            using var pen = CreateStrokePen(c, sw);
            var screen = new RectangleF(r.X + r.Width * 0.10f, r.Y + r.Height * 0.16f, r.Width * 0.80f, r.Height * 0.54f);
            using (var sp = GlassTheme.CreateRoundedRectPath(screen, Math.Max(1.2f, r.Width * 0.08f)))
                g.DrawPath(pen, sp);
            float cx = r.X + r.Width * 0.50f;
            g.DrawLine(pen, cx, screen.Bottom, cx, r.Y + r.Height * 0.88f);
            g.DrawLine(pen, r.X + r.Width * 0.32f, r.Y + r.Height * 0.88f, r.X + r.Width * 0.68f, r.Y + r.Height * 0.88f);
            g.SmoothingMode = prev;
        }

        public static void Trash(Graphics g, Rectangle b, Color c)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float sw = StrokeWidth(b, 1.4f);
            var r = FitRect(b);
            using var pen = CreateStrokePen(c, sw);
            g.DrawLine(pen, r.X + r.Width * 0.14f, r.Y + r.Height * 0.26f, r.X + r.Width * 0.86f, r.Y + r.Height * 0.26f);
            g.DrawLines(pen, new[]
            {
                new PointF(r.X + r.Width * 0.36f, r.Y + r.Height * 0.26f),
                new PointF(r.X + r.Width * 0.36f, r.Y + r.Height * 0.14f),
                new PointF(r.X + r.Width * 0.64f, r.Y + r.Height * 0.14f),
                new PointF(r.X + r.Width * 0.64f, r.Y + r.Height * 0.26f)
            });
            g.DrawLines(pen, new[]
            {
                new PointF(r.X + r.Width * 0.28f, r.Y + r.Height * 0.26f),
                new PointF(r.X + r.Width * 0.33f, r.Y + r.Height * 0.86f),
                new PointF(r.X + r.Width * 0.67f, r.Y + r.Height * 0.86f),
                new PointF(r.X + r.Width * 0.72f, r.Y + r.Height * 0.26f)
            });
            g.SmoothingMode = prev;
        }

        public static void ChevronUp(Graphics g, Rectangle b, Color c)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float sw = StrokeWidth(b, 1.65f);
            var r = FitRect(b);
            using var pen = CreateStrokePen(c, sw);
            g.DrawLines(pen, new[]
            {
                new PointF(r.X + r.Width * 0.22f, r.Y + r.Height * 0.64f),
                new PointF(r.X + r.Width * 0.50f, r.Y + r.Height * 0.34f),
                new PointF(r.X + r.Width * 0.78f, r.Y + r.Height * 0.64f)
            });
            g.SmoothingMode = prev;
        }

        public static void ChevronDown(Graphics g, Rectangle b, Color c)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float sw = StrokeWidth(b, 1.65f);
            var r = FitRect(b);
            using var pen = CreateStrokePen(c, sw);
            g.DrawLines(pen, new[]
            {
                new PointF(r.X + r.Width * 0.22f, r.Y + r.Height * 0.36f),
                new PointF(r.X + r.Width * 0.50f, r.Y + r.Height * 0.66f),
                new PointF(r.X + r.Width * 0.78f, r.Y + r.Height * 0.36f)
            });
            g.SmoothingMode = prev;
        }

        public static void DragGrip(Graphics g, Rectangle b, Color c)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float r = Math.Max(1.1f, b.Width * 0.08f);
            float col1 = b.X + b.Width * 0.34f;
            float col2 = b.X + b.Width * 0.66f;
            float[] rows = { b.Y + b.Height * 0.22f, b.Y + b.Height * 0.50f, b.Y + b.Height * 0.78f };
            using var brush = new SolidBrush(c);
            foreach (float ry in rows)
            {
                g.FillEllipse(brush, col1 - r, ry - r, r * 2, r * 2);
                g.FillEllipse(brush, col2 - r, ry - r, r * 2, r * 2);
            }
            g.SmoothingMode = prev;
        }

        public static void SearchGlass(Graphics g, Rectangle b, Color c)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float sw = StrokeWidth(b, 1.45f);
            var r = FitRect(b);
            using var pen = CreateStrokePen(c, sw);
            float diam = r.Width * 0.56f;
            g.DrawEllipse(pen, r.X + r.Width * 0.10f, r.Y + r.Height * 0.10f, diam, diam);
            g.DrawLine(pen, r.X + r.Width * 0.58f, r.Y + r.Height * 0.58f, r.X + r.Width * 0.88f, r.Y + r.Height * 0.88f);
            g.SmoothingMode = prev;
        }

        public static void Info(Graphics g, Rectangle b, Color c)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float sw = StrokeWidth(b, 1.45f);
            var r = FitRect(b);
            using var pen = CreateStrokePen(c, sw);
            g.DrawEllipse(pen, r.X + r.Width * 0.10f, r.Y + r.Height * 0.10f, r.Width * 0.80f, r.Height * 0.80f);
            float cx = r.X + r.Width * 0.50f;
            g.DrawLine(pen, cx, r.Y + r.Height * 0.44f, cx, r.Y + r.Height * 0.72f);
            float dotR = Math.Max(1f, sw * 0.6f);
            using var brush = new SolidBrush(c);
            g.FillEllipse(brush, cx - dotR, r.Y + r.Height * 0.27f - dotR, dotR * 2, dotR * 2);
            g.SmoothingMode = prev;
        }

        public static void Sun(Graphics g, Rectangle b, Color c)
        {
            // Exact Lucide sun 24x24 geometry (4x supersampled)
            DrawSupersampled24(g, b, c, 2.0f, (ig, pen) =>
            {
                ig.DrawEllipse(pen, 8f, 8f, 8f, 8f);
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4.0;
                    float cos = (float)Math.Cos(a);
                    float sin = (float)Math.Sin(a);
                    ig.DrawLine(pen, 12f + cos * 7.2f, 12f + sin * 7.2f, 12f + cos * 9.8f, 12f + sin * 9.8f);
                }
            });
        }

        public static void Moon(Graphics g, Rectangle b, Color c)
        {
            // Smooth outlined Lucide-style crescent moon via exact circle-circle intersection (4x supersampled, zero Region aliasing)
            DrawSupersampled24(g, b, c, 2.0f, (ig, pen) =>
            {
                // Outer circle centered at (12, 12), r=8.6; inner cutout centered at (16.4, 7.6), r=6.6
                const float x1 = 12f, y1 = 12f, r1 = 8.6f;
                const float x2 = 16.4f, y2 = 7.6f, r2 = 6.6f;

                double dx = x2 - x1;
                double dy = y2 - y1;
                double d = Math.Sqrt(dx * dx + dy * dy);
                double baseAngle = Math.Atan2(dy, dx);

                double a1 = Math.Acos((r1 * r1 + d * d - r2 * r2) / (2.0 * r1 * d));
                double p1x = x1 + r1 * Math.Cos(baseAngle - a1);
                double p1y = y1 + r1 * Math.Sin(baseAngle - a1);
                double p2x = x1 + r1 * Math.Cos(baseAngle + a1);
                double p2y = y1 + r1 * Math.Sin(baseAngle + a1);

                double s1 = Math.Atan2(p2y - y1, p2x - x1) * 180.0 / Math.PI;
                double e1 = Math.Atan2(p1y - y1, p1x - x1) * 180.0 / Math.PI;
                double sweep1 = e1 - s1;
                while (sweep1 <= 0) sweep1 += 360.0;

                double s2 = Math.Atan2(p1y - y2, p1x - x2) * 180.0 / Math.PI;
                double e2 = Math.Atan2(p2y - y2, p2x - x2) * 180.0 / Math.PI;
                double sweep2 = e2 - s2;
                while (sweep2 >= 0) sweep2 -= 360.0;

                using var path = new GraphicsPath();
                path.AddArc(x1 - r1, y1 - r1, r1 * 2f, r1 * 2f, (float)s1, (float)sweep1);
                path.AddArc(x2 - r2, y2 - r2, r2 * 2f, r2 * 2f, (float)s2, (float)sweep2);
                path.CloseFigure();
                ig.DrawPath(pen, path);
            });
        }

        public static void PlayCircle(Graphics g, Rectangle b, Color c)
        {
            DrawSupersampled24(g, b, c, 2.0f, (ig, pen) =>
            {
                ig.DrawEllipse(pen, 2.5f, 2.5f, 19f, 19f);
                var pts = new[]
                {
                    new PointF(10f, 8.2f),
                    new PointF(16f, 12f),
                    new PointF(10f, 15.8f)
                };
                ig.DrawPolygon(pen, pts);
            });
        }

        public static void Upload(Graphics g, Rectangle b, Color c)
        {
            DrawSupersampled24(g, b, c, 2.0f, (ig, pen) =>
            {
                ig.DrawLine(pen, 12f, 15f, 12f, 3.5f);
                ig.DrawLines(pen, new[] { new PointF(7.2f, 8.2f), new PointF(12f, 3.4f), new PointF(16.8f, 8.2f) });
                ig.DrawLines(pen, new[] { new PointF(3.5f, 15f), new PointF(3.5f, 19.5f), new PointF(20.5f, 19.5f), new PointF(20.5f, 15f) });
            });
        }

        public static void Download(Graphics g, Rectangle b, Color c)
        {
            DrawSupersampled24(g, b, c, 2.0f, (ig, pen) =>
            {
                ig.DrawLine(pen, 12f, 3.5f, 12f, 15f);
                ig.DrawLines(pen, new[] { new PointF(7.2f, 10.2f), new PointF(12f, 15f), new PointF(16.8f, 10.2f) });
                ig.DrawLines(pen, new[] { new PointF(3.5f, 15f), new PointF(3.5f, 19.5f), new PointF(20.5f, 19.5f), new PointF(20.5f, 15f) });
            });
        }

        public static void Folder(Graphics g, Rectangle b, Color c)
        {
            DrawSupersampled24(g, b, c, 1.9f, (ig, pen) =>
            {
                ig.DrawLines(pen, new[]
                {
                    new PointF(3f, 6.5f),
                    new PointF(9.5f, 6.5f),
                    new PointF(11.5f, 9f),
                    new PointF(21f, 9f),
                    new PointF(21f, 18.5f),
                    new PointF(3f, 18.5f),
                    new PointF(3f, 6.5f)
                });
            });
        }

        public static void Settings(Graphics g, Rectangle b, Color c)
        {
            DrawSupersampled24(g, b, c, 1.9f, (ig, pen) =>
            {
                ig.DrawEllipse(pen, 8.8f, 8.8f, 6.4f, 6.4f);
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4.0;
                    float cos = (float)Math.Cos(a);
                    float sin = (float)Math.Sin(a);
                    ig.DrawLine(pen, 12f + cos * 6.9f, 12f + sin * 6.9f, 12f + cos * 9.5f, 12f + sin * 9.5f);
                }
                ig.DrawEllipse(pen, 5.2f, 5.2f, 13.6f, 13.6f);
            });
        }

        public static void MoreHorizontal(Graphics g, Rectangle b, Color c)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float r = Math.Max(1.3f, b.Width * 0.085f);
            float cy = b.Y + b.Height / 2f;
            float cx = b.X + b.Width / 2f;
            float step = b.Width * 0.30f;
            using var brush = new SolidBrush(c);
            g.FillEllipse(brush, cx - step - r, cy - r, r * 2, r * 2);
            g.FillEllipse(brush, cx - r, cy - r, r * 2, r * 2);
            g.FillEllipse(brush, cx + step - r, cy - r, r * 2, r * 2);
            g.SmoothingMode = prev;
        }
    }

    public class GlassForm : Form, IMessageFilter
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NCCALCSIZE_PARAMS
        {
            public RECT rgrc0;
            public RECT rgrc1;
            public RECT rgrc2;
            public IntPtr lppos;
        }

        private bool _filterAdded;

        public GlassForm()
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = true;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            GlassTheme.ApplyFramelessWindowFrame(this);
            if (!_filterAdded)
            {
                Application.AddMessageFilter(this);
                _filterAdded = true;
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (_filterAdded)
            {
                Application.RemoveMessageFilter(this);
                _filterAdded = false;
            }
            base.OnHandleDestroyed(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (IsHandleCreated)
            {
                GlassTheme.ApplyRoundedWindowCorners(Handle, small: false);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == GlassTheme.WM_NCCALCSIZE && m.WParam != IntPtr.Zero)
            {
                if (IsHandleCreated && GlassTheme.IsZoomed(Handle))
                {
                    var ncp = Marshal.PtrToStructure<NCCALCSIZE_PARAMS>(m.LParam);
                    var wa = Screen.FromHandle(Handle).WorkingArea;
                    ncp.rgrc0 = new RECT { Left = wa.Left, Top = wa.Top, Right = wa.Right, Bottom = wa.Bottom };
                    Marshal.StructureToPtr(ncp, m.LParam, false);
                }
                m.Result = IntPtr.Zero;
                return;
            }

            if (m.Msg == GlassTheme.WM_NCHITTEST)
            {
                base.WndProc(ref m);
                if (WindowState == FormWindowState.Normal)
                {
                    int hit = HitTestResizeEdge(Cursor.Position);
                    if (hit != 0)
                    {
                        m.Result = new IntPtr(hit);
                        return;
                    }
                }
                return;
            }

            base.WndProc(ref m);
        }

        private int HitTestResizeEdge(Point screenPt)
        {
            if (WindowState != FormWindowState.Normal || !Visible) return 0;
            Point pt = PointToClient(screenPt);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            int grip = GlassTheme.Dpi(this, 5);
            int corner = GlassTheme.Dpi(this, 10);

            bool left = pt.X >= 0 && pt.X < grip;
            bool right = pt.X <= w && pt.X >= w - grip;
            bool top = pt.Y >= 0 && pt.Y < grip;
            bool bottom = pt.Y <= h && pt.Y >= h - grip;

            if (top && pt.X < corner) return GlassTheme.HTTOPLEFT;
            if (top && pt.X >= w - corner) return GlassTheme.HTTOPRIGHT;
            if (bottom && pt.X < corner) return GlassTheme.HTBOTTOMLEFT;
            if (bottom && pt.X >= w - corner) return GlassTheme.HTBOTTOMRIGHT;
            if (left) return GlassTheme.HTLEFT;
            if (right) return GlassTheme.HTRIGHT;
            if (top) return GlassTheme.HTTOP;
            if (bottom) return GlassTheme.HTBOTTOM;
            return 0;
        }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != GlassTheme.WM_MOUSEMOVE && m.Msg != GlassTheme.WM_LBUTTONDOWN)
                return false;
            if (!IsHandleCreated || !Visible || WindowState != FormWindowState.Normal)
                return false;
            if (Form.ActiveForm != this)
                return false;

            var target = Control.FromHandle(m.HWnd);
            if (target == null || target == this || target.FindForm() != this)
                return false;

            int hit = HitTestResizeEdge(Cursor.Position);
            if (hit == 0)
                return false;

            if (m.Msg == GlassTheme.WM_MOUSEMOVE)
            {
                Cursor.Current = hit switch
                {
                    GlassTheme.HTLEFT or GlassTheme.HTRIGHT => Cursors.SizeWE,
                    GlassTheme.HTTOP or GlassTheme.HTBOTTOM => Cursors.SizeNS,
                    GlassTheme.HTTOPLEFT or GlassTheme.HTBOTTOMRIGHT => Cursors.SizeNWSE,
                    GlassTheme.HTTOPRIGHT or GlassTheme.HTBOTTOMLEFT => Cursors.SizeNESW,
                    _ => Cursors.Default
                };
                return false;
            }

            // Do not hijack clicks on caption buttons outside the very top 2px edge
            if (target is GlassWindowControls)
            {
                Point local = PointToClient(Cursor.Position);
                if (local.Y >= GlassTheme.Dpi(this, 2))
                    return false;
            }

            GlassTheme.ReleaseCapture();
            GlassTheme.SendMessage(Handle, GlassTheme.WM_NCLBUTTONDOWN, new IntPtr(hit), IntPtr.Zero);
            return true;
        }
    }

    public sealed class GlassWindowControls : Control
    {
        private readonly Form _targetForm;
        private readonly ToolTip _toolTip = new();
        private int _hoveredIndex = -1; // 0=min, 1=max, 2=close
        private int _pressedIndex = -1;
        private bool _showMaximize = true;
        private bool _drawBottomHairline = true;
        private string? _lastTipKey;

        public GlassWindowControls(Form targetForm)
        {
            _targetForm = targetForm ?? throw new ArgumentNullException(nameof(targetForm));

            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            AccessibleName = "Window Controls";
            AccessibleRole = AccessibleRole.ToolBar;
            BackColor = GlassTheme.Shell;
            ForeColor = GlassTheme.TextMid;
            Cursor = Cursors.Default;
            TabStop = false;
            UpdatePreferredWidth();

            _targetForm.Resize += OnTargetFormResize;
            _targetForm.Disposed += (_, _) => _targetForm.Resize -= OnTargetFormResize;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool ShowMaximizeButton
        {
            get => _showMaximize;
            set
            {
                if (_showMaximize != value)
                {
                    _showMaximize = value;
                    UpdatePreferredWidth();
                    Invalidate();
                }
            }
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool DrawBottomHairline
        {
            get => _drawBottomHairline;
            set
            {
                if (_drawBottomHairline != value)
                {
                    _drawBottomHairline = value;
                    Invalidate();
                }
            }
        }

        private int ButtonWidth => GlassTheme.Dpi(this, 38);

        private void UpdatePreferredWidth()
        {
            int count = _showMaximize ? 3 : 2;
            Width = ButtonWidth * count;
        }

        private void OnTargetFormResize(object? sender, EventArgs e) => Invalidate();

        private int HitButton(Point pt)
        {
            if (pt.Y < 0 || pt.Y >= Height || pt.X < 0 || pt.X >= Width) return -1;
            int idx = pt.X / ButtonWidth;
            if (!_showMaximize)
                return idx == 0 ? 0 : (idx == 1 ? 2 : -1);
            return idx is >= 0 and <= 2 ? idx : -1;
        }

        private Rectangle GetButtonRect(int logicalIndex)
        {
            int col = _showMaximize ? logicalIndex : (logicalIndex == 2 ? 1 : 0);
            int w = ButtonWidth;
            int rightAdjust = (logicalIndex == 2) ? (Width - (col + 1) * w) : 0;
            return new Rectangle(col * w, 0, w + rightAdjust, Height);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitButton(e.Location);
            if (hit != _hoveredIndex)
            {
                _hoveredIndex = hit;
                string? tip = hit switch
                {
                    0 => "Minimize",
                    1 => _targetForm.WindowState == FormWindowState.Maximized ? "Restore" : "Maximize",
                    2 => "Close",
                    _ => null
                };
                if (_lastTipKey != tip)
                {
                    _lastTipKey = tip;
                    _toolTip.SetToolTip(this, tip ?? "");
                }
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoveredIndex != -1 || _pressedIndex != -1)
            {
                _hoveredIndex = -1;
                _pressedIndex = -1;
                _lastTipKey = null;
                _toolTip.SetToolTip(this, "");
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            _pressedIndex = HitButton(e.Location);
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            int clicked = HitButton(e.Location);
            int pressed = _pressedIndex;
            _pressedIndex = -1;
            Invalidate();

            if (clicked >= 0 && clicked == pressed)
            {
                InvokeCaptionAction(clicked);
            }
        }

        public void InvokeCaptionAction(int index)
        {
            switch (index)
            {
                case 0:
                    _targetForm.WindowState = FormWindowState.Minimized;
                    break;
                case 1:
                    if (_showMaximize && _targetForm.MaximizeBox)
                    {
                        _targetForm.WindowState = _targetForm.WindowState == FormWindowState.Maximized
                            ? FormWindowState.Normal
                            : FormWindowState.Maximized;
                    }
                    break;
                case 2:
                    _targetForm.Close();
                    break;
            }
        }

        protected override void OnPaintBackground(PaintEventArgs pevent) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Color bg = GlassTheme.ResolveOpaqueParentBackColor(this);
            g.SmoothingMode = SmoothingMode.None;
            g.Clear(bg);

            int[] buttons = _showMaximize ? new[] { 0, 1, 2 } : new[] { 0, 2 };
            bool isMaximized = _targetForm.WindowState == FormWindowState.Maximized;
            float closeTopRightRadius = isMaximized ? 0f : GlassTheme.Dpi(this, 7);

            foreach (int idx in buttons)
            {
                var r = GetButtonRect(idx);
                bool hot = _hoveredIndex == idx;
                bool down = _pressedIndex == idx;

                Color btnBg = Color.Transparent;
                Color glyphColor = hot ? GlassTheme.TextHi : GlassTheme.TextMid;

                if (idx == 2)
                {
                    if (down)
                    {
                        btnBg = Color.FromArgb(196, 43, 28);
                        glyphColor = Color.White;
                    }
                    else if (hot)
                    {
                        btnBg = Color.FromArgb(232, 17, 35);
                        glyphColor = Color.White;
                    }
                }
                else if (down)
                {
                    btnBg = GlassTheme.IsDark ? Color.FromArgb(48, 255, 255, 255) : Color.FromArgb(28, 17, 19, 24);
                }
                else if (hot)
                {
                    btnBg = GlassTheme.IsDark ? Color.FromArgb(28, 255, 255, 255) : Color.FromArgb(18, 17, 19, 24);
                }

                if (btnBg != Color.Transparent)
                {
                    if (idx == 2 && closeTopRightRadius > 0f)
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        using var path = CreateTopRightRoundedRect(r, closeTopRightRadius);
                        using var fill = new SolidBrush(btnBg);
                        g.FillPath(fill, path);
                    }
                    else
                    {
                        g.SmoothingMode = SmoothingMode.None;
                        using var fill = new SolidBrush(btnBg);
                        g.FillRectangle(fill, r);
                    }
                }

                int cx = r.X + r.Width / 2;
                int cy = r.Y + r.Height / 2;
                int s = GlassTheme.Dpi(this, 10);
                int half = s / 2;
                float stroke = Math.Max(1.0f, GlassTheme.Dpi(this, 10) / 9.0f);

                if (idx == 0)
                {
                    // Minimize line
                    g.SmoothingMode = SmoothingMode.None;
                    using var pen = new Pen(glyphColor, stroke);
                    g.DrawLine(pen, cx - half, cy, cx + half, cy);
                }
                else if (idx == 1)
                {
                    g.SmoothingMode = SmoothingMode.None;
                    using var pen = new Pen(glyphColor, stroke);
                    if (isMaximized)
                    {
                        int off = Math.Max(2, GlassTheme.Dpi(this, 2));
                        int sq = s - off;
                        g.DrawRectangle(pen, cx - half, cy - half + off, sq, sq);
                        g.DrawLine(pen, cx - half + off, cy - half, cx + half, cy - half);
                        g.DrawLine(pen, cx + half, cy - half, cx + half, cy + half - off);
                    }
                    else
                    {
                        g.DrawRectangle(pen, cx - half, cy - half, s, s);
                    }
                }
                else if (idx == 2)
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using var pen = new Pen(glyphColor, stroke * 1.05f)
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round
                    };
                    g.DrawLine(pen, cx - half, cy - half, cx + half, cy + half);
                    g.DrawLine(pen, cx + half, cy - half, cx - half, cy + half);
                }
            }

            if (_drawBottomHairline)
            {
                g.SmoothingMode = SmoothingMode.None;
                using var hairPen = new Pen(GlassTheme.Hairline, 1f);
                g.DrawLine(hairPen, 0, Height - 1, Width, Height - 1);
            }
        }

        private static GraphicsPath CreateTopRightRoundedRect(Rectangle r, float radius)
        {
            float d = radius * 2f;
            var path = new GraphicsPath();
            path.AddLine(r.Left, r.Top, r.Right - radius, r.Top);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddLine(r.Right, r.Top + radius, r.Right, r.Bottom);
            path.AddLine(r.Right, r.Bottom, r.Left, r.Bottom);
            path.CloseFigure();
            return path;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _toolTip.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
