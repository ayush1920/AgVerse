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
    public class MainForm : GlassForm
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
        private GlassButton _btnSyncRefresh = null!;
        private GlassButton _btnThemeToggle = null!;
        private GlassButton _btnGitHub = null!;
        private GlassWindowControls _windowControls = null!;

        // Workspace & Responsive Containers
        private Panel _workspacePanel = null!;
        private Panel _sidebarPanel = null!;
        private Panel _sidebarSplitter = null!;
        private bool _isDraggingSplitter = false;
        private bool _isHoveringSplitter = false;
        private int _splitterDragStartScreenX = 0;
        private int _splitterDragStartWidth = 0;
        private int _savedSidebarWidthLogical = 280;
        private VerticalScrollPanel _inspectorScrollPanel = null!;
        private Panel _inspectorContent = null!;
        private bool _isTwoPaneLayout = true;

        // Sidebar Controls
        private Label _lblSidebarTitle = null!;
        private Label _lblProfileCount = null!;
        private GlassButton _btnRefreshRc = null!;
        private GlassButton _btnNewProfile = null!;
        private GlassTextBox _txtFilter = null!;
        private Panel _playlistScrollHost = null!;
        private ProfilePlaylistControl _playlist = null!;
        private Panel _sbFooterFolderIcon = null!;
        private Label _lblProfilesPath = null!;
        private GlassButton _btnChangeDir = null!;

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
        private GlassButton _btnSetDefault = null!;

        private Label _lblMetaEmail = null!;
        private Panel _statusHostRow = null!;
        private FlowLayoutPanel _statusLeftFlow = null!;
        private Panel _tokenDot = null!;
        private Color _tokenDotColor = Color.Transparent;
        private Label _lblMetaToken = null!;
        private LinkLabel _lnkTokenRecover = null!;
        private Label _lblMetaRcStatus = null!;
        private FlowLayoutPanel _hostRightFlow = null!;
        private Label _lblMetaHost = null!;
        private GlassButton _btnCopyHost = null!;

        private Panel _primaryCtaRow = null!;
        private FlowLayoutPanel _primaryCtaLeft = null!;
        private GlassButton _btnLaunch = null!;
        private GlassButton _btnRcToggle = null!;
        private GlassButton _btnManageProjects = null!;
        private GlassButton _btnMoreActions = null!;

        private Panel _secondaryCtaRow = null!;
        private GlassButton _btnRefreshToken = null!;
        private GlassButton _btnShortcut = null!;
        private GlassButton _btnDelete = null!;

        // Inspector Zone 2: Remote Control
        private Panel _zoneGlobalRc = null!;
        private Label _lblSecRcTokens = null!;
        private Label _lblGlobalScope = null!;
        private Panel _rcMetricRow = null!;
        private Panel _rcMetricCols = null!;
        private Label _lblMetricLiveCap = null!;
        private Label _lblMetricLiveVal = null!;
        private Label _lblMetricHeadlessCap = null!;
        private Label _lblMetricHeadlessVal = null!;
        private Label _lblMetricMemCap = null!;
        private Label _lblMetricMemVal = null!;
        private GlassButton _btnRemoteControl = null!;
        private Label _lblRcBreakdown = null!;
        private Panel _awakeRow = null!;
        private GlassToggleSwitch _swKeepAwake = null!;
        private Label _lblKeepAwake = null!;
        private Panel _pnlTokensRow = null!;
        private Label _lblTokenVault = null!;
        private FlowLayoutPanel _tokenBtnGroup = null!;
        private GlassButton _btnExportToken = null!;
        private GlassButton _btnImportToken = null!;

        // Inspector Zone 3: Global IDE Defaults
        private Panel _zoneIdeDefaults = null!;
        private Label _lblSecIdeDefaults = null!;
        private Label _lblIdeDefaultsScope = null!;
        private TableLayoutPanel _defaultsGrid = null!;
        private Panel _verboseCell = null!;
        private Label _lblVerboseTitle = null!;
        private GlassToggleSwitch _swVerbose = null!;
        private Panel _quotaCell = null!;
        private Label _lblQuotaTitle = null!;
        private GlassToggleSwitch _swContextIndicator = null!;
        private Label _lblConvWidth = null!;
        private GlassComboBox _cbConvWidth = null!;
        private Label _lblDefaultPerms = null!;
        private GlassComboBox _cbPermissionPreset = null!;
        private Label _lblPermResetNote = null!;
        private Label _lblGroupBy = null!;
        private GlassComboBox _cbGroupBy = null!;
        private Label _lblSortBy = null!;
        private GlassComboBox _cbSortBy = null!;
        private Panel _runAsAdminRow = null!;
        private Label _lblRunAsAdmin = null!;
        private GlassToggleSwitch _swRunAsAdmin = null!;

        // Footer
        private Panel _footerPanel = null!;
        private Panel _footerInfoIcon = null!;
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
        private bool _isUpdatingGroupByCombo = false;
        private bool _isUpdatingSortByCombo = false;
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

            RemoteControlService.Initialize();
            GlassTheme.SetMode(AntigravityCore.GetThemeMode() == "light" ? ThemeMode.Light : ThemeMode.Dark);
            _sortMode = AntigravityCore.GetProfileSortMode();
            _savedSidebarWidthLogical = AntigravityCore.GetSidebarWidth();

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

            // 1. Global Header Bar (44px, app icon + brand only + quiet actions + custom window controls)
            _headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(44),
                BackColor = GlassTheme.Shell,
                Padding = new Padding(Dpi(14), 0, 0, 0)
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
                BackColor = GlassTheme.Shell,
                Margin = new Padding(0, Dpi(2), Dpi(8), 0)
            };
            _brandMark.Paint += (_, e) =>
            {
                e.Graphics.Clear(GlassTheme.Shell);
                GlassTheme.DrawAppIcon(e.Graphics, _brandMark.ClientRectangle, Icon);
            };

            _lblBrandName = new Label
            {
                Text = "AgVerse",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Title,
                ForeColor = GlassTheme.TextHi,
                Margin = Padding.Empty
            };
            hdrLeft.Controls.AddRange(new Control[] { _brandMark, _lblBrandName });

            var hdrRight = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, Dpi(8), Dpi(8), 0)
            };

            _btnSyncRefresh = new GlassButton
            {
                Name = "btnSyncProjects",
                AccessibleName = "Sync Projects",
                Text = Localization.T("btn_sync_refresh"),
                Variant = ButtonVariant.Ghost,
                Height = Dpi(28),
                Width = Dpi(120),
                Font = GlassTheme.TypeScale.Button,
                IconPainter = GlassIcons.SyncArrows,
                Margin = new Padding(0, 0, Dpi(4), 0)
            };
            _btnSyncRefresh.Width = MeasureGlassButtonWidth(_btnSyncRefresh, Dpi(106));
            _btnSyncRefresh.Click += OnSyncRefreshClick;
            _toolTip.SetToolTip(_btnSyncRefresh, "Sync shared projects across all profiles and refresh quota vault");

            _btnThemeToggle = new GlassButton
            {
                Name = "btnThemeToggle",
                AccessibleName = "Toggle Light and Dark Theme",
                Text = "",
                Variant = ButtonVariant.Ghost,
                Height = Dpi(28),
                Width = Dpi(28),
                Margin = new Padding(0, 0, Dpi(2), 0),
                IconPainter = GlassTheme.IsDark ? GlassIcons.Sun : GlassIcons.Moon
            };
            _btnThemeToggle.Click += OnToggleThemeClick;
            _toolTip.SetToolTip(_btnThemeToggle, Localization.T(GlassTheme.IsDark ? "tip_theme_light" : "tip_theme_dark"));

            _btnGitHub = new GlassButton
            {
                Name = "btnGitHub",
                AccessibleName = "GitHub Repository",
                Text = "",
                Variant = ButtonVariant.Ghost,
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

            var winCtrlDivider = new Panel
            {
                Dock = DockStyle.Right,
                Width = Dpi(9),
                BackColor = GlassTheme.Shell
            };
            winCtrlDivider.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                int yPad = Dpi(12);
                e.Graphics.DrawLine(pen, Dpi(4), yPad, Dpi(4), winCtrlDivider.Height - yPad);
                e.Graphics.DrawLine(pen, 0, winCtrlDivider.Height - 1, winCtrlDivider.Width, winCtrlDivider.Height - 1);
            };

            _windowControls = new GlassWindowControls(this)
            {
                Name = "windowControlsMain",
                Dock = DockStyle.Right,
                ShowMaximizeButton = true
            };

            _headerPanel.Controls.Add(hdrLeft);
            _headerPanel.Controls.Add(hdrRight);
            _headerPanel.Controls.Add(winCtrlDivider);
            _headerPanel.Controls.Add(_windowControls);

            foreach (Control dragTarget in new Control[] { _headerPanel, hdrLeft, _brandMark, _lblBrandName, winCtrlDivider })
            {
                GlassTheme.AttachHeaderDrag(dragTarget, this);
            }

            // 2. Footer Bar (42px clean strip)
            _footerPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = Dpi(42),
                BackColor = GlassTheme.FooterBg,
                Padding = new Padding(Dpi(14), 0, Dpi(14), 0)
            };
            _footerPanel.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, 0, _footerPanel.Width, 0);
            };

            var footerLeft = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };
            _footerInfoIcon = new Panel
            {
                Dock = DockStyle.Left,
                Width = Dpi(20),
                BackColor = Color.Transparent
            };
            _footerInfoIcon.Paint += (_, e) =>
            {
                int sz = Dpi(13);
                GlassIcons.Info(e.Graphics, new Rectangle(0, (_footerInfoIcon.Height - sz) / 2, sz, sz), GlassTheme.TextLo);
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
            _toolTip.SetToolTip(_lblInfoShared, "All projects are shared by default. Exclusions can be configured per profile.");
            _toolTip.SetToolTip(_footerInfoIcon, "All projects are shared by default. Exclusions can be configured per profile.");
            footerLeft.Controls.Add(_lblInfoShared);
            footerLeft.Controls.Add(_footerInfoIcon);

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
                Text = "v2.3.5",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.MonoSmall,
                ForeColor = GlassTheme.TextMid,
                Margin = new Padding(0, Dpi(5), 0, 0)
            };

            footerRight.Controls.Add(_cbLanguage);
            footerRight.Controls.Add(_lblVersion);
            _footerPanel.Controls.Add(footerLeft);
            _footerPanel.Controls.Add(footerRight);

            // 3. Center Workspace (Sidebar + Scrollable Inspector)
            _workspacePanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = GlassTheme.Shell
            };

            BuildSidebar();
            BuildInspector();

            _sidebarSplitter = new Panel
            {
                Name = "sidebarSplitter",
                AccessibleName = "Resize Profiles Sidebar",
                Dock = DockStyle.Left,
                Width = Dpi(5),
                BackColor = GlassTheme.Sidebar,
                Cursor = Cursors.VSplit
            };
            _sidebarSplitter.Paint += (_, e) =>
            {
                Color lineColor = _isDraggingSplitter
                    ? GlassTheme.FocusRing
                    : (_isHoveringSplitter ? GlassTheme.BorderHover : GlassTheme.Hairline);
                using var pen = new Pen(lineColor, _isDraggingSplitter ? 2f : 1f);
                int lx = _sidebarSplitter.Width - 1;
                e.Graphics.DrawLine(pen, lx, 0, lx, _sidebarSplitter.Height);
            };
            _sidebarSplitter.MouseEnter += (_, _) => { _isHoveringSplitter = true; _sidebarSplitter.Invalidate(); };
            _sidebarSplitter.MouseLeave += (_, _) => { if (!_isDraggingSplitter) { _isHoveringSplitter = false; _sidebarSplitter.Invalidate(); } };
            _sidebarSplitter.MouseDown += (_, e) =>
            {
                if (e.Button != MouseButtons.Left || !_isTwoPaneLayout) return;
                _isDraggingSplitter = true;
                _splitterDragStartScreenX = Cursor.Position.X;
                _splitterDragStartWidth = _sidebarPanel.Width;
                _sidebarSplitter.Capture = true;
                _sidebarSplitter.Invalidate();
            };
            _sidebarSplitter.MouseMove += (_, _) =>
            {
                if (!_isDraggingSplitter || !_isTwoPaneLayout) return;
                int delta = Cursor.Position.X - _splitterDragStartScreenX;
                int minW = Dpi(240);
                int maxW = Math.Min(Dpi(520), Math.Max(minW, _workspacePanel.ClientSize.Width - Dpi(360)));
                int newW = Math.Clamp(_splitterDragStartWidth + delta, minW, maxW);
                if (_sidebarPanel.Width != newW)
                {
                    _sidebarPanel.Width = newW;
                    LayoutInspectorContent();
                }
            };
            _sidebarSplitter.MouseUp += (_, e) =>
            {
                if (!_isDraggingSplitter) return;
                _isDraggingSplitter = false;
                _sidebarSplitter.Capture = false;
                _isHoveringSplitter = _sidebarSplitter.ClientRectangle.Contains(_sidebarSplitter.PointToClient(Cursor.Position));
                _sidebarSplitter.Invalidate();
                float scale = Math.Max(1.0f, DeviceDpi / 96.0f);
                _savedSidebarWidthLogical = Math.Clamp((int)Math.Round(_sidebarPanel.Width / scale), 240, 520);
                AntigravityCore.SetSidebarWidth(_savedSidebarWidthLogical);
            };

            _workspacePanel.Controls.Add(_inspectorScrollPanel);
            _workspacePanel.Controls.Add(_sidebarSplitter);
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
                Width = Dpi(_savedSidebarWidthLogical),
                BackColor = GlassTheme.Sidebar
            };
            _sidebarPanel.Paint += (_, e) =>
            {
                if (!_isTwoPaneLayout)
                {
                    using var pen = new Pen(GlassTheme.Hairline, 1f);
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
                Text = "",
                Variant = ButtonVariant.Ghost,
                Height = Dpi(26),
                Width = Dpi(26),
                IconPainter = GlassIcons.Signal,
                Margin = new Padding(0, 0, Dpi(2), 0)
            };
            _btnRefreshRc.Click += OnRefreshRcOnlyClick;
            _toolTip.SetToolTip(_btnRefreshRc, Localization.T("tip_refresh_rc"));

            _btnNewProfile = new GlassButton
            {
                Name = "btnNewProfile",
                AccessibleName = "Create New Profile",
                Text = "",
                Variant = ButtonVariant.Ghost,
                Height = Dpi(26),
                Width = Dpi(26),
                IconPainter = GlassIcons.Plus,
                Margin = Padding.Empty
            };
            _btnNewProfile.Click += OnNewProfileClick;
            _toolTip.SetToolTip(_btnNewProfile, Localization.T("dlg_new_profile_title"));

            sbTools.Controls.Add(_btnRefreshRc);
            sbTools.Controls.Add(_btnNewProfile);
            sbHead.Controls.Add(sbTools);
            sbHead.Controls.Add(sbTitlePanel);

            // Full-width search row (no Priority button; numbered rows communicate order)
            var sbSearchRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(38),
                Padding = new Padding(Dpi(12), Dpi(2), Dpi(12), Dpi(6)),
                BackColor = Color.Transparent
            };

            _txtFilter = new GlassTextBox
            {
                Name = "txtFilterProfiles",
                AccessibleName = "Filter Profiles",
                Dock = DockStyle.Fill,
                Height = Dpi(30),
                PlaceholderText = Localization.T("ph_filter_profiles"),
                LeadingIcon = GlassIcons.SearchGlass,
                Margin = Padding.Empty
            };
            _txtFilter.TextChanged += (_, _) =>
            {
                _filterText = _txtFilter.Text.Trim();
                ApplyFilterAndBindPlaylist();
            };

            sbSearchRow.Controls.Add(_txtFilter);

            // Sidebar Footer (folder icon + compact path + gear settings icon)
            var sbFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = Dpi(38),
                Padding = new Padding(Dpi(12), 0, Dpi(8), 0),
                BackColor = Color.Transparent
            };
            sbFooter.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, 0, sbFooter.Width, 0);
            };

            _sbFooterFolderIcon = new Panel
            {
                Dock = DockStyle.Left,
                Width = Dpi(20),
                BackColor = Color.Transparent
            };
            _sbFooterFolderIcon.Paint += (_, e) =>
            {
                int sz = Dpi(14);
                GlassIcons.Folder(e.Graphics, new Rectangle(0, (_sbFooterFolderIcon.Height - sz) / 2, sz, sz), GlassTheme.TextLo);
            };

            _btnChangeDir = new GlassButton
            {
                Name = "btnChangeDir",
                AccessibleName = "Change Profiles Directory",
                Text = "",
                Variant = ButtonVariant.Ghost,
                Dock = DockStyle.Right,
                Width = Dpi(28),
                Height = Dpi(28),
                IconPainter = GlassIcons.Settings,
                Margin = Padding.Empty
            };
            _btnChangeDir.Click += (_, _) => OnChangeProfilesFolder();
            _toolTip.SetToolTip(_btnChangeDir, Localization.T("tip_change_dir"));

            _lblProfilesPath = new Label
            {
                Name = "lblProfilesPath",
                Text = FormatShortProfilesPath(AntigravityCore.ProfilesDir),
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
            sbFooter.Controls.Add(_sbFooterFolderIcon);
            sbFooter.Controls.Add(_btnChangeDir);

            // Scrollable Playlist Container
            _playlistScrollHost = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = GlassTheme.Sidebar,
                Padding = new Padding(Dpi(8), Dpi(2), Dpi(8), Dpi(4))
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
            string? lastRowTip = null;
            _playlist.RowTooltipChanged += (_, tip) =>
            {
                if (!string.Equals(lastRowTip, tip, StringComparison.Ordinal))
                {
                    lastRowTip = tip;
                    _toolTip.SetToolTip(_playlist, tip ?? "");
                }
            };

            _playlistScrollHost.Controls.Add(_playlist);
            _playlistScrollHost.Resize += (_, _) => _playlist.UpdateLayoutHeight();

            _sidebarPanel.Controls.Add(_playlistScrollHost);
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
                Padding = new Padding(0, 0, 0, Dpi(4))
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
                AccessibleName = "Default IDE Active",
                Text = CleanSetDefaultText(Localization.T("btn_set_default")),
                Variant = ButtonVariant.Ghost,
                Dock = DockStyle.None,
                Width = Dpi(160),
                Height = Dpi(28),
                Font = GlassTheme.TypeScale.CaptionMedium,
                IconPainter = (g, r, _) => GlassIcons.Star(g, r, GlassTheme.Warn, filled: false),
                Margin = Padding.Empty
            };
            _btnSetDefault.Width = MeasureGlassButtonWidth(_btnSetDefault, Dpi(120));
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
                Size = new Size(Dpi(180), Dpi(36)),
                Font = GlassTheme.TypeScale.Hero,
                ForeColor = GlassTheme.TextHi,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };

            _pnlRenameBox = new Panel
            {
                Size = new Size(Dpi(324), Dpi(30)),
                Visible = false,
                BackColor = Color.Transparent,
                Margin = new Padding(0, Dpi(3), 0, 0)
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
                Font = GlassTheme.TypeScale.ButtonCta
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
                Font = GlassTheme.TypeScale.Button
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
                Size = new Size(Dpi(26), Dpi(26)),
                IconPainter = GlassIcons.Pencil,
                Margin = new Padding(0, Dpi(5), 0, 0)
            };
            _btnRenameStart.Click += (_, _) => BeginInlineRename();
            _toolTip.SetToolTip(_btnRenameStart, "Rename selected profile");

            _heroIdentity.Controls.AddRange(new Control[] { _lblHeroName, _pnlRenameBox, _btnRenameStart });
            _heroTop.Controls.Add(_btnSetDefault);
            _heroTop.Controls.Add(_heroIdentity);
            _btnSetDefault.BringToFront();

            // Email line (quiet secondary line directly beneath hero name)
            _lblMetaEmail = new Label
            {
                Name = "lblMetaEmail",
                Text = Localization.T("lbl_no_account"),
                Dock = DockStyle.Top,
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Body,
                ForeColor = GlassTheme.TextMid,
                Padding = new Padding(0, Dpi(2), 0, Dpi(4))
            };

            // Status & Hostname Row (token status + RC status on left, real hostname + Copy on right)
            _statusHostRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(28),
                BackColor = Color.Transparent,
                Margin = Padding.Empty
            };

            _statusLeftFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = new Padding(0, Dpi(3), 0, 0)
            };
            _tokenDot = new Panel
            {
                Size = new Size(Dpi(8), Dpi(18)),
                BackColor = Color.Transparent,
                Margin = new Padding(0, Dpi(1), Dpi(5), 0)
            };
            _tokenDot.Paint += (_, e) =>
            {
                if (_tokenDotColor == Color.Transparent) return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                int sz = Dpi(7);
                using var b = new SolidBrush(_tokenDotColor);
                e.Graphics.FillEllipse(b, 0, (_tokenDot.Height - sz) / 2, sz, sz);
            };
            _lblMetaToken = new Label
            {
                Name = "lblMetaToken",
                Text = "",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.CaptionMedium,
                ForeColor = GlassTheme.Live,
                Margin = new Padding(0, Dpi(2), Dpi(8), 0)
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
                Margin = new Padding(0, Dpi(2), Dpi(8), 0)
            };
            _lnkTokenRecover.LinkClicked += (_, _) => OnRefreshTokenClick(this, EventArgs.Empty);

            _lblMetaRcStatus = new Label
            {
                Name = "lblMetaRcStatus",
                Text = "",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = GlassTheme.TextLo,
                Margin = new Padding(0, Dpi(2), 0, 0)
            };
            _statusLeftFlow.Controls.AddRange(new Control[] { _tokenDot, _lblMetaToken, _lnkTokenRecover, _lblMetaRcStatus });

            _hostRightFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _lblMetaHost = new Label
            {
                Name = "lblMetaHost",
                Text = "",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Mono,
                ForeColor = GlassTheme.TextMid,
                Margin = new Padding(0, Dpi(5), Dpi(4), 0)
            };
            _btnCopyHost = new GlassButton
            {
                Name = "btnCopyHost",
                AccessibleName = "Copy Static Host Name",
                Text = "",
                Variant = ButtonVariant.Ghost,
                Size = new Size(Dpi(26), Dpi(26)),
                IconPainter = GlassIcons.Copy,
                Margin = Padding.Empty
            };
            _btnCopyHost.Click += OnCopyHostClick;
            _toolTip.SetToolTip(_btnCopyHost, Localization.T("tip_copy_host"));
            _hostRightFlow.Controls.AddRange(new Control[] { _lblMetaHost, _btnCopyHost });

            _statusHostRow.Controls.Add(_statusLeftFlow);
            _statusHostRow.Controls.Add(_hostRightFlow);

            // Primary CTA Row (ONE solid button + secondary outlined + overflow ...)
            _primaryCtaRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(42),
                BackColor = Color.Transparent,
                Padding = new Padding(0, Dpi(8), 0, 0)
            };
            _primaryCtaLeft = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            _btnLaunch = new GlassButton
            {
                Name = "btnLaunchProfile",
                AccessibleName = "Launch Profile",
                Text = Localization.T("btn_launch_short"),
                Variant = ButtonVariant.Luminous,
                Size = new Size(Dpi(134), Dpi(32)),
                Font = GlassTheme.TypeScale.ButtonCta,
                IconPainter = GlassIcons.PlayCircle,
                Margin = new Padding(0, 0, Dpi(8), 0)
            };
            _btnLaunch.Click += OnLaunchProfileClick;

            _btnRcToggle = new GlassButton
            {
                Name = "btnRcToggle",
                AccessibleName = "Toggle Remote Control",
                Text = Localization.T("btn_rc_start"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(92), Dpi(32)),
                Font = GlassTheme.TypeScale.Button,
                Margin = new Padding(0, 0, Dpi(8), 0)
            };
            _btnRcToggle.Click += OnToggleSelectedRcClick;

            _btnManageProjects = new GlassButton
            {
                Name = "btnManageProjects",
                AccessibleName = "Manage Projects",
                Text = Localization.T("btn_projects_short") + " · 0",
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(108), Dpi(32)),
                Font = GlassTheme.TypeScale.Button,
                Margin = Padding.Empty
            };
            _btnManageProjects.Click += OnManageProjectsClick;

            _primaryCtaLeft.Controls.AddRange(new Control[] { _btnLaunch, _btnRcToggle, _btnManageProjects });

            _btnMoreActions = new GlassButton
            {
                Name = "btnMoreActions",
                AccessibleName = "More Actions",
                Text = "",
                Variant = ButtonVariant.Ghost,
                Size = new Size(Dpi(28), Dpi(28)),
                IconPainter = GlassIcons.MoreHorizontal,
                Dock = DockStyle.Right
            };
            _btnMoreActions.Click += (_, _) =>
            {
                _profileContextMenu.Show(_btnMoreActions, new Point(0, _btnMoreActions.Height + 2));
            };
            _toolTip.SetToolTip(_btnMoreActions, Localization.T("tip_more_actions"));

            _primaryCtaRow.Controls.Add(_primaryCtaLeft);
            _primaryCtaRow.Controls.Add(_btnMoreActions);

            // Secondary Row (quiet text actions + compact destructive trash button)
            _secondaryCtaRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(31),
                BackColor = Color.Transparent,
                Padding = Padding.Empty
            };

            _btnRefreshToken = new GlassButton
            {
                Name = "btnRefreshToken",
                AccessibleName = "Refresh Token",
                Text = Localization.T("btn_refresh_token"),
                Variant = ButtonVariant.Ghost,
                Size = new Size(Dpi(112), Dpi(26)),
                Font = GlassTheme.TypeScale.CaptionMedium,
                IconPainter = GlassIcons.SyncArrows,
                Location = new Point(0, Dpi(3))
            };
            _btnRefreshToken.Click += OnRefreshTokenClick;

            _btnShortcut = new GlassButton
            {
                Name = "btnDesktopShortcut",
                AccessibleName = "Create Desktop Shortcut",
                Text = Localization.T("btn_shortcut_short"),
                Variant = ButtonVariant.Ghost,
                Size = new Size(Dpi(130), Dpi(26)),
                Font = GlassTheme.TypeScale.CaptionMedium,
                IconPainter = GlassIcons.Monitor,
                Location = new Point(Dpi(116), Dpi(3))
            };
            _btnShortcut.Click += OnCreateShortcutClick;

            _btnDelete = new GlassButton
            {
                Name = "btnDeleteProfile",
                AccessibleName = "Delete Profile",
                Text = "",
                Variant = ButtonVariant.GhostDanger,
                Size = new Size(Dpi(28), Dpi(28)),
                IconPainter = GlassIcons.Trash,
                Location = new Point(Dpi(300), Dpi(5))
            };
            _btnDelete.Click += OnDeleteProfileClick;
            _toolTip.SetToolTip(_btnDelete, Localization.T("tip_delete_profile"));

            _secondaryCtaRow.Controls.AddRange(new Control[] { _btnRefreshToken, _btnShortcut, _btnDelete });

            // Note: Dock.Top order is reverse of control addition order
            _zoneProfile.Controls.Add(_secondaryCtaRow);
            _zoneProfile.Controls.Add(_primaryCtaRow);
            _zoneProfile.Controls.Add(_statusHostRow);
            _zoneProfile.Controls.Add(_lblMetaEmail);
            _zoneProfile.Controls.Add(_heroTop);

            // Zone 2: Remote Control (flat hairline-separated, no cards)
            _zoneGlobalRc = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, Dpi(6), 0, Dpi(4))
            };
            _zoneGlobalRc.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, 0, _zoneGlobalRc.Width, 0);
            };

            var rcZoneHead = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(24),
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
                Height = Dpi(42),
                Padding = new Padding(0, Dpi(2), 0, Dpi(1)),
                BackColor = Color.Transparent
            };

            _rcMetricCols = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };
            _lblMetricLiveCap = new Label { Text = Localization.T("lbl_metric_live"), AutoSize = true, UseMnemonic = false, Font = GlassTheme.TypeScale.Caption, ForeColor = GlassTheme.TextLo, Location = new Point(0, 0) };
            _lblMetricLiveVal = new Label { Name = "lblMetricLiveVal", Text = "0", AutoSize = true, UseMnemonic = false, Font = GlassTheme.TypeScale.MetricValue, ForeColor = GlassTheme.TextHi, Location = new Point(0, Dpi(17)) };

            _lblMetricHeadlessCap = new Label { Text = Localization.T("lbl_metric_headless"), AutoSize = true, UseMnemonic = false, Font = GlassTheme.TypeScale.Caption, ForeColor = GlassTheme.TextLo, Location = new Point(Dpi(110), 0) };
            _lblMetricHeadlessVal = new Label { Name = "lblMetricHeadlessVal", Text = "0", AutoSize = true, UseMnemonic = false, Font = GlassTheme.TypeScale.MetricValue, ForeColor = GlassTheme.TextHi, Location = new Point(Dpi(110), Dpi(17)) };

            _lblMetricMemCap = new Label { Text = Localization.T("lbl_metric_memory"), AutoSize = true, UseMnemonic = false, Font = GlassTheme.TypeScale.Caption, ForeColor = GlassTheme.TextLo, Location = new Point(Dpi(220), 0) };
            _lblMetricMemVal = new Label { Name = "lblMetricMemVal", Text = "0 MB", AutoSize = true, UseMnemonic = false, Font = GlassTheme.TypeScale.MetricValue, ForeColor = GlassTheme.TextHi, Location = new Point(Dpi(220), Dpi(17)) };

            _rcMetricCols.Controls.AddRange(new Control[]
            {
                _lblMetricLiveCap, _lblMetricLiveVal,
                _lblMetricHeadlessCap, _lblMetricHeadlessVal,
                _lblMetricMemCap, _lblMetricMemVal
            });

            _btnRemoteControl = new GlassButton
            {
                Name = "btnRemoteControl",
                AccessibleName = "Manage Remote Control",
                Text = Localization.T("btn_rc_manager"),
                Variant = ButtonVariant.Secondary,
                Dock = DockStyle.None,
                Width = Dpi(102),
                Height = Dpi(30),
                Font = GlassTheme.TypeScale.Button
            };
            _btnRemoteControl.Click += OnOpenRemoteControlClick;
            _toolTip.SetToolTip(_btnRemoteControl, "Manage headless Remote Control hosts across all profiles (~140 MB private RAM/profile, static link)");

            _rcMetricRow.Controls.Add(_rcMetricCols);
            _rcMetricRow.Controls.Add(_btnRemoteControl);
            _btnRemoteControl.BringToFront();

            _lblRcBreakdown = new Label
            {
                Name = "lblRcBreakdown",
                Text = "App RC 0 · Retrying 0 · Starting 0 · Auth errors 0",
                Dock = DockStyle.Top,
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = GlassTheme.TextLo,
                Padding = new Padding(0, Dpi(2), 0, Dpi(4))
            };

            _awakeRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(26),
                BackColor = GlassTheme.Shell,
                Padding = Padding.Empty
            };
            _swKeepAwake = new GlassToggleSwitch
            {
                Name = "swKeepAwake",
                AccessibleName = "Keep PC awake",
                Checked = AntigravityCore.GetRcKeepAwakeConfig(),
                BackColor = GlassTheme.Shell,
                Size = new Size(Dpi(32), Dpi(18))
            };
            _swKeepAwake.CheckedChanged += (_, _) =>
            {
                if (_isUpdatingSwitches) return;
                AntigravityCore.SetRcKeepAwakeConfig(_swKeepAwake.Checked);
                UpdatePowerKeepAwake();
            };
            _awakeRow.Resize += (_, _) =>
            {
                _swKeepAwake.Location = new Point(
                    Math.Max(0, _awakeRow.ClientSize.Width - _swKeepAwake.Width),
                    Math.Max(0, (_awakeRow.ClientSize.Height - _swKeepAwake.Height) / 2));
            };
            _lblKeepAwake = new Label
            {
                Text = Localization.T("lbl_keep_awake"),
                Dock = DockStyle.Fill,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = GlassTheme.TypeScale.Body,
                ForeColor = GlassTheme.TextHi
            };
            _toolTip.SetToolTip(_lblKeepAwake, Localization.T("lbl_keep_awake_sub"));
            _toolTip.SetToolTip(_swKeepAwake, Localization.T("lbl_keep_awake_sub"));
            _awakeRow.Controls.Add(_lblKeepAwake);
            _awakeRow.Controls.Add(_swKeepAwake);
            _swKeepAwake.BringToFront();

            _runAsAdminRow = new Panel
            {
                Name = "pnlRunAsAdminRow",
                Dock = DockStyle.Top,
                Height = Dpi(26),
                BackColor = GlassTheme.Shell,
                Padding = Padding.Empty
            };
            _swRunAsAdmin = new GlassToggleSwitch
            {
                Name = "swRunProfileAsAdmin",
                AccessibleName = "Run Profile with Admin Rights",
                Checked = AntigravityCore.ShouldLaunchProfileAsAdmin(),
                VisuallyDisabled = !AntigravityCore.IsRunningAsAdmin(),
                BackColor = GlassTheme.Shell,
                Size = new Size(Dpi(32), Dpi(18))
            };
            _swRunAsAdmin.CheckedChanged += OnRunProfileAsAdminChanged;
            _swRunAsAdmin.DisabledClickAttempted += (_, _) => ShowNotAdminError();
            _runAsAdminRow.Resize += (_, _) =>
            {
                _swRunAsAdmin.Location = new Point(
                    Math.Max(0, _runAsAdminRow.ClientSize.Width - _swRunAsAdmin.Width),
                    Math.Max(0, (_runAsAdminRow.ClientSize.Height - _swRunAsAdmin.Height) / 2));
            };
            _lblRunAsAdmin = new Label
            {
                Name = "lblRunProfileAsAdmin",
                Text = Localization.T("lbl_run_as_admin_title"),
                Dock = DockStyle.Fill,
                UseMnemonic = false,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(0, 0, Dpi(42), 0),
                Font = GlassTheme.TypeScale.Body,
                ForeColor = GlassTheme.TextHi
            };
            _runAsAdminRow.Controls.Add(_lblRunAsAdmin);
            _runAsAdminRow.Controls.Add(_swRunAsAdmin);
            _swRunAsAdmin.BringToFront();
            UpdateRunAsAdminAppearance();

            _pnlTokensRow = new Panel
            {
                Name = "pnlTokensRow",
                Dock = DockStyle.Top,
                Height = Dpi(30),
                Padding = new Padding(0, Dpi(2), 0, 0),
                BackColor = Color.Transparent
            };

            _lblTokenVault = new Label
            {
                Text = Localization.T("lbl_token_vault"),
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.CaptionMedium,
                ForeColor = GlassTheme.TextLo,
                TextAlign = ContentAlignment.MiddleLeft
            };
            _toolTip.SetToolTip(_lblTokenVault, Localization.T("lbl_token_vault_sub"));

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
                Text = Localization.T("btn_export_token"),
                Variant = ButtonVariant.Ghost,
                Size = new Size(Dpi(74), Dpi(26)),
                Font = GlassTheme.TypeScale.CaptionMedium,
                IconPainter = GlassIcons.Upload,
                Margin = new Padding(0, 0, Dpi(4), 0)
            };
            _btnExportToken.Click += OnExportTokenClick;
            _toolTip.SetToolTip(_btnExportToken, "Export selected profile, all profiles, or default IDE session token to JSON");

            _btnImportToken = new GlassButton
            {
                Name = "btnImportToken",
                AccessibleName = "Import Tokens",
                Text = Localization.T("btn_import_token"),
                Variant = ButtonVariant.Ghost,
                Size = new Size(Dpi(74), Dpi(26)),
                Font = GlassTheme.TypeScale.CaptionMedium,
                IconPainter = GlassIcons.Download,
                Margin = Padding.Empty
            };
            _btnImportToken.Click += OnImportTokenClick;
            _toolTip.SetToolTip(_btnImportToken, "Import session token JSON to skip browser login (deduplicates by email)");

            _tokenBtnGroup.Controls.Add(_btnExportToken);
            _tokenBtnGroup.Controls.Add(_btnImportToken);

            _pnlTokensRow.Controls.Add(_lblTokenVault);
            _pnlTokensRow.Controls.Add(_tokenBtnGroup);

            _zoneGlobalRc.Controls.Add(_pnlTokensRow);
            _zoneGlobalRc.Controls.Add(_runAsAdminRow);
            _zoneGlobalRc.Controls.Add(_awakeRow);
            _zoneGlobalRc.Controls.Add(_lblRcBreakdown);
            _zoneGlobalRc.Controls.Add(_rcMetricRow);
            _zoneGlobalRc.Controls.Add(rcZoneHead);

            // Zone 3: Global IDE Defaults
            _zoneIdeDefaults = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, Dpi(6), 0, 0)
            };
            _zoneIdeDefaults.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, 0, _zoneIdeDefaults.Width, 0);
            };

            var ideHead = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(22),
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
            _toolTip.SetToolTip(_lblIdeDefaultsScope, "Applied to all profiles and Master ~/.gemini");
            ideHead.Controls.Add(_lblSecIdeDefaults);
            ideHead.Controls.Add(_lblIdeDefaultsScope);

            _defaultsGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 3,
                BackColor = GlassTheme.Shell,
                Padding = new Padding(0, Dpi(2), 0, 0),
                Margin = Padding.Empty
            };
            _defaultsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _defaultsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _defaultsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _defaultsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _defaultsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Verbose mode flat toggle row (no subtitle; explanation in tooltip)
            _verboseCell = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(32),
                Margin = new Padding(0, 0, Dpi(16), Dpi(8)),
                BackColor = GlassTheme.Shell
            };
            _swVerbose = new GlassToggleSwitch
            {
                Name = "swVerboseMode",
                AccessibleName = "Verbose mode",
                Checked = AntigravityCore.GetVerboseModeConfig(),
                BackColor = GlassTheme.Shell,
                Size = new Size(Dpi(32), Dpi(18))
            };
            _swVerbose.CheckedChanged += OnVerboseModeChanged;
            _verboseCell.Resize += (_, _) =>
            {
                _swVerbose.Location = new Point(
                    Math.Max(0, _verboseCell.ClientSize.Width - _swVerbose.Width),
                    Math.Max(0, (_verboseCell.ClientSize.Height - _swVerbose.Height) / 2));
            };
            _lblVerboseTitle = new Label
            {
                Text = Localization.T("lbl_verbose_title"),
                Dock = DockStyle.Fill,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = GlassTheme.TypeScale.Body,
                ForeColor = GlassTheme.TextHi
            };
            _toolTip.SetToolTip(_lblVerboseTitle, Localization.T("lbl_verbose_sub"));
            _toolTip.SetToolTip(_swVerbose, Localization.T("lbl_verbose_sub"));
            _verboseCell.Controls.Add(_lblVerboseTitle);
            _verboseCell.Controls.Add(_swVerbose);
            _swVerbose.BringToFront();

            // Context & quota indicator flat toggle row (no subtitle; explanation in tooltip)
            _quotaCell = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(32),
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
                    Math.Max(0, (_quotaCell.ClientSize.Height - _swContextIndicator.Height) / 2));
            };
            _lblQuotaTitle = new Label
            {
                Text = Localization.T("lbl_quota_ind_title"),
                Dock = DockStyle.Fill,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = GlassTheme.TypeScale.Body,
                ForeColor = GlassTheme.TextHi
            };
            _toolTip.SetToolTip(_lblQuotaTitle, Localization.T("lbl_quota_ind_sub"));
            _toolTip.SetToolTip(_swContextIndicator, Localization.T("lbl_quota_ind_sub"));
            _quotaCell.Controls.Add(_lblQuotaTitle);
            _quotaCell.Controls.Add(_swContextIndicator);
            _swContextIndicator.BringToFront();

            // Conversation width cell
            var widthCell = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(52),
                Margin = new Padding(0, 0, Dpi(16), Dpi(6)),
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
                Font = GlassTheme.TypeScale.Body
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

            // Default permissions cell (consequence warning stays visible per spec)
            var permCell = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(74),
                Margin = new Padding(Dpi(8), 0, 0, Dpi(6)),
                BackColor = GlassTheme.Shell
            };
            _lblDefaultPerms = new Label
            {
                Text = Localization.T("lbl_default_perms"),
                Dock = DockStyle.Top,
                Height = Dpi(20),
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Label,
                ForeColor = GlassTheme.TextMid
            };

            _cbPermissionPreset = new GlassComboBox
            {
                Name = "cbPermissionPreset",
                AccessibleName = "Default permissions",
                Dock = DockStyle.Top,
                Height = Dpi(30),
                Font = GlassTheme.TypeScale.Body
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
            _toolTip.SetToolTip(_cbPermissionPreset, "Applied globally to all profiles, Master ~/.gemini, and resets per-project overrides. Turbo disables the terminal sandbox (deny rules still apply).");

            _lblPermResetNote = new Label
            {
                Name = "lblPermResetNote",
                Text = Localization.T("lbl_perm_reset_note"),
                Dock = DockStyle.Top,
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = _cbPermissionPreset.SelectedIndex == 0 ? GlassTheme.Warn : GlassTheme.TextLo,
                Padding = new Padding(0, Dpi(3), 0, Dpi(2))
            };

            permCell.Controls.Add(_lblPermResetNote);
            permCell.Controls.Add(_cbPermissionPreset);
            permCell.Controls.Add(_lblDefaultPerms);

            // Group by cell (projectsGroupBy in data/app_storage.json + Master)
            var groupCell = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(52),
                Margin = new Padding(0, 0, Dpi(16), 0),
                BackColor = GlassTheme.Shell
            };
            _lblGroupBy = new Label
            {
                Text = Localization.T("lbl_group_by"),
                Dock = DockStyle.Top,
                Height = Dpi(19),
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Label,
                ForeColor = GlassTheme.TextMid
            };
            _cbGroupBy = new GlassComboBox
            {
                Name = "cbProjectsGroupBy",
                AccessibleName = "Group by",
                Dock = DockStyle.Top,
                Height = Dpi(30),
                Font = GlassTheme.TypeScale.Body
            };
            PopulateGroupByItems(preserveSelection: false);
            string curGroup = AntigravityCore.GetProjectsGroupByConfig();
            _isUpdatingGroupByCombo = true;
            _cbGroupBy.SelectedIndex = curGroup switch
            {
                AntigravityCore.GroupByRepo => 1,
                AntigravityCore.GroupByStatus => 2,
                _ => 0
            };
            _isUpdatingGroupByCombo = false;
            _cbGroupBy.SelectedIndexChanged += (_, _) =>
            {
                if (_isUpdatingGroupByCombo) return;
                string val = _cbGroupBy.SelectedIndex switch
                {
                    1 => AntigravityCore.GroupByRepo,
                    2 => AntigravityCore.GroupByStatus,
                    _ => AntigravityCore.GroupByProject
                };
                AntigravityCore.SetProjectsGroupByConfig(val);
            };
            _toolTip.SetToolTip(_cbGroupBy, "Sets projectsGroupBy in app_storage.json across all profiles and Master (default: Project).");
            groupCell.Controls.Add(_cbGroupBy);
            groupCell.Controls.Add(_lblGroupBy);

            // Sort by cell (projectsFolderSortBy in data/app_storage.json + Master)
            var sortCell = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(52),
                Margin = new Padding(Dpi(8), 0, 0, 0),
                BackColor = GlassTheme.Shell
            };
            _lblSortBy = new Label
            {
                Text = Localization.T("lbl_sort_by"),
                Dock = DockStyle.Top,
                Height = Dpi(19),
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Label,
                ForeColor = GlassTheme.TextMid
            };
            _cbSortBy = new GlassComboBox
            {
                Name = "cbProjectsSortBy",
                AccessibleName = "Sort by",
                Dock = DockStyle.Top,
                Height = Dpi(30),
                Font = GlassTheme.TypeScale.Body
            };
            PopulateSortByItems(preserveSelection: false);
            string curSort = AntigravityCore.GetProjectsSortByConfig();
            _isUpdatingSortByCombo = true;
            _cbSortBy.SelectedIndex = curSort switch
            {
                AntigravityCore.SortByLastUserPrompt => 1,
                AntigravityCore.SortByCustom => 2,
                _ => 0
            };
            _isUpdatingSortByCombo = false;
            _cbSortBy.SelectedIndexChanged += (_, _) =>
            {
                if (_isUpdatingSortByCombo) return;
                string val = _cbSortBy.SelectedIndex switch
                {
                    1 => AntigravityCore.SortByLastUserPrompt,
                    2 => AntigravityCore.SortByCustom,
                    _ => AntigravityCore.SortByLastUpdated
                };
                AntigravityCore.SetProjectsSortByConfig(val);
            };
            _toolTip.SetToolTip(_cbSortBy, "Sets projectsFolderSortBy in app_storage.json across all profiles and Master (default: Last Updated).");
            sortCell.Controls.Add(_cbSortBy);
            sortCell.Controls.Add(_lblSortBy);

            _defaultsGrid.Controls.Add(_verboseCell, 0, 0);
            _defaultsGrid.Controls.Add(_quotaCell, 1, 0);
            _defaultsGrid.Controls.Add(widthCell, 0, 1);
            _defaultsGrid.Controls.Add(permCell, 1, 1);
            _defaultsGrid.Controls.Add(groupCell, 0, 2);
            _defaultsGrid.Controls.Add(sortCell, 1, 2);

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
                bool twoPane = ClientSize.Width >= Dpi(760);
                int minSidebarW = Dpi(240);
                int maxSidebarW = Math.Min(Dpi(520), Math.Max(minSidebarW, _workspacePanel.ClientSize.Width - Dpi(360)));
                int targetSidebarW = Math.Clamp(Dpi(_savedSidebarWidthLogical), minSidebarW, maxSidebarW);

                if (twoPane != _isTwoPaneLayout)
                {
                    _isTwoPaneLayout = twoPane;
                    _sidebarPanel.SuspendLayout();
                    if (_isTwoPaneLayout)
                    {
                        _sidebarPanel.Dock = DockStyle.Left;
                        _sidebarPanel.Width = targetSidebarW;
                        if (_sidebarSplitter != null) _sidebarSplitter.Visible = true;
                    }
                    else
                    {
                        if (_sidebarSplitter != null) _sidebarSplitter.Visible = false;
                        _sidebarPanel.Dock = DockStyle.Top;
                        _sidebarPanel.Height = Math.Clamp(Dpi(240), Dpi(185), Math.Max(Dpi(200), _workspacePanel.ClientSize.Height / 2 - Dpi(16)));
                    }
                    _sidebarPanel.ResumeLayout(false);
                    _sidebarPanel.Invalidate();
                }
                else if (_isTwoPaneLayout)
                {
                    if (_sidebarSplitter != null) _sidebarSplitter.Visible = true;
                    if (!_isDraggingSplitter && _sidebarPanel.Width != targetSidebarW)
                        _sidebarPanel.Width = targetSidebarW;
                }
                else
                {
                    if (_sidebarSplitter != null) _sidebarSplitter.Visible = false;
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

            int padX = narrowInspector ? Dpi(16) : Dpi(24);
            _inspectorContent.Padding = new Padding(padX, Dpi(8), padX, Dpi(4));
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

                    int renameW = _btnRenameStart != null && _btnRenameStart.Visible ? _btnRenameStart.Width + Dpi(6) : 0;
                    int defW = _btnSetDefault != null && _btnSetDefault.Visible ? _btnSetDefault.Width + Dpi(14) : 0;
                    int maxNameW = Math.Max(Dpi(64), innerW - defW - renameW);
                    // Measure WITHOUT NoPadding so it matches WinForms Label GDI rendering overhang and never clips
                    int measuredNameW = TextRenderer.MeasureText(
                        _lblHeroName.Text ?? "",
                        _lblHeroName.Font,
                        Size.Empty,
                        TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width + Dpi(6);
                    _lblHeroName.Size = new Size(Math.Min(measuredNameW, maxNameW), heroLineH);

                    if (_btnRenameStart != null)
                        _btnRenameStart.Margin = new Padding(0, Math.Max(0, (heroLineH - _btnRenameStart.Height) / 2), 0, 0);
                }
            }

            // 2. Primary CTA Row button widths
            if (_btnLaunch != null && _btnRcToggle != null && _btnManageProjects != null && _btnMoreActions != null)
            {
                _btnLaunch.Size = new Size(MeasureGlassButtonWidth(_btnLaunch, Dpi(124)), Dpi(32));
                _btnRcToggle.Size = new Size(MeasureGlassButtonWidth(_btnRcToggle, Dpi(84)), Dpi(32));
                _btnManageProjects.Size = new Size(MeasureGlassButtonWidth(_btnManageProjects, Dpi(100)), Dpi(32));
                _btnMoreActions.Location = new Point(Math.Max(0, innerW - _btnMoreActions.Width), Dpi(10));
                _primaryCtaRow.Height = Dpi(42);
            }

            // 3. Secondary CTA Row (quiet text actions + right-aligned compact Delete icon button)
            if (_secondaryCtaRow != null && _btnRefreshToken != null && _btnShortcut != null && _btnDelete != null)
            {
                _btnRefreshToken.Size = new Size(MeasureGlassButtonWidth(_btnRefreshToken, Dpi(108)), Dpi(26));
                _btnShortcut.Size = new Size(MeasureGlassButtonWidth(_btnShortcut, Dpi(124)), Dpi(26));
                _btnDelete.Size = new Size(Dpi(28), Dpi(28));

                int gap = Dpi(8);
                int topY = Dpi(3);
                _btnRefreshToken.Location = new Point(0, topY);
                int nextX = _btnRefreshToken.Right + gap;
                int shortcutY = topY;
                if (nextX + _btnShortcut.Width + Dpi(36) > innerW)
                {
                    nextX = 0;
                    shortcutY = _btnRefreshToken.Bottom + Dpi(4);
                }
                _btnShortcut.Location = new Point(nextX, shortcutY);
                _btnDelete.Location = new Point(Math.Max(0, innerW - _btnDelete.Width), shortcutY - Dpi(1));
                _secondaryCtaRow.Height = Math.Max(_btnShortcut.Bottom, _btnDelete.Bottom) + Dpi(2);
            }

            // 4. Zone 2: Open RC Metrics & Session Tokens row
            if (_btnRemoteControl != null && _rcMetricRow != null && _rcMetricCols != null)
            {
                _btnRemoteControl.Size = new Size(MeasureGlassButtonWidth(_btnRemoteControl, Dpi(96)), Dpi(30));
                _btnRemoteControl.Location = new Point(
                    Math.Max(0, innerW - _btnRemoteControl.Width),
                    Math.Max(0, (_rcMetricRow.Height - _btnRemoteControl.Height) / 2));

                int colsAvailW = Math.Max(Dpi(180), innerW - _btnRemoteControl.Width - Dpi(16));
                int colStep = Math.Clamp(colsAvailW / 3, Dpi(68), Dpi(136));
                _lblMetricLiveCap.Location = new Point(0, 0);
                _lblMetricLiveVal.Location = new Point(0, Dpi(17));
                _lblMetricHeadlessCap.Location = new Point(colStep, 0);
                _lblMetricHeadlessVal.Location = new Point(colStep, Dpi(17));
                _lblMetricMemCap.Location = new Point(colStep * 2, 0);
                _lblMetricMemVal.Location = new Point(colStep * 2, Dpi(17));
            }

            if (_pnlTokensRow != null && _lblTokenVault != null && _tokenBtnGroup != null)
            {
                _btnExportToken.Size = new Size(MeasureGlassButtonWidth(_btnExportToken, Dpi(72)), Dpi(26));
                _btnImportToken.Size = new Size(MeasureGlassButtonWidth(_btnImportToken, Dpi(72)), Dpi(26));
                int btnGroupW = _btnExportToken.Width + Dpi(4) + _btnImportToken.Width;
                int btnGroupH = Math.Max(_btnExportToken.Height, _btnImportToken.Height);
                int topPad = Dpi(2);

                if (innerW >= btnGroupW + Dpi(110))
                {
                    _lblTokenVault.Location = new Point(0, topPad + Math.Max(0, (btnGroupH - _lblTokenVault.Height) / 2));
                    _tokenBtnGroup.Location = new Point(innerW - btnGroupW, topPad);
                    _tokenBtnGroup.Size = new Size(btnGroupW, btnGroupH);
                    _pnlTokensRow.Height = topPad + btnGroupH + Dpi(2);
                }
                else
                {
                    _lblTokenVault.Location = new Point(0, topPad);
                    _tokenBtnGroup.Location = new Point(0, _lblTokenVault.Bottom + Dpi(4));
                    _tokenBtnGroup.Size = new Size(btnGroupW, btnGroupH);
                    _pnlTokensRow.Height = _tokenBtnGroup.Bottom + Dpi(2);
                }
            }

            // 5. Zone 3: Global IDE Defaults Grid (1 or 2 columns + dynamic text wrapping height)
            if (_defaultsGrid != null && _defaultsGrid.Controls.Count == 6)
            {
                int desiredCols = narrowInspector ? 1 : 2;
                if (_defaultsGrid.ColumnCount != desiredCols)
                {
                    var c0 = _defaultsGrid.Controls[0];
                    var c1 = _defaultsGrid.Controls[1];
                    var c2 = _defaultsGrid.Controls[2];
                    var c3 = _defaultsGrid.Controls[3];
                    var c4 = _defaultsGrid.Controls[4];
                    var c5 = _defaultsGrid.Controls[5];

                    _defaultsGrid.SuspendLayout();
                    _defaultsGrid.ColumnStyles.Clear();
                    _defaultsGrid.RowStyles.Clear();
                    if (desiredCols == 1)
                    {
                        _defaultsGrid.ColumnCount = 1;
                        _defaultsGrid.RowCount = 6;
                        _defaultsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
                        for (int r = 0; r < 6; r++) _defaultsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                        _defaultsGrid.SetCellPosition(c0, new TableLayoutPanelCellPosition(0, 0));
                        _defaultsGrid.SetCellPosition(c1, new TableLayoutPanelCellPosition(0, 1));
                        _defaultsGrid.SetCellPosition(c2, new TableLayoutPanelCellPosition(0, 2));
                        _defaultsGrid.SetCellPosition(c3, new TableLayoutPanelCellPosition(0, 3));
                        _defaultsGrid.SetCellPosition(c4, new TableLayoutPanelCellPosition(0, 4));
                        _defaultsGrid.SetCellPosition(c5, new TableLayoutPanelCellPosition(0, 5));
                        c0.Margin = new Padding(0, 0, 0, Dpi(6));
                        c1.Margin = new Padding(0, 0, 0, Dpi(6));
                        c2.Margin = new Padding(0, 0, 0, Dpi(6));
                        c3.Margin = new Padding(0, 0, 0, Dpi(6));
                        c4.Margin = new Padding(0, 0, 0, Dpi(6));
                        c5.Margin = Padding.Empty;
                    }
                    else
                    {
                        _defaultsGrid.ColumnCount = 2;
                        _defaultsGrid.RowCount = 3;
                        _defaultsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
                        _defaultsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
                        for (int r = 0; r < 3; r++) _defaultsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                        _defaultsGrid.SetCellPosition(c0, new TableLayoutPanelCellPosition(0, 0));
                        _defaultsGrid.SetCellPosition(c1, new TableLayoutPanelCellPosition(1, 0));
                        _defaultsGrid.SetCellPosition(c2, new TableLayoutPanelCellPosition(0, 1));
                        _defaultsGrid.SetCellPosition(c3, new TableLayoutPanelCellPosition(1, 1));
                        _defaultsGrid.SetCellPosition(c4, new TableLayoutPanelCellPosition(0, 2));
                        _defaultsGrid.SetCellPosition(c5, new TableLayoutPanelCellPosition(1, 2));
                        c0.Margin = new Padding(0, 0, Dpi(16), Dpi(6));
                        c1.Margin = new Padding(Dpi(8), 0, 0, Dpi(6));
                        c2.Margin = new Padding(0, 0, Dpi(16), Dpi(6));
                        c3.Margin = new Padding(Dpi(8), 0, 0, Dpi(6));
                        c4.Margin = new Padding(0, 0, Dpi(16), 0);
                        c5.Margin = new Padding(Dpi(8), 0, 0, 0);
                    }
                    _defaultsGrid.ResumeLayout(true);
                }

                if (_verboseCell != null) _verboseCell.Height = Dpi(26);
                if (_quotaCell != null) _quotaCell.Height = Dpi(26);
                _defaultsGrid.PerformLayout();
            }

            _zoneProfile.PerformLayout();
            _zoneGlobalRc.PerformLayout();
            _zoneIdeDefaults.PerformLayout();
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

        private void PopulateGroupByItems(bool preserveSelection)
        {
            int idx = _cbGroupBy.SelectedIndex;
            _isUpdatingGroupByCombo = true;
            try
            {
                _cbGroupBy.Items.Clear();
                _cbGroupBy.Items.AddRange(new object[]
                {
                    Localization.T("group_project"),
                    Localization.T("group_repo"),
                    Localization.T("group_status")
                });
                if (preserveSelection && idx >= 0 && idx < _cbGroupBy.Items.Count)
                {
                    _cbGroupBy.SelectedIndex = idx;
                }
            }
            finally
            {
                _isUpdatingGroupByCombo = false;
            }
        }

        private void PopulateSortByItems(bool preserveSelection)
        {
            int idx = _cbSortBy.SelectedIndex;
            _isUpdatingSortByCombo = true;
            try
            {
                _cbSortBy.Items.Clear();
                _cbSortBy.Items.AddRange(new object[]
                {
                    Localization.T("sort_last_updated"),
                    Localization.T("sort_last_user_prompt"),
                    Localization.T("sort_custom")
                });
                if (preserveSelection && idx >= 0 && idx < _cbSortBy.Items.Count)
                {
                    _cbSortBy.SelectedIndex = idx;
                }
            }
            finally
            {
                _isUpdatingSortByCombo = false;
            }
        }

        private void LoadWindowIcon()
        {
            var ico = GlassTheme.LoadAppIcon();
            if (ico != null) Icon = ico;
        }

        private static string FormatShortProfilesPath(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath)) return "";
            string trimmed = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string leaf = Path.GetFileName(trimmed);
            return string.IsNullOrEmpty(leaf) ? trimmed : $".../{leaf}";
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
                UpdateRunAsAdminAppearance();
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
        }

        private static (string Text, Color Color) FormatPlaylistStatus(RcStatusSnapshot snap)
        {
            return snap.State switch
            {
                RcRuntimeState.Connected or RcRuntimeState.RunningAttached => ("Running", GlassTheme.Live),
                RcRuntimeState.RunningDesktopApp => (snap.EnabledInConfig ? "App RC" : "Desktop App", GlassTheme.Info),
                RcRuntimeState.Starting => ("Starting", GlassTheme.Info),
                RcRuntimeState.Reconnecting => ("Retrying", GlassTheme.Warn),
                RcRuntimeState.AuthError => ("Auth error", GlassTheme.Error),
                RcRuntimeState.Error => ("RC error", GlassTheme.Error),
                _ => snap.EnabledInConfig ? ("RC off (enabled)", GlassTheme.TextLo) : ("", Color.Transparent)
            };
        }

        private static (bool Visible, string Text, string Tooltip, Color Color) FormatHeroStatus(RcStatusSnapshot snap)
        {
            return snap.State switch
            {
                RcRuntimeState.Connected or RcRuntimeState.RunningAttached => (true, "RC live", "Headless Remote Control host connected", GlassTheme.Live),
                RcRuntimeState.RunningDesktopApp => (true, snap.EnabledInConfig ? "App RC" : "App", "Running inside Desktop App window", GlassTheme.Info),
                RcRuntimeState.Starting => (true, "Starting", "Remote Control host starting up", GlassTheme.Info),
                RcRuntimeState.Reconnecting => (true, "Retrying", "Connection dropped; retrying automatically", GlassTheme.Warn),
                RcRuntimeState.AuthError => (true, "Auth error", "Authentication error — refresh token to reconnect", GlassTheme.Error),
                RcRuntimeState.Error => (true, "RC error", "Remote Control host reported an error", GlassTheme.Error),
                _ => snap.EnabledInConfig
                    ? (true, Localization.T("lbl_rc_off"), "Enabled in profile config (currently stopped)", GlassTheme.TextLo)
                    : (true, Localization.T("lbl_rc_off"), "Disabled in profile config", GlassTheme.TextLo)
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

                _lblMetaEmail.Text = Localization.T("lbl_select_profile_hint");
                _tokenDotColor = Color.Transparent;
                _tokenDot.Invalidate();
                _lblMetaToken.Text = "";
                _lblMetaToken.Visible = false;
                _lnkTokenRecover.Visible = false;
                _lblMetaRcStatus.Text = "";
                _lblMetaRcStatus.Visible = false;
                _lblMetaHost.Text = "";
                _lblMetaHost.Visible = false;
                _btnCopyHost.Visible = false;

                _btnSetDefault.Enabled = false;
                _btnSetDefault.Visible = true;
                _btnSetDefault.Variant = ButtonVariant.Ghost;
                _btnSetDefault.Text = CleanSetDefaultText(Localization.T("btn_set_default"));
                _btnSetDefault.IconPainter = (g, r, _) => GlassIcons.Star(g, r, GlassTheme.Warn, filled: false);

                _btnLaunch.Enabled = false;
                _btnRcToggle.Enabled = false;
                _btnManageProjects.Enabled = false;
                _btnManageProjects.Text = $"{Localization.T("btn_projects_short")} · —";
                _btnMoreActions.Enabled = false;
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
            var (showHeroRc, heroRcText, heroRcTip, heroRcColor) = FormatHeroStatus(snap);
            _lblMetaRcStatus.Visible = showHeroRc;
            _lblMetaRcStatus.Text = heroRcText;
            _lblMetaRcStatus.ForeColor = heroRcColor;
            _toolTip.SetToolTip(_lblMetaRcStatus, heroRcTip);

            bool isDefault = VaultBridge.IsProfileActiveInIde(name, profilePath);
            _btnSetDefault.Enabled = true;
            _btnSetDefault.Variant = isDefault ? ButtonVariant.Ghost : ButtonVariant.Secondary;
            _btnSetDefault.Text = CleanSetDefaultText(isDefault ? Localization.T("btn_default_active") : Localization.T("btn_set_default"));
            _btnSetDefault.IconPainter = (g, r, _) => GlassIcons.Star(g, r, isDefault ? GlassTheme.Warn : GlassTheme.TextMid, filled: false);

            var (email, hasToken, isExpired, expiryText) = TokenService.GetTokenSummary(profilePath);
            _lblMetaEmail.Text = hasToken ? email : Localization.T("lbl_no_account");
            _lblMetaToken.Visible = true;
            _lblMetaToken.Text = expiryText.Replace(" (", " · ").TrimEnd(')');
            _tokenDotColor = !hasToken || isExpired ? GlassTheme.Error : GlassTheme.Live;
            _tokenDot.Invalidate();
            _lblMetaToken.ForeColor = !hasToken || isExpired ? GlassTheme.Error : GlassTheme.Live;
            _lnkTokenRecover.Visible = !hasToken || isExpired;

            bool hasHost = !string.IsNullOrWhiteSpace(snap.Hostname);
            _lblMetaHost.Visible = hasHost;
            _lblMetaHost.Text = hasHost ? snap.Hostname : "";
            _lblMetaHost.ForeColor = (snap.EnabledInConfig || snap.IsLiveAnywhere) ? GlassTheme.TextMid : GlassTheme.TextLo;
            _btnCopyHost.Visible = hasHost;
            _btnCopyHost.Enabled = hasHost;
            _btnCopyHost.Tag = snap.Hostname;

            _btnLaunch.Enabled = true;
            _btnManageProjects.Enabled = true;
            _btnManageProjects.Text = $"{Localization.T("btn_projects_short")} · {projCount}";
            _btnMoreActions.Enabled = true;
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
            _lblMetricLiveVal.Text = totalLive.ToString();
            _lblMetricHeadlessVal.Text = headlessCount.ToString();
            _lblMetricMemVal.Text = $"{totalRam:0} MB";
            _lblRcBreakdown.Text = $"App RC {appCount} · Retrying {retryingCount} · Starting {startingCount} · Auth errors {errCount}";

            _btnRemoteControl.Text = Localization.T("btn_rc_manager");

            string? sel = GetSelectedProfileName();
            if (string.IsNullOrEmpty(sel))
            {
                _btnRcToggle.Enabled = false;
                _btnRcToggle.Text = Localization.T("btn_rc_start");
                _btnRcToggle.Variant = ButtonVariant.Secondary;
                _btnRcToggle.IconPainter = null;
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
                _btnRcToggle.IconPainter = null;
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

        private void OnChangeProfilesFolder()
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
                    _lblProfilesPath.Text = FormatShortProfilesPath(dlg.SelectedPath);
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
            _btnSyncRefresh.Text = Localization.T("btn_sync_refresh");
            _btnSyncRefresh.Width = MeasureGlassButtonWidth(_btnSyncRefresh, Dpi(106));

            _lblSidebarTitle.Text = Localization.T("frame_perfis");
            _toolTip.SetToolTip(_btnRefreshRc, Localization.T("tip_refresh_rc"));
            _toolTip.SetToolTip(_btnNewProfile, Localization.T("dlg_new_profile_title"));
            _txtFilter.PlaceholderText = Localization.T("ph_filter_profiles");
            _toolTip.SetToolTip(_btnChangeDir, Localization.T("tip_change_dir"));

            _btnLaunch.Text = Localization.T("btn_launch_short");
            _btnRefreshToken.Text = Localization.T("btn_refresh_token");
            _btnShortcut.Text = Localization.T("btn_shortcut_short");
            _btnRenameSave.Text = Localization.T("btn_save");
            _btnRenameCancel.Text = Localization.T("btn_cancelar");
            _lnkTokenRecover.Text = Localization.T("btn_refresh_token");
            _toolTip.SetToolTip(_btnCopyHost, Localization.T("tip_copy_host"));
            _toolTip.SetToolTip(_btnDelete, Localization.T("tip_delete_profile"));
            _toolTip.SetToolTip(_btnMoreActions, Localization.T("tip_more_actions"));

            _lblSecRcTokens.Text = Localization.T("sec_rc_tokens");
            _lblGlobalScope.Text = Localization.T("lbl_global_scope");
            _lblMetricLiveCap.Text = Localization.T("lbl_metric_live");
            _lblMetricHeadlessCap.Text = Localization.T("lbl_metric_headless");
            _lblMetricMemCap.Text = Localization.T("lbl_metric_memory");
            _lblKeepAwake.Text = Localization.T("lbl_keep_awake");
            _toolTip.SetToolTip(_lblKeepAwake, Localization.T("lbl_keep_awake_sub"));
            _toolTip.SetToolTip(_swKeepAwake, Localization.T("lbl_keep_awake_sub"));
            _lblTokenVault.Text = Localization.T("lbl_token_vault");
            _toolTip.SetToolTip(_lblTokenVault, Localization.T("lbl_token_vault_sub"));
            _btnExportToken.Text = Localization.T("btn_export_token");
            _btnImportToken.Text = Localization.T("btn_import_token");

            _lblSecIdeDefaults.Text = Localization.T("sec_ide_defaults");
            _lblIdeDefaultsScope.Text = Localization.T("lbl_ide_defaults_scope");
            _lblVerboseTitle.Text = Localization.T("lbl_verbose_title");
            _toolTip.SetToolTip(_lblVerboseTitle, Localization.T("lbl_verbose_sub"));
            _toolTip.SetToolTip(_swVerbose, Localization.T("lbl_verbose_sub"));
            _lblQuotaTitle.Text = Localization.T("lbl_quota_ind_title");
            _toolTip.SetToolTip(_lblQuotaTitle, Localization.T("lbl_quota_ind_sub"));
            _toolTip.SetToolTip(_swContextIndicator, Localization.T("lbl_quota_ind_sub"));
            _lblConvWidth.Text = Localization.T("lbl_conv_width");
            _lblDefaultPerms.Text = Localization.T("lbl_default_perms");
            _lblPermResetNote.Text = Localization.T("lbl_perm_reset_note");
            _lblGroupBy.Text = Localization.T("lbl_group_by");
            _lblSortBy.Text = Localization.T("lbl_sort_by");
            _lblRunAsAdmin.Text = Localization.T("lbl_run_as_admin_title");
            UpdateRunAsAdminAppearance();

            // Preserve selected indices without firing config writes
            PopulateConversationWidthItems(preserveSelection: true);
            PopulatePermissionPresetItems(preserveSelection: true);
            PopulateGroupByItems(preserveSelection: true);
            PopulateSortByItems(preserveSelection: true);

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
            _lblPermResetNote.ForeColor = _cbPermissionPreset.SelectedIndex == 0 ? GlassTheme.Warn : GlassTheme.TextLo;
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

        private void UpdateRunAsAdminAppearance()
        {
            if (_lblRunAsAdmin == null || _swRunAsAdmin == null) return;
            bool isAdmin = AntigravityCore.IsRunningAsAdmin();
            _isUpdatingSwitches = true;
            _swRunAsAdmin.VisuallyDisabled = !isAdmin;
            _swRunAsAdmin.Checked = isAdmin && AntigravityCore.GetRunProfileAsAdminConfig();
            _isUpdatingSwitches = false;

            string tip = isAdmin
                ? Localization.T("lbl_run_as_admin_sub")
                : AntigravityCore.NotAdminErrorMessage;
            _lblRunAsAdmin.ForeColor = isAdmin ? GlassTheme.TextHi : GlassTheme.TextLo;
            _toolTip.SetToolTip(_lblRunAsAdmin, tip);
            _toolTip.SetToolTip(_swRunAsAdmin, tip);
        }

        private void ShowNotAdminError()
        {
            MessageBox.Show(this, AntigravityCore.NotAdminErrorMessage, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void OnRunProfileAsAdminChanged(object? sender, EventArgs e)
        {
            if (_isUpdatingSwitches) return;
            bool desired = _swRunAsAdmin.Checked;
            if (!AntigravityCore.IsRunningAsAdmin())
            {
                _isUpdatingSwitches = true;
                _swRunAsAdmin.Checked = false;
                _isUpdatingSwitches = false;
                UpdateRunAsAdminAppearance();
                ShowNotAdminError();
                return;
            }

            try
            {
                AntigravityCore.SetRunProfileAsAdminConfig(desired);
            }
            catch (InvalidOperationException ex)
            {
                _isUpdatingSwitches = true;
                _swRunAsAdmin.Checked = false;
                _isUpdatingSwitches = false;
                MessageBox.Show(this, ex.Message, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            UpdateRunAsAdminAppearance();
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
            catch (InvalidOperationException ex) when (ex.Message == AntigravityCore.NotAdminErrorMessage)
            {
                MessageBox.Show(this, ex.Message, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            private int _dragIndex = -1;
            private int _dropIndex = -1;
            private Point _mouseDownPoint;
            private bool _mouseDownPendingDrag = false;

            public event EventHandler<string?>? ProfileSelected;
            public event EventHandler<string>? ProfileActivated;
            public event EventHandler<ProfileMovedEventArgs>? ProfileMoved;
            public event EventHandler<ProfileReorderedEventArgs>? ProfileReordered;
            public event EventHandler<string?>? RowTooltipChanged;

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

            private int RowHeight => GlassTheme.Dpi(this, 34);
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
                string? tip = null;
                if (rowIdx >= 0 && rowIdx < _items.Count)
                {
                    var item = _items[rowIdx];
                    string rcLabel = string.IsNullOrEmpty(item.ShortStatus) ? "RC disabled" : item.ShortStatus;
                    string orderHint = _isPriorityMode
                        ? (_reorderAllowed ? Localization.T("lbl_priority_hint") : Localization.T("tip_reorder_filtered"))
                        : "";
                    tip = string.IsNullOrEmpty(orderHint)
                        ? $"{item.Name} · {rcLabel}"
                        : $"{item.Name} · {rcLabel} · {orderHint}";
                }
                RowTooltipChanged?.Invoke(this, tip);

                if (rowIdx != _hoveredIndex)
                {
                    _hoveredIndex = rowIdx;
                    Cursor = rowIdx >= 0 ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (_hoveredIndex != -1)
                {
                    _hoveredIndex = -1;
                    Invalidate();
                }
                RowTooltipChanged?.Invoke(this, null);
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

                var nameRegFont = GlassTheme.GetCachedUiFont(9.5f, FontWeight.Regular);
                var nameBoldFont = GlassTheme.GetCachedUiFont(9.5f, FontWeight.SemiBold);
                var monoSmallFont = GlassTheme.GetCachedMonoFont(8.25f, FontWeight.Regular);

                int radius = GlassTheme.Dpi(this, 6);
                int padLeft = GlassTheme.Dpi(this, 8);
                int padRight = GlassTheme.Dpi(this, 8);
                int gripSize = GlassTheme.Dpi(this, 12);
                int rankW = GlassTheme.Dpi(this, 12);
                int starSize = GlassTheme.Dpi(this, 11);
                int dotSlotW = GlassTheme.Dpi(this, 12);
                int dotSize = GlassTheme.Dpi(this, 6);
                int countW = GlassTheme.Dpi(this, 24);
                int gap = GlassTheme.Dpi(this, 4);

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
                            g.FillPath(b, path);
                            if (Focused)
                            {
                                using var p = new Pen(GlassTheme.FocusRing, 1f);
                                g.DrawPath(p, path);
                            }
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

                    // Right cluster: fixed-width project count + consistent semantic status dot slot (NO repeated "RC Off" text)
                    int rightCursor = rowRect.Right - padRight;

                    var dotSlotRect = new Rectangle(rightCursor - dotSlotW, rowRect.Top, dotSlotW, rowRect.Height);
                    if (!string.IsNullOrEmpty(item.ShortStatus) && item.StatusColor != Color.Transparent)
                    {
                        int dx = dotSlotRect.X + (dotSlotRect.Width - dotSize) / 2;
                        int dy = dotSlotRect.Y + (dotSlotRect.Height - dotSize) / 2;
                        using var dotBrush = new SolidBrush(item.StatusColor);
                        g.FillEllipse(dotBrush, dx, dy, dotSize, dotSize);
                    }
                    rightCursor -= dotSlotW + gap;

                    var countRect = new Rectangle(rightCursor - countW, rowRect.Top, countW, rowRect.Height);
                    TextRenderer.DrawText(
                        g,
                        item.ProjectCount.ToString(),
                        monoSmallFont,
                        countRect,
                        GlassTheme.TextLo,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    rightCursor -= countW + gap;

                    int leftLimit = rightCursor;

                    // Left cluster: subtle drag grip, tabular rank, name, default outlined star
                    int x = rowRect.Left + padLeft;
                    if (_isPriorityMode)
                    {
                        Color gripColor = !_reorderAllowed
                            ? Color.FromArgb(40, GlassTheme.TextLo)
                            : (isHovered ? GlassTheme.TextMid : Color.FromArgb(110, GlassTheme.TextLo));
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
                    Color nameColor = GlassTheme.TextHi;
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
                        GlassIcons.Star(g, new Rectangle(sx, sy, starSize, starSize), GlassTheme.Warn, filled: false);
                    }
                }
            }
        }
    }
}
