using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AgVerse
{
    public class MainForm : Form
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint SetThreadExecutionState(uint esFlags);

        private const uint ES_CONTINUOUS = 0x80000000;
        private const uint ES_SYSTEM_REQUIRED = 0x00000001;
        private bool _keepAwakeActive = false;

        // Top Header
        private Panel _headerPanel = null!;
        private Panel _brandMark = null!;
        private Label _lblBrandName = null!;
        private Label _lblBrandSub = null!;
        private Label _lblHeaderSummary = null!;
        private GlassButton _btnSyncRefresh = null!;
        private GlassButton _btnThemeToggle = null!;
        private GlassButton _btnGitHub = null!;

        // Workspace & Responsive Containers
        private Panel _workspacePanel = null!;
        private Panel _sidebarPanel = null!;
        private VerticalScrollPanel _inspectorScrollPanel = null!;
        private Panel _inspectorContent = null!;
        private bool _isTwoPaneLayout = true;

        // Sidebar Controls
        private Label _lblSidebarTitle = null!;
        private Label _lblProfileCount = null!;
        private GlassButton _btnRefreshRc = null!;
        private GlassButton _btnNewProfile = null!;
        private GlassTextBox _txtFilter = null!;
        private GlassButton _btnSortMode = null!;
        private Panel _playlistScrollHost = null!;
        private ProfilePlaylistControl _playlist = null!;
        private Label _lblPriorityHint = null!;
        private Label _lblProfilesPath = null!;
        private LinkLabel _lnkChangeDir = null!;

        // Inspector Zone 1: Selected Profile
        private Panel _zoneProfile = null!;
        private Panel _heroTop = null!;
        private FlowLayoutPanel _heroIdentity = null!;
        private Label _lblHeroName = null!;
        private Panel _pnlRenameBox = null!;
        private GlassTextBox _txtRename = null!;
        private GlassButton _btnRenameSave = null!;
        private GlassButton _btnRenameCancel = null!;
        private GlassButton _btnRenameStart = null!;
        private StatusBadgeControl _heroStatusReadout = null!;
        private GlassButton _btnSetDefault = null!;

        private FlowLayoutPanel _metaFlow = null!;
        private Label _lblMetaEmail = null!;
        private Label _lblMetaSep1 = null!;
        private Label _lblMetaToken = null!;
        private LinkLabel _lnkTokenRecover = null!;
        private Label _lblMetaHostSep = null!;
        private Label _lblMetaHost = null!;
        private GlassButton _btnCopyHost = null!;

        private FlowLayoutPanel _primaryCtaRow = null!;
        private GlassButton _btnLaunch = null!;
        private GlassButton _btnRcToggle = null!;
        private GlassButton _btnManageProjects = null!;

        private Panel _secondaryCtaRow = null!;
        private GlassButton _btnRefreshToken = null!;
        private GlassButton _btnShortcut = null!;
        private GlassButton _btnDelete = null!;

        // Inspector Zone 2: Remote Control & Session Tokens
        private Panel _zoneGlobalRc = null!;
        private Label _lblSecRcTokens = null!;
        private Label _lblGlobalScope = null!;
        private Panel _rcMetricRow = null!;
        private Label _lblRcMetrics = null!;
        private GlassButton _btnRemoteControl = null!;
        private GlassToggleSwitch _swKeepAwake = null!;
        private Label _lblKeepAwake = null!;
        private Label _lblKeepAwakeSub = null!;
        private Panel _pnlTokensRow = null!;
        private FlowLayoutPanel _tokenMetaPanel = null!;
        private FlowLayoutPanel _tokenBtnGroup = null!;
        private Label _lblTokenVault = null!;
        private Label _lblTokenVaultSub = null!;
        private GlassButton _btnExportToken = null!;
        private GlassButton _btnImportToken = null!;

        // Inspector Zone 3: Global IDE Defaults
        private Panel _zoneIdeDefaults = null!;
        private Label _lblSecIdeDefaults = null!;
        private Label _lblIdeDefaultsScope = null!;
        private TableLayoutPanel _defaultsGrid = null!;
        private Panel _verboseCell = null!;
        private Panel _verboseText = null!;
        private Label _lblVerboseTitle = null!;
        private Label _lblVerboseSub = null!;
        private GlassToggleSwitch _swVerbose = null!;
        private Panel _quotaCell = null!;
        private Panel _quotaText = null!;
        private Label _lblQuotaTitle = null!;
        private Label _lblQuotaSub = null!;
        private GlassToggleSwitch _swContextIndicator = null!;
        private Label _lblConvWidth = null!;
        private GlassComboBox _cbConvWidth = null!;
        private Panel _permHead = null!;
        private Label _lblDefaultPerms = null!;
        private Label _lblTurboWarn = null!;
        private GlassComboBox _cbPermissionPreset = null!;
        private Label _lblPermResetNote = null!;

        // Footer
        private Panel _footerPanel = null!;
        private Label _lblInfoShared = null!;
        private GlassComboBox _cbLanguage = null!;
        private Label _lblVersion = null!;

        // Context Menu & Tray
        private ContextMenuStrip _profileContextMenu = null!;
        private ToolStripMenuItem _ctxLaunch = null!;
        private ToolStripMenuItem _ctxRcToggle = null!;
        private ToolStripMenuItem _ctxRcMgr = null!;
        private ToolStripMenuItem _ctxRefreshToken = null!;
        private ToolStripMenuItem _ctxShortcut = null!;
        private ToolStripMenuItem _ctxDelete = null!;
        private NotifyIcon _trayIcon = null!;
        private ToolStripMenuItem _trayOpen = null!;
        private ToolStripMenuItem _trayStartAll = null!;
        private ToolStripMenuItem _trayStopAll = null!;
        private ToolStripMenuItem _trayExitKeep = null!;
        private ToolStripMenuItem _trayExitStop = null!;

        // State
        private List<ProfileInfo> _allOrderedProfiles = new();
        private string? _selectedProfileName;
        private string _sortMode = "priority";
        private string _filterText = "";
        private bool _isRenamingProfile = false;
        private string? _renamingOriginalName;
        private bool _forceExit = false;
        private bool _isUpdatingPresetCombo = false;
        private bool _isUpdatingWidthCombo = false;
        private bool _isUpdatingLanguageCombo = false;
        private bool _isUpdatingSwitches = false;
        private bool _isRefreshingRc = false;
        private bool _isLayingOutInspector = false;
        private readonly ToolTip _toolTip = new();
        private DateTime _lastAutoSyncUtc = DateTime.UtcNow;
        private bool _isModalOpen = false;

        private static Image? _githubIcon16;
        private static Image? _githubIcon32;

        public MainForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            GlassTheme.ApplyDarkTitleBar(this);

            RemoteControlService.Initialize();
            GlassTheme.SetMode(AntigravityCore.GetThemeMode() == "light" ? ThemeMode.Light : ThemeMode.Dark);
            _sortMode = AntigravityCore.GetProfileSortMode();

            InitializeComponent();
            InitializeTrayIcon();
            LoadProfiles();
            UpdateLocalizedTexts();
            UpdateRcSummariesAndButtons();
            UpdatePowerKeepAwake();
            UpdateResponsiveLayout();

            GlassTheme.ThemeChanged += OnGlassThemeChanged;
            RemoteControlService.StatusChanged += OnRemoteControlStatusChanged;
            FormClosed += (_, _) => GlassTheme.ThemeChanged -= OnGlassThemeChanged;
            Activated += (_, _) => OnFormActivated();
            Shown += (_, _) =>
            {
                UpdateResponsiveLayout();
                if (AntigravityCore.GetRcAutoStartConfig())
                {
                    Task.Run(RemoteControlService.StartAllEnabled);
                }
            };
            Resize += (_, _) => UpdateResponsiveLayout();
            FormClosing += OnMainFormClosing;
        }

        private int Dpi(int px) => GlassTheme.Dpi(this, px);

        private static string CleanSetDefaultText(string raw) =>
            (raw ?? "").Replace("⭐ ", "").Replace("⭐", "").Trim();

        private int MeasureGlassButtonWidth(GlassButton btn, int minWidth = 0)
        {
            var sz = string.IsNullOrEmpty(btn.Text)
                ? Size.Empty
                : TextRenderer.MeasureText(btn.Text, btn.Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int iconSize = btn.IconPainter != null ? Dpi(13) : 0;
            int dotSize = btn.DotColor.HasValue ? Dpi(6) : 0;
            int gap = Dpi(6);
            int w = sz.Width;
            if (iconSize > 0) w += iconSize + (sz.Width > 0 ? gap : 0);
            if (dotSize > 0) w += dotSize + (sz.Width > 0 ? gap : 0);
            if (!string.IsNullOrEmpty(btn.BadgeText))
            {
                var badgeFont = GlassTheme.GetCachedMonoFont(7.75f, FontWeight.Medium);
                var bsz = TextRenderer.MeasureText(btn.BadgeText, badgeFont, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                w += (w > 0 ? gap : 0) + bsz.Width + Dpi(12);
            }
            return Math.Max(minWidth, w + Dpi(24));
        }

        private void InitializeComponent()
        {
            Name = "MainForm";
            AccessibleName = "AgVerse Main Window";
            GlassTheme.ApplyScaledWindowBounds(this, 1060, 680, 520, 580);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = GlassTheme.Shell;
            ForeColor = GlassTheme.TextHi;
            Font = GlassTheme.TypeScale.Body;
            KeyPreview = true;

            LoadWindowIcon();

            // 1. Global Header Bar (46px)
            _headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(46),
                BackColor = GlassTheme.Shell,
                Padding = new Padding(Dpi(14), 0, Dpi(14), 0)
            };
            _headerPanel.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, _headerPanel.Height - 1, _headerPanel.Width, _headerPanel.Height - 1);
            };

            var hdrLeft = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, Dpi(11), 0, 0)
            };

            _brandMark = new Panel
            {
                Size = new Size(Dpi(18), Dpi(18)),
                BackColor = Color.Transparent,
                Margin = new Padding(0, Dpi(2), Dpi(8), 0)
            };
            _brandMark.Paint += (_, e) => DrawBrandGlyph(e.Graphics, _brandMark.ClientRectangle);

            _lblBrandName = new Label
            {
                Text = "AgVerse",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Title,
                ForeColor = GlassTheme.TextHi,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _lblBrandSub = new Label
            {
                Text = Localization.T("app_subtitle"),
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Body,
                ForeColor = GlassTheme.TextLo,
                Margin = new Padding(0, Dpi(1), Dpi(8), 0)
            };
            _lblHeaderSummary = new Label
            {
                Name = "lblHeaderSummary",
                AccessibleName = "Live Remote Control Summary",
                Text = "",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Mono,
                ForeColor = GlassTheme.TextMid,
                Margin = new Padding(0, Dpi(2), 0, 0)
            };
            hdrLeft.Controls.AddRange(new Control[] { _brandMark, _lblBrandName, _lblBrandSub, _lblHeaderSummary });

            var hdrRight = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, Dpi(9), 0, 0)
            };

            _btnSyncRefresh = new GlassButton
            {
                Name = "btnSyncProjects",
                AccessibleName = "Sync Projects",
                Text = Localization.T("btn_sync_refresh"),
                Variant = ButtonVariant.Secondary,
                Height = Dpi(28),
                Width = Dpi(124),
                Font = GlassTheme.CreateUiFont(8.75f, FontStyle.Regular),
                IconPainter = GlassIcons.SyncArrows,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _btnSyncRefresh.Width = MeasureGlassButtonWidth(_btnSyncRefresh, Dpi(110));
            _btnSyncRefresh.Click += OnSyncRefreshClick;
            _toolTip.SetToolTip(_btnSyncRefresh, "Sync shared projects across all profiles and refresh quota vault");

            _btnThemeToggle = new GlassButton
            {
                Name = "btnThemeToggle",
                AccessibleName = "Toggle Light and Dark Theme",
                Text = "",
                Variant = ButtonVariant.Secondary,
                Height = Dpi(28),
                Width = Dpi(28),
                Margin = new Padding(0, 0, Dpi(6), 0),
                IconPainter = GlassTheme.IsDark ? GlassIcons.Sun : GlassIcons.Moon
            };
            _btnThemeToggle.Click += OnToggleThemeClick;
            _toolTip.SetToolTip(_btnThemeToggle, Localization.T(GlassTheme.IsDark ? "tip_theme_light" : "tip_theme_dark"));

            _btnGitHub = new GlassButton
            {
                Name = "btnGitHub",
                AccessibleName = "GitHub Repository",
                Text = "",
                Variant = ButtonVariant.Secondary,
                Height = Dpi(28),
                Width = Dpi(28),
                Margin = Padding.Empty,
                IconPainter = DrawGitHubIcon
            };
            _btnGitHub.Click += (_, _) =>
            {
                try
                {
                    Process.Start(new ProcessStartInfo("https://github.com/ayush1920/AgVerse") { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, $"Could not open repository link: {ex.Message}", "AgVerse", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            _toolTip.SetToolTip(_btnGitHub, "View AgVerse source repository on GitHub (ayush1920/AgVerse)");

            hdrRight.Controls.Add(_btnSyncRefresh);
            hdrRight.Controls.Add(_btnThemeToggle);
            hdrRight.Controls.Add(_btnGitHub);

            _headerPanel.Controls.Add(hdrRight);
            _headerPanel.Controls.Add(hdrLeft);

            // 2. Footer Bar (48px so ComboBox never clips at 125%+ DPI)
            _footerPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = Dpi(48),
                BackColor = GlassTheme.FooterBg,
                Padding = new Padding(Dpi(14), 0, Dpi(14), 0)
            };
            _footerPanel.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, 0, _footerPanel.Width, 0);
            };

            _lblInfoShared = new Label
            {
                Name = "lblInfoShared",
                Text = Localization.T("info_default_shared"),
                Dock = DockStyle.Fill,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = GlassTheme.TextLo
            };

            var footerRight = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = GlassTheme.FooterBg,
                Margin = Padding.Empty,
                Padding = new Padding(Dpi(10), Dpi(8), 0, Dpi(6))
            };

            _cbLanguage = new GlassComboBox
            {
                Name = "cbLanguage",
                AccessibleName = "Language Selector",
                Width = Dpi(114),
                Height = Dpi(30),
                Font = GlassTheme.TypeScale.CaptionMedium,
                Margin = new Padding(0, 0, Dpi(10), 0)
            };
            foreach (var kvp in Localization.LanguageOptions)
            {
                _cbLanguage.Items.Add(kvp.Key);
            }
            _isUpdatingLanguageCombo = true;
            var currentLangKey = Localization.LanguageOptions.FirstOrDefault(x => x.Value == Localization.CurrentLanguage).Key ?? "English";
            _cbLanguage.SelectedItem = currentLangKey;
            _isUpdatingLanguageCombo = false;
            _cbLanguage.SelectedIndexChanged += OnLanguageChanged;

            _lblVersion = new Label
            {
                Text = "v2.3.2",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.MonoSmall,
                ForeColor = GlassTheme.TextMid,
                Margin = new Padding(0, Dpi(5), 0, 0)
            };

            footerRight.Controls.Add(_cbLanguage);
            footerRight.Controls.Add(_lblVersion);
            _footerPanel.Controls.Add(_lblInfoShared);
            _footerPanel.Controls.Add(footerRight);

            // 3. Center Workspace (Sidebar + Scrollable Inspector)
            _workspacePanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = GlassTheme.Shell
            };

            BuildSidebar();
            BuildInspector();

            _workspacePanel.Controls.Add(_inspectorScrollPanel);
            _workspacePanel.Controls.Add(_sidebarPanel);

            Controls.Add(_workspacePanel);
            Controls.Add(_footerPanel);
            Controls.Add(_headerPanel);
        }

        private void BuildSidebar()
        {
            _sidebarPanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = Dpi(316),
                BackColor = GlassTheme.Sidebar
            };
            _sidebarPanel.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                if (_isTwoPaneLayout)
                {
                    e.Graphics.DrawLine(pen, _sidebarPanel.Width - 1, 0, _sidebarPanel.Width - 1, _sidebarPanel.Height);
                }
                else
                {
                    e.Graphics.DrawLine(pen, 0, _sidebarPanel.Height - 1, _sidebarPanel.Width, _sidebarPanel.Height - 1);
                }
            };

            // Sidebar Top Header
            var sbHead = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(44),
                Padding = new Padding(Dpi(14), Dpi(8), Dpi(12), Dpi(4)),
                BackColor = Color.Transparent
            };

            var sbTitlePanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Padding = new Padding(0, Dpi(5), 0, 0),
                Margin = Padding.Empty
            };
            _lblSidebarTitle = new Label
            {
                Text = Localization.T("frame_perfis"),
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Section,
                ForeColor = GlassTheme.TextHi,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _lblProfileCount = new Label
            {
                Name = "lblProfileCount",
                Text = "0",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.MonoSmall,
                ForeColor = GlassTheme.TextMid,
                Margin = new Padding(0, Dpi(2), 0, 0)
            };
            sbTitlePanel.Controls.Add(_lblSidebarTitle);
            sbTitlePanel.Controls.Add(_lblProfileCount);

            var sbTools = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Padding = new Padding(0, Dpi(1), 0, 0),
                Margin = Padding.Empty
            };
            _btnRefreshRc = new GlassButton
            {
                Name = "btnRefreshRc",
                AccessibleName = "Refresh RC",
                Text = Localization.T("btn_refresh_rc"),
                Variant = ButtonVariant.Secondary,
                Height = Dpi(28),
                Width = Dpi(102),
                Font = GlassTheme.TypeScale.CaptionMedium,
                IconPainter = GlassIcons.Signal,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _btnRefreshRc.Width = MeasureGlassButtonWidth(_btnRefreshRc, Dpi(96));
            _btnRefreshRc.Click += OnRefreshRcOnlyClick;
            _toolTip.SetToolTip(_btnRefreshRc, Localization.T("tip_refresh_rc"));

            _btnNewProfile = new GlassButton
            {
                Name = "btnNewProfile",
                AccessibleName = "Create New Profile",
                Text = "",
                Variant = ButtonVariant.Secondary,
                Height = Dpi(28),
                Width = Dpi(28),
                IconPainter = GlassIcons.Plus,
                Margin = Padding.Empty
            };
            _btnNewProfile.Click += OnNewProfileClick;
            _toolTip.SetToolTip(_btnNewProfile, Localization.T("dlg_new_profile_title"));

            sbTools.Controls.Add(_btnRefreshRc);
            sbTools.Controls.Add(_btnNewProfile);
            sbHead.Controls.Add(sbTools);
            sbHead.Controls.Add(sbTitlePanel);

            // Search & Sort Row
            var sbSearchRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(36),
                Padding = new Padding(Dpi(14), Dpi(2), Dpi(12), Dpi(6)),
                BackColor = Color.Transparent
            };

            _btnSortMode = new GlassButton
            {
                Name = "btnSortMode",
                AccessibleName = "Toggle Profile Sort Mode",
                Text = _sortMode == "alpha" ? Localization.T("sort_alpha") : Localization.T("sort_priority"),
                Variant = ButtonVariant.Ghost,
                Dock = DockStyle.Right,
                Width = Dpi(68),
                Height = Dpi(28),
                Font = GlassTheme.TypeScale.CaptionMedium,
                Margin = Padding.Empty
            };
            _btnSortMode.Width = MeasureGlassButtonWidth(_btnSortMode, Dpi(64));
            _btnSortMode.Click += OnToggleSortModeClick;

            _txtFilter = new GlassTextBox
            {
                Name = "txtFilterProfiles",
                AccessibleName = "Filter Profiles",
                Dock = DockStyle.Fill,
                Height = Dpi(28),
                PlaceholderText = Localization.T("ph_filter_profiles"),
                LeadingIcon = GlassIcons.SearchGlass,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            var filterSpacer = new Panel { Dock = DockStyle.Right, Width = Dpi(6), BackColor = Color.Transparent };
            _txtFilter.TextChanged += (_, _) =>
            {
                _filterText = _txtFilter.Text.Trim();
                ApplyFilterAndBindPlaylist();
            };

            sbSearchRow.Controls.Add(_txtFilter);
            sbSearchRow.Controls.Add(filterSpacer);
            sbSearchRow.Controls.Add(_btnSortMode);

            // Sidebar Footer (ProfilesDir + Change...)
            var sbFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = Dpi(38),
                Padding = new Padding(Dpi(12), 0, Dpi(10), 0),
                BackColor = Color.Transparent
            };
            sbFooter.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, 0, sbFooter.Width, 0);
            };

            _lnkChangeDir = new LinkLabel
            {
                Name = "lnkChangeDir",
                AccessibleName = "Change Profiles Directory",
                Text = Localization.T("lnk_change_dir"),
                Dock = DockStyle.Right,
                AutoSize = true,
                UseMnemonic = false,
                LinkColor = GlassTheme.LinkBlue,
                ActiveLinkColor = GlassTheme.TextHi,
                VisitedLinkColor = GlassTheme.LinkBlue,
                LinkBehavior = LinkBehavior.HoverUnderline,
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(Dpi(8), Dpi(10), 0, 0),
                Font = GlassTheme.TypeScale.CaptionMedium
            };
            _lnkChangeDir.LinkClicked += OnChangeProfilesFolder;

            _lblProfilesPath = new Label
            {
                Name = "lblProfilesPath",
                Text = AntigravityCore.ProfilesDir,
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = GlassTheme.TypeScale.MonoSmall,
                ForeColor = GlassTheme.TextMid
            };
            _lblProfilesPath.Paint += (_, e) =>
            {
                using var bg = new SolidBrush(GlassTheme.Sidebar);
                e.Graphics.FillRectangle(bg, _lblProfilesPath.ClientRectangle);
                TextRenderer.DrawText(
                    e.Graphics,
                    _lblProfilesPath.Text,
                    _lblProfilesPath.Font,
                    _lblProfilesPath.ClientRectangle,
                    GlassTheme.TextMid,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.PathEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            };
            _toolTip.SetToolTip(_lblProfilesPath, AntigravityCore.ProfilesDir);

            sbFooter.Controls.Add(_lblProfilesPath);
            sbFooter.Controls.Add(_lnkChangeDir);

            // Priority Hint Note
            var sbNoteWrap = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = Dpi(26),
                Padding = new Padding(Dpi(14), Dpi(3), Dpi(12), Dpi(3)),
                BackColor = GlassTheme.Sidebar
            };
            sbNoteWrap.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, 0, sbNoteWrap.Width, 0);
            };
            _lblPriorityHint = new Label
            {
                Text = Localization.T("lbl_priority_hint"),
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = GlassTheme.TextLo
            };
            sbNoteWrap.Controls.Add(_lblPriorityHint);

            // Scrollable Playlist Container
            _playlistScrollHost = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = GlassTheme.Sidebar,
                Padding = new Padding(Dpi(8), Dpi(2), Dpi(8), Dpi(2))
            };
            GlassTheme.ApplyDarkScrollbars(_playlistScrollHost);

            _profileContextMenu = BuildProfileContextMenu();

            _playlist = new ProfilePlaylistControl
            {
                Name = "lstProfiles",
                AccessibleName = "Profiles Playlist",
                Dock = DockStyle.Top,
                ContextMenuStrip = _profileContextMenu
            };
            _playlist.ProfileSelected += (_, name) => OnPlaylistSelectionChanged(name);
            _playlist.ProfileActivated += (_, name) =>
            {
                _selectedProfileName = name;
                OnLaunchProfileClick(this, EventArgs.Empty);
            };
            _playlist.ProfileMoved += (_, args) => OnMoveProfilePriority(args.ProfileName, args.Delta);
            _playlist.ProfileReordered += (_, args) => OnReorderProfileToIndex(args.ProfileName, args.TargetIndex);
            _playlist.BlockedReorderHover += (_, blocked) =>
            {
                if (blocked && !string.IsNullOrWhiteSpace(_filterText))
                {
                    _toolTip.SetToolTip(_playlist, Localization.T("tip_reorder_filtered"));
                }
                else
                {
                    _toolTip.SetToolTip(_playlist, "");
                }
            };

            _playlistScrollHost.Controls.Add(_playlist);
            _playlistScrollHost.Resize += (_, _) => _playlist.UpdateLayoutHeight();

            _sidebarPanel.Controls.Add(_playlistScrollHost);
            _sidebarPanel.Controls.Add(sbNoteWrap);
            _sidebarPanel.Controls.Add(sbFooter);
            _sidebarPanel.Controls.Add(sbSearchRow);
            _sidebarPanel.Controls.Add(sbHead);
        }

        private void BuildInspector()
        {
            _inspectorScrollPanel = new VerticalScrollPanel
            {
                Dock = DockStyle.Fill,
                BackColor = GlassTheme.Shell
            };

            _inspectorContent = new Panel
            {
                Location = Point.Empty,
                BackColor = GlassTheme.Shell,
                Padding = new Padding(Dpi(26), Dpi(14), Dpi(26), Dpi(12))
            };

            // Zone 1: Selected Profile
            _zoneProfile = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 0, 0, Dpi(12))
            };

            _heroTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(36),
                BackColor = Color.Transparent
            };

            _btnSetDefault = new GlassButton
            {
                Name = "btnSetDefault",
                AccessibleName = "Set as Default IDE Active",
                Text = CleanSetDefaultText(Localization.T("btn_set_default")),
                Variant = ButtonVariant.Secondary,
                Dock = DockStyle.None,
                Width = Dpi(188),
                Height = Dpi(28),
                Font = GlassTheme.TypeScale.CaptionMedium,
                IconPainter = (g, r, _) => GlassIcons.Star(g, r, GlassTheme.Warn, filled: false),
                Margin = Padding.Empty
            };
            _btnSetDefault.Width = MeasureGlassButtonWidth(_btnSetDefault, Dpi(130));
            _btnSetDefault.Click += OnSetDefaultClick;

            _heroIdentity = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            _lblHeroName = new Label
            {
                Name = "lblHeroName",
                AccessibleName = "Selected Profile Name",
                Text = "Profile",
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Size = new Size(Dpi(180), Dpi(34)),
                Font = GlassTheme.TypeScale.Hero,
                ForeColor = GlassTheme.TextHi,
                Margin = new Padding(0, 0, Dpi(8), 0)
            };

            _pnlRenameBox = new Panel
            {
                Size = new Size(Dpi(324), Dpi(30)),
                Visible = false,
                BackColor = Color.Transparent,
                Margin = new Padding(0, Dpi(2), 0, 0)
            };
            _txtRename = new GlassTextBox
            {
                Name = "txtRenameProfile",
                AccessibleName = "New Profile Name",
                Location = Point.Empty,
                Size = new Size(Dpi(182), Dpi(28))
            };
            _txtRename.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    CommitInlineRename();
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    CancelInlineRename();
                }
            };
            _btnRenameSave = new GlassButton
            {
                Name = "btnRenameSave",
                Text = Localization.T("btn_save"),
                Variant = ButtonVariant.Luminous,
                Location = new Point(Dpi(188), 0),
                Size = new Size(Dpi(64), Dpi(28)),
                Font = GlassTheme.CreateUiFont(8.5f, FontStyle.Bold)
            };
            _btnRenameSave.Width = MeasureGlassButtonWidth(_btnRenameSave, Dpi(56));
            _btnRenameSave.Click += (_, _) => CommitInlineRename();
            _btnRenameCancel = new GlassButton
            {
                Name = "btnRenameCancel",
                Text = Localization.T("btn_cancelar"),
                Variant = ButtonVariant.Secondary,
                Location = new Point(Dpi(256), 0),
                Size = new Size(Dpi(66), Dpi(28)),
                Font = GlassTheme.CreateUiFont(8.5f)
            };
            _btnRenameCancel.Width = MeasureGlassButtonWidth(_btnRenameCancel, Dpi(60));
            _btnRenameCancel.Click += (_, _) => CancelInlineRename();
            _pnlRenameBox.Controls.AddRange(new Control[] { _txtRename, _btnRenameSave, _btnRenameCancel });

            _btnRenameStart = new GlassButton
            {
                Name = "btnRenameStart",
                AccessibleName = "Rename Profile",
                Text = "",
                Variant = ButtonVariant.Ghost,
                Size = new Size(Dpi(28), Dpi(28)),
                IconPainter = GlassIcons.Pencil,
                Margin = new Padding(0, Dpi(3), Dpi(8), 0)
            };
            _btnRenameStart.Click += (_, _) => BeginInlineRename();
            _toolTip.SetToolTip(_btnRenameStart, "Rename selected profile");

            _heroStatusReadout = new StatusBadgeControl
            {
                Name = "lblHeroStatus",
                Size = new Size(Dpi(120), Dpi(24)),
                Margin = new Padding(0, Dpi(5), 0, 0)
            };

            _heroIdentity.Controls.AddRange(new Control[] { _lblHeroName, _pnlRenameBox, _btnRenameStart, _heroStatusReadout });
            _heroTop.Controls.Add(_btnSetDefault);
            _heroTop.Controls.Add(_heroIdentity);
            _btnSetDefault.BringToFront();

            // Metadata Line
            _metaFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent,
                Padding = new Padding(0, Dpi(4), 0, 0),
                Margin = Padding.Empty
            };

            _lblMetaEmail = new Label
            {
                Name = "lblMetaEmail",
                Text = Localization.T("lbl_no_account"),
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Body,
                ForeColor = GlassTheme.TextMid,
                Margin = new Padding(0, Dpi(4), Dpi(6), 0)
            };
            _lblMetaSep1 = new Label
            {
                Text = "·",
                AutoSize = true,
                ForeColor = GlassTheme.TextLo,
                Margin = new Padding(0, Dpi(4), Dpi(6), 0)
            };
            _lblMetaToken = new Label
            {
                Name = "lblMetaToken",
                Text = "",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Body,
                ForeColor = GlassTheme.TextMid,
                Margin = new Padding(0, Dpi(4), Dpi(6), 0)
            };
            _lnkTokenRecover = new LinkLabel
            {
                Name = "lnkTokenRecover",
                Text = Localization.T("btn_refresh_token"),
                AutoSize = true,
                UseMnemonic = false,
                Visible = false,
                LinkColor = GlassTheme.LinkBlue,
                ActiveLinkColor = GlassTheme.TextHi,
                VisitedLinkColor = GlassTheme.LinkBlue,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Font = GlassTheme.TypeScale.CaptionMedium,
                Margin = new Padding(0, Dpi(5), Dpi(6), 0)
            };
            _lnkTokenRecover.LinkClicked += (_, _) => OnRefreshTokenClick(this, EventArgs.Empty);

            _lblMetaHostSep = new Label
            {
                Text = "·",
                AutoSize = true,
                ForeColor = GlassTheme.TextLo,
                Margin = new Padding(0, Dpi(4), Dpi(6), 0)
            };
            _lblMetaHost = new Label
            {
                Name = "lblMetaHost",
                Text = "",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Mono,
                ForeColor = GlassTheme.TextHi,
                Margin = new Padding(0, Dpi(5), Dpi(4), 0)
            };
            _btnCopyHost = new GlassButton
            {
                Name = "btnCopyHost",
                AccessibleName = "Copy Static Host Name",
                Text = "",
                Variant = ButtonVariant.Ghost,
                Size = new Size(Dpi(28), Dpi(28)),
                IconPainter = GlassIcons.Copy,
                Margin = Padding.Empty
            };
            _btnCopyHost.Click += OnCopyHostClick;
            _toolTip.SetToolTip(_btnCopyHost, Localization.T("tip_copy_host"));

            _metaFlow.Controls.AddRange(new Control[]
            {
                _lblMetaEmail, _lblMetaSep1, _lblMetaToken, _lnkTokenRecover,
                _lblMetaHostSep, _lblMetaHost, _btnCopyHost
            });

            // Primary CTA Row
            _primaryCtaRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent,
                Padding = new Padding(0, Dpi(10), 0, 0),
                Margin = Padding.Empty
            };

            _btnLaunch = new GlassButton
            {
                Name = "btnLaunchProfile",
                AccessibleName = "Launch Profile",
                Text = Localization.T("btn_launch_short"),
                Variant = ButtonVariant.Luminous,
                Size = new Size(Dpi(136), Dpi(32)),
                Font = GlassTheme.TypeScale.ButtonCta,
                IconPainter = GlassIcons.Play,
                Margin = new Padding(0, 0, Dpi(8), Dpi(4))
            };
            _btnLaunch.Click += OnLaunchProfileClick;

            _btnRcToggle = new GlassButton
            {
                Name = "btnRcToggle",
                AccessibleName = "Toggle Remote Control",
                Text = Localization.T("btn_rc_start"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(114), Dpi(32)),
                Font = GlassTheme.TypeScale.Button,
                IconPainter = GlassIcons.Play,
                Margin = new Padding(0, 0, Dpi(8), Dpi(4))
            };
            _btnRcToggle.Click += OnToggleSelectedRcClick;

            _btnManageProjects = new GlassButton
            {
                Name = "btnManageProjects",
                AccessibleName = "Manage Projects",
                Text = Localization.T("btn_proj"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(168), Dpi(32)),
                Font = GlassTheme.TypeScale.Button,
                BadgeText = "0",
                Margin = new Padding(0, 0, 0, Dpi(4))
            };
            _btnManageProjects.Click += OnManageProjectsClick;

            _primaryCtaRow.Controls.AddRange(new Control[] { _btnLaunch, _btnRcToggle, _btnManageProjects });

            // Secondary Row (custom responsive layout so right-aligned Delete wraps cleanly when narrow)
            _secondaryCtaRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(36),
                BackColor = Color.Transparent,
                Padding = Padding.Empty
            };

            _btnRefreshToken = new GlassButton
            {
                Name = "btnRefreshToken",
                AccessibleName = "Refresh Token",
                Text = Localization.T("btn_refresh_token"),
                Variant = ButtonVariant.Ghost,
                Size = new Size(Dpi(124), Dpi(28)),
                Font = GlassTheme.TypeScale.CaptionMedium,
                IconPainter = GlassIcons.SyncArrows,
                Location = new Point(0, Dpi(6))
            };
            _btnRefreshToken.Click += OnRefreshTokenClick;

            _btnShortcut = new GlassButton
            {
                Name = "btnDesktopShortcut",
                AccessibleName = "Create Desktop Shortcut",
                Text = Localization.T("btn_shortcut_short"),
                Variant = ButtonVariant.Ghost,
                Size = new Size(Dpi(142), Dpi(28)),
                Font = GlassTheme.TypeScale.CaptionMedium,
                IconPainter = GlassIcons.Monitor,
                Location = new Point(Dpi(128), Dpi(6))
            };
            _btnShortcut.Click += OnCreateShortcutClick;

            _btnDelete = new GlassButton
            {
                Name = "btnDeleteProfile",
                AccessibleName = "Delete Profile",
                Text = Localization.T("btn_del"),
                Variant = ButtonVariant.GhostDanger,
                Size = new Size(Dpi(124), Dpi(28)),
                Font = GlassTheme.TypeScale.CaptionMedium,
                IconPainter = GlassIcons.Trash,
                Location = new Point(Dpi(300), Dpi(6))
            };
            _btnDelete.Click += OnDeleteProfileClick;

            _secondaryCtaRow.Controls.AddRange(new Control[] { _btnRefreshToken, _btnShortcut, _btnDelete });

            // Note: Dock.Top order is reverse of control addition order
            _zoneProfile.Controls.Add(_secondaryCtaRow);
            _zoneProfile.Controls.Add(_primaryCtaRow);
            _zoneProfile.Controls.Add(_metaFlow);
            _zoneProfile.Controls.Add(_heroTop);

            // Zone 2: Remote Control & Session Tokens
            _zoneGlobalRc = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, Dpi(14), 0, Dpi(12))
            };
            _zoneGlobalRc.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, 0, _zoneGlobalRc.Width, 0);
            };

            var rcZoneHead = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(22),
                BackColor = Color.Transparent
            };
            _lblSecRcTokens = new Label
            {
                Text = Localization.T("sec_rc_tokens"),
                Dock = DockStyle.Left,
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Section,
                ForeColor = GlassTheme.TextHi
            };
            _lblGlobalScope = new Label
            {
                Text = Localization.T("lbl_global_scope"),
                Dock = DockStyle.Right,
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = GlassTheme.TextLo,
                TextAlign = ContentAlignment.MiddleRight
            };
            rcZoneHead.Controls.Add(_lblSecRcTokens);
            rcZoneHead.Controls.Add(_lblGlobalScope);

            _rcMetricRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(32),
                Padding = new Padding(0, Dpi(4), 0, 0),
                BackColor = Color.Transparent
            };
            _btnRemoteControl = new GlassButton
            {
                Name = "btnRemoteControl",
                AccessibleName = "Open Remote Control Manager",
                Text = Localization.T("btn_rc_manager"),
                Variant = ButtonVariant.Secondary,
                Dock = DockStyle.Right,
                Width = Dpi(164),
                Height = Dpi(28),
                Font = GlassTheme.TypeScale.CaptionMedium
            };
            _btnRemoteControl.Width = MeasureGlassButtonWidth(_btnRemoteControl, Dpi(148));
            _btnRemoteControl.Click += OnOpenRemoteControlClick;
            _toolTip.SetToolTip(_btnRemoteControl, "Manage headless Remote Control hosts across all profiles (~140 MB private RAM/profile, static link)");

            _lblRcMetrics = new Label
            {
                Name = "lblRcMetrics",
                Text = "0 headless · 0 MB  |  0 live",
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = GlassTheme.TypeScale.MonoSmall,
                ForeColor = GlassTheme.TextMid
            };
            _rcMetricRow.Controls.Add(_lblRcMetrics);
            _rcMetricRow.Controls.Add(_btnRemoteControl);

            var awakeRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = GlassTheme.Shell,
                Padding = new Padding(0, Dpi(8), 0, Dpi(10)),
                Margin = Padding.Empty
            };
            _swKeepAwake = new GlassToggleSwitch
            {
                Name = "swKeepAwake",
                AccessibleName = "Keep PC awake",
                Checked = AntigravityCore.GetRcKeepAwakeConfig(),
                BackColor = GlassTheme.Shell,
                Margin = new Padding(0, Dpi(1), Dpi(8), 0)
            };
            _swKeepAwake.CheckedChanged += (_, _) =>
            {
                if (_isUpdatingSwitches) return;
                AntigravityCore.SetRcKeepAwakeConfig(_swKeepAwake.Checked);
                UpdatePowerKeepAwake();
            };
            _lblKeepAwake = new Label
            {
                Text = Localization.T("lbl_keep_awake"),
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Label,
                ForeColor = GlassTheme.TextHi,
                Margin = new Padding(0, Dpi(1), Dpi(6), 0)
            };
            var lblAwakeDot = new Label
            {
                Text = "·",
                AutoSize = true,
                ForeColor = GlassTheme.TextLo,
                Margin = new Padding(0, Dpi(1), Dpi(6), 0)
            };
            _lblKeepAwakeSub = new Label
            {
                Name = "lblKeepAwakeSub",
                Text = Localization.T("lbl_keep_awake_sub"),
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = GlassTheme.TextLo,
                Margin = new Padding(0, Dpi(2), 0, 0)
            };
            awakeRow.Controls.AddRange(new Control[] { _swKeepAwake, _lblKeepAwake, lblAwakeDot, _lblKeepAwakeSub });

            _pnlTokensRow = new Panel
            {
                Name = "pnlTokensRow",
                Dock = DockStyle.Top,
                Height = Dpi(42),
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            _pnlTokensRow.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, 0, _pnlTokensRow.Width, 0);
            };

            _tokenMetaPanel = new FlowLayoutPanel
            {
                Name = "pnlTokenMeta",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Size = Size.Empty,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = GlassTheme.Shell,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                Location = new Point(0, Dpi(14))
            };
            _lblTokenVault = new Label
            {
                Text = Localization.T("lbl_token_vault"),
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Label,
                ForeColor = GlassTheme.TextMid,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            var lblTokDot = new Label
            {
                Text = "·",
                AutoSize = true,
                ForeColor = GlassTheme.TextLo,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _lblTokenVaultSub = new Label
            {
                Name = "lblTokenVaultSub",
                Text = Localization.T("lbl_token_vault_sub"),
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = GlassTheme.TextLo,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty
            };
            _tokenMetaPanel.Controls.AddRange(new Control[] { _lblTokenVault, lblTokDot, _lblTokenVaultSub });

            _tokenBtnGroup = new FlowLayoutPanel
            {
                Name = "pnlTokenBtns",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Size = Size.Empty,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = GlassTheme.Shell,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _btnExportToken = new GlassButton
            {
                Name = "btnExportToken",
                AccessibleName = "Export Tokens",
                Text = Localization.T("btn_export_token") + " ▾",
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(130), Dpi(28)),
                Font = GlassTheme.TypeScale.CaptionMedium,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _btnExportToken.Click += OnExportTokenClick;
            _toolTip.SetToolTip(_btnExportToken, "Export selected profile, all profiles, or default IDE session token to JSON");

            _btnImportToken = new GlassButton
            {
                Name = "btnImportToken",
                AccessibleName = "Import Tokens",
                Text = Localization.T("btn_import_token"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(118), Dpi(28)),
                Font = GlassTheme.TypeScale.CaptionMedium,
                Margin = Padding.Empty
            };
            _btnImportToken.Click += OnImportTokenClick;
            _toolTip.SetToolTip(_btnImportToken, "Import session token JSON to skip browser login (deduplicates by email)");

            _tokenBtnGroup.Controls.Add(_btnExportToken);
            _tokenBtnGroup.Controls.Add(_btnImportToken);

            _pnlTokensRow.Controls.Add(_tokenMetaPanel);
            _pnlTokensRow.Controls.Add(_tokenBtnGroup);

            _zoneGlobalRc.Controls.Add(_pnlTokensRow);
            _zoneGlobalRc.Controls.Add(awakeRow);
            _zoneGlobalRc.Controls.Add(_rcMetricRow);
            _zoneGlobalRc.Controls.Add(rcZoneHead);

            // Zone 3: Global IDE Defaults
            _zoneIdeDefaults = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, Dpi(14), 0, Dpi(6))
            };
            _zoneIdeDefaults.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, 0, _zoneIdeDefaults.Width, 0);
            };

            var ideHead = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(24),
                BackColor = Color.Transparent
            };
            _lblSecIdeDefaults = new Label
            {
                Text = Localization.T("sec_ide_defaults"),
                Dock = DockStyle.Left,
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Section,
                ForeColor = GlassTheme.TextHi
            };
            _lblIdeDefaultsScope = new Label
            {
                Text = Localization.T("lbl_ide_defaults_scope"),
                Dock = DockStyle.Right,
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = GlassTheme.TextLo,
                TextAlign = ContentAlignment.MiddleRight
            };
            ideHead.Controls.Add(_lblSecIdeDefaults);
            ideHead.Controls.Add(_lblIdeDefaultsScope);

            _defaultsGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = GlassTheme.Shell,
                Padding = new Padding(0, Dpi(6), 0, 0),
                Margin = Padding.Empty
            };
            _defaultsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _defaultsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _defaultsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _defaultsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Verbose switch row
            _verboseCell = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(42),
                Margin = new Padding(0, 0, Dpi(16), Dpi(8)),
                BackColor = GlassTheme.Shell
            };
            _swVerbose = new GlassToggleSwitch
            {
                Name = "swVerboseMode",
                AccessibleName = "Verbose Mode",
                Checked = AntigravityCore.GetVerboseModeConfig(),
                BackColor = GlassTheme.Shell,
                Size = new Size(Dpi(32), Dpi(18))
            };
            _swVerbose.CheckedChanged += OnVerboseModeChanged;
            _verboseCell.Resize += (_, _) =>
            {
                _swVerbose.Location = new Point(
                    Math.Max(0, _verboseCell.ClientSize.Width - _swVerbose.Width),
                    Math.Max(0, (_verboseCell.ClientSize.Height - _swVerbose.Height) / 2 - Dpi(2)));
            };
            _verboseText = new Panel { Dock = DockStyle.Fill, AutoSize = true, BackColor = GlassTheme.Shell, Padding = new Padding(0, 0, Dpi(42), 0) };
            _lblVerboseTitle = new Label
            {
                Text = Localization.T("lbl_verbose_title"),
                Dock = DockStyle.Top,
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.BodyMedium,
                ForeColor = GlassTheme.TextHi
            };
            _lblVerboseSub = new Label
            {
                Text = Localization.T("lbl_verbose_sub"),
                Dock = DockStyle.Top,
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = GlassTheme.TextLo
            };
            _verboseText.Controls.Add(_lblVerboseSub);
            _verboseText.Controls.Add(_lblVerboseTitle);
            _verboseCell.Controls.Add(_swVerbose);
            _verboseCell.Controls.Add(_verboseText);

            // Context & quota indicator row
            _quotaCell = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(42),
                Margin = new Padding(Dpi(8), 0, 0, Dpi(8)),
                BackColor = GlassTheme.Shell
            };
            _swContextIndicator = new GlassToggleSwitch
            {
                Name = "swContextQuotaIndicator",
                AccessibleName = "Context and quota indicator",
                Checked = AntigravityCore.GetContextQuotaIndicatorConfig(),
                BackColor = GlassTheme.Shell,
                Size = new Size(Dpi(32), Dpi(18))
            };
            _swContextIndicator.CheckedChanged += (_, _) =>
            {
                if (_isUpdatingSwitches) return;
                AntigravityCore.SetContextQuotaIndicatorConfig(_swContextIndicator.Checked);
            };
            _quotaCell.Resize += (_, _) =>
            {
                _swContextIndicator.Location = new Point(
                    Math.Max(0, _quotaCell.ClientSize.Width - _swContextIndicator.Width),
                    Math.Max(0, (_quotaCell.ClientSize.Height - _swContextIndicator.Height) / 2 - Dpi(2)));
            };
            _quotaText = new Panel { Dock = DockStyle.Fill, AutoSize = true, BackColor = GlassTheme.Shell, Padding = new Padding(0, 0, Dpi(42), 0) };
            _lblQuotaTitle = new Label
            {
                Text = Localization.T("lbl_quota_ind_title"),
                Dock = DockStyle.Top,
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.BodyMedium,
                ForeColor = GlassTheme.TextHi
            };
            _lblQuotaSub = new Label
            {
                Text = Localization.T("lbl_quota_ind_sub"),
                Dock = DockStyle.Top,
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = GlassTheme.TextLo
            };
            _quotaText.Controls.Add(_lblQuotaSub);
            _quotaText.Controls.Add(_lblQuotaTitle);
            _quotaCell.Controls.Add(_swContextIndicator);
            _quotaCell.Controls.Add(_quotaText);

            // Conversation width cell
            var widthCell = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(68),
                Margin = new Padding(0, 0, Dpi(16), 0),
                BackColor = GlassTheme.Shell
            };
            _lblConvWidth = new Label
            {
                Text = Localization.T("lbl_conv_width"),
                Dock = DockStyle.Top,
                Height = Dpi(20),
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Label,
                ForeColor = GlassTheme.TextMid
            };
            _cbConvWidth = new GlassComboBox
            {
                Name = "cbConversationWidth",
                AccessibleName = "Conversation width",
                Dock = DockStyle.Top,
                Height = Dpi(30),
                Font = GlassTheme.TypeScale.Button
            };
            PopulateConversationWidthItems(preserveSelection: false);
            string curWidth = AntigravityCore.GetConversationWidthConfig();
            _isUpdatingWidthCombo = true;
            _cbConvWidth.SelectedIndex = curWidth switch
            {
                "CONVERSATION_WIDTH_NARROW" => 0,
                "CONVERSATION_WIDTH_DEFAULT" => 1,
                "CONVERSATION_WIDTH_FILL" => 3,
                _ => 2
            };
            _isUpdatingWidthCombo = false;
            _cbConvWidth.SelectedIndexChanged += (_, _) =>
            {
                if (_isUpdatingWidthCombo) return;
                string val = _cbConvWidth.SelectedIndex switch
                {
                    0 => "CONVERSATION_WIDTH_NARROW",
                    1 => "CONVERSATION_WIDTH_DEFAULT",
                    3 => "CONVERSATION_WIDTH_FILL",
                    _ => "CONVERSATION_WIDTH_WIDE"
                };
                AntigravityCore.SetConversationWidthConfig(val);
            };
            widthCell.Controls.Add(_cbConvWidth);
            widthCell.Controls.Add(_lblConvWidth);

            // Default permissions cell
            var permCell = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(72),
                Margin = new Padding(Dpi(8), 0, 0, 0),
                BackColor = GlassTheme.Shell
            };
            _permHead = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(20),
                BackColor = GlassTheme.Shell
            };
            _lblDefaultPerms = new Label
            {
                Text = Localization.T("lbl_default_perms"),
                Dock = DockStyle.Left,
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Label,
                ForeColor = GlassTheme.TextMid
            };
            _lblTurboWarn = new Label
            {
                Name = "lblTurboWarn",
                Text = "● " + Localization.T("lbl_turbo_warn"),
                Dock = DockStyle.Right,
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.CaptionMedium,
                ForeColor = GlassTheme.Warn,
                TextAlign = ContentAlignment.MiddleRight
            };
            _permHead.Controls.Add(_lblDefaultPerms);
            _permHead.Controls.Add(_lblTurboWarn);

            _cbPermissionPreset = new GlassComboBox
            {
                Name = "cbPermissionPreset",
                AccessibleName = "Default permissions",
                Dock = DockStyle.Top,
                Height = Dpi(30),
                Font = GlassTheme.TypeScale.Button
            };
            PopulatePermissionPresetItems(preserveSelection: false);
            string curPreset = AntigravityCore.GetPermissionPresetConfig();
            _isUpdatingPresetCombo = true;
            _cbPermissionPreset.SelectedIndex = curPreset switch
            {
                AntigravityCore.PresetAuto => 1,
                AntigravityCore.PresetRequestReview => 2,
                _ => 0
            };
            _isUpdatingPresetCombo = false;
            _cbPermissionPreset.SelectedIndexChanged += OnPermissionPresetChanged;
            _toolTip.SetToolTip(_cbPermissionPreset, "Applied globally to all profiles, Master ~/.gemini, and resets per-project overrides so every folder inherits this default. Turbo disables the terminal sandbox (deny rules still apply).");
            _lblTurboWarn.Visible = _cbPermissionPreset.SelectedIndex == 0;

            _lblPermResetNote = new Label
            {
                Text = Localization.T("lbl_perm_reset_note"),
                Dock = DockStyle.Top,
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = GlassTheme.TextLo,
                Padding = new Padding(0, Dpi(4), 0, 0)
            };

            permCell.Controls.Add(_lblPermResetNote);
            permCell.Controls.Add(_cbPermissionPreset);
            permCell.Controls.Add(_permHead);

            _defaultsGrid.Controls.Add(_verboseCell, 0, 0);
            _defaultsGrid.Controls.Add(_quotaCell, 1, 0);
            _defaultsGrid.Controls.Add(widthCell, 0, 1);
            _defaultsGrid.Controls.Add(permCell, 1, 1);

            _zoneIdeDefaults.Controls.Add(_defaultsGrid);
            _zoneIdeDefaults.Controls.Add(ideHead);

            // Stack zones into _inspectorContent
            _inspectorContent.Controls.Add(_zoneIdeDefaults);
            _inspectorContent.Controls.Add(_zoneGlobalRc);
            _inspectorContent.Controls.Add(_zoneProfile);

            _inspectorScrollPanel.Controls.Add(_inspectorContent);
            _inspectorScrollPanel.BeforeLayout += () =>
            {
                if (_inspectorContent != null && !_isLayingOutInspector && _inspectorScrollPanel.ClientSize.Width > 0)
                {
                    _inspectorContent.Width = _inspectorScrollPanel.ClientSize.Width;
                    if (!_inspectorScrollPanel.AutoScroll && _inspectorScrollPanel.ClientSize.Height > 0)
                    {
                        _inspectorContent.Height = _inspectorScrollPanel.ClientSize.Height;
                    }
                }
            };
            _inspectorScrollPanel.Resize += (_, _) => LayoutInspectorContent();
        }

        private void UpdateResponsiveLayout()
        {
            if (_workspacePanel == null || _sidebarPanel == null || _inspectorScrollPanel == null) return;

            _workspacePanel.SuspendLayout();
            _inspectorScrollPanel.SuspendLayout();
            try
            {
                if (_lblBrandSub != null)
                {
                    _lblBrandSub.Visible = ClientSize.Width >= Dpi(680);
                }

                bool twoPane = ClientSize.Width >= Dpi(760);
                if (twoPane != _isTwoPaneLayout)
                {
                    _isTwoPaneLayout = twoPane;
                    _sidebarPanel.SuspendLayout();
                    if (_isTwoPaneLayout)
                    {
                        _sidebarPanel.Dock = DockStyle.Left;
                        _sidebarPanel.Width = Dpi(316);
                    }
                    else
                    {
                        _sidebarPanel.Dock = DockStyle.Top;
                        _sidebarPanel.Height = Math.Clamp(Dpi(240), Dpi(185), Math.Max(Dpi(200), _workspacePanel.ClientSize.Height / 2 - Dpi(16)));
                    }
                    _sidebarPanel.ResumeLayout(false);
                    _sidebarPanel.Invalidate();
                }
                else if (!_isTwoPaneLayout)
                {
                    int targetH = Math.Clamp(Dpi(240), Dpi(185), Math.Max(Dpi(200), _workspacePanel.ClientSize.Height / 2 - Dpi(16)));
                    if (_sidebarPanel.Height != targetH)
                        _sidebarPanel.Height = targetH;
                }
            }
            finally
            {
                _inspectorScrollPanel.ResumeLayout(false);
                _workspacePanel.ResumeLayout(true);
            }

            LayoutInspectorContent();
        }

        private void LayoutInspectorContent()
        {
            if (_inspectorScrollPanel == null || _inspectorContent == null || _isLayingOutInspector) return;

            _isLayingOutInspector = true;
            _inspectorContent.SuspendLayout();
            try
            {
                int prevScrollY = _inspectorScrollPanel.AutoScroll ? _inspectorScrollPanel.AutoScrollPosition.Y : 0;

                _inspectorScrollPanel.SuspendLayout();
                _inspectorScrollPanel.AutoScroll = false;
                _inspectorScrollPanel.AutoScrollMinSize = Size.Empty;
                _inspectorScrollPanel.HorizontalScroll.Maximum = 0;
                _inspectorScrollPanel.HorizontalScroll.Enabled = false;
                _inspectorScrollPanel.HorizontalScroll.Visible = false;
                int initW = Math.Max(Dpi(320), _inspectorScrollPanel.ClientSize.Width);
                int initH = Math.Max(Dpi(120), _inspectorScrollPanel.ClientSize.Height);
                _inspectorContent.Location = Point.Empty;
                _inspectorContent.Size = new Size(initW, initH);
                _inspectorScrollPanel.ResumeLayout(true);

                int cleanW = Math.Max(Dpi(320), _inspectorScrollPanel.ClientSize.Width);
                int cleanH = Math.Max(Dpi(120), _inspectorScrollPanel.ClientSize.Height);
                _inspectorScrollPanel.SuspendLayout();
                _inspectorContent.Location = Point.Empty;
                _inspectorContent.Size = new Size(cleanW, cleanH);

                int totalH = PerformInspectorPass(cleanW);

                if (totalH > cleanH)
                {
                    _inspectorScrollPanel.AutoScroll = true;
                    _inspectorScrollPanel.AutoScrollMinSize = new Size(0, totalH);
                    _inspectorScrollPanel.HorizontalScroll.Maximum = 0;
                    _inspectorScrollPanel.HorizontalScroll.Enabled = false;
                    _inspectorScrollPanel.HorizontalScroll.Visible = false;
                    _inspectorScrollPanel.ResumeLayout(true);

                    int postScrollW = Math.Max(Dpi(320), _inspectorScrollPanel.ClientSize.Width);
                    _inspectorScrollPanel.SuspendLayout();
                    if (postScrollW != cleanW)
                    {
                        totalH = PerformInspectorPass(postScrollW);
                        _inspectorScrollPanel.AutoScrollMinSize = new Size(0, totalH);
                    }

                    if (prevScrollY < 0)
                    {
                        int maxScroll = Math.Max(0, totalH - _inspectorScrollPanel.ClientSize.Height);
                        int targetScroll = Math.Min(-prevScrollY, maxScroll);
                        _inspectorScrollPanel.AutoScrollPosition = new Point(0, targetScroll);
                    }

                    _inspectorContent.Location = new Point(0, _inspectorScrollPanel.AutoScrollPosition.Y);
                    _inspectorContent.Size = new Size(
                        _inspectorScrollPanel.ClientSize.Width,
                        Math.Max(_inspectorScrollPanel.ClientSize.Height, totalH));
                }
                else
                {
                    _inspectorScrollPanel.AutoScroll = false;
                    _inspectorScrollPanel.AutoScrollMinSize = Size.Empty;
                    _inspectorContent.Location = Point.Empty;
                    _inspectorContent.Size = new Size(
                        _inspectorScrollPanel.ClientSize.Width,
                        _inspectorScrollPanel.ClientSize.Height);
                }

                _inspectorScrollPanel.HorizontalScroll.Maximum = 0;
                _inspectorScrollPanel.HorizontalScroll.Enabled = false;
                _inspectorScrollPanel.HorizontalScroll.Visible = false;
            }
            finally
            {
                _inspectorContent.ResumeLayout(true);
                _inspectorScrollPanel.ResumeLayout(true);
                _isLayingOutInspector = false;
            }
        }

        private int PerformInspectorPass(int availW)
        {
            bool narrowInspector = availW < Dpi(600);

            int padX = narrowInspector ? Dpi(16) : Dpi(26);
            _inspectorContent.Padding = new Padding(padX, Dpi(14), padX, Dpi(12));
            int innerW = Math.Max(Dpi(260), availW - padX * 2);

            // 1. Hero Top (single-line ellipsized name OR inline rename box)
            if (_heroTop != null)
            {
                int heroLineH = Math.Max(
                    Dpi(34),
                    TextRenderer.MeasureText("Ag", _lblHeroName.Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Height + Dpi(2));
                _heroTop.Height = heroLineH;

                if (_isRenamingProfile)
                {
                    _btnRenameSave.Width = MeasureGlassButtonWidth(_btnRenameSave, Dpi(56));
                    _btnRenameCancel.Width = MeasureGlassButtonWidth(_btnRenameCancel, Dpi(60));

                    int boxW = Math.Max(Dpi(180), innerW);
                    _pnlRenameBox.Size = new Size(boxW, Dpi(30));
                    _btnRenameCancel.Location = new Point(boxW - _btnRenameCancel.Width, 0);
                    _btnRenameSave.Location = new Point(_btnRenameCancel.Left - Dpi(6) - _btnRenameSave.Width, 0);
                    _txtRename.Location = Point.Empty;
                    _txtRename.Size = new Size(Math.Max(Dpi(80), _btnRenameSave.Left - Dpi(6)), Dpi(28));
                }
                else
                {
                    _btnSetDefault.Width = MeasureGlassButtonWidth(_btnSetDefault, Dpi(130));
                    _btnSetDefault.Height = Dpi(28);
                    _btnSetDefault.Location = new Point(
                        Math.Max(0, innerW - _btnSetDefault.Width),
                        Math.Max(0, (heroLineH - _btnSetDefault.Height) / 2));
                    _btnSetDefault.BringToFront();

                    int statusW = _heroStatusReadout != null && _heroStatusReadout.Visible ? _heroStatusReadout.Width + Dpi(8) : 0;
                    int renameW = _btnRenameStart != null && _btnRenameStart.Visible ? _btnRenameStart.Width + Dpi(8) : 0;
                    int defW = _btnSetDefault != null && _btnSetDefault.Visible ? _btnSetDefault.Width + Dpi(14) : 0;
                    int maxNameW = Math.Max(Dpi(64), innerW - defW - renameW - statusW);
                    // Measure WITHOUT NoPadding so it matches WinForms Label GDI rendering overhang and never clips
                    int measuredNameW = TextRenderer.MeasureText(
                        _lblHeroName.Text ?? "",
                        _lblHeroName.Font,
                        Size.Empty,
                        TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width + Dpi(6);
                    _lblHeroName.Size = new Size(Math.Min(measuredNameW, maxNameW), heroLineH);

                    if (_btnRenameStart != null)
                        _btnRenameStart.Margin = new Padding(0, Math.Max(0, (heroLineH - _btnRenameStart.Height) / 2), Dpi(8), 0);
                    if (_heroStatusReadout != null)
                        _heroStatusReadout.Margin = new Padding(0, Math.Max(0, (heroLineH - _heroStatusReadout.Height) / 2), 0, 0);
                }
            }

            // 2. Primary CTA Row button widths
            if (_btnLaunch != null && _btnRcToggle != null && _btnManageProjects != null)
            {
                _btnLaunch.Size = new Size(MeasureGlassButtonWidth(_btnLaunch, Dpi(124)), Dpi(32));
                _btnRcToggle.Size = new Size(MeasureGlassButtonWidth(_btnRcToggle, Dpi(106)), Dpi(32));
                _btnManageProjects.Size = new Size(MeasureGlassButtonWidth(_btnManageProjects, Dpi(148)), Dpi(32));
            }

            // 3. Secondary CTA Row (right-aligned Delete when it fits; wraps cleanly when narrow)
            if (_secondaryCtaRow != null && _btnRefreshToken != null && _btnShortcut != null && _btnDelete != null)
            {
                _btnRefreshToken.Size = new Size(MeasureGlassButtonWidth(_btnRefreshToken, Dpi(110)), Dpi(28));
                _btnShortcut.Size = new Size(MeasureGlassButtonWidth(_btnShortcut, Dpi(120)), Dpi(28));
                _btnDelete.Size = new Size(MeasureGlassButtonWidth(_btnDelete, Dpi(108)), Dpi(28));

                int gap = Dpi(4);
                int topY = Dpi(4);
                _btnRefreshToken.Location = new Point(0, topY);
                int nextX = _btnRefreshToken.Right + gap;
                int shortcutY = topY;
                if (nextX + _btnShortcut.Width > innerW)
                {
                    nextX = 0;
                    shortcutY = _btnRefreshToken.Bottom + Dpi(6);
                }
                _btnShortcut.Location = new Point(nextX, shortcutY);

                if (shortcutY == topY && _btnShortcut.Right + Dpi(8) + _btnDelete.Width <= innerW)
                {
                    _btnDelete.Location = new Point(innerW - _btnDelete.Width, topY);
                }
                else if (_btnShortcut.Right + Dpi(8) + _btnDelete.Width <= innerW)
                {
                    _btnDelete.Location = new Point(innerW - _btnDelete.Width, shortcutY);
                }
                else
                {
                    _btnDelete.Location = new Point(0, _btnShortcut.Bottom + Dpi(6));
                }
                _secondaryCtaRow.Height = _btnDelete.Bottom + Dpi(2);
            }

            // 4. Zone 2: RC Row & Token Vault Row (prevents vertical clipping when _lblTokenVaultSub wraps)
            if (_btnRemoteControl != null)
            {
                _btnRemoteControl.Width = MeasureGlassButtonWidth(_btnRemoteControl, Dpi(148));
            }

            if (_pnlTokensRow != null && _tokenMetaPanel != null && _tokenBtnGroup != null)
            {
                _btnExportToken.Size = new Size(MeasureGlassButtonWidth(_btnExportToken, Dpi(116)), Dpi(28));
                _btnImportToken.Size = new Size(MeasureGlassButtonWidth(_btnImportToken, Dpi(106)), Dpi(28));
                int btnGroupW = _btnExportToken.Width + Dpi(6) + _btnImportToken.Width;
                int btnGroupH = Math.Max(_btnExportToken.Height, _btnImportToken.Height);
                int topPad = Dpi(10);

                int metaAvailW = innerW - btnGroupW - Dpi(12);
                if (metaAvailW >= Dpi(140))
                {
                    _lblTokenVaultSub.MaximumSize = new Size(metaAvailW, 0);
                    _tokenMetaPanel.MaximumSize = new Size(metaAvailW, 0);
                    Size metaPref = _tokenMetaPanel.GetPreferredSize(new Size(metaAvailW, 0));
                    int metaY = topPad + Math.Max(0, (btnGroupH - metaPref.Height) / 2);
                    _tokenMetaPanel.Location = new Point(0, metaY);
                    _tokenMetaPanel.Size = new Size(metaAvailW, metaPref.Height);

                    _tokenBtnGroup.Location = new Point(innerW - btnGroupW, topPad);
                    _tokenBtnGroup.Size = new Size(btnGroupW, btnGroupH);
                    _pnlTokensRow.Height = Math.Max(_tokenMetaPanel.Bottom, _tokenBtnGroup.Bottom) + Dpi(2);
                }
                else
                {
                    _lblTokenVaultSub.MaximumSize = new Size(innerW, 0);
                    _tokenMetaPanel.MaximumSize = new Size(innerW, 0);
                    Size metaPref = _tokenMetaPanel.GetPreferredSize(new Size(innerW, 0));
                    _tokenMetaPanel.Location = new Point(0, topPad);
                    _tokenMetaPanel.Size = new Size(innerW, metaPref.Height);

                    _tokenBtnGroup.Location = new Point(0, _tokenMetaPanel.Bottom + Dpi(8));
                    _tokenBtnGroup.Size = new Size(btnGroupW, btnGroupH);
                    _pnlTokensRow.Height = _tokenBtnGroup.Bottom + Dpi(2);
                }
            }

            // 5. Zone 3: Global IDE Defaults Grid (1 or 2 columns + dynamic text wrapping height)
            if (_defaultsGrid != null && _defaultsGrid.Controls.Count == 4)
            {
                int desiredCols = narrowInspector ? 1 : 2;
                if (_defaultsGrid.ColumnCount != desiredCols)
                {
                    var c0 = _defaultsGrid.Controls[0];
                    var c1 = _defaultsGrid.Controls[1];
                    var c2 = _defaultsGrid.Controls[2];
                    var c3 = _defaultsGrid.Controls[3];

                    _defaultsGrid.SuspendLayout();
                    _defaultsGrid.ColumnStyles.Clear();
                    _defaultsGrid.RowStyles.Clear();
                    if (desiredCols == 1)
                    {
                        _defaultsGrid.ColumnCount = 1;
                        _defaultsGrid.RowCount = 4;
                        _defaultsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
                        for (int r = 0; r < 4; r++) _defaultsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                        _defaultsGrid.SetCellPosition(c0, new TableLayoutPanelCellPosition(0, 0));
                        _defaultsGrid.SetCellPosition(c1, new TableLayoutPanelCellPosition(0, 1));
                        _defaultsGrid.SetCellPosition(c2, new TableLayoutPanelCellPosition(0, 2));
                        _defaultsGrid.SetCellPosition(c3, new TableLayoutPanelCellPosition(0, 3));
                        c0.Margin = new Padding(0, 0, 0, Dpi(8));
                        c1.Margin = new Padding(0, 0, 0, Dpi(8));
                        c2.Margin = new Padding(0, 0, 0, Dpi(8));
                        c3.Margin = Padding.Empty;
                    }
                    else
                    {
                        _defaultsGrid.ColumnCount = 2;
                        _defaultsGrid.RowCount = 2;
                        _defaultsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
                        _defaultsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
                        _defaultsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                        _defaultsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                        _defaultsGrid.SetCellPosition(c0, new TableLayoutPanelCellPosition(0, 0));
                        _defaultsGrid.SetCellPosition(c1, new TableLayoutPanelCellPosition(1, 0));
                        _defaultsGrid.SetCellPosition(c2, new TableLayoutPanelCellPosition(0, 1));
                        _defaultsGrid.SetCellPosition(c3, new TableLayoutPanelCellPosition(1, 1));
                        c0.Margin = new Padding(0, 0, Dpi(16), Dpi(8));
                        c1.Margin = new Padding(Dpi(8), 0, 0, Dpi(8));
                        c2.Margin = new Padding(0, 0, Dpi(16), 0);
                        c3.Margin = new Padding(Dpi(8), 0, 0, 0);
                    }
                    _defaultsGrid.ResumeLayout(true);
                }

                int colW = desiredCols == 1 ? innerW : Math.Max(Dpi(160), (innerW - Dpi(24)) / 2);
                int switchReserve = Dpi(42);
                if (_lblVerboseTitle != null && _lblVerboseSub != null && _verboseCell != null)
                {
                    int textMaxW = Math.Max(Dpi(80), colW - switchReserve);
                    _lblVerboseTitle.MaximumSize = new Size(textMaxW, 0);
                    _lblVerboseSub.MaximumSize = new Size(textMaxW, 0);
                    _verboseCell.Height = Math.Max(Dpi(42), _verboseText.PreferredSize.Height + Dpi(4));
                }
                if (_lblQuotaTitle != null && _lblQuotaSub != null && _quotaCell != null)
                {
                    int textMaxW = Math.Max(Dpi(80), colW - switchReserve);
                    _lblQuotaTitle.MaximumSize = new Size(textMaxW, 0);
                    _lblQuotaSub.MaximumSize = new Size(textMaxW, 0);
                    _quotaCell.Height = Math.Max(Dpi(42), _quotaText.PreferredSize.Height + Dpi(4));
                }
            }

            _inspectorContent.Width = availW;
            return _inspectorContent.Padding.Vertical
                 + _zoneProfile.PreferredSize.Height
                 + _zoneGlobalRc.PreferredSize.Height
                 + _zoneIdeDefaults.PreferredSize.Height;
        }

        private void PopulateConversationWidthItems(bool preserveSelection)
        {
            int idx = _cbConvWidth.SelectedIndex;
            _isUpdatingWidthCombo = true;
            try
            {
                _cbConvWidth.Items.Clear();
                _cbConvWidth.Items.AddRange(new object[]
                {
                    Localization.T("width_narrow"),
                    Localization.T("width_default"),
                    Localization.T("width_wide"),
                    Localization.T("width_fill")
                });
                if (preserveSelection && idx >= 0 && idx < _cbConvWidth.Items.Count)
                {
                    _cbConvWidth.SelectedIndex = idx;
                }
            }
            finally
            {
                _isUpdatingWidthCombo = false;
            }
        }

        private void PopulatePermissionPresetItems(bool preserveSelection)
        {
            int idx = _cbPermissionPreset.SelectedIndex;
            _isUpdatingPresetCombo = true;
            try
            {
                _cbPermissionPreset.Items.Clear();
                _cbPermissionPreset.Items.AddRange(new object[]
                {
                    Localization.T("perm_turbo"),
                    Localization.T("perm_auto"),
                    Localization.T("perm_review")
                });
                if (preserveSelection && idx >= 0 && idx < _cbPermissionPreset.Items.Count)
                {
                    _cbPermissionPreset.SelectedIndex = idx;
                }
            }
            finally
            {
                _isUpdatingPresetCombo = false;
            }
        }

        private void LoadWindowIcon()
        {
            try
            {
                var asm = typeof(MainForm).Assembly;
                var resName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("icon.ico", StringComparison.OrdinalIgnoreCase));
                if (resName != null)
                {
                    using var stream = asm.GetManifestResourceStream(resName);
                    if (stream != null)
                    {
                        Icon = new Icon(stream);
                        return;
                    }
                }
            }
            catch { }

            string[] candidates =
            {
                Path.Combine(AntigravityCore.BaseDir, "icon.ico"),
                Path.Combine(AntigravityCore.BaseDir, "..", "..", "icon.ico")
            };
            foreach (string path in candidates)
            {
                if (File.Exists(path))
                {
                    try { Icon = new Icon(path); return; } catch { }
                }
            }
        }

        private static void DrawBrandGlyph(Graphics g, Rectangle bounds)
        {
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float w = bounds.Width;
            float h = bounds.Height;
            var outer = new[]
            {
                new PointF(w * 0.50f, h * 0.10f),
                new PointF(w * 0.89f, h * 0.81f),
                new PointF(w * 0.69f, h * 0.81f),
                new PointF(w * 0.50f, h * 0.46f),
                new PointF(w * 0.31f, h * 0.81f),
                new PointF(w * 0.11f, h * 0.81f)
            };
            using (var b1 = new SolidBrush(GlassTheme.TextHi))
                g.FillPolygon(b1, outer);

            var inner = new[]
            {
                new PointF(w * 0.36f, h * 0.68f),
                new PointF(w * 0.64f, h * 0.68f),
                new PointF(w * 0.70f, h * 0.81f),
                new PointF(w * 0.30f, h * 0.81f)
            };
            using (var b2 = new SolidBrush(GlassTheme.LinkBlue))
                g.FillPolygon(b2, inner);
            g.SmoothingMode = prev;
        }

        private void DrawGitHubIcon(Graphics g, Rectangle bounds, Color fg)
        {
            float dpiScale = g.DpiX / 96.0f;
            var icon = LoadGitHubIcon(dpiScale > 1.25f);
            if (icon == null) return;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            int targetSize = Math.Min(bounds.Width, bounds.Height);
            int x = bounds.X + (bounds.Width - targetSize) / 2;
            int y = bounds.Y + (bounds.Height - targetSize) / 2;

            // Monochrome tint onto current theme foreground so icon stays crisp in both Dark and Light modes
            float r = fg.R / 255f, gr = fg.G / 255f, b = fg.B / 255f;
            using var attrs = new System.Drawing.Imaging.ImageAttributes();
            var cm = new System.Drawing.Imaging.ColorMatrix(new[]
            {
                new[] { 0f, 0f, 0f, 0f, 0f },
                new[] { 0f, 0f, 0f, 0f, 0f },
                new[] { 0f, 0f, 0f, 0f, 0f },
                new[] { 0f, 0f, 0f, 1f, 0f },
                new[] { r,  gr, b,  0f, 1f }
            });
            attrs.SetColorMatrix(cm);
            g.DrawImage(icon, new Rectangle(x, y, targetSize, targetSize), 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel, attrs);
        }

        private void OnToggleThemeClick(object? sender, EventArgs e)
        {
            var next = GlassTheme.IsDark ? ThemeMode.Light : ThemeMode.Dark;
            AntigravityCore.SetThemeMode(next == ThemeMode.Light ? "light" : "dark");
            GlassTheme.SetMode(next);
        }

        private void OnGlassThemeChanged(GlassPalette prev, GlassPalette next)
        {
            if (IsDisposed) return;
            void Apply()
            {
                if (IsDisposed) return;
                if (_btnThemeToggle != null)
                {
                    _btnThemeToggle.IconPainter = GlassTheme.IsDark ? GlassIcons.Sun : GlassIcons.Moon;
                    _toolTip.SetToolTip(_btnThemeToggle, Localization.T(GlassTheme.IsDark ? "tip_theme_light" : "tip_theme_dark"));
                }
                GlassTheme.ApplyThemeTree(this, prev, next);
                ApplyFilterAndBindPlaylist();
                UpdateSelectedProfileInspector();
                UpdateRcSummariesAndButtons();
                _playlist?.Invalidate();
                _profileContextMenu?.Invalidate(true);
                _trayIcon?.ContextMenuStrip?.Invalidate(true);
            }

            if (InvokeRequired)
                BeginInvoke((Action)Apply);
            else
                Apply();
        }

        private static Image? LoadGitHubIcon(bool highDpi = false)
        {
            if (highDpi && _githubIcon32 != null) return _githubIcon32;
            if (!highDpi && _githubIcon16 != null) return _githubIcon16;

            string preferredName = highDpi ? "github_32.png" : "github_16.png";
            string fallbackName = highDpi ? "github_24.png" : "github_20.png";

            Image? img = LoadIconFromResource(preferredName)
                      ?? LoadIconFromFile(preferredName)
                      ?? LoadIconFromResource(fallbackName)
                      ?? LoadIconFromFile(fallbackName);

            if (highDpi) _githubIcon32 = img;
            else _githubIcon16 = img;
            return img;
        }

        private static Image? LoadIconFromResource(string fileName)
        {
            try
            {
                var asm = typeof(MainForm).Assembly;
                var resName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(fileName, StringComparison.OrdinalIgnoreCase));
                if (resName != null)
                {
                    using var stream = asm.GetManifestResourceStream(resName);
                    if (stream != null) return Image.FromStream(stream);
                }
            }
            catch { }
            return null;
        }

        private static Image? LoadIconFromFile(string fileName)
        {
            string[] candidates =
            {
                Path.Combine(AntigravityCore.BaseDir, fileName),
                Path.Combine(AntigravityCore.BaseDir, "..", "..", fileName),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName)
            };
            foreach (var path in candidates)
            {
                if (File.Exists(path))
                {
                    try { return Image.FromFile(path); } catch { }
                }
            }
            return null;
        }

        private void LoadProfiles(string? selectName = null)
        {
            string? desiredSelection = selectName ?? _selectedProfileName;
            _sortMode = AntigravityCore.GetProfileSortMode();
            _allOrderedProfiles = AntigravityCore.GetOrderedProfiles(syncVault: true);

            if (!string.IsNullOrEmpty(desiredSelection))
            {
                var match = _allOrderedProfiles.FirstOrDefault(p => p.Name.Equals(desiredSelection, StringComparison.OrdinalIgnoreCase));
                _selectedProfileName = match?.Name ?? _allOrderedProfiles.FirstOrDefault()?.Name;
            }
            else
            {
                _selectedProfileName = _allOrderedProfiles.FirstOrDefault()?.Name;
            }

            _lblProfileCount.Text = _allOrderedProfiles.Count.ToString();
            ApplyFilterAndBindPlaylist();
            UpdateSelectedProfileInspector();
            UpdateRcSummariesAndButtons();
        }

        private void ApplyFilterAndBindPlaylist()
        {
            bool hasFilter = !string.IsNullOrWhiteSpace(_filterText);
            var priorityOrder = AntigravityCore.GetProfilePriorityOrder();

            // Compute priority rank lookup (1-based) from full priority list
            var priorityFull = AntigravityCore.OrderProfiles(_allOrderedProfiles, priorityOrder, "priority");
            var rankLookup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < priorityFull.Count; i++)
            {
                rankLookup[priorityFull[i].Name] = i + 1;
            }

            IEnumerable<ProfileInfo> filtered = _allOrderedProfiles;
            if (hasFilter)
            {
                filtered = filtered.Where(p => p.Name.Contains(_filterText, StringComparison.OrdinalIgnoreCase));
            }

            var items = new List<PlaylistItemData>();
            foreach (var p in filtered)
            {
                bool isDefault = VaultBridge.IsProfileActiveInIde(p.Name, p.Path);
                var snap = RemoteControlService.GetSnapshot(p.Name, forceDesktopRefresh: false, allowProcessScan: false);
                var (shortStatus, statusColor) = FormatPlaylistStatus(snap);
                int rank = rankLookup.TryGetValue(p.Name, out int r) ? r : 0;

                items.Add(new PlaylistItemData
                {
                    Name = p.Name,
                    ProjectCount = p.ProjectCount,
                    IsDefault = isDefault,
                    PriorityRank = rank,
                    ShortStatus = shortStatus,
                    StatusColor = statusColor
                });
            }

            bool reorderAllowed = _sortMode == "priority" && !hasFilter;
            _playlist.SetItems(items, _selectedProfileName, _sortMode == "priority", reorderAllowed);

            _btnSortMode.Text = _sortMode == "alpha" ? Localization.T("sort_alpha") : Localization.T("sort_priority");
            if (_sortMode == "alpha")
            {
                _lblPriorityHint.Text = "";
                _lblPriorityHint.Visible = false;
            }
            else if (hasFilter)
            {
                _lblPriorityHint.Text = Localization.T("tip_reorder_filtered");
                _lblPriorityHint.Visible = true;
            }
            else
            {
                _lblPriorityHint.Text = Localization.T("lbl_priority_hint");
                _lblPriorityHint.Visible = true;
            }
        }

        private static (string Text, Color Color) FormatPlaylistStatus(RcStatusSnapshot snap)
        {
            return snap.State switch
            {
                RcRuntimeState.Connected or RcRuntimeState.RunningAttached => ("Live", GlassTheme.Live),
                RcRuntimeState.RunningDesktopApp => (snap.EnabledInConfig ? "App RC" : "App", GlassTheme.Info),
                RcRuntimeState.Starting => ("Starting", GlassTheme.Info),
                RcRuntimeState.Reconnecting => ("Retrying", GlassTheme.Warn),
                RcRuntimeState.AuthError => ("Auth err", GlassTheme.Error),
                RcRuntimeState.Error => ("RC Err", GlassTheme.Error),
                _ => snap.EnabledInConfig ? ("RC Off", GlassTheme.TextLo) : ("", GlassTheme.TextLo)
            };
        }

        private static (bool Visible, string Text, Color Color) FormatHeroStatus(RcStatusSnapshot snap)
        {
            return snap.State switch
            {
                RcRuntimeState.Connected or RcRuntimeState.RunningAttached => (true, "RC Live", GlassTheme.Live),
                RcRuntimeState.RunningDesktopApp => (true, snap.EnabledInConfig ? "App RC" : "App", GlassTheme.Info),
                RcRuntimeState.Starting => (true, "Starting", GlassTheme.Info),
                RcRuntimeState.Reconnecting => (true, "Retrying", GlassTheme.Warn),
                RcRuntimeState.AuthError => (true, "Auth Err", GlassTheme.Error),
                RcRuntimeState.Error => (true, "RC Err", GlassTheme.Error),
                _ => snap.EnabledInConfig ? (true, "RC Off (enabled)", GlassTheme.TextLo) : (false, "", GlassTheme.TextLo)
            };
        }

        private void OnPlaylistSelectionChanged(string? profileName)
        {
            if (_isRenamingProfile && !string.Equals(_renamingOriginalName, profileName, StringComparison.OrdinalIgnoreCase))
            {
                CancelInlineRename();
            }

            _selectedProfileName = profileName;
            UpdateSelectedProfileInspector();
            UpdateRcSummariesAndButtons();
        }

        private void OnToggleSortModeClick(object? sender, EventArgs e)
        {
            _sortMode = _sortMode == "priority" ? "alpha" : "priority";
            AntigravityCore.SetProfileSortMode(_sortMode);
            _allOrderedProfiles = AntigravityCore.GetOrderedProfiles(syncVault: false);
            ApplyFilterAndBindPlaylist();
        }

        private void OnMoveProfilePriority(string profileName, int delta)
        {
            if (_sortMode != "priority" || !string.IsNullOrWhiteSpace(_filterText))
                return;

            // Materialize the full current priority order before calling MoveProfileInPriority
            var currentFull = AntigravityCore.OrderProfiles(
                AntigravityCore.GetProfiles(syncVault: false),
                AntigravityCore.GetProfilePriorityOrder(),
                "priority")
                .Select(p => p.Name)
                .ToList();

            var updated = AntigravityCore.MoveProfileInPriority(currentFull, profileName, delta);
            AntigravityCore.SaveProfilePriorityOrder(updated);

            _selectedProfileName = profileName;
            _allOrderedProfiles = AntigravityCore.GetOrderedProfiles(syncVault: false);
            ApplyFilterAndBindPlaylist();
            _playlist.EnsureProfileVisible(profileName);
        }

        private void OnReorderProfileToIndex(string profileName, int targetVisibleIndex)
        {
            if (_sortMode != "priority" || !string.IsNullOrWhiteSpace(_filterText))
                return;

            var currentFull = AntigravityCore.OrderProfiles(
                AntigravityCore.GetProfiles(syncVault: false),
                AntigravityCore.GetProfilePriorityOrder(),
                "priority")
                .Select(p => p.Name)
                .ToList();

            int fromIdx = currentFull.FindIndex(x => string.Equals(x, profileName, StringComparison.OrdinalIgnoreCase));
            if (fromIdx < 0) return;

            int clampedTarget = Math.Clamp(targetVisibleIndex, 0, currentFull.Count - 1);
            if (clampedTarget == fromIdx) return;

            string moved = currentFull[fromIdx];
            currentFull.RemoveAt(fromIdx);
            currentFull.Insert(clampedTarget, moved);

            AntigravityCore.SaveProfilePriorityOrder(currentFull);
            _selectedProfileName = moved;
            _allOrderedProfiles = AntigravityCore.GetOrderedProfiles(syncVault: false);
            ApplyFilterAndBindPlaylist();
            _playlist.EnsureProfileVisible(moved);
        }

        private string? GetSelectedProfileName()
        {
            if (string.IsNullOrEmpty(_selectedProfileName)) return null;
            bool exists = _allOrderedProfiles.Any(p => p.Name.Equals(_selectedProfileName, StringComparison.OrdinalIgnoreCase));
            return exists ? _selectedProfileName : null;
        }

        private void UpdateSelectedProfileInspector()
        {
            string? name = GetSelectedProfileName();
            if (string.IsNullOrEmpty(name))
            {
                if (_isRenamingProfile) CancelInlineRename();
                _lblHeroName.Text = Localization.T("lbl_no_profile_selected");
                _lblHeroName.Visible = true;
                _btnRenameStart.Visible = false;
                _btnRenameStart.Enabled = false;
                _heroStatusReadout.Visible = false;

                _lblMetaEmail.Text = Localization.T("lbl_select_profile_hint");
                _lblMetaSep1.Visible = false;
                _lblMetaToken.Text = "";
                _lblMetaToken.Visible = false;
                _lnkTokenRecover.Visible = false;
                _lblMetaHostSep.Visible = false;
                _lblMetaHost.Text = "";
                _lblMetaHost.Visible = false;
                _btnCopyHost.Visible = false;

                _btnSetDefault.Enabled = false;
                _btnSetDefault.Visible = true;
                _btnSetDefault.Text = CleanSetDefaultText(Localization.T("btn_set_default"));
                _btnSetDefault.IconPainter = (g, r, _) => GlassIcons.Star(g, r, GlassTheme.Warn, filled: false);

                _btnLaunch.Enabled = false;
                _btnRcToggle.Enabled = false;
                _btnManageProjects.Enabled = false;
                _btnManageProjects.BadgeText = "—";
                _btnRefreshToken.Enabled = false;
                _btnShortcut.Enabled = false;
                _btnDelete.Enabled = false;
                LayoutInspectorContent();
                return;
            }

            var profileInfo = _allOrderedProfiles.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            string profilePath = profileInfo?.Path ?? Path.Combine(AntigravityCore.ProfilesDir, name);
            int projCount = profileInfo?.ProjectCount ?? 0;

            if (!_isRenamingProfile)
            {
                _lblHeroName.Text = name;
                _lblHeroName.Visible = true;
                _pnlRenameBox.Visible = false;
                _btnRenameStart.Visible = true;
                _btnRenameStart.Enabled = true;
                _btnSetDefault.Visible = true;
            }

            var snap = RemoteControlService.GetSnapshot(name, forceDesktopRefresh: false, allowProcessScan: false);
            var (showHeroPill, heroText, heroColor) = FormatHeroStatus(snap);
            _heroStatusReadout.Visible = showHeroPill && !_isRenamingProfile;
            if (showHeroPill)
            {
                _heroStatusReadout.SetStatus(heroText, heroColor);
            }

            bool isDefault = VaultBridge.IsProfileActiveInIde(name, profilePath);
            _btnSetDefault.Enabled = true; // Always clickable when a profile is selected (shows explanatory MessageBox if !hasToken)
            _btnSetDefault.Text = CleanSetDefaultText(isDefault ? Localization.T("btn_default_active") : Localization.T("btn_set_default"));
            _btnSetDefault.IconPainter = (g, r, _) => GlassIcons.Star(g, r, GlassTheme.Warn, filled: isDefault);

            var (email, hasToken, isExpired, expiryText) = TokenService.GetTokenSummary(profilePath);
            _lblMetaEmail.Text = hasToken ? email : Localization.T("lbl_no_account");
            _lblMetaSep1.Visible = true;
            _lblMetaToken.Visible = true;
            _lblMetaToken.Text = expiryText;
            _lblMetaToken.ForeColor = isExpired ? GlassTheme.Error : GlassTheme.TextMid;
            _lnkTokenRecover.Visible = !hasToken || isExpired;

            bool hostActive = !string.IsNullOrWhiteSpace(snap.Hostname) && (snap.EnabledInConfig || snap.IsLiveAnywhere);
            _lblMetaHostSep.Visible = true;
            _lblMetaHost.Visible = true;
            _lblMetaHost.Text = hostActive ? snap.Hostname : Localization.T("lbl_rc_disabled");
            _lblMetaHost.ForeColor = hostActive ? GlassTheme.TextHi : GlassTheme.TextLo;
            _btnCopyHost.Visible = hostActive;
            _btnCopyHost.Enabled = hostActive;
            _btnCopyHost.Tag = snap.Hostname;

            _btnLaunch.Enabled = true;
            _btnManageProjects.Enabled = true;
            _btnManageProjects.BadgeText = projCount.ToString();
            _btnRefreshToken.Enabled = true;
            _btnShortcut.Enabled = true;
            _btnDelete.Enabled = true;

            LayoutInspectorContent();
        }

        private void UpdateRcSummariesAndButtons()
        {
            if (_btnRemoteControl == null || _btnRcToggle == null) return;

            var names = _allOrderedProfiles.Select(p => p.Name).ToList();
            if (!_isRefreshingRc)
            {
                Task.Run(() => RemoteControlService.RefreshDesktopAppCache(false));
            }

            int headlessCount = 0;
            double totalRam = 0;
            int liveCount = 0;
            int appCount = 0;
            int retryingCount = 0;
            int startingCount = 0;
            int errCount = 0;

            foreach (string name in names)
            {
                var s = RemoteControlService.GetSnapshot(name, forceDesktopRefresh: false, allowProcessScan: false);
                if (s.IsRunning)
                {
                    headlessCount++;
                    totalRam += s.PrivateRamMb;
                }

                switch (s.State)
                {
                    case RcRuntimeState.Connected:
                    case RcRuntimeState.RunningAttached:
                        liveCount++;
                        break;
                    case RcRuntimeState.RunningDesktopApp:
                        appCount++;
                        break;
                    case RcRuntimeState.Reconnecting:
                        retryingCount++;
                        break;
                    case RcRuntimeState.Starting:
                        startingCount++;
                        break;
                    case RcRuntimeState.AuthError:
                    case RcRuntimeState.Error:
                        errCount++;
                        break;
                }
            }

            int totalLive = RemoteControlService.TotalLiveCount(names);
            _lblHeaderSummary.Text = $"·  {totalLive} live · {headlessCount} headless ({totalRam:0} MB)";
            _lblRcMetrics.Text = $"{headlessCount} headless · {totalRam:0} MB  |  {liveCount} live · {appCount} app RC · {retryingCount} retrying · {startingCount} starting · {errCount} auth err";

            _btnRemoteControl.Text = totalLive > 0
                ? Localization.T("btn_rc_manager_count", totalLive)
                : Localization.T("btn_rc_manager");

            string? sel = GetSelectedProfileName();
            if (string.IsNullOrEmpty(sel))
            {
                _btnRcToggle.Enabled = false;
                _btnRcToggle.Text = Localization.T("btn_rc_start");
                _btnRcToggle.Variant = ButtonVariant.Secondary;
                _btnRcToggle.IconPainter = GlassIcons.Play;
                return;
            }

            var snap = RemoteControlService.GetSnapshot(sel, forceDesktopRefresh: false, allowProcessScan: false);
            if (snap.IsRunning)
            {
                _btnRcToggle.Enabled = true;
                _btnRcToggle.Text = Localization.T("btn_rc_stop");
                _btnRcToggle.Variant = ButtonVariant.DangerTint;
                _btnRcToggle.IconPainter = GlassIcons.Stop;
            }
            else if (snap.State == RcRuntimeState.RunningDesktopApp)
            {
                _btnRcToggle.Enabled = false;
                _btnRcToggle.Text = Localization.T("btn_rc_live_app");
                _btnRcToggle.Variant = ButtonVariant.Secondary;
                _btnRcToggle.IconPainter = null;
            }
            else
            {
                _btnRcToggle.Enabled = true;
                _btnRcToggle.Text = Localization.T("btn_rc_start");
                _btnRcToggle.Variant = ButtonVariant.Secondary;
                _btnRcToggle.IconPainter = GlassIcons.Play;
            }

            LayoutInspectorContent();
        }

        private async void OnRefreshRcOnlyClick(object? sender, EventArgs e)
        {
            if (_isRefreshingRc) return;
            _isRefreshingRc = true;
            _btnRefreshRc.Enabled = false;
            try
            {
                await Task.Run(() => RemoteControlService.RefreshDesktopAppCache(true));
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (IsDisposed) return;
                        ApplyFilterAndBindPlaylist();
                        UpdateSelectedProfileInspector();
                        UpdateRcSummariesAndButtons();
                    }));
                }
            }
            finally
            {
                _isRefreshingRc = false;
                if (!IsDisposed) _btnRefreshRc.Enabled = true;
            }
        }

        private void OnNewProfileClick(object? sender, EventArgs e)
        {
            _isModalOpen = true;
            try
            {
                using var dlg = new Form
                {
                    Name = "CreateProfileDialog",
                    AccessibleName = "Create Profile Dialog",
                    Text = Localization.T("dlg_new_profile_title"),
                    AutoScaleMode = AutoScaleMode.None,
                    Size = new Size(Dpi(400), Dpi(176)),
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    StartPosition = FormStartPosition.CenterParent,
                    MaximizeBox = false,
                    MinimizeBox = false,
                    BackColor = GlassTheme.Shell,
                    ForeColor = GlassTheme.TextHi,
                    Font = GlassTheme.CreateUiFont(9.5f),
                    Icon = Icon
                };
                GlassTheme.ApplyDarkTitleBar(dlg);

                var lblPrompt = new Label
                {
                    Text = Localization.T("dlg_new_profile_prompt"),
                    Location = new Point(Dpi(18), Dpi(16)),
                    AutoSize = true,
                    ForeColor = GlassTheme.TextMid,
                    Font = GlassTheme.CreateUiFont(9f)
                };

                var txtName = new GlassTextBox
                {
                    Name = "txtNewProfileName",
                    AccessibleName = "Profile name",
                    Location = new Point(Dpi(18), Dpi(42)),
                    Size = new Size(Dpi(348), Dpi(30))
                };

                var btnCancel = new GlassButton
                {
                    Name = "btnNewProfileCancel",
                    Text = Localization.T("btn_cancelar"),
                    Variant = ButtonVariant.Secondary,
                    Location = new Point(Dpi(190), Dpi(92)),
                    Size = new Size(Dpi(84), Dpi(30)),
                    DialogResult = DialogResult.Cancel
                };

                var btnCreate = new GlassButton
                {
                    Name = "btnNewProfileConfirm",
                    Text = Localization.T("btn_add"),
                    Variant = ButtonVariant.Luminous,
                    Location = new Point(Dpi(282), Dpi(92)),
                    Size = new Size(Dpi(84), Dpi(30))
                };

                btnCreate.Click += (_, _) =>
                {
                    string name = txtName.Text.Trim();
                    if (string.IsNullOrEmpty(name))
                    {
                        MessageBox.Show(dlg, Localization.T("aviso_nome"), Localization.T("t_aviso"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txtName.Focus();
                        return;
                    }
                    if (Path.GetInvalidFileNameChars().Any(name.Contains))
                    {
                        MessageBox.Show(dlg, "Profile name contains invalid characters.", Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                        txtName.Focus();
                        return;
                    }
                    string targetDir = Path.Combine(AntigravityCore.ProfilesDir, name);
                    if (Directory.Exists(targetDir))
                    {
                        MessageBox.Show(dlg, Localization.T("erro_existe"), Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                        txtName.Focus();
                        return;
                    }

                    try
                    {
                        AntigravityCore.CreateProfile(name);
                        dlg.Tag = name;
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(dlg, ex.Message, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };

                dlg.Controls.AddRange(new Control[] { lblPrompt, txtName, btnCancel, btnCreate });
                dlg.AcceptButton = btnCreate;
                dlg.CancelButton = btnCancel;
                dlg.Shown += (_, _) => txtName.Focus();

                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.Tag is string createdName)
                {
                    LoadProfiles(createdName);
                    MessageBox.Show(this, Localization.T("sucesso_criado", createdName), Localization.T("t_sucesso"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            finally
            {
                _lastAutoSyncUtc = DateTime.UtcNow;
                _isModalOpen = false;
            }
        }

        private void BeginInlineRename()
        {
            string? sel = GetSelectedProfileName();
            if (string.IsNullOrEmpty(sel)) return;

            _isRenamingProfile = true;
            _renamingOriginalName = sel;
            _txtRename.Text = sel;
            _lblHeroName.Visible = false;
            _btnRenameStart.Visible = false;
            _btnSetDefault.Visible = false;
            _heroStatusReadout.Visible = false;
            _pnlRenameBox.Visible = true;
            LayoutInspectorContent();
            _txtRename.Focus();
            _txtRename.SelectAll();
        }

        private void CancelInlineRename()
        {
            _isRenamingProfile = false;
            _renamingOriginalName = null;
            _pnlRenameBox.Visible = false;
            _lblHeroName.Visible = true;
            _btnSetDefault.Visible = true;
            _btnRenameStart.Visible = !string.IsNullOrEmpty(GetSelectedProfileName());
            UpdateSelectedProfileInspector();
        }

        private void CommitInlineRename()
        {
            if (!_isRenamingProfile) return;
            string? oldName = _renamingOriginalName ?? GetSelectedProfileName();
            string newName = _txtRename.Text.Trim();

            if (string.IsNullOrEmpty(oldName))
            {
                CancelInlineRename();
                return;
            }
            if (string.IsNullOrEmpty(newName))
            {
                MessageBox.Show(this, Localization.T("aviso_nome"), Localization.T("t_aviso"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtRename.Focus();
                return;
            }
            if (Path.GetInvalidFileNameChars().Any(newName.Contains))
            {
                MessageBox.Show(this, "Profile name contains invalid characters.", Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                _txtRename.Focus();
                return;
            }

            if (string.Equals(oldName, newName, StringComparison.Ordinal))
            {
                CancelInlineRename();
                return;
            }

            try
            {
                AntigravityCore.RenameProfile(oldName, newName);
                CancelInlineRename();
                LoadProfiles(newName);
                MessageBox.Show(this, Localization.T("sucesso_renomeado", oldName, newName), Localization.T("t_sucesso"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                _txtRename.Focus();
            }
        }

        private void OnCopyHostClick(object? sender, EventArgs e)
        {
            string? host = _btnCopyHost.Tag as string;
            if (!string.IsNullOrWhiteSpace(host))
            {
                try
                {
                    Clipboard.SetText(host);
                    _toolTip.Show($"Copied: {host}", _btnCopyHost, 0, _btnCopyHost.Height + 4, 1500);
                }
                catch { }
            }
        }

        private void OnChangeProfilesFolder(object? sender, LinkLabelLinkClickedEventArgs e)
        {
            _isModalOpen = true;
            try
            {
                using var dlg = new FolderBrowserDialog
                {
                    Description = "Select AgVerse Profiles Folder",
                    SelectedPath = AntigravityCore.ProfilesDir,
                    UseDescriptionForTitle = true
                };

                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                {
                    AntigravityCore.SetProfilesDir(dlg.SelectedPath);
                    _lblProfilesPath.Text = dlg.SelectedPath;
                    _toolTip.SetToolTip(_lblProfilesPath, dlg.SelectedPath);
                    AntigravityCore.SyncAllProfiles();
                    LoadProfiles();
                }
            }
            finally
            {
                _lastAutoSyncUtc = DateTime.UtcNow;
                _isModalOpen = false;
            }
        }

        private void OnLanguageChanged(object? sender, EventArgs e)
        {
            if (_isUpdatingLanguageCombo) return;
            if (_cbLanguage.SelectedItem != null &&
                Localization.LanguageOptions.TryGetValue(_cbLanguage.SelectedItem.ToString()!, out string? code))
            {
                Localization.SetLanguage(code, AntigravityCore.ConfigFile);
                UpdateLocalizedTexts();
                LoadProfiles();
            }
        }

        private void UpdateLocalizedTexts()
        {
            Text = Localization.T("title");
            _lblBrandSub.Text = Localization.T("app_subtitle");
            _btnSyncRefresh.Text = Localization.T("btn_sync_refresh");
            _btnSyncRefresh.Width = MeasureGlassButtonWidth(_btnSyncRefresh, Dpi(110));

            _lblSidebarTitle.Text = Localization.T("frame_perfis");
            _btnRefreshRc.Text = Localization.T("btn_refresh_rc");
            _btnRefreshRc.Width = MeasureGlassButtonWidth(_btnRefreshRc, Dpi(96));
            _toolTip.SetToolTip(_btnRefreshRc, Localization.T("tip_refresh_rc"));
            _txtFilter.PlaceholderText = Localization.T("ph_filter_profiles");
            _btnSortMode.Text = _sortMode == "alpha" ? Localization.T("sort_alpha") : Localization.T("sort_priority");
            _btnSortMode.Width = MeasureGlassButtonWidth(_btnSortMode, Dpi(64));
            _lblPriorityHint.Text = string.IsNullOrWhiteSpace(_filterText)
                ? Localization.T("lbl_priority_hint")
                : Localization.T("tip_reorder_filtered");
            _lnkChangeDir.Text = Localization.T("lnk_change_dir");

            _btnLaunch.Text = Localization.T("btn_launch_short");
            _btnManageProjects.Text = Localization.T("btn_proj");
            _btnRefreshToken.Text = Localization.T("btn_refresh_token");
            _btnShortcut.Text = Localization.T("btn_shortcut_short");
            _btnDelete.Text = Localization.T("btn_del");
            _btnRenameSave.Text = Localization.T("btn_save");
            _btnRenameCancel.Text = Localization.T("btn_cancelar");
            _lnkTokenRecover.Text = Localization.T("btn_refresh_token");
            _toolTip.SetToolTip(_btnCopyHost, Localization.T("tip_copy_host"));

            _lblSecRcTokens.Text = Localization.T("sec_rc_tokens");
            _lblGlobalScope.Text = Localization.T("lbl_global_scope");
            _lblKeepAwake.Text = Localization.T("lbl_keep_awake");
            _lblKeepAwakeSub.Text = Localization.T("lbl_keep_awake_sub");
            _lblTokenVault.Text = Localization.T("lbl_token_vault");
            _lblTokenVaultSub.Text = Localization.T("lbl_token_vault_sub");
            _btnExportToken.Text = Localization.T("btn_export_token") + " ▾";
            _btnImportToken.Text = Localization.T("btn_import_token");

            _lblSecIdeDefaults.Text = Localization.T("sec_ide_defaults");
            _lblIdeDefaultsScope.Text = Localization.T("lbl_ide_defaults_scope");
            _lblVerboseTitle.Text = Localization.T("lbl_verbose_title");
            _lblVerboseSub.Text = Localization.T("lbl_verbose_sub");
            _lblQuotaTitle.Text = Localization.T("lbl_quota_ind_title");
            _lblQuotaSub.Text = Localization.T("lbl_quota_ind_sub");
            _lblConvWidth.Text = Localization.T("lbl_conv_width");
            _lblDefaultPerms.Text = Localization.T("lbl_default_perms");
            _lblTurboWarn.Text = "● " + Localization.T("lbl_turbo_warn");
            _lblPermResetNote.Text = Localization.T("lbl_perm_reset_note");

            // Preserve selected indices without firing config writes
            PopulateConversationWidthItems(preserveSelection: true);
            PopulatePermissionPresetItems(preserveSelection: true);

            _lblInfoShared.Text = Localization.T("info_default_shared");
            if (_btnThemeToggle != null)
                _toolTip.SetToolTip(_btnThemeToggle, Localization.T(GlassTheme.IsDark ? "tip_theme_light" : "tip_theme_dark"));

            // Context menu & Tray menu items
            if (_ctxLaunch != null)
            {
                _ctxLaunch.Text = Localization.T("ctx_launch_app");
                _ctxRcMgr.Text = Localization.T("ctx_rc_mgr");
                _ctxRefreshToken.Text = Localization.T("btn_refresh_token");
                _ctxShortcut.Text = Localization.T("btn_shortcut_short");
                _ctxDelete.Text = Localization.T("btn_del");
            }
            if (_trayOpen != null)
            {
                _trayOpen.Text = Localization.T("tray_open");
                _trayStartAll.Text = Localization.T("tray_start_all");
                _trayStopAll.Text = Localization.T("tray_stop_all");
                _trayExitKeep.Text = Localization.T("tray_exit_keep");
                _trayExitStop.Text = Localization.T("tray_exit_stop");
            }

            UpdateSelectedProfileInspector();
            UpdateRcSummariesAndButtons();
            LayoutInspectorContent();
        }

        private void OnPermissionPresetChanged(object? sender, EventArgs e)
        {
            if (_isUpdatingPresetCombo) return;
            _lblTurboWarn.Visible = _cbPermissionPreset.SelectedIndex == 0;
            string preset = _cbPermissionPreset.SelectedIndex switch
            {
                1 => AntigravityCore.PresetAuto,
                2 => AntigravityCore.PresetRequestReview,
                _ => AntigravityCore.PresetTurbo
            };
            AntigravityCore.SetPermissionPresetConfig(preset, resetProjectOverrides: true);
        }

        private void OnVerboseModeChanged(object? sender, EventArgs e)
        {
            if (_isUpdatingSwitches) return;
            bool isVerbose = _swVerbose.Checked;
            AntigravityCore.SetVerboseModeConfig(isVerbose);
            AntigravityCore.SetVerboseModeForAllProfiles(isVerbose);
        }

        private ContextMenuStrip BuildProfileContextMenu()
        {
            var menu = new ContextMenuStrip
            {
                Renderer = new GlassMenuRenderer(),
                ShowImageMargin = false,
                Font = GlassTheme.CreateUiFont(9f)
            };

            _ctxLaunch = new ToolStripMenuItem(Localization.T("ctx_launch_app"));
            _ctxLaunch.Click += (s, e) => OnLaunchProfileClick(s, e);

            _ctxRcToggle = new ToolStripMenuItem(Localization.T("ctx_rc_start"));
            _ctxRcToggle.Click += OnToggleSelectedRcClick;

            _ctxRcMgr = new ToolStripMenuItem(Localization.T("ctx_rc_mgr"));
            _ctxRcMgr.Click += OnOpenRemoteControlClick;

            _ctxRefreshToken = new ToolStripMenuItem(Localization.T("btn_refresh_token"));
            _ctxRefreshToken.Click += OnRefreshTokenClick;

            _ctxShortcut = new ToolStripMenuItem(Localization.T("btn_shortcut_short"));
            _ctxShortcut.Click += OnCreateShortcutClick;

            _ctxDelete = new ToolStripMenuItem(Localization.T("btn_del"))
            {
                ForeColor = GlassTheme.DangerFg
            };
            _ctxDelete.Click += OnDeleteProfileClick;

            menu.Items.AddRange(new ToolStripItem[]
            {
                _ctxLaunch,
                _ctxRcToggle,
                new ToolStripSeparator(),
                _ctxRcMgr,
                new ToolStripSeparator(),
                _ctxRefreshToken,
                _ctxShortcut,
                _ctxDelete
            });

            menu.Opening += (_, _) =>
            {
                string? sel = GetSelectedProfileName();
                bool hasSel = !string.IsNullOrEmpty(sel);
                _ctxLaunch.Enabled = hasSel;
                _ctxRefreshToken.Enabled = hasSel;
                _ctxShortcut.Enabled = hasSel;
                _ctxDelete.Enabled = hasSel;

                if (!hasSel)
                {
                    _ctxRcToggle.Text = Localization.T("ctx_rc_start");
                    _ctxRcToggle.Enabled = false;
                    return;
                }

                var snap = RemoteControlService.GetSnapshot(sel!, forceDesktopRefresh: false, allowProcessScan: false);
                if (snap.IsRunning)
                {
                    _ctxRcToggle.Text = Localization.T("ctx_rc_stop");
                    _ctxRcToggle.Enabled = true;
                }
                else if (snap.State == RcRuntimeState.RunningDesktopApp)
                {
                    _ctxRcToggle.Text = Localization.T("ctx_rc_live_app");
                    _ctxRcToggle.Enabled = false;
                }
                else
                {
                    _ctxRcToggle.Text = Localization.T("ctx_rc_start");
                    _ctxRcToggle.Enabled = true;
                }
            };

            return menu;
        }

        private void InitializeTrayIcon()
        {
            _trayIcon = new NotifyIcon
            {
                Text = "AgVerse",
                Icon = Icon ?? SystemIcons.Application,
                Visible = false
            };

            var menu = new ContextMenuStrip
            {
                Renderer = new GlassMenuRenderer(),
                ShowImageMargin = false,
                Font = GlassTheme.CreateUiFont(9f)
            };

            _trayOpen = new ToolStripMenuItem(Localization.T("tray_open"));
            _trayOpen.Click += (_, _) => ShowFromTray();
            _trayStartAll = new ToolStripMenuItem(Localization.T("tray_start_all"));
            _trayStartAll.Click += (_, _) => Task.Run(RemoteControlService.StartAllEnabled);
            _trayStopAll = new ToolStripMenuItem(Localization.T("tray_stop_all"));
            _trayStopAll.Click += (_, _) => Task.Run(RemoteControlService.StopAll);
            _trayExitKeep = new ToolStripMenuItem(Localization.T("tray_exit_keep"));
            _trayExitKeep.Click += (_, _) => { _forceExit = true; _trayIcon.Visible = false; Close(); };
            _trayExitStop = new ToolStripMenuItem(Localization.T("tray_exit_stop"));
            _trayExitStop.Click += (_, _) => { RemoteControlService.StopAll(); _forceExit = true; _trayIcon.Visible = false; Close(); };

            menu.Items.AddRange(new ToolStripItem[]
            {
                _trayOpen,
                new ToolStripSeparator(),
                _trayStartAll,
                _trayStopAll,
                new ToolStripSeparator(),
                _trayExitKeep,
                _trayExitStop
            });

            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.DoubleClick += (_, _) => ShowFromTray();
        }

        private void ShowFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            _trayIcon.Visible = false;
            UpdateRcSummariesAndButtons();
            _playlist.Invalidate();
        }

        public void UpdatePowerKeepAwake()
        {
            if (IsDisposed || !IsHandleCreated) return;
            bool shouldStayAwake = AntigravityCore.GetRcKeepAwakeConfig() && RemoteControlService.ActiveCount > 0;
            if (shouldStayAwake == _keepAwakeActive) return;

            try
            {
                if (shouldStayAwake)
                {
                    SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED);
                    _keepAwakeActive = true;
                }
                else
                {
                    SetThreadExecutionState(ES_CONTINUOUS);
                    _keepAwakeActive = false;
                }
            }
            catch { }
        }

        private void ReleasePowerKeepAwake()
        {
            if (!_keepAwakeActive) return;
            try
            {
                SetThreadExecutionState(ES_CONTINUOUS);
                _keepAwakeActive = false;
            }
            catch { }
        }

        private void OnMainFormClosing(object? sender, FormClosingEventArgs e)
        {
            if (_forceExit || e.CloseReason != CloseReason.UserClosing)
            {
                ReleasePowerKeepAwake();
                RemoteControlService.StatusChanged -= OnRemoteControlStatusChanged;
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                return;
            }

            int active = RemoteControlService.ActiveCount;
            if (active <= 0)
            {
                ReleasePowerKeepAwake();
                RemoteControlService.StatusChanged -= OnRemoteControlStatusChanged;
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                return;
            }

            if (AntigravityCore.GetRcMinimizeToTrayConfig())
            {
                e.Cancel = true;
                Hide();
                _trayIcon.Text = $"AgVerse ({active} RC host{(active == 1 ? "" : "s")} live)";
                _trayIcon.Visible = true;
                _trayIcon.ShowBalloonTip(2500, "AgVerse", $"{active} headless Remote Control host{(active == 1 ? "" : "s")} still running in the tray.", ToolTipIcon.Info);
                return;
            }

            var ans = MessageBox.Show(
                this,
                $"{active} headless Remote Control host(s) are currently running.\n\nYes = Keep running in background\nNo = Stop all hosts and exit\nCancel = Stay open",
                "AgVerse — Remote Control Active",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (ans == DialogResult.Cancel)
            {
                e.Cancel = true;
                return;
            }
            if (ans == DialogResult.No)
            {
                RemoteControlService.StopAll();
            }

            ReleasePowerKeepAwake();
            RemoteControlService.StatusChanged -= OnRemoteControlStatusChanged;
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }

        private void OnRemoteControlStatusChanged()
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)(() =>
                {
                    if (IsDisposed) return;
                    ApplyFilterAndBindPlaylist();
                    UpdateSelectedProfileInspector();
                    UpdateRcSummariesAndButtons();
                    UpdatePowerKeepAwake();
                    if (_trayIcon.Visible)
                    {
                        int n = RemoteControlService.ActiveCount;
                        _trayIcon.Text = n > 0 ? $"AgVerse ({n} RC host{(n == 1 ? "" : "s")} live)" : "AgVerse";
                    }
                }));
            }
            catch { }
        }

        private void OnOpenRemoteControlClick(object? sender, EventArgs e)
        {
            _isModalOpen = true;
            try
            {
                using var dlg = new RemoteControlForm { Owner = this };
                dlg.ShowDialog(this);
                _isUpdatingSwitches = true;
                _swKeepAwake.Checked = AntigravityCore.GetRcKeepAwakeConfig();
                _isUpdatingSwitches = false;
                ApplyFilterAndBindPlaylist();
                UpdateSelectedProfileInspector();
                UpdateRcSummariesAndButtons();
                UpdatePowerKeepAwake();
            }
            finally
            {
                _lastAutoSyncUtc = DateTime.UtcNow;
                _isModalOpen = false;
            }
        }

        private async void OnToggleSelectedRcClick(object? sender, EventArgs e)
        {
            string? sel = GetSelectedProfileName();
            if (string.IsNullOrEmpty(sel))
            {
                MessageBox.Show(this, Localization.T("aviso_selecao"), Localization.T("t_aviso"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var snap = RemoteControlService.GetSnapshot(sel, forceDesktopRefresh: false, allowProcessScan: false);
            _btnRcToggle.Enabled = false;
            if (snap.IsRunning)
            {
                await Task.Run(() => RemoteControlService.StopProfile(sel));
            }
            else
            {
                var (ok, msg) = await Task.Run(() => RemoteControlService.StartProfile(sel));
                if (!ok)
                {
                    MessageBox.Show(this, msg, "Remote Control", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            ApplyFilterAndBindPlaylist();
            UpdateSelectedProfileInspector();
            UpdateRcSummariesAndButtons();
        }

        private void OnFormActivated()
        {
            if (_isModalOpen || _isRenamingProfile) return;

            if ((DateTime.UtcNow - _lastAutoSyncUtc).TotalSeconds >= 3)
            {
                _lastAutoSyncUtc = DateTime.UtcNow;
                var syncRes = AntigravityCore.SyncAllProfiles();
                var latest = AntigravityCore.GetOrderedProfiles(syncVault: false);

                if (syncRes.FilesCopied > 0 || syncRes.FilesRemoved > 0 || latest.Count != _allOrderedProfiles.Count)
                {
                    LoadProfiles();
                    return;
                }
            }

            UpdateSelectedProfileInspector();
        }

        private void OnSyncRefreshClick(object? sender, EventArgs e)
        {
            _isModalOpen = true;
            try
            {
                var syncRes = AntigravityCore.SyncAllProfiles();
                _lastAutoSyncUtc = DateTime.UtcNow;
                LoadProfiles();

                string summary = syncRes.FilesCopied > 0 || syncRes.FilesRemoved > 0
                    ? $"Synced projects across {syncRes.ProfilesTouched} profile(s):\n• Copied/Updated: {syncRes.FilesCopied}\n• Removed (excluded/archived): {syncRes.FilesRemoved}" +
                      (syncRes.SyncedProjectNames.Count > 0 ? $"\n\nProjects synced: {string.Join(", ", syncRes.SyncedProjectNames)}" : "")
                    : "All profiles and projects are already up-to-date and in sync!";

                MessageBox.Show(this, summary, "Sync & Refresh - AgVerse", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Sync failed: " + ex.Message, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isModalOpen = false;
            }
        }

        private void OnSetDefaultClick(object? sender, EventArgs e)
        {
            string? name = GetSelectedProfileName();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show(this, Localization.T("aviso_selecao"), Localization.T("t_aviso"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string profilePath = Path.Combine(AntigravityCore.ProfilesDir, name);
            bool success = VaultBridge.SetActiveProfile(name, profilePath);
            if (success)
            {
                LoadProfiles(name);
                MessageBox.Show(this, Localization.T("msg_default_set", name), Localization.T("t_sucesso"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(this, "Could not set as default profile. Ensure the profile has an account linked or token refreshed.", Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnLaunchProfileClick(object? sender, EventArgs e)
        {
            string? name = GetSelectedProfileName();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show(this, Localization.T("aviso_selecao"), Localization.T("t_aviso"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                AntigravityCore.LaunchProfile(name);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Failed to launch Antigravity: " + ex.Message, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnManageProjectsClick(object? sender, EventArgs e)
        {
            _isModalOpen = true;
            try
            {
                string? name = GetSelectedProfileName();
                using var form = new ProjectsManagerForm(name) { Owner = this };
                form.ShowDialog(this);
                _lastAutoSyncUtc = DateTime.UtcNow;
                LoadProfiles(name);
            }
            finally
            {
                _isModalOpen = false;
            }
        }

        private async void OnRefreshTokenClick(object? sender, EventArgs e)
        {
            string? name = GetSelectedProfileName();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show(this, Localization.T("aviso_selecao"), Localization.T("t_aviso"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string profilePath = Path.Combine(AntigravityCore.ProfilesDir, name);
            if (!Directory.Exists(profilePath))
            {
                MessageBox.Show(this, "Profile folder not found.", Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _btnRefreshToken.Enabled = false;
            string origText = _btnRefreshToken.Text;
            _btnRefreshToken.Text = "Refreshing token...";

            try
            {
                var (success, message) = await TokenService.RefreshTokenForProfileAsync(profilePath, name);
                if (success)
                {
                    UpdateSelectedProfileInspector();
                    MessageBox.Show(this, message, Localization.T("t_sucesso"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    var ask = MessageBox.Show(this,
                        $"{message}\n\nWould you like to sign in with Google in your browser to generate a fresh token?",
                        "Refresh Token - AgVerse",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (ask == DialogResult.Yes)
                    {
                        _btnRefreshToken.Text = "Waiting for sign-in...";
                        var (authSuccess, authMsg) = await TokenService.AuthenticateInBrowserAsync(profilePath, name);
                        UpdateSelectedProfileInspector();
                        if (authSuccess)
                        {
                            MessageBox.Show(this, authMsg, Localization.T("t_sucesso"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show(this, authMsg, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Error refreshing token: " + ex.Message, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _btnRefreshToken.Enabled = true;
                _btnRefreshToken.Text = origText;
                UpdateSelectedProfileInspector();
            }
        }

        private void OnCreateShortcutClick(object? sender, EventArgs e)
        {
            string? name = GetSelectedProfileName();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show(this, Localization.T("aviso_selecao"), Localization.T("t_aviso"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                AntigravityCore.CreateDesktopShortcut(name);
                MessageBox.Show(this, Localization.T("sucesso_atalho", name), Localization.T("t_sucesso"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Failed to create shortcut: " + ex.Message, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnDeleteProfileClick(object? sender, EventArgs e)
        {
            string? name = GetSelectedProfileName();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show(this, Localization.T("aviso_selecao"), Localization.T("t_aviso"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirm = MessageBox.Show(this, Localization.T("confirma_del", name), Localization.T("t_confirma"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm == DialogResult.Yes)
            {
                try
                {
                    string profilePath = Path.Combine(AntigravityCore.ProfilesDir, name);
                    string? email = null;
                    if (Directory.Exists(profilePath))
                    {
                        var (tEmail, hasToken, _, _) = TokenService.GetTokenSummary(profilePath);
                        if (hasToken) email = tEmail;
                    }

                    AntigravityCore.DeleteProfile(name);
                    VaultBridge.RemoveAccount(email, name);
                    _selectedProfileName = null;
                    LoadProfiles();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Failed to delete profile: " + ex.Message, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void OnExportTokenClick(object? sender, EventArgs e)
        {
            string? selectedName = GetSelectedProfileName();
            bool selectedHasToken = false;
            if (!string.IsNullOrEmpty(selectedName))
            {
                string profPath = Path.Combine(AntigravityCore.ProfilesDir, selectedName);
                var (_, hasTok, _, _) = TokenService.GetTokenSummary(profPath);
                selectedHasToken = hasTok;
            }

            int exportableCount = SessionTokenTransfer.CountExportableProfiles();
            bool hasDefaultIdeToken = SessionTokenTransfer.HasDefaultIdeToken();

            if (!selectedHasToken && exportableCount == 0 && !hasDefaultIdeToken)
            {
                MessageBox.Show(
                    this,
                    "No signed-in session tokens were found to export. Sign in or refresh a profile token first.",
                    Localization.T("t_aviso"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            var menu = new ContextMenuStrip
            {
                Renderer = new GlassMenuRenderer(),
                ShowImageMargin = false,
                Font = GlassTheme.CreateUiFont(9f)
            };

            if (!string.IsNullOrEmpty(selectedName))
            {
                var itemSelected = new ToolStripMenuItem($"Export Selected Profile ('{selectedName}')")
                {
                    Enabled = selectedHasToken
                };
                itemSelected.Click += (_, _) =>
                    RunTokenExportWithDialog(
                        $"AgVerse-Token-{selectedName}.json",
                        $"Export Session Token - {selectedName}",
                        path => SessionTokenTransfer.ExportSingleProfile(selectedName, path));
                menu.Items.Add(itemSelected);
            }

            var itemAll = new ToolStripMenuItem($"Export All Signed-in Profiles ({exportableCount})")
            {
                Enabled = exportableCount > 0 || hasDefaultIdeToken
            };
            itemAll.Click += (_, _) =>
                RunTokenExportWithDialog(
                    $"AgVerse-Tokens-All-{DateTime.Now:yyyyMMdd}.json",
                    "Export All Session Tokens - AgVerse",
                    SessionTokenTransfer.ExportAllProfiles);
            menu.Items.Add(itemAll);

            if (hasDefaultIdeToken)
            {
                menu.Items.Add(new ToolStripSeparator());
                var itemDefaultIde = new ToolStripMenuItem("Export Default IDE Token (~/.gemini)");
                itemDefaultIde.Click += (_, _) =>
                    RunTokenExportWithDialog(
                        "AgVerse-Token-Default-IDE.json",
                        "Export Default IDE Session Token - AgVerse",
                        SessionTokenTransfer.ExportDefaultIdeToken);
                menu.Items.Add(itemDefaultIde);
            }

            menu.Closed += (_, _) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(_btnExportToken, new Point(0, _btnExportToken.Height));
        }

        private void RunTokenExportWithDialog(
            string defaultFileName,
            string title,
            Func<string, (bool Success, string Message, int ExportedCount)> exporter)
        {
            _isModalOpen = true;
            try
            {
                using var dlg = new SaveFileDialog
                {
                    Title = title,
                    Filter = "AgVerse Token Files (*.json)|*.json|All Files (*.*)|*.*",
                    DefaultExt = "json",
                    FileName = defaultFileName,
                    OverwritePrompt = true
                };

                if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.FileName))
                {
                    return;
                }

                var (success, message, _) = exporter(dlg.FileName);
                if (success)
                {
                    MessageBox.Show(
                        this,
                        $"{message}\n\nSaved to:\n{dlg.FileName}\n\nNote: This file contains OAuth session credentials — keep it private.",
                        Localization.T("t_sucesso"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(this, message, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                _lastAutoSyncUtc = DateTime.UtcNow;
                _isModalOpen = false;
            }
        }

        private async void OnImportTokenClick(object? sender, EventArgs e)
        {
            string? selectedFile = null;
            _isModalOpen = true;
            try
            {
                using var dlg = new OpenFileDialog
                {
                    Title = "Import Session Token(s) - AgVerse",
                    Filter = "AgVerse Token Files (*.json)|*.json|All Files (*.*)|*.*",
                    CheckFileExists = true
                };

                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.FileName))
                {
                    selectedFile = dlg.FileName;
                }
            }
            finally
            {
                _lastAutoSyncUtc = DateTime.UtcNow;
                _isModalOpen = false;
            }

            if (string.IsNullOrEmpty(selectedFile)) return;

            _btnImportToken.Enabled = false;
            string origText = _btnImportToken.Text;
            _btnImportToken.Text = "Importing...";
            _isModalOpen = true;

            try
            {
                var result = await SessionTokenTransfer.ImportFromFileAsync(
                    selectedFile,
                    autoRefreshExpired: true,
                    activateDefaultIfNone: true);

                string? focusProfile = result.ActivatedDefaultProfile
                    ?? result.Outcomes.FirstOrDefault(o => o.Action != ImportedProfileAction.SkippedInvalid)?.ProfileName;
                LoadProfiles(focusProfile);

                MessageBox.Show(
                    this,
                    result.Message,
                    result.Success ? Localization.T("t_sucesso") : Localization.T("t_erro"),
                    MessageBoxButtons.OK,
                    result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Error);

                if (result.Success && !string.IsNullOrEmpty(result.SuggestedDefaultProfile))
                {
                    string targetName = result.SuggestedDefaultProfile;
                    var askDefault = MessageBox.Show(
                        this,
                        $"Would you like to set '{targetName}' as the Default (IDE Active) profile so default Antigravity also skips login?",
                        "Set Default Profile - AgVerse",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (askDefault == DialogResult.Yes)
                    {
                        string targetPath = Path.Combine(AntigravityCore.ProfilesDir, targetName);
                        if (VaultBridge.SetActiveProfile(targetName, targetPath))
                        {
                            LoadProfiles(targetName);
                            MessageBox.Show(this, Localization.T("msg_default_set", targetName), Localization.T("t_sucesso"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Error importing token(s): " + ex.Message, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _btnImportToken.Enabled = true;
                _btnImportToken.Text = origText;
                _lastAutoSyncUtc = DateTime.UtcNow;
                _isModalOpen = false;
            }
        }

        // --- Nested Custom Controls for Stitch Take Playlist & Status Readout ---

        internal sealed class PlaylistItemData
        {
            public required string Name { get; init; }
            public required int ProjectCount { get; init; }
            public required bool IsDefault { get; init; }
            public required int PriorityRank { get; init; }
            public required string ShortStatus { get; init; }
            public required Color StatusColor { get; init; }
        }

        internal sealed class ProfileMovedEventArgs : EventArgs
        {
            public string ProfileName { get; }
            public int Delta { get; }
            public ProfileMovedEventArgs(string profileName, int delta)
            {
                ProfileName = profileName;
                Delta = delta;
            }
        }

        internal sealed class ProfileReorderedEventArgs : EventArgs
        {
            public string ProfileName { get; }
            public int TargetIndex { get; }
            public ProfileReorderedEventArgs(string profileName, int targetIndex)
            {
                ProfileName = profileName;
                TargetIndex = targetIndex;
            }
        }

        private sealed class VerticalScrollPanel : Panel
        {
            private const int SB_HORZ = 0;

            [DllImport("user32.dll")]
            private static extern bool ShowScrollBar(IntPtr hWnd, int wBar, bool bShow);

            public event Action? BeforeLayout;

            public VerticalScrollPanel()
            {
                AutoScroll = true;
                GlassTheme.EnableDoubleBuffer(this);
                GlassTheme.ApplyDarkScrollbars(this);
            }

            protected override void OnLayout(LayoutEventArgs levent)
            {
                BeforeLayout?.Invoke();
                HorizontalScroll.Maximum = 0;
                HorizontalScroll.Visible = false;
                HorizontalScroll.Enabled = false;
                base.OnLayout(levent);
                HorizontalScroll.Maximum = 0;
                HorizontalScroll.Visible = false;
                HorizontalScroll.Enabled = false;
                if (IsHandleCreated)
                {
                    try { ShowScrollBar(Handle, SB_HORZ, false); } catch { }
                }
            }

            protected override void WndProc(ref Message m)
            {
                const int WM_HSCROLL = 0x0114;
                if (m.Msg == WM_HSCROLL) return;
                base.WndProc(ref m);
            }
        }

        private sealed class StatusBadgeControl : Control
        {
            private string _text = "";
            private Color _color = GlassTheme.Live;

            public StatusBadgeControl()
            {
                SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw,
                    true);
                BackColor = GlassTheme.Shell;
            }

            public void SetStatus(string text, Color color)
            {
                if (_text != text || _color != color)
                {
                    _text = text;
                    _color = color;
                    var f = GlassTheme.GetCachedUiFont(8.25f, FontWeight.Medium);
                    var sz = TextRenderer.MeasureText(_text, f, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    Width = Math.Max(GlassTheme.Dpi(this, 60), sz.Width + GlassTheme.Dpi(this, 18));
                    Invalidate();
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                using var bg = new SolidBrush(GlassTheme.Shell);
                e.Graphics.FillRectangle(bg, ClientRectangle);
                if (string.IsNullOrEmpty(_text)) return;

                var f = GlassTheme.GetCachedUiFont(8.25f, FontWeight.Medium);
                GlassTheme.DrawStatusDotAndText(
                    e.Graphics,
                    ClientRectangle,
                    _color,
                    _text,
                    f,
                    _color,
                    GlassTheme.Dpi(this, 6),
                    GlassTheme.Dpi(this, 6));
            }
        }

        internal sealed class ProfilePlaylistControl : Control
        {
            private List<PlaylistItemData> _items = new();
            private string? _selectedName;
            private bool _isPriorityMode = true;
            private bool _reorderAllowed = true;
            private int _hoveredIndex = -1;
            private int _hoveredArrow = 0; // -1 = up, 1 = down, 0 = none
            private int _dragIndex = -1;
            private int _dropIndex = -1;
            private Point _mouseDownPoint;
            private bool _mouseDownPendingDrag = false;
            private bool _lastBlockedHover = false;

            public event EventHandler<string?>? ProfileSelected;
            public event EventHandler<string>? ProfileActivated;
            public event EventHandler<ProfileMovedEventArgs>? ProfileMoved;
            public event EventHandler<ProfileReorderedEventArgs>? ProfileReordered;
            public event EventHandler<bool>? BlockedReorderHover;

            public ProfilePlaylistControl()
            {
                SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw |
                    ControlStyles.Selectable,
                    true);

                BackColor = GlassTheme.Sidebar;
                ForeColor = GlassTheme.TextHi;
                TabStop = true;
                AccessibleRole = AccessibleRole.List;
            }

            private int RowHeight => GlassTheme.Dpi(this, 38);
            private int RowGap => GlassTheme.Dpi(this, 2);
            private int StepHeight => RowHeight + RowGap;

            public void SetItems(List<PlaylistItemData> items, string? selectedName, bool isPriorityMode, bool reorderAllowed)
            {
                _items = items ?? new List<PlaylistItemData>();
                _selectedName = selectedName;
                _isPriorityMode = isPriorityMode;
                _reorderAllowed = reorderAllowed;
                UpdateLayoutHeight();
                Invalidate();
            }

            public void UpdateLayoutHeight()
            {
                int count = _items.Count;
                int needed = Math.Max(GlassTheme.Dpi(this, 48), count * StepHeight + GlassTheme.Dpi(this, 4));
                if (Height != needed)
                    Height = needed;
            }

            public void EnsureProfileVisible(string profileName)
            {
                int idx = _items.FindIndex(i => i.Name.Equals(profileName, StringComparison.OrdinalIgnoreCase));
                if (idx < 0 || Parent is not ScrollableControl sc) return;
                int yTop = idx * StepHeight;
                int yBottom = yTop + RowHeight;
                int viewTop = -sc.AutoScrollPosition.Y;
                int viewBottom = viewTop + sc.ClientSize.Height;

                if (yTop < viewTop)
                    sc.AutoScrollPosition = new Point(0, yTop);
                else if (yBottom > viewBottom)
                    sc.AutoScrollPosition = new Point(0, Math.Max(0, yBottom - sc.ClientSize.Height));
            }

            private int HitTestRow(Point pt)
            {
                if (pt.Y < 0) return -1;
                int idx = pt.Y / StepHeight;
                if (idx < 0 || idx >= _items.Count) return -1;
                int rowTop = idx * StepHeight;
                if (pt.Y > rowTop + RowHeight) return -1;
                return idx;
            }

            private Rectangle GetRowRect(int index) =>
                new Rectangle(GlassTheme.Dpi(this, 2), index * StepHeight, Math.Max(40, Width - GlassTheme.Dpi(this, 4)), RowHeight);

            private (Rectangle UpRect, Rectangle DownRect) GetArrowRects(Rectangle rowRect)
            {
                int statusW = GlassTheme.Dpi(this, 64);
                int countW = GlassTheme.Dpi(this, 22);
                int padRight = GlassTheme.Dpi(this, 8);
                int gap = GlassTheme.Dpi(this, 5);
                int arrowsW = GlassTheme.Dpi(this, 34);
                int arrowsRight = rowRect.Right - padRight - statusW - gap - countW - gap;
                int arrowsLeft = arrowsRight - arrowsW;
                int btnSize = GlassTheme.Dpi(this, 16);
                int y = rowRect.Top + (rowRect.Height - btnSize) / 2;
                return (
                    new Rectangle(arrowsLeft, y, btnSize, btnSize),
                    new Rectangle(arrowsLeft + btnSize + GlassTheme.Dpi(this, 2), y, btnSize, btnSize)
                );
            }

            protected override bool IsInputKey(Keys keyData)
            {
                Keys key = keyData & Keys.KeyCode;
                if (key is Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.Return)
                    return true;
                return base.IsInputKey(keyData);
            }

            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if (_items.Count == 0) return;

                int curIdx = string.IsNullOrEmpty(_selectedName)
                    ? -1
                    : _items.FindIndex(i => i.Name.Equals(_selectedName, StringComparison.OrdinalIgnoreCase));

                if (e.Alt && (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down))
                {
                    if (_isPriorityMode && _reorderAllowed && curIdx >= 0)
                    {
                        e.Handled = true;
                        e.SuppressKeyPress = true;
                        ProfileMoved?.Invoke(this, new ProfileMovedEventArgs(_items[curIdx].Name, e.KeyCode == Keys.Up ? -1 : 1));
                    }
                    return;
                }

                if (e.KeyCode == Keys.Up)
                {
                    e.Handled = true;
                    int next = curIdx <= 0 ? 0 : curIdx - 1;
                    SelectIndex(next);
                }
                else if (e.KeyCode == Keys.Down)
                {
                    e.Handled = true;
                    int next = curIdx < 0 ? 0 : Math.Min(_items.Count - 1, curIdx + 1);
                    SelectIndex(next);
                }
                else if (e.KeyCode == Keys.Home)
                {
                    e.Handled = true;
                    SelectIndex(0);
                }
                else if (e.KeyCode == Keys.End)
                {
                    e.Handled = true;
                    SelectIndex(_items.Count - 1);
                }
                else if (e.KeyCode == Keys.Return)
                {
                    if (curIdx >= 0)
                    {
                        e.Handled = true;
                        e.SuppressKeyPress = true;
                        ProfileActivated?.Invoke(this, _items[curIdx].Name);
                    }
                }
            }

            private void SelectIndex(int index)
            {
                if (index < 0 || index >= _items.Count) return;
                string name = _items[index].Name;
                if (!string.Equals(_selectedName, name, StringComparison.OrdinalIgnoreCase))
                {
                    _selectedName = name;
                    Invalidate();
                    ProfileSelected?.Invoke(this, _selectedName);
                }
                EnsureProfileVisible(name);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);

                if (_mouseDownPendingDrag && _reorderAllowed && _isPriorityMode && _dragIndex >= 0 && e.Button == MouseButtons.Left)
                {
                    int dx = Math.Abs(e.X - _mouseDownPoint.X);
                    int dy = Math.Abs(e.Y - _mouseDownPoint.Y);
                    if (dx > 4 || dy > 4)
                    {
                        int hover = HitTestRow(e.Location);
                        if (hover >= 0 && hover != _dropIndex)
                        {
                            _dropIndex = hover;
                            Invalidate();
                        }
                        Cursor = Cursors.SizeAll;
                        return;
                    }
                }

                int rowIdx = HitTestRow(e.Location);
                int arrowHit = 0;
                bool blockedHover = false;

                if (rowIdx >= 0 && _isPriorityMode)
                {
                    var rowRect = GetRowRect(rowIdx);
                    var (upRect, downRect) = GetArrowRects(rowRect);
                    if (upRect.Contains(e.Location)) arrowHit = -1;
                    else if (downRect.Contains(e.Location)) arrowHit = 1;

                    if (!_reorderAllowed && (arrowHit != 0 || e.X < rowRect.Left + GlassTheme.Dpi(this, 24)))
                    {
                        blockedHover = true;
                    }
                }

                if (blockedHover != _lastBlockedHover)
                {
                    _lastBlockedHover = blockedHover;
                    BlockedReorderHover?.Invoke(this, blockedHover);
                }

                if (rowIdx != _hoveredIndex || arrowHit != _hoveredArrow)
                {
                    _hoveredIndex = rowIdx;
                    _hoveredArrow = arrowHit;
                    Cursor = (rowIdx >= 0 && (_hoveredArrow != 0 || _reorderAllowed)) ? Cursors.Hand : (rowIdx >= 0 ? Cursors.Hand : Cursors.Default);
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (_hoveredIndex != -1 || _hoveredArrow != 0)
                {
                    _hoveredIndex = -1;
                    _hoveredArrow = 0;
                    Invalidate();
                }
                if (_lastBlockedHover)
                {
                    _lastBlockedHover = false;
                    BlockedReorderHover?.Invoke(this, false);
                }
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                Focus();

                int idx = HitTestRow(e.Location);
                if (idx < 0) return;

                if (e.Button == MouseButtons.Right)
                {
                    SelectIndex(idx);
                    return;
                }

                if (e.Button == MouseButtons.Left)
                {
                    if (_isPriorityMode && _reorderAllowed)
                    {
                        var rowRect = GetRowRect(idx);
                        var (upRect, downRect) = GetArrowRects(rowRect);
                        if (upRect.Contains(e.Location))
                        {
                            ProfileMoved?.Invoke(this, new ProfileMovedEventArgs(_items[idx].Name, -1));
                            return;
                        }
                        if (downRect.Contains(e.Location))
                        {
                            ProfileMoved?.Invoke(this, new ProfileMovedEventArgs(_items[idx].Name, 1));
                            return;
                        }
                    }

                    SelectIndex(idx);
                    if (_isPriorityMode && _reorderAllowed)
                    {
                        _mouseDownPoint = e.Location;
                        _mouseDownPendingDrag = true;
                        _dragIndex = idx;
                        _dropIndex = idx;
                    }
                }
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                if (_mouseDownPendingDrag)
                {
                    int dragIdx = _dragIndex;
                    int dropIdx = _dropIndex;
                    _mouseDownPendingDrag = false;
                    _dragIndex = -1;
                    _dropIndex = -1;
                    Cursor = Cursors.Default;
                    Invalidate();

                    if (_isPriorityMode && _reorderAllowed && dragIdx >= 0 && dragIdx < _items.Count && dropIdx >= 0 && dropIdx != dragIdx)
                    {
                        ProfileReordered?.Invoke(this, new ProfileReorderedEventArgs(_items[dragIdx].Name, dropIdx));
                    }
                }
            }

            protected override void OnMouseDoubleClick(MouseEventArgs e)
            {
                base.OnMouseDoubleClick(e);
                if (e.Button != MouseButtons.Left) return;
                int idx = HitTestRow(e.Location);
                if (idx < 0) return;
                var rowRect = GetRowRect(idx);
                var (upRect, downRect) = GetArrowRects(rowRect);
                if (_isPriorityMode && _reorderAllowed && (upRect.Contains(e.Location) || downRect.Contains(e.Location)))
                    return;

                SelectIndex(idx);
                ProfileActivated?.Invoke(this, _items[idx].Name);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                using (var bg = new SolidBrush(GlassTheme.Sidebar))
                    g.FillRectangle(bg, ClientRectangle);

                if (_items.Count == 0)
                {
                    var emptyFont = GlassTheme.GetCachedUiFont(9.0f, FontWeight.Regular);
                    TextRenderer.DrawText(
                        g,
                        Localization.T("lbl_no_profile_selected"),
                        emptyFont,
                        new Rectangle(0, GlassTheme.Dpi(this, 14), Width, GlassTheme.Dpi(this, 24)),
                        GlassTheme.TextLo,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                    return;
                }

                var nameRegFont = GlassTheme.GetCachedUiFont(9.25f, FontWeight.Regular);
                var nameBoldFont = GlassTheme.GetCachedUiFont(9.25f, FontWeight.SemiBold);
                var monoSmallFont = GlassTheme.GetCachedMonoFont(8.0f, FontWeight.Regular);
                var statusFont = GlassTheme.GetCachedUiFont(8.0f, FontWeight.Medium);

                int radius = GlassTheme.Dpi(this, 7);
                int padLeft = GlassTheme.Dpi(this, 8);
                int padRight = GlassTheme.Dpi(this, 8);
                int gripSize = GlassTheme.Dpi(this, 12);
                int rankW = GlassTheme.Dpi(this, 14);
                int starSize = GlassTheme.Dpi(this, 11);
                int statusW = GlassTheme.Dpi(this, 64);
                int countW = GlassTheme.Dpi(this, 22);
                int gap = GlassTheme.Dpi(this, 5);

                for (int i = 0; i < _items.Count; i++)
                {
                    var item = _items[i];
                    var rowRect = GetRowRect(i);
                    bool isSelected = !string.IsNullOrEmpty(_selectedName) &&
                                      item.Name.Equals(_selectedName, StringComparison.OrdinalIgnoreCase);
                    bool isHovered = i == _hoveredIndex;
                    bool isDropTarget = _mouseDownPendingDrag && _dropIndex == i && _dragIndex != i;

                    var fillRect = new RectangleF(rowRect.X + 0.5f, rowRect.Y + 0.5f, rowRect.Width - 1f, rowRect.Height - 1f);
                    using (var path = GlassTheme.CreateRoundedRectPath(fillRect, radius))
                    {
                        if (isSelected)
                        {
                            using var b = new SolidBrush(GlassTheme.SelectedRow);
                            using var p = new Pen(Focused ? GlassTheme.FocusRing : GlassTheme.SelectedRowBorder, 1f);
                            g.FillPath(b, path);
                            g.DrawPath(p, path);
                        }
                        else if (isHovered)
                        {
                            using var b = new SolidBrush(GlassTheme.RowHover);
                            g.FillPath(b, path);
                        }

                        if (isDropTarget)
                        {
                            using var dropPen = new Pen(GlassTheme.FocusRing, 1.2f) { DashStyle = DashStyle.Dash };
                            g.DrawPath(dropPen, path);
                        }
                    }

                    // Right cluster (fixed widths so project count & status NEVER shift horizontally)
                    int rightCursor = rowRect.Right - padRight;

                    var statusRect = new Rectangle(rightCursor - statusW, rowRect.Top, statusW, rowRect.Height);
                    if (!string.IsNullOrEmpty(item.ShortStatus))
                    {
                        GlassTheme.DrawStatusDotAndText(
                            g,
                            statusRect,
                            item.StatusColor,
                            item.ShortStatus,
                            statusFont,
                            item.StatusColor,
                            GlassTheme.Dpi(this, 6),
                            GlassTheme.Dpi(this, 5),
                            rightAlign: false);
                    }
                    rightCursor -= statusW + gap;

                    var countRect = new Rectangle(rightCursor - countW, rowRect.Top, countW, rowRect.Height);
                    TextRenderer.DrawText(
                        g,
                        item.ProjectCount.ToString(),
                        monoSmallFont,
                        countRect,
                        GlassTheme.TextLo,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    rightCursor -= countW + gap;

                    // Fixed 34px slot for hover/focus up/down arrows (Priority mode only)
                    var (upRect, downRect) = GetArrowRects(rowRect);
                    bool showArrows = _isPriorityMode && _reorderAllowed && (isHovered || (Focused && isSelected));
                    if (showArrows)
                    {
                        if (isHovered && _hoveredArrow == -1)
                        {
                            using var hb = new SolidBrush(GlassTheme.ControlHover);
                            using var hp = GlassTheme.CreateRoundedRectPath(upRect, GlassTheme.Dpi(this, 4));
                            g.FillPath(hb, hp);
                        }
                        if (isHovered && _hoveredArrow == 1)
                        {
                            using var hb = new SolidBrush(GlassTheme.ControlHover);
                            using var hp = GlassTheme.CreateRoundedRectPath(downRect, GlassTheme.Dpi(this, 4));
                            g.FillPath(hb, hp);
                        }

                        Color upColor = (i == 0) ? GlassTheme.DisabledFg : ((isHovered && _hoveredArrow == -1) ? GlassTheme.TextHi : GlassTheme.TextMid);
                        Color dnColor = (i == _items.Count - 1) ? GlassTheme.DisabledFg : ((isHovered && _hoveredArrow == 1) ? GlassTheme.TextHi : GlassTheme.TextMid);
                        int padA = GlassTheme.Dpi(this, 2);
                        GlassIcons.ChevronUp(g, Rectangle.Inflate(upRect, -padA, -padA), upColor);
                        GlassIcons.ChevronDown(g, Rectangle.Inflate(downRect, -padA, -padA), dnColor);
                    }

                    int leftLimit = _isPriorityMode ? (upRect.Left - gap) : rightCursor;

                    // Left cluster: grip, rank, name, default star
                    int x = rowRect.Left + padLeft;
                    if (_isPriorityMode)
                    {
                        Color gripColor = !_reorderAllowed
                            ? Color.FromArgb(45, GlassTheme.TextHi)
                            : (isHovered ? Color.FromArgb(180, GlassTheme.TextHi) : Color.FromArgb(80, GlassTheme.TextHi));
                        GlassIcons.DragGrip(g, new Rectangle(x, rowRect.Top + (rowRect.Height - gripSize) / 2, gripSize, gripSize), gripColor);
                        x += gripSize + GlassTheme.Dpi(this, 4);

                        string rankStr = item.PriorityRank is >= 1 and <= 9 ? item.PriorityRank.ToString() : "·";
                        var rankRect = new Rectangle(x, rowRect.Top, rankW, rowRect.Height);
                        TextRenderer.DrawText(
                            g,
                            rankStr,
                            monoSmallFont,
                            rankRect,
                            GlassTheme.TextLo,
                            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                        x += rankW + GlassTheme.Dpi(this, 6);
                    }

                    Font nameFont = item.IsDefault ? nameBoldFont : nameRegFont;
                    Color nameColor = item.IsDefault ? GlassTheme.DefaultGreen : GlassTheme.TextHi;
                    int starReserve = item.IsDefault ? starSize + GlassTheme.Dpi(this, 5) : 0;
                    int availNameW = Math.Max(20, leftLimit - x - starReserve);

                    Size measuredName = TextRenderer.MeasureText(
                        g,
                        item.Name,
                        nameFont,
                        new Size(availNameW, rowRect.Height),
                        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

                    var nameRect = new Rectangle(x, rowRect.Top, availNameW, rowRect.Height);
                    TextRenderer.DrawText(
                        g,
                        item.Name,
                        nameFont,
                        nameRect,
                        nameColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

                    if (item.IsDefault)
                    {
                        int sx = Math.Min(leftLimit - starSize, x + Math.Min(availNameW, measuredName.Width) + GlassTheme.Dpi(this, 5));
                        int sy = rowRect.Top + (rowRect.Height - starSize) / 2;
                        GlassIcons.Star(g, new Rectangle(sx, sy, starSize, starSize), GlassTheme.Warn, filled: true);
                    }
                }
            }
        }
    }
}
