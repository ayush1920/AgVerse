using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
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
        private Button _btnSyncRefresh = null!;
        private Button _btnGitHub = null!;
        private ComboBox _cbLanguage = null!;
        private GroupBox _grpCreate = null!;
        private Label _lblProfileName = null!;
        private TextBox _txtProfileName = null!;
        private Button _btnSaveProfile = null!;
        private Button _btnAddProfile = null!;
        private Label _lblInfoShared = null!;

        private GroupBox _grpProfiles = null!;
        private ListBox _lstProfiles = null!;
        private Label _lblProfilesPath = null!;
        private Label _lblTokenInfo = null!;

        private Button _btnLaunch = null!;
        private Button _btnSetDefault = null!;
        private Button _btnManageProjects = null!;
        private Button _btnRefreshToken = null!;
        private Button _btnShortcut = null!;
        private Button _btnDelete = null!;
        private Button _btnExportToken = null!;
        private Button _btnImportToken = null!;
        private Button _btnRemoteControl = null!;
        private Button _btnRcToggle = null!;
        private ComboBox _cbPermissionPreset = null!;
        private CheckBox _chkVerbose = null!;
        private ComboBox _cbConvWidth = null!;
        private CheckBox _chkContextIndicator = null!;
        private NotifyIcon _trayIcon = null!;
        private bool _forceExit = false;
        private bool _isUpdatingPresetCombo = false;
        private readonly ToolTip _toolTip = new();
        private DateTime _lastAutoSyncUtc = DateTime.UtcNow;
        private bool _isModalOpen = false;

        public MainForm()
        {
            RemoteControlService.Initialize();
            InitializeComponent();
            InitializeTrayIcon();
            LoadProfiles();
            UpdateLocalizedTexts();
            UpdateRcButtons();
            UpdatePowerKeepAwake();
            RemoteControlService.StatusChanged += OnRemoteControlStatusChanged;
            Activated += (s, e) => OnFormActivated();
            Shown += (s, e) =>
            {
                if (AntigravityCore.GetRcAutoStartConfig())
                {
                    System.Threading.Tasks.Task.Run(RemoteControlService.StartAllEnabled);
                }
            };
            FormClosing += OnMainFormClosing;
        }

        private int Dpi(int px) => (int)Math.Round(px * (DeviceDpi / 96.0f));

        private static Button CreateUniformButton(
            string text,
            int height,
            Color backColor,
            Color foreColor,
            Color borderColor,
            Color hoverBackColor,
            bool bold = false,
            Padding? margin = null)
        {
            var btn = new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                Height = height,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                BackColor = backColor,
                ForeColor = foreColor,
                Font = new Font("Segoe UI", 9F, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point),
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = margin ?? Padding.Empty
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = borderColor;
            btn.FlatAppearance.MouseOverBackColor = hoverBackColor;
            return btn;
        }

        private void InitializeComponent()
        {
            Size = new Size(Dpi(580), Dpi(756));
            MinimumSize = new Size(Dpi(520), Dpi(610));
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(247, 248, 250);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            string iconPath = Path.Combine(AntigravityCore.BaseDir, "icon.ico");
            if (!File.Exists(iconPath))
            {
                iconPath = Path.Combine(AntigravityCore.BaseDir, "..", "..", "icon.ico");
            }
            if (File.Exists(iconPath))
            {
                try { Icon = new Icon(iconPath); } catch { }
            }

            var rootPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(Dpi(10), Dpi(6), Dpi(10), Dpi(10)),
                RowCount = 4,
                ColumnCount = 1,
                BackColor = Color.Transparent
            };
            rootPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // 0: Language + GitHub
            rootPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // 1: Create Profile
            rootPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // 2: Profiles List
            rootPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // 3: Options & Action Buttons

            // 1. Top Header: Language Selector + GitHub Link Button
            var topHeaderPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, Dpi(3)),
                Padding = Padding.Empty
            };
            topHeaderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            topHeaderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var langPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                WrapContents = false,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            var lblLang = new Label
            {
                Text = "Language / Idioma:",
                AutoSize = true,
                Padding = new Padding(0, Dpi(4), Dpi(6), 0),
                Margin = Padding.Empty
            };
            _cbLanguage = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = Dpi(135),
                Margin = new Padding(0, Dpi(1), 0, 0)
            };
            foreach (var kvp in Localization.LanguageOptions)
            {
                _cbLanguage.Items.Add(kvp.Key);
            }
            var currentKey = Localization.LanguageOptions.FirstOrDefault(x => x.Value == Localization.CurrentLanguage).Key ?? "English";
            _cbLanguage.SelectedItem = currentKey;
            _cbLanguage.SelectedIndexChanged += OnLanguageChanged;

            langPanel.Controls.Add(lblLang);
            langPanel.Controls.Add(_cbLanguage);

            var headerRightPanel = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Anchor = AnchorStyles.Right | AnchorStyles.Top,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            _btnSyncRefresh = new Button
            {
                Text = "↻ " + Localization.T("btn_sync_refresh"),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(9, 105, 218),
                Height = Dpi(26),
                AutoSize = true,
                MinimumSize = new Size(Dpi(110), Dpi(26)),
                Padding = new Padding(Dpi(8), 0, Dpi(8), 0),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _btnSyncRefresh.FlatAppearance.BorderColor = Color.FromArgb(208, 215, 222);
            _btnSyncRefresh.FlatAppearance.BorderSize = 1;
            _btnSyncRefresh.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 246, 255);
            _btnSyncRefresh.Click += OnSyncRefreshClick;
            _toolTip.SetToolTip(_btnSyncRefresh, "Sync newly created projects across all profiles and refresh quota vault");

            _btnGitHub = new Button
            {
                Text = "GitHub",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(36, 41, 47),
                Height = Dpi(26),
                Width = Dpi(90),
                Cursor = Cursors.Hand,
                Margin = Padding.Empty,
                Padding = new Padding(Dpi(18), 0, 0, 0)
            };
            _btnGitHub.FlatAppearance.BorderColor = Color.FromArgb(208, 215, 222);
            _btnGitHub.FlatAppearance.BorderSize = 1;
            _btnGitHub.FlatAppearance.MouseOverBackColor = Color.FromArgb(243, 244, 246);
            _btnGitHub.Paint += (s, pe) =>
            {
                pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                pe.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                pe.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

                float dpiScale = pe.Graphics.DpiX / 96.0f;
                int iconTargetSize = dpiScale > 1.25f ? (int)Math.Round(16.0f * dpiScale) : 16;
                var icon = LoadGitHubIcon(dpiScale > 1.25f);
                if (icon != null)
                {
                    int x = Math.Max(7, (int)Math.Round(8.0f * dpiScale));
                    int y = (_btnGitHub.ClientSize.Height - iconTargetSize) / 2;
                    pe.Graphics.DrawImage(icon, new Rectangle(x, y, iconTargetSize, iconTargetSize));
                }
            };
            _btnGitHub.Click += (s, e) =>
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

            headerRightPanel.Controls.Add(_btnSyncRefresh);
            headerRightPanel.Controls.Add(_btnGitHub);
            topHeaderPanel.Controls.Add(langPanel, 0, 0);
            topHeaderPanel.Controls.Add(headerRightPanel, 1, 0);
            rootPanel.Controls.Add(topHeaderPanel, 0, 0);

            // 2. Create Profile GroupBox (compact top padding)
            _grpCreate = new GroupBox
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                Padding = new Padding(Dpi(10), Dpi(4), Dpi(10), Dpi(6)),
                Margin = new Padding(0, 0, 0, Dpi(4))
            };
            var createLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                ColumnCount = 4,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            createLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            createLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            createLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Dpi(75)));
            createLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Dpi(75)));

            _lblProfileName = new Label
            {
                Text = Localization.T("lbl_nome"),
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _txtProfileName = new TextBox
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, Dpi(1), Dpi(6), Dpi(1))
            };
            _txtProfileName.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    string? cur = GetSelectedProfileName();
                    string text = _txtProfileName.Text.Trim();
                    if (!string.IsNullOrEmpty(cur) && !string.Equals(cur, text, StringComparison.OrdinalIgnoreCase) && Directory.Exists(Path.Combine(AntigravityCore.ProfilesDir, cur)))
                    {
                        OnSaveProfileClick(s, e);
                    }
                    else
                    {
                        OnAddProfileClick(s, e);
                    }
                    e.SuppressKeyPress = true;
                }
            };

            _btnSaveProfile = CreateUniformButton(
                Localization.T("btn_save"),
                Dpi(25),
                Color.White,
                Color.FromArgb(31, 35, 40),
                Color.FromArgb(208, 215, 222),
                Color.FromArgb(243, 244, 246),
                bold: false,
                margin: new Padding(0, 0, Dpi(6), 0));
            _btnSaveProfile.Click += OnSaveProfileClick;

            _btnAddProfile = CreateUniformButton(
                Localization.T("btn_add"),
                Dpi(25),
                Color.White,
                Color.FromArgb(31, 35, 40),
                Color.FromArgb(208, 215, 222),
                Color.FromArgb(243, 244, 246),
                bold: false,
                margin: Padding.Empty);
            _btnAddProfile.Click += OnAddProfileClick;

            _lblInfoShared = new Label
            {
                Text = Localization.T("info_default_shared"),
                Font = new Font("Segoe UI", 8F, FontStyle.Italic),
                ForeColor = Color.DimGray,
                AutoSize = true,
                Margin = new Padding(0, Dpi(4), 0, 0)
            };

            createLayout.Controls.Add(_lblProfileName, 0, 0);
            createLayout.Controls.Add(_txtProfileName, 1, 0);
            createLayout.Controls.Add(_btnSaveProfile, 2, 0);
            createLayout.Controls.Add(_btnAddProfile, 3, 0);
            createLayout.Controls.Add(_lblInfoShared, 0, 1);
            createLayout.SetColumnSpan(_lblInfoShared, 4);
            _grpCreate.Controls.Add(createLayout);
            rootPanel.Controls.Add(_grpCreate, 0, 1);

            // 3. Profiles List GroupBox (expanded vertical space)
            _grpProfiles = new GroupBox
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(Dpi(10), Dpi(6), Dpi(10), Dpi(8)),
                Margin = new Padding(0, 0, 0, Dpi(6))
            };
            var profilesLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            profilesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            profilesLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            profilesLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _lstProfiles = new ListBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point),
                IntegralHeight = false,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = Dpi(26),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                Margin = Padding.Empty
            };
            _lstProfiles.DrawItem += OnDrawProfileItem;
            _lstProfiles.DoubleClick += (s, e) => OnLaunchProfileClick(s, e);
            _lstProfiles.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Right)
                {
                    int idx = _lstProfiles.IndexFromPoint(e.Location);
                    if (idx >= 0) _lstProfiles.SelectedIndex = idx;
                }
            };
            _lstProfiles.ContextMenuStrip = BuildProfileContextMenu();
            _lstProfiles.SelectedIndexChanged += (s, e) =>
            {
                string? sel = GetSelectedProfileName();
                if (!string.IsNullOrEmpty(sel))
                {
                    _txtProfileName.Text = sel;
                }
                UpdateSelectedProfileTokenInfo();
                UpdateRcButtons();
            };
            profilesLayout.Controls.Add(_lstProfiles, 0, 0);

            // Token info status bar
            _lblTokenInfo = new Label
            {
                Text = "Account: Select a profile...",
                AutoSize = false,
                AutoEllipsis = true,
                Dock = DockStyle.Fill,
                Height = Dpi(20),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Color.DarkSlateGray,
                Margin = new Padding(0, Dpi(5), 0, Dpi(1))
            };
            profilesLayout.Controls.Add(_lblTokenInfo, 0, 1);

            // Profiles directory location bar
            var dirPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                Height = Dpi(20),
                ColumnCount = 3,
                Margin = new Padding(0, Dpi(1), 0, 0),
                Padding = Padding.Empty
            };
            dirPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            dirPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            dirPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var lblDir = new Label
            {
                Text = "Path:",
                AutoSize = true,
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.Gray,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, Dpi(4), 0)
            };
            _lblProfilesPath = new Label
            {
                Text = AntigravityCore.ProfilesDir,
                AutoEllipsis = true,
                AutoSize = false,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.DarkSlateGray,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty
            };
            var lnkChange = new LinkLabel
            {
                Text = "Change...",
                AutoSize = true,
                Font = new Font("Segoe UI", 8F),
                Anchor = AnchorStyles.Right,
                Margin = new Padding(Dpi(6), 0, 0, 0)
            };
            lnkChange.LinkClicked += OnChangeProfilesFolder;

            _toolTip.SetToolTip(_lblProfilesPath, AntigravityCore.ProfilesDir);
            _toolTip.SetToolTip(lblDir, AntigravityCore.ProfilesDir);

            dirPanel.Controls.Add(lblDir, 0, 0);
            dirPanel.Controls.Add(_lblProfilesPath, 1, 0);
            dirPanel.Controls.Add(lnkChange, 2, 0);
            profilesLayout.Controls.Add(dirPanel, 0, 2);

            _grpProfiles.Controls.Add(profilesLayout);
            rootPanel.Controls.Add(_grpProfiles, 0, 2);

            // 4. Options & Uniform 2-Column Action Grid
            var bottomPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                RowCount = 2,
                ColumnCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            bottomPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bottomPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _chkVerbose = new CheckBox
            {
                Text = Localization.T("chk_verbose"),
                AutoSize = true,
                Checked = AntigravityCore.GetVerboseModeConfig(),
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                Margin = new Padding(Dpi(2), 0, 0, Dpi(4))
            };
            _chkVerbose.CheckedChanged += OnVerboseModeChanged;

            var chatLayoutPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = new Padding(Dpi(2), 0, 0, Dpi(6)),
                Padding = Padding.Empty
            };

            var lblConvWidth = new Label
            {
                Text = "Conversation width:",
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                Margin = new Padding(0, Dpi(4), Dpi(4), 0)
            };

            _cbConvWidth = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = Dpi(92),
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                Margin = new Padding(0, 0, Dpi(12), 0)
            };
            _cbConvWidth.Items.AddRange(new object[] { "Narrow", "Default", "Wide", "Fill" });
            string curWidth = AntigravityCore.GetConversationWidthConfig();
            _cbConvWidth.SelectedIndex = curWidth switch
            {
                "CONVERSATION_WIDTH_NARROW" => 0,
                "CONVERSATION_WIDTH_DEFAULT" => 1,
                "CONVERSATION_WIDTH_FILL" => 3,
                _ => 2
            };
            _cbConvWidth.SelectedIndexChanged += (s, e) =>
            {
                string val = _cbConvWidth.SelectedIndex switch
                {
                    0 => "CONVERSATION_WIDTH_NARROW",
                    1 => "CONVERSATION_WIDTH_DEFAULT",
                    3 => "CONVERSATION_WIDTH_FILL",
                    _ => "CONVERSATION_WIDTH_WIDE"
                };
                AntigravityCore.SetConversationWidthConfig(val);
            };

            _chkContextIndicator = new CheckBox
            {
                Text = "Context && quota indicator",
                AutoSize = true,
                Checked = AntigravityCore.GetContextQuotaIndicatorConfig(),
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                Margin = new Padding(0, Dpi(3), 0, 0)
            };
            _chkContextIndicator.CheckedChanged += (s, e) =>
            {
                AntigravityCore.SetContextQuotaIndicatorConfig(_chkContextIndicator.Checked);
            };

            chatLayoutPanel.Controls.Add(lblConvWidth);
            chatLayoutPanel.Controls.Add(_cbConvWidth);
            chatLayoutPanel.Controls.Add(_chkContextIndicator);

            var permPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = new Padding(Dpi(2), 0, 0, Dpi(6)),
                Padding = Padding.Empty
            };
            permPanel.Controls.Add(new Label
            {
                Text = "Default permissions:",
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                Margin = new Padding(0, Dpi(4), Dpi(4), 0)
            });
            _cbPermissionPreset = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = Dpi(172),
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                Margin = new Padding(0, 0, Dpi(8), 0)
            };
            _cbPermissionPreset.Items.AddRange(new object[]
            {
                "Turbo (All profiles)",
                "Auto (Sandboxed)",
                "Request Review"
            });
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
            var lblPermHint = new Label
            {
                Text = "⚠ Turbo = full access",
                AutoSize = true,
                ForeColor = Color.FromArgb(154, 103, 0),
                Font = new Font("Segoe UI", 8.2F, FontStyle.Regular),
                Margin = new Padding(0, Dpi(5), 0, 0)
            };
            _cbPermissionPreset.SelectedIndexChanged += (_, _) =>
            {
                lblPermHint.Visible = _cbPermissionPreset.SelectedIndex == 0;
            };
            lblPermHint.Visible = _cbPermissionPreset.SelectedIndex == 0;
            permPanel.Controls.Add(_cbPermissionPreset);
            permPanel.Controls.Add(lblPermHint);

            bottomPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var optionsStack = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            optionsStack.Controls.Add(_chkVerbose);
            optionsStack.Controls.Add(chatLayoutPanel);
            optionsStack.Controls.Add(permPanel);

            var btnGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 5,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            btnGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            btnGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            btnGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            btnGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            btnGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            btnGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            btnGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            int btnHeight = Dpi(34);
            int colGap = Dpi(4);
            int rowGap = Dpi(6);

            _btnLaunch = CreateUniformButton(
                Localization.T("btn_abrir"),
                btnHeight,
                Color.FromArgb(9, 105, 218),
                Color.White,
                Color.FromArgb(8, 90, 190),
                Color.FromArgb(7, 88, 188),
                bold: true,
                margin: new Padding(0, 0, colGap, rowGap));
            _btnLaunch.Click += OnLaunchProfileClick;

            _btnSetDefault = CreateUniformButton(
                Localization.T("btn_set_default"),
                btnHeight,
                Color.White,
                Color.FromArgb(146, 94, 0),
                Color.FromArgb(224, 198, 124),
                Color.FromArgb(255, 250, 235),
                bold: true,
                margin: new Padding(colGap, 0, 0, rowGap));
            _btnSetDefault.Click += OnSetDefaultClick;

            _btnManageProjects = CreateUniformButton(
                Localization.T("btn_proj"),
                btnHeight,
                Color.White,
                Color.FromArgb(31, 35, 40),
                Color.FromArgb(208, 215, 222),
                Color.FromArgb(243, 244, 246),
                bold: false,
                margin: new Padding(0, 0, colGap, rowGap));
            _btnManageProjects.Click += OnManageProjectsClick;

            _btnRefreshToken = CreateUniformButton(
                "↻ " + Localization.T("btn_refresh_token"),
                btnHeight,
                Color.White,
                Color.FromArgb(31, 35, 40),
                Color.FromArgb(208, 215, 222),
                Color.FromArgb(243, 244, 246),
                bold: false,
                margin: new Padding(colGap, 0, 0, rowGap));
            _btnRefreshToken.Click += OnRefreshTokenClick;

            _btnShortcut = CreateUniformButton(
                Localization.T("btn_atalho"),
                btnHeight,
                Color.White,
                Color.FromArgb(31, 35, 40),
                Color.FromArgb(208, 215, 222),
                Color.FromArgb(243, 244, 246),
                bold: false,
                margin: new Padding(0, 0, colGap, rowGap));
            _btnShortcut.Click += OnCreateShortcutClick;

            _btnDelete = CreateUniformButton(
                Localization.T("btn_del"),
                btnHeight,
                Color.White,
                Color.FromArgb(207, 34, 46),
                Color.FromArgb(238, 195, 200),
                Color.FromArgb(255, 240, 242),
                bold: false,
                margin: new Padding(colGap, 0, 0, rowGap));
            _btnDelete.Click += OnDeleteProfileClick;

            _btnExportToken = CreateUniformButton(
                "↑ " + Localization.T("btn_export_token"),
                btnHeight,
                Color.White,
                Color.FromArgb(31, 35, 40),
                Color.FromArgb(208, 215, 222),
                Color.FromArgb(243, 244, 246),
                bold: false,
                margin: new Padding(0, 0, colGap, rowGap));
            _btnExportToken.Click += OnExportTokenClick;
            _toolTip.SetToolTip(_btnExportToken, "Export selected profile, all profiles, or default IDE session token to JSON");

            _btnImportToken = CreateUniformButton(
                "↓ " + Localization.T("btn_import_token"),
                btnHeight,
                Color.White,
                Color.FromArgb(16, 124, 65),
                Color.FromArgb(160, 210, 175),
                Color.FromArgb(240, 250, 244),
                bold: false,
                margin: new Padding(colGap, 0, 0, rowGap));
            _btnImportToken.Click += OnImportTokenClick;
            _toolTip.SetToolTip(_btnImportToken, "Import session token JSON to skip browser login (deduplicates by email)");

            _btnRemoteControl = CreateUniformButton(
                "Remote Control…",
                btnHeight,
                Color.White,
                Color.FromArgb(9, 105, 218),
                Color.FromArgb(160, 200, 245),
                Color.FromArgb(235, 245, 255),
                bold: true,
                margin: new Padding(0, 0, colGap, 0));
            _btnRemoteControl.Click += OnOpenRemoteControlClick;
            _toolTip.SetToolTip(_btnRemoteControl, "Manage headless Remote Control hosts across all profiles (~140 MB private RAM/profile, static link)");

            _btnRcToggle = CreateUniformButton(
                "▶ Start RC",
                btnHeight,
                Color.White,
                Color.FromArgb(26, 127, 55),
                Color.FromArgb(160, 210, 175),
                Color.FromArgb(240, 250, 244),
                bold: false,
                margin: new Padding(colGap, 0, 0, 0));
            _btnRcToggle.Click += OnToggleSelectedRcClick;
            _toolTip.SetToolTip(_btnRcToggle, "Start or stop headless Remote Control for the selected profile");

            btnGrid.Controls.Add(_btnLaunch, 0, 0);
            btnGrid.Controls.Add(_btnSetDefault, 1, 0);
            btnGrid.Controls.Add(_btnManageProjects, 0, 1);
            btnGrid.Controls.Add(_btnRefreshToken, 1, 1);
            btnGrid.Controls.Add(_btnShortcut, 0, 2);
            btnGrid.Controls.Add(_btnDelete, 1, 2);
            btnGrid.Controls.Add(_btnExportToken, 0, 3);
            btnGrid.Controls.Add(_btnImportToken, 1, 3);
            btnGrid.Controls.Add(_btnRemoteControl, 0, 4);
            btnGrid.Controls.Add(_btnRcToggle, 1, 4);

            bottomPanel.Controls.Add(optionsStack, 0, 0);
            bottomPanel.Controls.Add(btnGrid, 0, 1);
            rootPanel.Controls.Add(bottomPanel, 0, 3);

            Controls.Add(rootPanel);
        }

        private static Image? _githubIcon16;
        private static Image? _githubIcon32;

        private Image? LoadGitHubIcon(bool highDpi = false)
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
            string[] candidates = [
                Path.Combine(AntigravityCore.BaseDir, fileName),
                Path.Combine(AntigravityCore.BaseDir, "..", "..", fileName),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName)
            ];
            foreach (var path in candidates)
            {
                if (File.Exists(path))
                {
                    try { return Image.FromFile(path); } catch { }
                }
            }
            return null;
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

        private void LoadProfiles(string? selectName = null)
        {
            string? selectedName = selectName ?? GetSelectedProfileName();
            _lstProfiles.BeginUpdate();
            _lstProfiles.Items.Clear();

            var profiles = AntigravityCore.GetProfiles();
            int selectedIndex = -1;

            for (int i = 0; i < profiles.Count; i++)
            {
                var p = profiles[i];
                bool isActive = VaultBridge.IsProfileActiveInIde(p.Name, p.Path);
                string defaultBadge = isActive ? "  " + Localization.T("badge_default") : "";
                string display = $"{p.Name}{defaultBadge}  ({p.ProjectCount} {Localization.T("projetos_sufixo")})";
                _lstProfiles.Items.Add(display);

                if (selectedName != null && p.Name.Equals(selectedName, StringComparison.OrdinalIgnoreCase))
                {
                    selectedIndex = i;
                }
            }

            if (selectedIndex >= 0)
            {
                _lstProfiles.SelectedIndex = selectedIndex;
            }
            else if (_lstProfiles.Items.Count > 0)
            {
                _lstProfiles.SelectedIndex = 0;
            }

            _lstProfiles.EndUpdate();
            UpdateSelectedProfileTokenInfo();
        }

        private void OnDrawProfileItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _lstProfiles.Items.Count) return;

            string text = _lstProfiles.Items[e.Index]?.ToString() ?? "";
            bool isDefault = text.Contains(Localization.T("badge_default")) || text.Contains("★");
            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            // Soft-tinted selection background or alternating rows
            Color bgColor;
            if (isSelected)
            {
                bgColor = isDefault ? Color.FromArgb(235, 248, 238) : Color.FromArgb(235, 245, 255);
            }
            else
            {
                bgColor = e.Index % 2 == 0 ? Color.White : Color.FromArgb(250, 252, 255);
            }

            using (var bgBrush = new SolidBrush(bgColor))
            {
                e.Graphics.FillRectangle(bgBrush, e.Bounds);
            }

            // Selection border
            if (isSelected)
            {
                Color borderColor = isDefault ? Color.FromArgb(140, 210, 160) : Color.FromArgb(160, 200, 245);
                using var pen = new Pen(borderColor);
                e.Graphics.DrawRectangle(pen, e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1);
            }

            // Default profile in Green, rest of profiles in Blue
            Color textColor = isDefault ? Color.FromArgb(16, 124, 65) : Color.FromArgb(9, 105, 218);
            using var font = new Font(e.Font ?? _lstProfiles.Font, isDefault ? FontStyle.Bold : FontStyle.Regular);

            // Check Remote Control badge for right edge (crisp rounded pill, no jagged unicode glyphs)
            string? rowName = ExtractProfileNameFromDisplay(text);
            string badgeText = "";
            Color badgeFg = Color.Gray;
            Color badgeBg = Color.Transparent;
            Color badgeBorder = Color.Transparent;
            int badgeReserve = 0;

            if (!string.IsNullOrEmpty(rowName))
            {
                var snap = RemoteControlService.GetSnapshot(rowName, forceDesktopRefresh: false, allowProcessScan: false);
                if (snap.State is RcRuntimeState.Connected or RcRuntimeState.RunningAttached)
                {
                    badgeText = "● RC Live";
                    badgeFg = Color.FromArgb(21, 128, 61);
                    badgeBg = Color.FromArgb(220, 252, 231);
                    badgeBorder = Color.FromArgb(134, 239, 172);
                }
                else if (snap.State == RcRuntimeState.Starting)
                {
                    badgeText = "● Starting";
                    badgeFg = Color.FromArgb(29, 78, 216);
                    badgeBg = Color.FromArgb(219, 234, 254);
                    badgeBorder = Color.FromArgb(147, 197, 253);
                }
                else if (snap.State == RcRuntimeState.Reconnecting)
                {
                    badgeText = "● Retrying";
                    badgeFg = Color.FromArgb(180, 83, 9);
                    badgeBg = Color.FromArgb(254, 243, 199);
                    badgeBorder = Color.FromArgb(252, 211, 77);
                }
                else if (snap.State == RcRuntimeState.RunningDesktopApp)
                {
                    badgeText = snap.EnabledInConfig ? "● App RC" : "● App";
                    badgeFg = Color.FromArgb(3, 105, 161);
                    badgeBg = Color.FromArgb(224, 242, 254);
                    badgeBorder = Color.FromArgb(125, 211, 252);
                }
                else if (snap.State == RcRuntimeState.AuthError)
                {
                    badgeText = "● Auth Err";
                    badgeFg = Color.FromArgb(185, 28, 28);
                    badgeBg = Color.FromArgb(254, 226, 226);
                    badgeBorder = Color.FromArgb(252, 165, 165);
                }
                else if (snap.State == RcRuntimeState.Error)
                {
                    badgeText = "● RC Err";
                    badgeFg = Color.FromArgb(185, 28, 28);
                    badgeBg = Color.FromArgb(254, 226, 226);
                    badgeBorder = Color.FromArgb(252, 165, 165);
                }
                else if (snap.EnabledInConfig)
                {
                    badgeText = "○ RC Off";
                    badgeFg = Color.FromArgb(71, 85, 105);
                    badgeBg = Color.FromArgb(241, 245, 249);
                    badgeBorder = Color.FromArgb(203, 213, 225);
                }
            }

            if (!string.IsNullOrEmpty(badgeText))
            {
                using var badgeFont = new Font("Segoe UI", 7.8F, FontStyle.Bold);
                var sz = TextRenderer.MeasureText(e.Graphics, badgeText, badgeFont, Size.Empty, TextFormatFlags.NoPadding);
                int bw = sz.Width + Dpi(14);
                int bh = Math.Min(e.Bounds.Height - Dpi(6), Dpi(19));
                int bx = e.Bounds.Right - bw - Dpi(6);
                int by = e.Bounds.Y + (e.Bounds.Height - bh) / 2;
                var bRect = new Rectangle(bx, by, bw, bh);
                using var path = CreateRoundedRectPath(bRect, bh / 2);
                var oldSmooth = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var bBrush = new SolidBrush(badgeBg))
                    e.Graphics.FillPath(bBrush, path);
                using (var bPen = new Pen(badgeBorder, 1f))
                    e.Graphics.DrawPath(bPen, path);
                e.Graphics.SmoothingMode = oldSmooth;
                TextRenderer.DrawText(e.Graphics, badgeText, badgeFont, bRect, badgeFg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                badgeReserve = bw + Dpi(10);
            }

            var textRect = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, Math.Max(40, e.Bounds.Width - 12 - badgeReserve), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, text, font, textRect, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        private static GraphicsPath CreateRoundedRectPath(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = Math.Max(2, radius * 2);
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static string? ExtractProfileNameFromDisplay(string item)
        {
            if (string.IsNullOrEmpty(item)) return null;
            int idx = item.IndexOf("  (");
            string namePart = idx > 0 ? item.Substring(0, idx) : item;
            int badgeIdx = namePart.IndexOf("  ⭐");
            if (badgeIdx > 0) namePart = namePart.Substring(0, badgeIdx);
            return namePart.Trim();
        }

        private void UpdateSelectedProfileTokenInfo()
        {
            string? name = GetSelectedProfileName();
            if (string.IsNullOrEmpty(name))
            {
                _lblTokenInfo.Text = "● Account: No profile selected";
                _lblTokenInfo.ForeColor = Color.Gray;
                _btnRefreshToken.Enabled = false;
                _btnSetDefault.Enabled = false;
                return;
            }

            _btnRefreshToken.Enabled = true;
            _btnSetDefault.Enabled = true;
            string profilePath = Path.Combine(AntigravityCore.ProfilesDir, name);
            var (email, hasToken, isExpired, expiryText) = TokenService.GetTokenSummary(profilePath);

            bool isActive = VaultBridge.IsProfileActiveInIde(name, profilePath);
            string activeTag = isActive ? "  •  " + Localization.T("badge_default") : "";

            // For default show in Green, rest of profiles in Blue
            Color activeColor = isActive ? Color.FromArgb(16, 124, 65) : Color.FromArgb(9, 105, 218);
            var rcSnap = RemoteControlService.GetSnapshot(name, forceDesktopRefresh: false, allowProcessScan: false);
            string rcTag = rcSnap.EnabledInConfig || rcSnap.IsLiveAnywhere
                ? $"  •  RC: {rcSnap.Hostname}"
                : "";

            if (!hasToken)
            {
                _lblTokenInfo.Text = $"○ Account: None linked (click Refresh Token to sign in){activeTag}";
                _lblTokenInfo.ForeColor = activeColor;
            }
            else if (isExpired)
            {
                _lblTokenInfo.Text = $"● {email}  •  Status: Expired (click Refresh Token){activeTag}{rcTag}";
                _lblTokenInfo.ForeColor = Color.FromArgb(190, 70, 0);
            }
            else
            {
                _lblTokenInfo.Text = $"● {email}  •  Status: {expiryText}{activeTag}{rcTag}";
                _lblTokenInfo.ForeColor = activeColor;
            }
            _toolTip.SetToolTip(_lblTokenInfo, _lblTokenInfo.Text);
        }

        private string? GetSelectedProfileName()
        {
            if (_lstProfiles.SelectedIndex < 0) return null;
            string item = _lstProfiles.SelectedItem?.ToString() ?? "";
            return ExtractProfileNameFromDisplay(item);
        }

        private void OnLanguageChanged(object? sender, EventArgs e)
        {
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
            _btnSyncRefresh.Text = "↻ " + Localization.T("btn_sync_refresh");
            _grpCreate.Text = Localization.T("frame_create");
            _lblProfileName.Text = Localization.T("lbl_nome");
            _btnSaveProfile.Text = Localization.T("btn_save");
            _btnAddProfile.Text = Localization.T("btn_add");
            _lblInfoShared.Text = Localization.T("info_default_shared");
            _grpProfiles.Text = Localization.T("frame_perfis");
            _chkVerbose.Text = Localization.T("chk_verbose");
            _btnLaunch.Text = Localization.T("btn_abrir");
            _btnSetDefault.Text = Localization.T("btn_set_default");
            _btnManageProjects.Text = Localization.T("btn_proj");
            _btnRefreshToken.Text = "↻ " + Localization.T("btn_refresh_token");
            _btnShortcut.Text = Localization.T("btn_atalho");
            _btnDelete.Text = Localization.T("btn_del");
            _btnExportToken.Text = "↑ " + Localization.T("btn_export_token");
            _btnImportToken.Text = "↓ " + Localization.T("btn_import_token");
            UpdateRcButtons();
        }

        private void OnPermissionPresetChanged(object? sender, EventArgs e)
        {
            if (_isUpdatingPresetCombo) return;
            string preset = _cbPermissionPreset.SelectedIndex switch
            {
                1 => AntigravityCore.PresetAuto,
                2 => AntigravityCore.PresetRequestReview,
                _ => AntigravityCore.PresetTurbo
            };
            AntigravityCore.SetPermissionPresetConfig(preset, resetProjectOverrides: true);
        }

        private ContextMenuStrip BuildProfileContextMenu()
        {
            var menu = new ContextMenuStrip();
            var itemLaunch = new ToolStripMenuItem("Launch Desktop App");
            itemLaunch.Click += (s, e) => OnLaunchProfileClick(s, e);
            var itemRcToggle = new ToolStripMenuItem("Start / Stop Headless RC");
            itemRcToggle.Click += OnToggleSelectedRcClick;
            var itemRcMgr = new ToolStripMenuItem("Remote Control Manager…");
            itemRcMgr.Click += OnOpenRemoteControlClick;
            menu.Items.AddRange(new ToolStripItem[] { itemLaunch, itemRcToggle, new ToolStripSeparator(), itemRcMgr });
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

            var menu = new ContextMenuStrip();
            var itemOpen = new ToolStripMenuItem("Open AgVerse");
            itemOpen.Click += (_, _) => ShowFromTray();
            var itemStartAll = new ToolStripMenuItem("Start All Enabled RC");
            itemStartAll.Click += (_, _) => System.Threading.Tasks.Task.Run(RemoteControlService.StartAllEnabled);
            var itemStopAll = new ToolStripMenuItem("Stop All Headless RC");
            itemStopAll.Click += (_, _) => System.Threading.Tasks.Task.Run(RemoteControlService.StopAll);
            var itemExitKeep = new ToolStripMenuItem("Exit (Keep RC Running)");
            itemExitKeep.Click += (_, _) => { _forceExit = true; _trayIcon.Visible = false; Close(); };
            var itemExitStop = new ToolStripMenuItem("Exit (Stop All RC)");
            itemExitStop.Click += (_, _) => { RemoteControlService.StopAll(); _forceExit = true; _trayIcon.Visible = false; Close(); };

            menu.Items.AddRange(new ToolStripItem[]
            {
                itemOpen,
                new ToolStripSeparator(),
                itemStartAll,
                itemStopAll,
                new ToolStripSeparator(),
                itemExitKeep,
                itemExitStop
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
            UpdateRcButtons();
            _lstProfiles.Invalidate();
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
                    UpdateRcButtons();
                    UpdatePowerKeepAwake();
                    UpdateSelectedProfileTokenInfo();
                    _lstProfiles.Invalidate();
                    if (_trayIcon.Visible)
                    {
                        int n = RemoteControlService.ActiveCount;
                        _trayIcon.Text = n > 0 ? $"AgVerse ({n} RC host{(n == 1 ? "" : "s")} live)" : "AgVerse";
                    }
                }));
            }
            catch { }
        }

        private void UpdateRcButtons()
        {
            if (_btnRemoteControl == null || _btnRcToggle == null) return;
            var names = AntigravityCore.GetProfiles(syncVault: false).Select(p => p.Name).ToList();
            System.Threading.Tasks.Task.Run(() => RemoteControlService.RefreshDesktopAppCache(false));
            int live = RemoteControlService.TotalLiveCount(names);
            _btnRemoteControl.Text = live > 0 ? $"Remote Control ({live})…" : "Remote Control…";

            string? sel = GetSelectedProfileName();
            if (string.IsNullOrEmpty(sel))
            {
                _btnRcToggle.Enabled = false;
                _btnRcToggle.Text = "▶ Start RC";
                return;
            }

            var snap = RemoteControlService.GetSnapshot(sel);
            if (snap.IsRunning)
            {
                _btnRcToggle.Enabled = true;
                _btnRcToggle.Text = "■ Stop RC";
                _btnRcToggle.ForeColor = Color.FromArgb(207, 34, 46);
                _btnRcToggle.FlatAppearance.BorderColor = Color.FromArgb(238, 195, 200);
                _btnRcToggle.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 240, 242);
            }
            else if (snap.State == RcRuntimeState.RunningDesktopApp)
            {
                _btnRcToggle.Enabled = false;
                _btnRcToggle.Text = "● Live in App";
                _btnRcToggle.ForeColor = Color.FromArgb(2, 132, 199);
                _btnRcToggle.FlatAppearance.BorderColor = Color.FromArgb(160, 200, 245);
                _btnRcToggle.FlatAppearance.MouseOverBackColor = Color.White;
            }
            else
            {
                _btnRcToggle.Enabled = true;
                _btnRcToggle.Text = "▶ Start RC";
                _btnRcToggle.ForeColor = Color.FromArgb(26, 127, 55);
                _btnRcToggle.FlatAppearance.BorderColor = Color.FromArgb(160, 210, 175);
                _btnRcToggle.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 250, 244);
            }
        }

        private void OnOpenRemoteControlClick(object? sender, EventArgs e)
        {
            _isModalOpen = true;
            try
            {
                using var dlg = new RemoteControlForm { Owner = this };
                dlg.ShowDialog(this);
                UpdateRcButtons();
                UpdatePowerKeepAwake();
                UpdateSelectedProfileTokenInfo();
                _lstProfiles.Invalidate();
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

            var snap = RemoteControlService.GetSnapshot(sel);
            _btnRcToggle.Enabled = false;
            if (snap.IsRunning)
            {
                await System.Threading.Tasks.Task.Run(() => RemoteControlService.StopProfile(sel));
            }
            else
            {
                var (ok, msg) = await System.Threading.Tasks.Task.Run(() => RemoteControlService.StartProfile(sel));
                if (!ok)
                {
                    MessageBox.Show(this, msg, "Remote Control", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            UpdateRcButtons();
            UpdateSelectedProfileTokenInfo();
            _lstProfiles.Invalidate();
        }

        private void OnFormActivated()
        {
            if (_isModalOpen) return;

            if ((DateTime.UtcNow - _lastAutoSyncUtc).TotalSeconds >= 3)
            {
                _lastAutoSyncUtc = DateTime.UtcNow;
                var syncRes = AntigravityCore.SyncAllProfiles();
                var latest = AntigravityCore.GetProfiles(syncVault: false);

                if (syncRes.FilesCopied > 0 || syncRes.FilesRemoved > 0 || latest.Count != _lstProfiles.Items.Count)
                {
                    LoadProfiles();
                    return;
                }
            }

            UpdateSelectedProfileTokenInfo();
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
                LoadProfiles();
                UpdateSelectedProfileTokenInfo();
                MessageBox.Show(this, Localization.T("msg_default_set", name), Localization.T("t_sucesso"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(this, "Could not set as default profile. Ensure the profile has an account linked or token refreshed.", Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnVerboseModeChanged(object? sender, EventArgs e)
        {
            bool isVerbose = _chkVerbose.Checked;
            AntigravityCore.SetVerboseModeConfig(isVerbose);
            AntigravityCore.SetVerboseModeForAllProfiles(isVerbose);
        }

        private void OnAddProfileClick(object? sender, EventArgs e)
        {
            string name = _txtProfileName.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show(this, Localization.T("aviso_nome"), Localization.T("t_aviso"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (Path.GetInvalidFileNameChars().Any(name.Contains))
            {
                MessageBox.Show(this, "Profile name contains invalid characters.", Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                AntigravityCore.CreateProfile(name);
                _txtProfileName.Clear();
                LoadProfiles(name);
                MessageBox.Show(this, Localization.T("sucesso_criado", name), Localization.T("t_sucesso"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnSaveProfileClick(object? sender, EventArgs e)
        {
            string newName = _txtProfileName.Text.Trim();
            if (string.IsNullOrEmpty(newName))
            {
                MessageBox.Show(this, Localization.T("aviso_nome"), Localization.T("t_aviso"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (Path.GetInvalidFileNameChars().Any(newName.Contains))
            {
                MessageBox.Show(this, "Profile name contains invalid characters.", Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string? currentSelected = GetSelectedProfileName();
            if (string.IsNullOrEmpty(currentSelected))
            {
                MessageBox.Show(this, Localization.T("aviso_selecao"), Localization.T("t_aviso"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.Equals(currentSelected, newName, StringComparison.Ordinal))
            {
                return;
            }

            try
            {
                AntigravityCore.RenameProfile(currentSelected, newName);
                LoadProfiles(newName);
                MessageBox.Show(this, Localization.T("sucesso_renomeado", currentSelected, newName), Localization.T("t_sucesso"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                using var form = new ProjectsManagerForm(name);
                form.ShowDialog(this);
                _lastAutoSyncUtc = DateTime.UtcNow;
                LoadProfiles();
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
            _btnRefreshToken.Text = "↻ Refreshing token...";

            try
            {
                var (success, message) = await TokenService.RefreshTokenForProfileAsync(profilePath, name);
                if (success)
                {
                    UpdateSelectedProfileTokenInfo();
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
                        _btnRefreshToken.Text = "↻ Waiting for browser sign-in...";
                        var (authSuccess, authMsg) = await TokenService.AuthenticateInBrowserAsync(profilePath, name);
                        UpdateSelectedProfileTokenInfo();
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
                UpdateSelectedProfileTokenInfo();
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

            var menu = new ContextMenuStrip();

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
            _btnImportToken.Text = "↓ Importing...";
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
                UpdateSelectedProfileTokenInfo();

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
                            UpdateSelectedProfileTokenInfo();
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
    }
}
