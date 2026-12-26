using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AgVerse
{
    public sealed class RemoteControlForm : GlassForm
    {
        private sealed class RowMeta
        {
            public required string ProfileName { get; init; }
            public required bool IsDefault { get; init; }
            public Color StatusColor { get; set; }
        }

        private Label _lblSummary = null!;
        private GlassTextBox _txtPrefix = null!;
        private GlassButton _btnApplyPrefix = null!;
        private Label _lblHostPreview = null!;
        private GlassCheckBox _chkTray = null!;
        private GlassCheckBox _chkAutoStart = null!;
        private GlassCheckBox _chkKeepAwake = null!;
        private readonly ToolTip _toolTip = new();

        private GlassListView _lv = null!;
        private Label _lblDetail = null!;
        private GlassButton _btnCopyHost = null!;
        private Label _lblPhoneTip = null!;

        private GlassButton _btnEditName = null!;
        private GlassButton _btnStartSel = null!;
        private GlassButton _btnStopSel = null!;
        private GlassButton _btnDashboard = null!;
        private GlassButton _btnStartAll = null!;
        private GlassButton _btnStopAll = null!;
        private GlassButton _btnClose = null!;

        private System.Windows.Forms.Timer _refreshTimer = null!;
        private bool _isPopulating = false;
        private bool _isRealizingHandle = false;
        private int _desktopScanInFlight = 0;

        public RemoteControlForm()
        {
            AutoScaleMode = AutoScaleMode.None;

            InitializeComponent();
            GlassTheme.ThemeChanged += OnGlassThemeChanged;
            RemoteControlService.StatusChanged += OnServiceStatusChanged;

            FormClosed += (_, _) =>
            {
                GlassTheme.ThemeChanged -= OnGlassThemeChanged;
                RemoteControlService.StatusChanged -= OnServiceStatusChanged;
                _refreshTimer?.Stop();
                _refreshTimer?.Dispose();
            };
        }

        private void OnGlassThemeChanged(GlassPalette prev, GlassPalette next)
        {
            if (IsDisposed) return;
            void Apply()
            {
                if (IsDisposed) return;
                GlassTheme.ApplyThemeTree(this, prev, next);
                PopulateRows(forceDesktopRefresh: false);
            }
            if (InvokeRequired) BeginInvoke((Action)Apply);
            else Apply();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _ = _lv.Handle;
            PopulateRows(forceDesktopRefresh: false);
            AdjustColumnWidths();
            BeginInvoke((Action)(() =>
            {
                if (!IsDisposed)
                {
                    _txtPrefix.InnerTextBox.SelectionLength = 0;
                    ActiveControl = _lv;
                    RefreshDesktopCacheAsync(force: true);
                }
            }));
        }

        private int Dpi(int px) => GlassTheme.Dpi(this, px);

        private int MeasureGlassButtonWidth(GlassButton btn, int minWidth = 0)
        {
            var sz = string.IsNullOrEmpty(btn.Text)
                ? Size.Empty
                : TextRenderer.MeasureText(btn.Text, btn.Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            int iconSize = btn.IconPainter != null ? Dpi(13) : 0;
            int gap = Dpi(6);
            int w = sz.Width + (iconSize > 0 ? iconSize + (sz.Width > 0 ? gap : 0) : 0);
            return Math.Max(minWidth, w + Dpi(24));
        }

        private void InitializeComponent()
        {
            Name = "RemoteControlForm";
            AccessibleName = "Remote Control Manager";
            Text = Localization.T("rc_title");
            GlassTheme.ApplyScaledWindowBounds(this, 980, 676, 760, 470);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = GlassTheme.Shell;
            ForeColor = GlassTheme.TextHi;
            Font = GlassTheme.TypeScale.Body;

            Icon = Owner?.Icon ?? GlassTheme.LoadAppIcon();

            var hdrStrip = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(42),
                BackColor = GlassTheme.Shell,
                Padding = new Padding(Dpi(18), 0, 0, 0)
            };
            hdrStrip.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, hdrStrip.Height - 1, hdrStrip.Width, hdrStrip.Height - 1);
            };
            var hdrLeft = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, Dpi(11), 0, 0),
                Margin = Padding.Empty
            };
            var appIconMark = new Panel
            {
                Size = new Size(Dpi(18), Dpi(18)),
                BackColor = GlassTheme.Shell,
                Margin = new Padding(0, Dpi(1), Dpi(8), 0)
            };
            appIconMark.Paint += (_, e) =>
            {
                e.Graphics.Clear(GlassTheme.Shell);
                GlassTheme.DrawAppIcon(e.Graphics, appIconMark.ClientRectangle, Icon);
            };
            var lblTitle = new Label
            {
                Text = "Remote Control — Multi-Profile Manager",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Title,
                ForeColor = GlassTheme.TextHi,
                Margin = new Padding(0, 0, Dpi(8), 0)
            };
            var lblSub = new Label
            {
                Text = "Headless",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = GlassTheme.TextLo,
                Margin = new Padding(0, Dpi(2), 0, 0)
            };
            hdrLeft.Controls.Add(appIconMark);
            hdrLeft.Controls.Add(lblTitle);
            hdrLeft.Controls.Add(lblSub);

            _lblSummary = new Label
            {
                Name = "lblRcSummary",
                Text = "0 live  ·  0 headless (0 MB priv)",
                Dock = DockStyle.Right,
                AutoSize = false,
                Width = Dpi(260),
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleRight,
                Font = GlassTheme.TypeScale.Mono,
                ForeColor = GlassTheme.TextMid,
                Padding = new Padding(0, 0, Dpi(10), 0)
            };
            _lblSummary.TextChanged += (_, _) =>
            {
                int w = TextRenderer.MeasureText(_lblSummary.Text, _lblSummary.Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                _lblSummary.Width = Math.Max(Dpi(120), w + Dpi(20));
            };

            var winCtrlDivider = new Panel
            {
                Dock = DockStyle.Right,
                Width = Dpi(9),
                BackColor = GlassTheme.Shell
            };
            winCtrlDivider.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                int yPad = Dpi(11);
                e.Graphics.DrawLine(pen, Dpi(4), yPad, Dpi(4), winCtrlDivider.Height - yPad);
                e.Graphics.DrawLine(pen, 0, winCtrlDivider.Height - 1, winCtrlDivider.Width, winCtrlDivider.Height - 1);
            };
            var windowControls = new GlassWindowControls(this)
            {
                Name = "windowControlsRc",
                Dock = DockStyle.Right,
                ShowMaximizeButton = true
            };

            hdrStrip.Controls.Add(hdrLeft);
            hdrStrip.Controls.Add(_lblSummary);
            hdrStrip.Controls.Add(winCtrlDivider);
            hdrStrip.Controls.Add(windowControls);
            hdrStrip.Paint += (_, e) => { };
            _lblSummary.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, _lblSummary.Height - 1, _lblSummary.Width, _lblSummary.Height - 1);
            };

            foreach (Control dragTarget in new Control[] { hdrStrip, hdrLeft, appIconMark, lblTitle, lblSub, _lblSummary, winCtrlDivider })
            {
                GlassTheme.AttachHeaderDrag(dragTarget, this);
            }

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(Dpi(18), Dpi(6), Dpi(18), Dpi(14)),
                RowCount = 5,
                ColumnCount = 1,
                BackColor = GlassTheme.Shell
            };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 0: Lead info note
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 1: Naming & lifecycle band
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // 2: Table
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 3: Detail strip
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 4: Footer actions

            // 1. Concise Lead Info Banner
            var banner = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(38),
                Margin = Padding.Empty,
                Padding = new Padding(0, Dpi(6), 0, Dpi(6))
            };
            banner.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, banner.Height - 1, banner.Width, banner.Height - 1);
            };
            var infoGlyph = new Panel
            {
                Dock = DockStyle.Left,
                Width = Dpi(20),
                BackColor = Color.Transparent
            };
            infoGlyph.Paint += (_, e) =>
            {
                int sz = Dpi(14);
                GlassIcons.Info(e.Graphics, new Rectangle(0, (infoGlyph.Height - sz) / 2, sz, sz), GlassTheme.LinkBlue);
            };
            var lblLead = new Label
            {
                Text = "Runs language_server.exe headless (~140 MB private RAM/profile) using your Desktop App login, shared conversations, and static device hostname.",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = GlassTheme.TextMid
            };
            banner.Controls.Add(lblLead);
            banner.Controls.Add(infoGlyph);
            root.Controls.Add(banner, 0, 0);

            // 2. Naming & Lifecycle Band
            var configBand = new Panel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                Padding = new Padding(0, Dpi(10), 0, Dpi(10)),
                Margin = Padding.Empty
            };
            configBand.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, configBand.Height - 1, configBand.Width, configBand.Height - 1);
            };

            var configStack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                RowCount = 2,
                ColumnCount = 1,
                Margin = Padding.Empty
            };

            var prefixRow = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(32),
                Margin = new Padding(0, 0, 0, Dpi(6))
            };

            var prefixLeft = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            prefixLeft.Controls.Add(new Label
            {
                Text = "Laptop prefix",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Label,
                ForeColor = GlassTheme.TextMid,
                Margin = new Padding(0, Dpi(6), Dpi(8), 0)
            });
            _txtPrefix = new GlassTextBox
            {
                Name = "txtPrefix",
                AccessibleName = "Laptop prefix",
                Text = AntigravityCore.GetRcPrefixConfig(),
                UseMonospace = true,
                Width = Dpi(176),
                Height = Dpi(28),
                Margin = new Padding(0, Dpi(1), Dpi(8), 0)
            };
            _txtPrefix.TextChanged += (_, _) => UpdateHostPreview();

            _btnApplyPrefix = new GlassButton
            {
                Name = "btnApplyPrefix",
                AccessibleName = "Rename All Hostnames",
                Text = "Rename All (<prefix>-<profile>)",
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(216), Dpi(28)),
                Font = GlassTheme.TypeScale.CaptionMedium,
                Margin = new Padding(0, Dpi(1), 0, 0)
            };
            _btnApplyPrefix.Width = MeasureGlassButtonWidth(_btnApplyPrefix, Dpi(196));
            _btnApplyPrefix.Click += OnApplyPrefixAll;

            prefixLeft.Controls.Add(_txtPrefix);
            prefixLeft.Controls.Add(_btnApplyPrefix);

            _lblHostPreview = new Label
            {
                Name = "lblHostPreview",
                Text = "",
                Dock = DockStyle.Right,
                AutoSize = true,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleRight,
                Font = GlassTheme.TypeScale.Mono,
                ForeColor = GlassTheme.TextMid,
                Padding = new Padding(Dpi(8), Dpi(6), 0, 0)
            };

            prefixRow.Controls.Add(_lblHostPreview);
            prefixRow.Controls.Add(prefixLeft);

            var lifecycleStack = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = GlassTheme.Shell,
                Margin = Padding.Empty
            };

            _chkTray = new GlassCheckBox
            {
                Name = "chkKeepInTray",
                Text = "Keep running in system tray when AgVerse closes",
                AutoSize = true,
                Checked = AntigravityCore.GetRcMinimizeToTrayConfig(),
                ForeColor = GlassTheme.TextHi,
                BackColor = GlassTheme.Shell,
                Font = GlassTheme.TypeScale.Body,
                Margin = new Padding(0, Dpi(2), 0, Dpi(3))
            };
            _chkTray.CheckedChanged += (_, _) => AntigravityCore.SetRcMinimizeToTrayConfig(_chkTray.Checked);

            _chkAutoStart = new GlassCheckBox
            {
                Name = "chkAutoStart",
                Text = "Auto-start enabled profiles when AgVerse opens",
                AutoSize = true,
                Checked = AntigravityCore.GetRcAutoStartConfig(),
                ForeColor = GlassTheme.TextHi,
                BackColor = GlassTheme.Shell,
                Font = GlassTheme.TypeScale.Body,
                Margin = new Padding(0, Dpi(2), 0, Dpi(3))
            };
            _chkAutoStart.CheckedChanged += (_, _) => AntigravityCore.SetRcAutoStartConfig(_chkAutoStart.Checked);

            var awakeLine = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = GlassTheme.Shell,
                Margin = new Padding(0, Dpi(2), 0, 0),
                Padding = Padding.Empty
            };
            _chkKeepAwake = new GlassCheckBox
            {
                Name = "chkKeepAwake",
                Text = "Keep PC awake while hosts run",
                AutoSize = true,
                Checked = AntigravityCore.GetRcKeepAwakeConfig(),
                ForeColor = GlassTheme.TextHi,
                BackColor = GlassTheme.Shell,
                Font = GlassTheme.TypeScale.Body,
                Margin = Padding.Empty
            };
            _chkKeepAwake.CheckedChanged += (_, _) =>
            {
                AntigravityCore.SetRcKeepAwakeConfig(_chkKeepAwake.Checked);
                (Owner as MainForm)?.UpdatePowerKeepAwake();
            };
            _toolTip.SetToolTip(_chkKeepAwake, "Uses Windows execution state (ES_SYSTEM_REQUIRED) to keep CPU and Wi-Fi awake while headless Remote Control hosts are active.");

            var lblAwakeHint = new Label
            {
                Name = "lblKeepAwakeHint",
                Text = "— helps prevent Wi-Fi disconnect on battery (screen can still turn off)",
                AutoSize = true,
                UseMnemonic = false,
                ForeColor = GlassTheme.TextLo,
                Font = GlassTheme.TypeScale.Caption,
                Margin = new Padding(Dpi(6), Dpi(3), 0, 0)
            };
            awakeLine.Controls.Add(_chkKeepAwake);
            awakeLine.Controls.Add(lblAwakeHint);

            lifecycleStack.Controls.Add(_chkTray);
            lifecycleStack.Controls.Add(_chkAutoStart);
            lifecycleStack.Controls.Add(awakeLine);

            configStack.Controls.Add(prefixRow, 0, 0);
            configStack.Controls.Add(lifecycleStack, 0, 1);
            configBand.Controls.Add(configStack);
            root.Controls.Add(configBand, 0, 1);

            // 3. Dark Owner-Drawn 5-Column Profile ListView
            _lv = new GlassListView
            {
                Name = "lvRcProfiles",
                AccessibleName = "Remote Control Profiles Table",
                Dock = DockStyle.Fill,
                View = View.Details,
                CheckBoxes = true,
                MultiSelect = false,
                Margin = new Padding(0, Dpi(6), 0, Dpi(6))
            };
            _lv.Columns.Add("Enable / Profile", Dpi(175), HorizontalAlignment.Left);
            _lv.Columns.Add("Account Email", Dpi(215), HorizontalAlignment.Left);
            _lv.Columns.Add("Static Host Name", Dpi(240), HorizontalAlignment.Left);
            _lv.Columns.Add("Status", Dpi(155), HorizontalAlignment.Left);
            _lv.Columns.Add("RAM (Priv)", Dpi(96), HorizontalAlignment.Right);

            GlassTheme.ApplyDarkListView(_lv, new GlassTheme.DarkListViewOptions
            {
                RowHeight = 29,
                GetHoveredItem = () => _lv.HoveredItem,
                ColumnAlignment = col => col == 4 ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                ItemNameColor = item => (item.Tag as RowMeta)?.IsDefault == true ? GlassTheme.DefaultGreen : GlassTheme.TextHi,
                SubItemPill = (item, col) =>
                {
                    if (col != 3) return null;
                    var sc = (item.Tag as RowMeta)?.StatusColor ?? GlassTheme.TextLo;
                    if (sc == GlassTheme.Live) return (GlassTheme.Live, GlassTheme.LiveBg, GlassTheme.LiveBorder, GlassTheme.Live);
                    if (sc == GlassTheme.Info) return (GlassTheme.Info, GlassTheme.InfoBg, GlassTheme.InfoBorder, GlassTheme.Info);
                    if (sc == GlassTheme.Warn) return (GlassTheme.Warn, GlassTheme.WarnBg, GlassTheme.WarnBorder, GlassTheme.WarnAlertFg);
                    if (sc == GlassTheme.Error) return (GlassTheme.Error, GlassTheme.ErrorBg, GlassTheme.ErrorBorder, GlassTheme.Error);
                    return (GlassTheme.TextLo, GlassTheme.Control, GlassTheme.Border, GlassTheme.TextMid);
                },
                SubItemStyle = (item, col) =>
                {
                    var meta = item.Tag as RowMeta;
                    return col switch
                    {
                        1 => (false, Color.Empty, GlassTheme.TextMid, false),
                        2 => (false, Color.Empty, GlassTheme.TextHi, true),
                        3 => (true, meta?.StatusColor ?? GlassTheme.TextLo, meta?.StatusColor ?? GlassTheme.TextLo, false),
                        4 => (false, Color.Empty, GlassTheme.TextMid, true),
                        _ => (false, Color.Empty, meta?.IsDefault == true ? GlassTheme.DefaultGreen : GlassTheme.TextHi, false)
                    };
                }
            });

            _lv.HandleCreated += (_, _) =>
            {
                if (_lv.Items.Count > 0)
                {
                    _isRealizingHandle = true;
                    if (IsHandleCreated)
                        BeginInvoke((Action)(() => _isRealizingHandle = false));
                    else
                        _isRealizingHandle = false;
                }
            };
            _lv.ItemChecked += OnItemChecked;
            _lv.SelectedIndexChanged += (_, _) => UpdateSelectionUI();
            _lv.DoubleClick += (_, _) => OnEditHostname();
            _lv.Resize += (_, _) => AdjustColumnWidths();
            Shown += (_, _) => AdjustColumnWidths();
            root.Controls.Add(_lv, 0, 2);

            // 4. Detail Strip + Copy Host
            var detailBox = new Panel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                Padding = new Padding(0, Dpi(9), 0, Dpi(9)),
                Margin = Padding.Empty
            };
            detailBox.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, 0, detailBox.Width, 0);
                e.Graphics.DrawLine(pen, 0, detailBox.Height - 1, detailBox.Width, detailBox.Height - 1);
            };

            var detailTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = Dpi(28),
                BackColor = Color.Transparent
            };
            _btnCopyHost = new GlassButton
            {
                Name = "btnCopyHost",
                AccessibleName = "Copy Host",
                Text = Localization.T("rc_btn_copy_host"),
                Variant = ButtonVariant.Secondary,
                Dock = DockStyle.Right,
                Width = Dpi(106),
                Height = Dpi(26),
                Font = GlassTheme.CreateUiFont(8.25f),
                IconPainter = GlassIcons.Copy
            };
            _btnCopyHost.Width = MeasureGlassButtonWidth(_btnCopyHost, Dpi(96));
            _btnCopyHost.Click += OnCopyHostClick;

            _lblDetail = new Label
            {
                Name = "lblRcDetail",
                Text = "Select a profile to view live Remote Control details.",
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = GlassTheme.CreateUiFont(8.75f),
                ForeColor = GlassTheme.TextHi
            };
            detailTop.Controls.Add(_lblDetail);
            detailTop.Controls.Add(_btnCopyHost);

            _lblPhoneTip = new Label
            {
                Name = "lblRcPhoneTip",
                Text = "Phone: open Antigravity Mobile, switch to the profile's Google account, and pick its static host name.",
                Dock = DockStyle.Top,
                Height = Dpi(20),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = GlassTheme.CreateUiFont(8.25f),
                ForeColor = GlassTheme.TextMid
            };

            detailBox.Controls.Add(_lblPhoneTip);
            detailBox.Controls.Add(detailTop);
            root.Controls.Add(detailBox, 0, 3);

            // 5. Footer Action Bar
            var btnRow = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(42),
                Padding = new Padding(0, Dpi(10), 0, 0),
                Margin = Padding.Empty
            };

            var leftBtns = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _btnEditName = new GlassButton
            {
                Name = "btnEditName",
                Text = Localization.T("rc_btn_edit_name"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(104), Dpi(31)),
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _btnEditName.Width = MeasureGlassButtonWidth(_btnEditName, Dpi(96));
            _btnEditName.Click += (_, _) => OnEditHostname();

            _btnStartSel = new GlassButton
            {
                Name = "btnStartSelected",
                Text = Localization.T("rc_btn_start"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(86), Dpi(31)),
                IconPainter = GlassIcons.Play,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _btnStartSel.Width = MeasureGlassButtonWidth(_btnStartSel, Dpi(82));
            _btnStartSel.Click += OnStartSelected;

            _btnStopSel = new GlassButton
            {
                Name = "btnStopSelected",
                Text = Localization.T("rc_btn_stop"),
                Variant = ButtonVariant.DangerTint,
                Size = new Size(Dpi(86), Dpi(31)),
                IconPainter = GlassIcons.Stop,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _btnStopSel.Width = MeasureGlassButtonWidth(_btnStopSel, Dpi(82));
            _btnStopSel.Click += OnStopSelected;

            _btnDashboard = new GlassButton
            {
                Name = "btnOpenWeb",
                Text = Localization.T("rc_btn_open_web"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(96), Dpi(31)),
                Margin = Padding.Empty
            };
            _btnDashboard.Width = MeasureGlassButtonWidth(_btnDashboard, Dpi(90));
            _btnDashboard.Click += (_, _) =>
            {
                try { Process.Start(new ProcessStartInfo("https://antigravity.google.com") { UseShellExecute = true }); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "Remote Control", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            leftBtns.Controls.AddRange(new Control[] { _btnEditName, _btnStartSel, _btnStopSel, _btnDashboard });

            var rightBtns = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _btnStartAll = new GlassButton
            {
                Name = "btnStartAllEnabled",
                AccessibleName = "Start All Enabled",
                Text = Localization.T("rc_btn_start_all"),
                Variant = ButtonVariant.Luminous,
                Size = new Size(Dpi(142), Dpi(31)),
                Font = GlassTheme.TypeScale.ButtonCta,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _btnStartAll.Width = MeasureGlassButtonWidth(_btnStartAll, Dpi(130));
            _btnStartAll.Click += OnStartAllEnabled;

            _btnStopAll = new GlassButton
            {
                Name = "btnStopAll",
                Text = Localization.T("rc_btn_stop_all"),
                Variant = ButtonVariant.DangerTint,
                Size = new Size(Dpi(90), Dpi(31)),
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _btnStopAll.Width = MeasureGlassButtonWidth(_btnStopAll, Dpi(86));
            _btnStopAll.Click += OnStopAll;
            _toolTip.SetToolTip(_btnStopAll, "Stops headless hosts only; Desktop App sessions stay open");

            _btnClose = new GlassButton
            {
                Name = "btnCloseRc",
                Text = Localization.T("btn_close"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(80), Dpi(31)),
                Margin = Padding.Empty
            };
            _btnClose.Width = MeasureGlassButtonWidth(_btnClose, Dpi(76));
            _btnClose.Click += (_, _) => Close();

            rightBtns.Controls.AddRange(new Control[] { _btnStartAll, _btnStopAll, _btnClose });

            btnRow.Controls.Add(leftBtns);
            btnRow.Controls.Add(rightBtns);
            root.Controls.Add(btnRow, 0, 4);

            CancelButton = _btnClose;
            Controls.Add(root);
            Controls.Add(hdrStrip);

            _refreshTimer = new System.Windows.Forms.Timer { Interval = 2000 };
            _refreshTimer.Tick += OnRefreshTimerTick;
            _refreshTimer.Start();
        }

        private void AdjustColumnWidths()
        {
            if (_lv == null || _lv.Columns.Count < 5) return;
            int w = _lv.ClientSize.Width;
            if (w <= 100) return;
            int usable = Math.Max(100, w);
            int c0 = Math.Max(Dpi(132), (int)(usable * 0.19));
            int c1 = Math.Max(Dpi(148), (int)(usable * 0.24));
            int c3 = Math.Max(Dpi(118), (int)(usable * 0.17));
            int c4 = Math.Max(Dpi(78), (int)(usable * 0.11));
            int c2 = Math.Max(Dpi(120), usable - c0 - c1 - c3 - c4);
            _lv.Columns[0].Width = c0;
            _lv.Columns[1].Width = c1;
            _lv.Columns[2].Width = c2;
            _lv.Columns[3].Width = c3;
            _lv.Columns[4].Width = c4;
        }

        private void OnRefreshTimerTick(object? sender, EventArgs e)
        {
            RefreshDesktopCacheAsync(force: false);
        }

        private void RefreshDesktopCacheAsync(bool force)
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (Interlocked.CompareExchange(ref _desktopScanInFlight, 1, 0) != 0)
            {
                if (!force) PopulateRows(forceDesktopRefresh: false);
                return;
            }

            Task.Run(() =>
            {
                try
                {
                    RemoteControlService.RefreshDesktopAppCache(force);
                }
                finally
                {
                    Interlocked.Exchange(ref _desktopScanInFlight, 0);
                }
            }).ContinueWith(_ =>
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    try
                    {
                        BeginInvoke((Action)(() =>
                        {
                            if (!IsDisposed) PopulateRows(forceDesktopRefresh: false);
                        }));
                    }
                    catch { }
                }
            });
        }

        private void OnServiceStatusChanged()
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)(() =>
                {
                    if (!IsDisposed) PopulateRows(forceDesktopRefresh: false);
                }));
            }
            catch { }
        }

        private string? GetSelectedProfileName()
        {
            return _lv.SelectedItems.Count > 0 ? (_lv.SelectedItems[0].Tag as RowMeta)?.ProfileName : null;
        }

        private void PopulateRows(bool forceDesktopRefresh)
        {
            string? keepSelected = GetSelectedProfileName();
            var profiles = AntigravityCore.GetOrderedProfiles(syncVault: false);

            _isPopulating = true;
            _lv.BeginUpdate();
            try
            {
                if (forceDesktopRefresh) RemoteControlService.RefreshDesktopAppCache(true);

                bool sameShape = _lv.Items.Count == profiles.Count &&
                    Enumerable.Range(0, profiles.Count).All(i =>
                        string.Equals((_lv.Items[i].Tag as RowMeta)?.ProfileName, profiles[i].Name, StringComparison.OrdinalIgnoreCase));

                if (!sameShape) _lv.Items.Clear();

                int liveCount = 0;
                int headlessCount = 0;
                double totalRam = 0;

                for (int i = 0; i < profiles.Count; i++)
                {
                    var p = profiles[i];
                    var snap = RemoteControlService.GetSnapshot(p.Name, forceDesktopRefresh: false, allowProcessScan: false);
                    var (email, hasToken, _, _) = TokenService.GetTokenSummary(p.Path);
                    bool isDefault = VaultBridge.IsProfileActiveInIde(p.Name, p.Path);
                    string displayName = isDefault ? $"{p.Name} ★" : p.Name;
                    string emailCol = hasToken ? email : "(no account)";
                    var (statusText, statusColor) = FormatStatus(snap);
                    string ramText = snap.PrivateRamMb > 0 ? $"{snap.PrivateRamMb:0} MB" : "—";

                    if (snap.IsLiveAnywhere) liveCount++;
                    if (snap.IsRunning)
                    {
                        headlessCount++;
                        totalRam += snap.PrivateRamMb;
                    }

                    var meta = new RowMeta
                    {
                        ProfileName = p.Name,
                        IsDefault = isDefault,
                        StatusColor = statusColor
                    };

                    if (!sameShape)
                    {
                        var item = new ListViewItem(displayName)
                        {
                            Tag = meta,
                            Checked = snap.EnabledInConfig,
                            UseItemStyleForSubItems = false
                        };
                        item.SubItems.Add(emailCol);
                        item.SubItems.Add(snap.Hostname);
                        item.SubItems.Add(statusText);
                        item.SubItems.Add(ramText);
                        _lv.Items.Add(item);
                    }
                    else
                    {
                        var item = _lv.Items[i];
                        item.Tag = meta;
                        if (item.Text != displayName) item.Text = displayName;
                        if (item.Checked != snap.EnabledInConfig) item.Checked = snap.EnabledInConfig;
                        if (item.SubItems[1].Text != emailCol) item.SubItems[1].Text = emailCol;
                        if (item.SubItems[2].Text != snap.Hostname) item.SubItems[2].Text = snap.Hostname;
                        if (item.SubItems[3].Text != statusText) item.SubItems[3].Text = statusText;
                        if (item.SubItems[4].Text != ramText) item.SubItems[4].Text = ramText;
                    }
                }

                _lblSummary.Text = $"{liveCount} live  ·  {headlessCount} headless ({totalRam:0} MB priv)";

                if (!string.IsNullOrEmpty(keepSelected))
                {
                    foreach (ListViewItem it in _lv.Items)
                    {
                        if (string.Equals((it.Tag as RowMeta)?.ProfileName, keepSelected, StringComparison.OrdinalIgnoreCase))
                        {
                            it.Selected = true;
                            break;
                        }
                    }
                }
                else if (_lv.Items.Count > 0 && _lv.SelectedItems.Count == 0)
                {
                    _lv.Items[0].Selected = true;
                }
            }
            finally
            {
                _lv.EndUpdate();
                _isPopulating = false;
            }

            UpdateSelectionUI();
        }

        private static (string Text, Color Color) FormatStatus(RcStatusSnapshot s) => s.State switch
        {
            RcRuntimeState.Connected => ("Connected", GlassTheme.Live),
            RcRuntimeState.Starting => ("Starting", GlassTheme.Info),
            RcRuntimeState.Reconnecting => ("Reconnecting", GlassTheme.Warn),
            RcRuntimeState.RunningAttached => ($"Live ({s.Pid})", GlassTheme.Live),
            RcRuntimeState.RunningDesktopApp => (s.EnabledInConfig ? "App (RC On)" : "App (RC Off)", GlassTheme.Info),
            RcRuntimeState.AuthError => ("Auth Expired", GlassTheme.Error),
            RcRuntimeState.Error => ("Error", GlassTheme.Error),
            _ => (s.EnabledInConfig ? "Stopped" : "Off", GlassTheme.TextLo)
        };

        private void UpdateHostPreview()
        {
            string? sel = GetSelectedProfileName();
            string cleanPrefix = AntigravityCore.SanitizeHostnameSlug(_txtPrefix.Text);
            string targetProfile = sel ?? (_lv.Items.Count > 0 ? ((_lv.Items[0].Tag as RowMeta)?.ProfileName ?? "profile") : "profile");
            _lblHostPreview.Text = $"Preview: {AntigravityCore.BuildRcHostname(cleanPrefix, targetProfile)}";
        }

        private void UpdateSelectionUI()
        {
            UpdateHostPreview();

            string? sel = GetSelectedProfileName();
            if (string.IsNullOrEmpty(sel))
            {
                _btnEditName.Enabled = false;
                _btnStartSel.Enabled = false;
                _btnStopSel.Enabled = false;
                _btnCopyHost.Enabled = false;
                _lblDetail.Text = "Select a profile to view live Remote Control details.";
                _lblPhoneTip.Text = "Check a row to include it in Start All Enabled.";
                return;
            }

            string profPath = Path.Combine(AntigravityCore.ProfilesDir, sel);
            var snap = RemoteControlService.GetSnapshot(sel, forceDesktopRefresh: false, allowProcessScan: false);
            var (email, hasToken, _, _) = TokenService.GetTokenSummary(profPath);

            _btnEditName.Enabled = true;
            _btnCopyHost.Enabled = !string.IsNullOrWhiteSpace(snap.Hostname);
            _btnCopyHost.Tag = snap.Hostname;
            _btnStartSel.Enabled = hasToken && !snap.IsLiveAnywhere;
            _btnStopSel.Enabled = snap.IsRunning;

            _lblDetail.Text = $"{sel}  ·  {snap.Hostname}" +
                (snap.Pid > 0 ? $"  ·  PID {snap.Pid} ({snap.PrivateRamMb:0.0} MB priv)" : "") +
                $"  ·  {snap.LastMessage}";

            _lblPhoneTip.Text = !hasToken
                ? $"Sign in via Refresh Token on main window before starting {sel}."
                : (!snap.EnabledInConfig && !snap.IsRunning)
                    ? $"Check the box next to {sel} to enable Remote Control (static host: \"{snap.Hostname}\")."
                    : $"Phone: switch Antigravity Mobile to {email} → select \"{snap.Hostname}\"";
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

        private void OnItemChecked(object? sender, ItemCheckedEventArgs e)
        {
            if (_isPopulating || _isRealizingHandle || !_lv.IsHandleCreated) return;
            if (e.Item?.Tag is not RowMeta meta) return;

            string profPath = Path.Combine(AntigravityCore.ProfilesDir, meta.ProfileName);
            var cur = AntigravityCore.GetRemoteControlSettings(profPath);
            if (cur.Enabled != e.Item.Checked)
            {
                AntigravityCore.SetRemoteControlSettings(profPath, e.Item.Checked, null);
            }

            var snap = RemoteControlService.GetSnapshot(meta.ProfileName, forceDesktopRefresh: false, allowProcessScan: false);
            var (statusText, statusColor) = FormatStatus(snap);
            meta.StatusColor = statusColor;
            if (e.Item.SubItems.Count > 3 && e.Item.SubItems[3].Text != statusText)
            {
                e.Item.SubItems[3].Text = statusText;
            }
            UpdateSelectionUI();
        }

        private void OnApplyPrefixAll(object? sender, EventArgs e)
        {
            string prefix = AntigravityCore.SanitizeHostnameSlug(_txtPrefix.Text);
            _txtPrefix.Text = prefix;
            int count = AntigravityCore.RenameAllRcHostnames(prefix);
            PopulateRows(forceDesktopRefresh: false);
            MessageBox.Show(
                this,
                $"Updated {count} profile host name(s) using prefix '{prefix}' (format: {prefix}-<profile>).\n\nRestart any currently running Remote Control hosts to broadcast the new name.",
                "Remote Control",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void OnEditHostname()
        {
            string? name = GetSelectedProfileName();
            if (string.IsNullOrEmpty(name)) return;

            string profPath = Path.Combine(AntigravityCore.ProfilesDir, name);
            var cur = AntigravityCore.GetRemoteControlSettings(profPath);

            using var dlg = new Form
            {
                Name = "EditRcHostnameDialog",
                Text = $"Edit Remote Control Name — {name}",
                AutoScaleMode = AutoScaleMode.None,
                Size = new Size(Dpi(440), Dpi(180)),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = GlassTheme.Shell,
                ForeColor = GlassTheme.TextHi,
                Font = Font,
                Icon = Icon
            };
            GlassTheme.ApplyDarkTitleBar(dlg);

            var lbl = new Label
            {
                Text = "Static host name (lowercase letters, digits, hyphens):",
                Location = new Point(Dpi(16), Dpi(16)),
                AutoSize = true,
                ForeColor = GlassTheme.TextMid
            };
            var txt = new GlassTextBox
            {
                Text = cur.Hostname,
                UseMonospace = true,
                Location = new Point(Dpi(16), Dpi(42)),
                Size = new Size(Dpi(390), Dpi(30))
            };
            var btnReset = new GlassButton
            {
                Text = "Reset Default",
                Variant = ButtonVariant.Secondary,
                Location = new Point(Dpi(16), Dpi(88)),
                Size = new Size(Dpi(114), Dpi(30))
            };
            btnReset.Click += (_, _) => txt.Text = AntigravityCore.BuildRcHostname(AntigravityCore.GetRcPrefixConfig(), name);

            var btnOk = new GlassButton
            {
                Text = Localization.T("btn_save"),
                Variant = ButtonVariant.Luminous,
                DialogResult = DialogResult.OK,
                Location = new Point(Dpi(236), Dpi(88)),
                Size = new Size(Dpi(80), Dpi(30))
            };
            var btnCancel = new GlassButton
            {
                Text = Localization.T("btn_cancelar"),
                Variant = ButtonVariant.Secondary,
                DialogResult = DialogResult.Cancel,
                Location = new Point(Dpi(324), Dpi(88)),
                Size = new Size(Dpi(82), Dpi(30))
            };

            dlg.Controls.AddRange(new Control[] { lbl, txt, btnReset, btnOk, btnCancel });
            dlg.AcceptButton = btnOk;
            dlg.CancelButton = btnCancel;
            dlg.Shown += (_, _) => { txt.Focus(); txt.SelectAll(); };

            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                string sanitized = AntigravityCore.SanitizeHostnameSlug(txt.Text);
                AntigravityCore.SetRemoteControlSettings(profPath, null, sanitized);
                var snap = RemoteControlService.GetSnapshot(name, forceDesktopRefresh: false, allowProcessScan: false);
                if (snap.IsRunning)
                {
                    var restart = MessageBox.Show(
                        this,
                        $"Host name saved as '{sanitized}'. Restart '{name}' now so the new name takes effect?",
                        "Remote Control",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);
                    if (restart == DialogResult.Yes)
                    {
                        Task.Run(() => RemoteControlService.RestartProfile(name));
                    }
                }
                PopulateRows(forceDesktopRefresh: false);
            }
        }

        private async void OnStartSelected(object? sender, EventArgs e)
        {
            string? name = GetSelectedProfileName();
            if (string.IsNullOrEmpty(name)) return;
            _btnStartSel.Enabled = false;
            var (ok, msg) = await Task.Run(() => RemoteControlService.StartProfile(name));
            if (IsDisposed) return;
            PopulateRows(forceDesktopRefresh: false);
            if (!ok)
                MessageBox.Show(this, msg, "Remote Control", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private async void OnStopSelected(object? sender, EventArgs e)
        {
            string? name = GetSelectedProfileName();
            if (string.IsNullOrEmpty(name)) return;
            _btnStopSel.Enabled = false;
            await Task.Run(() => RemoteControlService.StopProfile(name));
            if (IsDisposed) return;
            PopulateRows(forceDesktopRefresh: false);
        }

        private async void OnStartAllEnabled(object? sender, EventArgs e)
        {
            _btnStartAll.Enabled = false;
            string orig = _btnStartAll.Text;
            _btnStartAll.Text = "Starting…";
            try
            {
                var (started, skipped, errors) = await Task.Run(RemoteControlService.StartAllEnabled);
                if (IsDisposed) return;
                PopulateRows(forceDesktopRefresh: false);
                string summary = $"Started: {started}\nAlready live / skipped: {skipped}";
                if (errors.Count > 0)
                    summary += "\n\nErrors:\n• " + string.Join("\n• ", errors);
                if (started == 0 && skipped == 0 && errors.Count == 0)
                    summary = "No profiles are checked/enabled yet. Check the box next to each profile you want to enable.";
                MessageBox.Show(this, summary, "Remote Control", MessageBoxButtons.OK,
                    errors.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
            finally
            {
                if (!IsDisposed)
                {
                    _btnStartAll.Text = orig;
                    _btnStartAll.Enabled = true;
                }
            }
        }

        private async void OnStopAll(object? sender, EventArgs e)
        {
            _btnStopAll.Enabled = false;
            await Task.Run(RemoteControlService.StopAll);
            if (IsDisposed) return;
            PopulateRows(forceDesktopRefresh: false);
            _btnStopAll.Enabled = true;
        }
    }
}
