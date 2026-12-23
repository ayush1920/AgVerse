using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AgVerse
{
    public sealed class RemoteControlForm : Form
    {
        private TextBox _txtPrefix = null!;
        private Button _btnApplyPrefix = null!;
        private CheckBox _chkTray = null!;
        private CheckBox _chkAutoStart = null!;
        private CheckBox _chkKeepAwake = null!;
        private readonly ToolTip _toolTip = new();
        private ListView _lv = null!;
        private Label _lblDetail = null!;
        private Label _lblPhoneTip = null!;
        private Button _btnEditName = null!;
        private Button _btnStartSel = null!;
        private Button _btnStopSel = null!;
        private Button _btnDashboard = null!;
        private Button _btnStartAll = null!;
        private Button _btnStopAll = null!;
        private Button _btnClose = null!;
        private System.Windows.Forms.Timer _refreshTimer = null!;
        private Font _boldRowFont = null!;
        private Font _regularRowFont = null!;
        private bool _isPopulating = false;

        public RemoteControlForm()
        {
            InitializeComponent();
            _regularRowFont = new Font(_lv.Font, FontStyle.Regular);
            _boldRowFont = new Font(_lv.Font, FontStyle.Bold);
            PopulateRows(forceDesktopRefresh: true);
            RemoteControlService.StatusChanged += OnServiceStatusChanged;
            FormClosed += (_, _) =>
            {
                RemoteControlService.StatusChanged -= OnServiceStatusChanged;
                _refreshTimer?.Stop();
                _refreshTimer?.Dispose();
                _boldRowFont?.Dispose();
                _regularRowFont?.Dispose();
            };
        }

        private int Dpi(int px) => (int)Math.Round(px * (DeviceDpi / 96.0f));

        private void InitializeComponent()
        {
            Text = "Remote Control — Multi-Profile Manager (Headless)";
            Size = new Size(Dpi(860), Dpi(580));
            MinimumSize = new Size(Dpi(760), Dpi(470));
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(247, 248, 250);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            if (Owner?.Icon != null) Icon = Owner.Icon;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(Dpi(12)),
                RowCount = 5,
                ColumnCount = 1,
                BackColor = Color.Transparent
            };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 0: Info banner
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 1: Prefix & toggles
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // 2: Profile list
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 3: Detail strip
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 4: Buttons

            // 0. Info banner
            var banner = new Panel
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                Height = Dpi(46),
                BackColor = Color.FromArgb(235, 244, 255),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(Dpi(10), Dpi(6), Dpi(10), Dpi(6)),
                Margin = new Padding(0, 0, 0, Dpi(8))
            };
            banner.Controls.Add(new Label
            {
                Text = "ℹ Headless mode runs language_server.exe without Electron (~140 MB private RAM/profile). Reuses your existing Desktop App login, shared conversations, and static <prefix>-<profile> device link.",
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(25, 65, 115),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular)
            });
            root.Controls.Add(banner, 0, 0);

            // 1. Top settings strip
            var topBox = new GroupBox
            {
                Text = "Naming && Lifecycle",
                Dock = DockStyle.Fill,
                AutoSize = true,
                Padding = new Padding(Dpi(10), Dpi(6), Dpi(10), Dpi(8)),
                Margin = new Padding(0, 0, 0, Dpi(8))
            };
            var topFlow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                RowCount = 2,
                ColumnCount = 1,
                Margin = Padding.Empty
            };

            var prefixRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                WrapContents = false,
                Margin = new Padding(0, 0, 0, Dpi(4))
            };
            prefixRow.Controls.Add(new Label
            {
                Text = "Laptop prefix:",
                AutoSize = true,
                Margin = new Padding(0, Dpi(5), Dpi(6), 0)
            });
            _txtPrefix = new TextBox
            {
                Text = AntigravityCore.GetRcPrefixConfig(),
                Width = Dpi(170),
                Margin = new Padding(0, Dpi(2), Dpi(8), 0)
            };
            _btnApplyPrefix = MakeBtn("Rename All (<prefix>-<profile>)", Dpi(27), Dpi(210), false,
                Color.White, Color.FromArgb(31, 35, 40), Color.FromArgb(208, 215, 222));
            _btnApplyPrefix.Click += OnApplyPrefixAll;

            prefixRow.Controls.Add(_txtPrefix);
            prefixRow.Controls.Add(_btnApplyPrefix);

            var toggleRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 2,
                Margin = Padding.Empty
            };
            toggleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            toggleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            _chkTray = new CheckBox
            {
                Text = "Keep running in system tray when AgVerse closes",
                AutoSize = true,
                Checked = AntigravityCore.GetRcMinimizeToTrayConfig(),
                Margin = new Padding(0, Dpi(2), Dpi(8), Dpi(2))
            };
            _chkTray.CheckedChanged += (_, _) => AntigravityCore.SetRcMinimizeToTrayConfig(_chkTray.Checked);

            _chkAutoStart = new CheckBox
            {
                Text = "Auto-start enabled profiles when AgVerse opens",
                AutoSize = true,
                Checked = AntigravityCore.GetRcAutoStartConfig(),
                Margin = new Padding(0, Dpi(2), 0, Dpi(2))
            };
            _chkAutoStart.CheckedChanged += (_, _) => AntigravityCore.SetRcAutoStartConfig(_chkAutoStart.Checked);

            _chkKeepAwake = new CheckBox
            {
                Text = "Keep PC awake while hosts run (helps prevent Wi-Fi disconnect on battery)",
                AutoSize = true,
                Checked = AntigravityCore.GetRcKeepAwakeConfig(),
                Margin = new Padding(0, Dpi(2), 0, 0)
            };
            _chkKeepAwake.CheckedChanged += (_, _) =>
            {
                AntigravityCore.SetRcKeepAwakeConfig(_chkKeepAwake.Checked);
                (Owner as MainForm)?.UpdatePowerKeepAwake();
            };
            _toolTip.SetToolTip(_chkKeepAwake, "Uses Windows execution state (ES_SYSTEM_REQUIRED) to keep CPU and Wi-Fi awake while headless Remote Control hosts are active. The screen can still turn off normally. Released when all hosts stop or AgVerse exits.");

            toggleRow.Controls.Add(_chkTray, 0, 0);
            toggleRow.Controls.Add(_chkAutoStart, 1, 0);
            toggleRow.Controls.Add(_chkKeepAwake, 0, 1);
            toggleRow.SetColumnSpan(_chkKeepAwake, 2);

            topFlow.Controls.Add(prefixRow, 0, 0);
            topFlow.Controls.Add(toggleRow, 0, 1);
            topBox.Controls.Add(topFlow);
            root.Controls.Add(topBox, 0, 1);

            // 2. Profile ListView
            _lv = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                CheckBoxes = true,
                FullRowSelect = true,
                MultiSelect = false,
                HideSelection = false,
                GridLines = true,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                Margin = new Padding(0, 0, 0, Dpi(8))
            };
            _lv.Columns.Add("Enable / Profile", Dpi(145));
            _lv.Columns.Add("Account Email", Dpi(205));
            _lv.Columns.Add("Static Host Name", Dpi(225));
            _lv.Columns.Add("Status", Dpi(130));
            _lv.Columns.Add("RAM (Priv)", Dpi(80));
            _lv.ItemChecked += OnItemChecked;
            _lv.SelectedIndexChanged += (_, _) => UpdateSelectionUI();
            _lv.DoubleClick += (_, _) => OnEditHostname();
            root.Controls.Add(_lv, 0, 2);

            // 3. Detail strip
            var detailBox = new Panel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(Dpi(8), Dpi(6), Dpi(8), Dpi(6)),
                Margin = new Padding(0, 0, 0, Dpi(8))
            };
            var detailStack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                RowCount = 2,
                ColumnCount = 1,
                Margin = Padding.Empty
            };
            _lblDetail = new Label
            {
                Text = "Select a profile to view live Remote Control details.",
                AutoSize = false,
                AutoEllipsis = true,
                Dock = DockStyle.Fill,
                Height = Dpi(18),
                ForeColor = Color.FromArgb(31, 35, 40),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular)
            };
            _lblPhoneTip = new Label
            {
                Text = "Phone: open Antigravity Mobile, switch to the profile's Google account, and pick its static host name.",
                AutoSize = false,
                AutoEllipsis = true,
                Dock = DockStyle.Fill,
                Height = Dpi(18),
                ForeColor = Color.FromArgb(87, 96, 106),
                Font = new Font("Segoe UI", 8.2F, FontStyle.Italic)
            };
            detailStack.Controls.Add(_lblDetail, 0, 0);
            detailStack.Controls.Add(_lblPhoneTip, 0, 1);
            detailBox.Controls.Add(detailStack);
            root.Controls.Add(detailBox, 0, 3);

            // 4. Button bar
            var btnRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty
            };
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

            var leftBtns = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = Padding.Empty
            };
            _btnEditName = MakeBtn("Edit Name…", Dpi(31), Dpi(96), false, Color.White, Color.FromArgb(31, 35, 40), Color.FromArgb(208, 215, 222));
            _btnEditName.Click += (_, _) => OnEditHostname();
            _btnStartSel = MakeBtn("▶ Start", Dpi(31), Dpi(82), true, Color.FromArgb(26, 127, 55), Color.White, Color.FromArgb(20, 108, 46));
            _btnStartSel.Click += OnStartSelected;
            _btnStopSel = MakeBtn("■ Stop", Dpi(31), Dpi(78), false, Color.White, Color.FromArgb(207, 34, 46), Color.FromArgb(238, 195, 200));
            _btnStopSel.Click += OnStopSelected;
            _btnDashboard = MakeBtn("Open Web", Dpi(31), Dpi(88), false, Color.White, Color.FromArgb(9, 105, 218), Color.FromArgb(208, 215, 222));
            _btnDashboard.Click += (_, _) =>
            {
                try { Process.Start(new ProcessStartInfo("https://antigravity.google.com") { UseShellExecute = true }); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "Remote Control", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            leftBtns.Controls.AddRange(new Control[] { _btnEditName, _btnStartSel, _btnStopSel, _btnDashboard });

            var rightBtns = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.RightToLeft,
                Margin = Padding.Empty
            };
            _btnClose = MakeBtn("Close", Dpi(31), Dpi(74), false, Color.White, Color.FromArgb(31, 35, 40), Color.FromArgb(208, 215, 222));
            _btnClose.Click += (_, _) => Close();
            _btnStopAll = MakeBtn("Stop All", Dpi(31), Dpi(84), false, Color.White, Color.FromArgb(207, 34, 46), Color.FromArgb(238, 195, 200));
            _btnStopAll.Click += OnStopAll;
            _btnStartAll = MakeBtn("Start All Enabled", Dpi(31), Dpi(126), true, Color.FromArgb(9, 105, 218), Color.White, Color.FromArgb(8, 90, 190));
            _btnStartAll.Click += OnStartAllEnabled;
            rightBtns.Controls.AddRange(new Control[] { _btnClose, _btnStopAll, _btnStartAll });

            btnRow.Controls.Add(leftBtns, 0, 0);
            btnRow.Controls.Add(rightBtns, 1, 0);
            root.Controls.Add(btnRow, 0, 4);

            Controls.Add(root);

            _refreshTimer = new System.Windows.Forms.Timer { Interval = 2000 };
            _refreshTimer.Tick += (_, _) =>
            {
                Task.Run(() => RemoteControlService.RefreshDesktopAppCache(false));
                PopulateRows(forceDesktopRefresh: false);
            };
            _refreshTimer.Start();
        }

        private Button MakeBtn(string text, int h, int w, bool bold, Color bg, Color fg, Color border)
        {
            var b = new Button
            {
                Text = text,
                Height = h,
                Width = w,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                BackColor = bg,
                ForeColor = fg,
                Font = new Font("Segoe UI", 8.8F, bold ? FontStyle.Bold : FontStyle.Regular),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = border;
            return b;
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
            return _lv.SelectedItems.Count > 0 ? _lv.SelectedItems[0].Tag as string : null;
        }

        private void PopulateRows(bool forceDesktopRefresh)
        {
            string? keepSelected = GetSelectedProfileName();
            var profiles = AntigravityCore.GetProfiles(syncVault: false);

            _isPopulating = true;
            _lv.BeginUpdate();
            try
            {
                if (forceDesktopRefresh) RemoteControlService.RefreshDesktopAppCache(true);

                // Rebuild only if profile list changed; otherwise update in place to avoid flicker
                bool sameShape = _lv.Items.Count == profiles.Count &&
                    Enumerable.Range(0, profiles.Count).All(i => string.Equals(_lv.Items[i].Tag as string, profiles[i].Name, StringComparison.OrdinalIgnoreCase));

                if (!sameShape) _lv.Items.Clear();

                for (int i = 0; i < profiles.Count; i++)
                {
                    var p = profiles[i];
                    var snap = RemoteControlService.GetSnapshot(p.Name, forceDesktopRefresh: false, allowProcessScan: false);
                    var (email, hasToken, _, _) = TokenService.GetTokenSummary(p.Path);
                    string emailCol = hasToken ? email : "(no account)";
                    var (statusText, statusColor) = FormatStatus(snap);
                    string ramText = snap.PrivateRamMb > 0 ? $"{snap.PrivateRamMb:0} MB" : "—";
                    var targetFont = snap.State is RcRuntimeState.Connected or RcRuntimeState.RunningDesktopApp
                        ? _boldRowFont
                        : _regularRowFont;

                    if (!sameShape)
                    {
                        var item = new ListViewItem(p.Name)
                        {
                            Tag = p.Name,
                            Checked = snap.EnabledInConfig,
                            UseItemStyleForSubItems = false
                        };
                        item.SubItems.Add(emailCol);
                        item.SubItems.Add(snap.Hostname);
                        var stSub = item.SubItems.Add(statusText);
                        stSub.ForeColor = statusColor;
                        stSub.Font = targetFont;
                        item.SubItems.Add(ramText);
                        _lv.Items.Add(item);
                    }
                    else
                    {
                        var item = _lv.Items[i];
                        if (item.Checked != snap.EnabledInConfig) item.Checked = snap.EnabledInConfig;
                        if (item.SubItems[1].Text != emailCol) item.SubItems[1].Text = emailCol;
                        if (item.SubItems[2].Text != snap.Hostname) item.SubItems[2].Text = snap.Hostname;
                        if (item.SubItems[3].Text != statusText) item.SubItems[3].Text = statusText;
                        if (item.SubItems[3].ForeColor != statusColor) item.SubItems[3].ForeColor = statusColor;
                        if (!ReferenceEquals(item.SubItems[3].Font, targetFont)) item.SubItems[3].Font = targetFont;
                        if (item.SubItems[4].Text != ramText) item.SubItems[4].Text = ramText;
                    }
                }

                if (!string.IsNullOrEmpty(keepSelected))
                {
                    foreach (ListViewItem it in _lv.Items)
                    {
                        if (string.Equals(it.Tag as string, keepSelected, StringComparison.OrdinalIgnoreCase))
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
            RcRuntimeState.Connected => ("● Connected", Color.FromArgb(21, 128, 61)),
            RcRuntimeState.Starting => ("● Starting", Color.FromArgb(29, 78, 216)),
            RcRuntimeState.Reconnecting => ("● Reconnecting", Color.FromArgb(180, 83, 9)),
            RcRuntimeState.RunningAttached => ($"● Live ({s.Pid})", Color.FromArgb(21, 128, 61)),
            RcRuntimeState.RunningDesktopApp => (s.EnabledInConfig ? "● App (RC On)" : "● App (RC Off)", Color.FromArgb(3, 105, 161)),
            RcRuntimeState.AuthError => ("● Auth Expired", Color.FromArgb(185, 28, 28)),
            RcRuntimeState.Error => ("● Error", Color.FromArgb(185, 28, 28)),
            _ => (s.EnabledInConfig ? "○ Stopped" : "— Off", Color.FromArgb(100, 116, 139))
        };

        private void UpdateSelectionUI()
        {
            string? sel = GetSelectedProfileName();
            if (string.IsNullOrEmpty(sel))
            {
                _btnEditName.Enabled = false;
                _btnStartSel.Enabled = false;
                _btnStopSel.Enabled = false;
                _lblDetail.Text = "Select a profile to view live Remote Control details.";
                return;
            }

            string profPath = Path.Combine(AntigravityCore.ProfilesDir, sel);
            var snap = RemoteControlService.GetSnapshot(sel, forceDesktopRefresh: false, allowProcessScan: false);
            var (email, hasToken, _, _) = TokenService.GetTokenSummary(profPath);

            _btnEditName.Enabled = true;
            _btnStartSel.Enabled = hasToken && !snap.IsLiveAnywhere;
            _btnStopSel.Enabled = snap.IsRunning;

            _lblDetail.Text = $"{sel}  •  {snap.Hostname}" +
                (snap.Pid > 0 ? $"  •  PID {snap.Pid} ({snap.PrivateRamMb:0.0} MB priv)" : "") +
                $"  •  {snap.LastMessage}";

            _lblPhoneTip.Text = !hasToken
                ? $"Sign in via Refresh Token on main window before starting {sel}."
                : (!snap.EnabledInConfig && !snap.IsRunning)
                    ? $"Check the box next to {sel} to enable Remote Control (static host: \"{snap.Hostname}\")."
                    : $"Phone: switch Antigravity Mobile to {email} → select \"{snap.Hostname}\"";
        }

        private void OnItemChecked(object? sender, ItemCheckedEventArgs e)
        {
            if (_isPopulating) return;
            if (e.Item.Tag is not string name) return;
            string profPath = Path.Combine(AntigravityCore.ProfilesDir, name);
            var cur = AntigravityCore.GetRemoteControlSettings(profPath);
            if (cur.Enabled != e.Item.Checked)
            {
                AntigravityCore.SetRemoteControlSettings(profPath, e.Item.Checked, null);
                UpdateSelectionUI();
            }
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
                Text = $"Edit Remote Control Name — {name}",
                Size = new Size(Dpi(420), Dpi(170)),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                Font = Font
            };
            var lbl = new Label { Text = "Static host name (lowercase letters, digits, hyphens):", Location = new Point(Dpi(14), Dpi(14)), AutoSize = true };
            var txt = new TextBox { Text = cur.Hostname, Location = new Point(Dpi(14), Dpi(38)), Width = Dpi(374) };
            var btnReset = new Button { Text = "Reset Default", Location = new Point(Dpi(14), Dpi(76)), Size = new Size(Dpi(108), Dpi(30)) };
            btnReset.Click += (_, _) => txt.Text = AntigravityCore.BuildRcHostname(AntigravityCore.GetRcPrefixConfig(), name);
            var btnOk = new Button { Text = "Save", DialogResult = DialogResult.OK, Location = new Point(Dpi(224), Dpi(76)), Size = new Size(Dpi(78), Dpi(30)) };
            var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(Dpi(310), Dpi(76)), Size = new Size(Dpi(78), Dpi(30)) };
            dlg.Controls.AddRange(new Control[] { lbl, txt, btnReset, btnOk, btnCancel });
            dlg.AcceptButton = btnOk;
            dlg.CancelButton = btnCancel;

            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                string sanitized = AntigravityCore.SanitizeHostnameSlug(txt.Text);
                AntigravityCore.SetRemoteControlSettings(profPath, null, sanitized);
                var snap = RemoteControlService.GetSnapshot(name);
                if (snap.IsRunning)
                {
                    var restart = MessageBox.Show(this, $"Host name saved as '{sanitized}'. Restart '{name}' now so the new name takes effect?", "Remote Control", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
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
                _btnStartAll.Text = orig;
                _btnStartAll.Enabled = true;
            }
        }

        private async void OnStopAll(object? sender, EventArgs e)
        {
            _btnStopAll.Enabled = false;
            await Task.Run(RemoteControlService.StopAll);
            PopulateRows(forceDesktopRefresh: false);
            _btnStopAll.Enabled = true;
        }
    }
}
