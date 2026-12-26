using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AgVerse
{
    public class ProjectsManagerForm : GlassForm
    {
        private enum FilterMode { All, Shared, Unsynced, Excluded, Archived }

        private sealed class DisplayRow
        {
            public required ProjectInfo Project { get; init; }
            public required string StatusText { get; init; }
            public required Color StatusColor { get; init; }
            public required string PresenceText { get; init; }
            public required string FolderText { get; init; }
            public required bool FolderMissing { get; init; }
            public required bool IsUnsynced { get; init; }
        }

        private string _currentProfileName;
        private string _currentProfilePath = "";
        private List<ProfileInfo> _profiles = new();

        private Dictionary<string, ProjectInfo> _activeProjects = new(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, ProjectInfo> _archivedProjects = new(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, HashSet<string>> _projectPresenceMap = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HashSet<string>> _profileExclusionsMap = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _checkedProjectIds = new(StringComparer.OrdinalIgnoreCase);

        private bool _isPopulating = false;
        private bool _isRealizingHandle = false;
        private bool _isUpdatingProfileCombo = false;
        private bool _hasUnsavedChanges = false;
        private FilterMode _currentFilter = FilterMode.All;
        private string _searchFilter = "";
        private int _sortColumn = 1;
        private SortOrder _sortOrder = SortOrder.Ascending;
        private bool _isAdjustingColumns = false;

        // UI Controls
        private Label _lblWinSubtitle = null!;
        private GlassComboBox _cbProfile = null!;
        private GlassButton _btnRefreshToken = null!;
        private GlassTextBox _txtSearch = null!;
        private GlassButton _btnSyncAll = null!;
        private GlassButton _btnRefresh = null!;
        private readonly ToolTip _toolTip = new();

        private GlassButton _btnPillAll = null!;
        private GlassButton _btnPillShared = null!;
        private GlassButton _btnPillUnsynced = null!;
        private GlassButton _btnPillExcluded = null!;
        private GlassButton _btnPillArchived = null!;
        private Label _lblBatchSummary = null!;
        private GlassButton _btnCheckAll = null!;
        private GlassButton _btnClearChecks = null!;

        private GlassListView _lvProjects = null!;
        private Label _lblCountFoot = null!;
        private GlassButton _btnToggle = null!;
        private GlassButton _btnArchiveRestore = null!;
        private GlassButton _btnOpenFolder = null!;
        private GlassButton _btnSave = null!;
        private GlassButton _btnClose = null!;
        private ContextMenuStrip _contextMenu = null!;

        public ProjectsManagerForm(string? initialProfileName = null)
        {
            AutoScaleMode = AutoScaleMode.None;

            _profiles = AntigravityCore.GetOrderedProfiles(syncVault: false);
            _currentProfileName = initialProfileName ?? _profiles.FirstOrDefault()?.Name ?? "Default";
            UpdateProfilePath();

            LoadAllExclusions();
            ReloadProjectsData();

            InitializeComponent();
            GlassTheme.ThemeChanged += OnGlassThemeChanged;
            FormClosed += (_, _) => GlassTheme.ThemeChanged -= OnGlassThemeChanged;
        }

        private void OnGlassThemeChanged(GlassPalette prev, GlassPalette next)
        {
            if (IsDisposed) return;
            void Apply()
            {
                if (IsDisposed) return;
                GlassTheme.ApplyThemeTree(this, prev, next);
                ApplyFilterAndRender();
            }
            if (InvokeRequired) BeginInvoke((Action)Apply);
            else Apply();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _ = _lvProjects.Handle;
            ApplyFilterAndRender();
            AdjustColumnWidths();
            AdjustSearchBoxWidth();
            BeginInvoke((Action)(() => { if (!IsDisposed) ActiveControl = _lvProjects; }));
        }

        private void UpdateProfilePath()
        {
            _currentProfilePath = Path.Combine(AntigravityCore.ProfilesDir, _currentProfileName);
        }

        private void LoadAllExclusions()
        {
            _profileExclusionsMap.Clear();
            foreach (var p in _profiles)
            {
                _profileExclusionsMap[p.Name] = AntigravityCore.GetExclusions(p.Path);
            }
            if (!_profileExclusionsMap.ContainsKey(_currentProfileName) && Directory.Exists(_currentProfilePath))
            {
                _profileExclusionsMap[_currentProfileName] = AntigravityCore.GetExclusions(_currentProfilePath);
            }
            _hasUnsavedChanges = false;
        }

        private void ReloadProjectsData()
        {
            _activeProjects = AntigravityCore.GetAllProjects();
            _archivedProjects = AntigravityCore.GetArchivedProjects();
            _projectPresenceMap = AntigravityCore.GetProjectPresenceMap();
        }

        private void ReloadAllFromDisk()
        {
            _profiles = AntigravityCore.GetOrderedProfiles(syncVault: false);
            ReloadProjectsData();
            LoadAllExclusions();
            RefreshProfileComboBox();
        }

        private void RefreshProfileComboBox()
        {
            if (_cbProfile == null) return;
            _isUpdatingProfileCombo = true;
            try
            {
                _cbProfile.Items.Clear();
                foreach (var p in _profiles)
                {
                    _cbProfile.Items.Add(p.Name);
                }

                if (_cbProfile.Items.Contains(_currentProfileName))
                {
                    _cbProfile.SelectedItem = _currentProfileName;
                }
                else if (_cbProfile.Items.Count > 0)
                {
                    _cbProfile.SelectedIndex = 0;
                    _currentProfileName = _cbProfile.SelectedItem?.ToString() ?? "Default";
                }
                UpdateProfilePath();
            }
            finally
            {
                _isUpdatingProfileCombo = false;
            }
        }

        private HashSet<string> GetProfileExclusions(string profileName)
        {
            if (!_profileExclusionsMap.TryGetValue(profileName, out var set))
            {
                set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                _profileExclusionsMap[profileName] = set;
            }
            return set;
        }

        private HashSet<string> GetCurrentProfileExclusions() => GetProfileExclusions(_currentProfileName);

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
            Name = "ProjectsManagerForm";
            AccessibleName = "Manage Projects";
            Text = Localization.T("pm_title");
            GlassTheme.ApplyScaledWindowBounds(this, 1020, 650, 800, 500);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = GlassTheme.Shell;
            ForeColor = GlassTheme.TextHi;
            Font = GlassTheme.TypeScale.Body;

            Icon = Owner?.Icon ?? GlassTheme.LoadAppIcon();

            FormClosing += OnFormClosingPromptUnsaved;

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
                Text = "Manage Projects",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Title,
                ForeColor = GlassTheme.TextHi,
                Margin = new Padding(0, 0, Dpi(10), 0)
            };
            _lblWinSubtitle = new Label
            {
                Name = "lblPmSubtitle",
                Text = $"{_currentProfileName} · 0 on disk",
                AutoSize = true,
                UseMnemonic = false,
                Font = GlassTheme.TypeScale.Caption,
                ForeColor = GlassTheme.TextLo,
                Margin = new Padding(0, Dpi(2), 0, 0)
            };
            hdrLeft.Controls.Add(appIconMark);
            hdrLeft.Controls.Add(lblTitle);
            hdrLeft.Controls.Add(_lblWinSubtitle);

            var windowControls = new GlassWindowControls(this)
            {
                Name = "windowControlsPm",
                Dock = DockStyle.Right,
                ShowMaximizeButton = true
            };

            hdrStrip.Controls.Add(hdrLeft);
            hdrStrip.Controls.Add(windowControls);

            foreach (Control dragTarget in new Control[] { hdrStrip, hdrLeft, appIconMark, lblTitle, _lblWinSubtitle })
            {
                GlassTheme.AttachHeaderDrag(dragTarget, this);
            }

            var rootLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(Dpi(18), Dpi(6), Dpi(18), Dpi(14)),
                RowCount = 5,
                ColumnCount = 1,
                BackColor = GlassTheme.Shell
            };
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 0: Top toolbar
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 1: Filter pills & batch bar
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // 2: Projects Table
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 3: Hint strip
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // 4: Footer actions

            // 1. Top Toolbar (3-column grid so Search NEVER collides with Refresh Token!)
            var topGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(44),
                ColumnCount = 3,
                RowCount = 1,
                Padding = new Padding(0, Dpi(10), 0, Dpi(6)),
                Margin = Padding.Empty,
                BackColor = GlassTheme.Shell
            };
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            topGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var leftTop = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = new Padding(0, 0, Dpi(14), 0),
                Padding = Padding.Empty,
                Anchor = AnchorStyles.Left
            };
            leftTop.Controls.Add(new Label
            {
                Text = Localization.T("pm_lbl_profile"),
                Font = GlassTheme.TypeScale.Label,
                ForeColor = GlassTheme.TextMid,
                AutoSize = true,
                UseMnemonic = false,
                Margin = new Padding(0, Dpi(6), Dpi(8), 0)
            });

            _cbProfile = new GlassComboBox
            {
                Name = "cbTargetProfile",
                AccessibleName = "Target Profile",
                Width = Dpi(150),
                Height = Dpi(28),
                Font = GlassTheme.TypeScale.Button,
                Margin = new Padding(0, 0, Dpi(8), 0)
            };
            RefreshProfileComboBox();
            _cbProfile.SelectedIndexChanged += OnProfileChanged;

            _btnRefreshToken = new GlassButton
            {
                Name = "btnPmRefreshToken",
                Text = Localization.T("btn_refresh_token"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(130), Dpi(28)),
                Font = GlassTheme.TypeScale.CaptionMedium,
                IconPainter = GlassIcons.SyncArrows,
                Margin = Padding.Empty
            };
            _btnRefreshToken.Width = MeasureGlassButtonWidth(_btnRefreshToken, Dpi(118));
            _btnRefreshToken.Click += OnRefreshProfileTokenClick;

            leftTop.Controls.Add(_cbProfile);
            leftTop.Controls.Add(_btnRefreshToken);

            _txtSearch = new GlassTextBox
            {
                Name = "txtSearchProjects",
                AccessibleName = "Search projects or folders",
                Dock = DockStyle.Fill,
                Height = Dpi(28),
                PlaceholderText = Localization.T("pm_ph_search"),
                LeadingIcon = GlassIcons.SearchGlass,
                Margin = new Padding(0, 0, Dpi(8), 0)
            };
            _txtSearch.TextChanged += (_, _) =>
            {
                _searchFilter = _txtSearch.Text.Trim();
                ApplyFilterAndRender();
            };

            var rightTop = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                Anchor = AnchorStyles.Right
            };

            _btnSyncAll = new GlassButton
            {
                Name = "btnSyncAll",
                Text = Localization.T("btn_sync_all"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(106), Dpi(28)),
                Font = GlassTheme.TypeScale.CaptionMedium,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _btnSyncAll.Width = MeasureGlassButtonWidth(_btnSyncAll, Dpi(96));
            _btnSyncAll.Click += OnSyncAllClick;
            _toolTip.SetToolTip(_btnSyncAll, "Sync all shared projects across Master and every non-excluded profile");

            _btnRefresh = new GlassButton
            {
                Name = "btnPmRefresh",
                Text = Localization.T("btn_refresh"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(88), Dpi(28)),
                Font = GlassTheme.TypeScale.CaptionMedium,
                Margin = Padding.Empty
            };
            _btnRefresh.Width = MeasureGlassButtonWidth(_btnRefresh, Dpi(82));
            _btnRefresh.Click += OnRefreshClick;
            _toolTip.SetToolTip(_btnRefresh, "Reload profiles, project files, and sync status from disk");

            rightTop.Controls.Add(_btnSyncAll);
            rightTop.Controls.Add(_btnRefresh);

            topGrid.Controls.Add(leftTop, 0, 0);
            topGrid.Controls.Add(_txtSearch, 1, 0);
            topGrid.Controls.Add(rightTop, 2, 0);
            rootLayout.Controls.Add(topGrid, 0, 0);

            // 2. Filter Pills & Batch Summary Bar
            var filterBand = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(38),
                Padding = new Padding(0, Dpi(2), 0, Dpi(8)),
                Margin = Padding.Empty
            };
            filterBand.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, filterBand.Height - 1, filterBand.Width, filterBand.Height - 1);
            };

            var pillsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _btnPillAll = CreatePillButton("All (0)", FilterMode.All, null);
            _btnPillShared = CreatePillButton("Shared (0)", FilterMode.Shared, GlassTheme.Live);
            _btnPillUnsynced = CreatePillButton("Unsynced (0)", FilterMode.Unsynced, GlassTheme.Warn);
            _btnPillExcluded = CreatePillButton("Excluded (0)", FilterMode.Excluded, GlassTheme.TextLo);
            _btnPillArchived = CreatePillButton("Archived (0)", FilterMode.Archived, GlassTheme.TextLo);
            _toolTip.SetToolTip(_btnPillUnsynced, "Projects whose disk presence across profiles does not match sharing/exclusion rules");
            pillsPanel.Controls.AddRange(new Control[] { _btnPillAll, _btnPillShared, _btnPillUnsynced, _btnPillExcluded, _btnPillArchived });

            var batchPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _lblBatchSummary = new Label
            {
                Name = "lblBatchSummary",
                Text = "0 targeted",
                AutoSize = true,
                Font = GlassTheme.CreateMonoFont(8.25f),
                ForeColor = GlassTheme.TextMid,
                Margin = new Padding(0, Dpi(6), Dpi(8), 0)
            };
            _btnCheckAll = new GlassButton
            {
                Name = "btnCheckAllVisible",
                Text = "Check All",
                Variant = ButtonVariant.Ghost,
                Size = new Size(Dpi(78), Dpi(26)),
                Font = GlassTheme.CreateUiFont(8.5f),
                Margin = new Padding(0, 0, Dpi(2), 0)
            };
            _btnCheckAll.Click += (_, _) => SetAllVisibleChecked(true);

            _btnClearChecks = new GlassButton
            {
                Name = "btnClearVisible",
                Text = "Clear",
                Variant = ButtonVariant.Ghost,
                Size = new Size(Dpi(58), Dpi(26)),
                Font = GlassTheme.CreateUiFont(8.5f),
                Margin = Padding.Empty
            };
            _btnClearChecks.Click += (_, _) => SetAllVisibleChecked(false);

            batchPanel.Controls.AddRange(new Control[] { _lblBatchSummary, _btnCheckAll, _btnClearChecks });
            filterBand.Controls.Add(batchPanel);
            filterBand.Controls.Add(pillsPanel);
            rootLayout.Controls.Add(filterBand, 0, 1);

            // 3. Dark Owner-Drawn 5-Column Projects Table
            _lvProjects = new GlassListView
            {
                Name = "lvProjects",
                AccessibleName = "Projects Table",
                Dock = DockStyle.Fill,
                View = View.Details,
                MultiSelect = true,
                CheckBoxes = true,
                Margin = new Padding(0, Dpi(4), 0, Dpi(4))
            };

            _lvProjects.Columns.Add("Status", Dpi(138), HorizontalAlignment.Left);
            _lvProjects.Columns.Add("Project Name", Dpi(190), HorizontalAlignment.Left);
            _lvProjects.Columns.Add("Profiles", Dpi(148), HorizontalAlignment.Left);
            _lvProjects.Columns.Add("Workspace Folder", Dpi(330), HorizontalAlignment.Left);
            _lvProjects.Columns.Add("ID", Dpi(92), HorizontalAlignment.Right);

            GlassTheme.ApplyDarkListView(_lvProjects, new GlassTheme.DarkListViewOptions
            {
                RowHeight = 30,
                GetHoveredItem = () => _lvProjects.HoveredItem,
                ColumnAlignment = col => col == 4 ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                ColumnPathEllipsis = col => col == 3,
                SortIndicator = col => col == _sortColumn ? (_sortOrder == SortOrder.Descending ? "▼" : "▲") : null,
                SubItemPill = (item, col) =>
                {
                    if (col != 0 || item.Tag is not DisplayRow row) return null;
                    if (row.Project.IsArchived) return (GlassTheme.TextLo, GlassTheme.Control, GlassTheme.Border, GlassTheme.TextMid);
                    if (row.StatusColor == GlassTheme.Live) return (GlassTheme.Live, GlassTheme.LiveBg, GlassTheme.LiveBorder, GlassTheme.Live);
                    if (row.StatusColor == GlassTheme.Info) return (GlassTheme.Info, GlassTheme.InfoBg, GlassTheme.InfoBorder, GlassTheme.Info);
                    if (row.StatusColor == GlassTheme.Warn) return (GlassTheme.Warn, GlassTheme.WarnBg, GlassTheme.WarnBorder, GlassTheme.WarnAlertFg);
                    return (GlassTheme.TextLo, GlassTheme.Control, GlassTheme.Border, GlassTheme.TextMid);
                },
                SubItemStyle = (item, col) =>
                {
                    if (item.Tag is not DisplayRow row)
                        return (false, Color.Empty, GlassTheme.TextHi, false);

                    return col switch
                    {
                        0 => (true, row.StatusColor, row.StatusColor, false),
                        1 => (false, Color.Empty, row.Project.IsArchived ? GlassTheme.TextLo : GlassTheme.TextHi, false),
                        2 => (false, Color.Empty, row.IsUnsynced ? GlassTheme.WarnAlertFg : GlassTheme.TextMid, true),
                        3 => (false, Color.Empty, row.FolderMissing ? GlassTheme.Warn : GlassTheme.TextMid, true),
                        4 => (false, Color.Empty, GlassTheme.TextLo, true),
                        _ => (false, Color.Empty, GlassTheme.TextHi, false)
                    };
                }
            });

            _lvProjects.HandleCreated += (_, _) =>
            {
                if (_lvProjects.Items.Count > 0)
                {
                    _isRealizingHandle = true;
                    if (IsHandleCreated)
                        BeginInvoke((Action)(() => _isRealizingHandle = false));
                    else
                        _isRealizingHandle = false;
                }
            };
            _lvProjects.SelectedIndexChanged += OnSelectedProjectChanged;
            _lvProjects.ItemChecked += OnItemChecked;
            _lvProjects.DoubleClick += (s, e) => OnOpenFolderClick(s, e);
            _lvProjects.ColumnClick += OnColumnClick;
            _lvProjects.Resize += (_, _) => AdjustColumnWidths();
            _lvProjects.SizeChanged += (_, _) => AdjustColumnWidths();
            _lvProjects.ColumnWidthChanged += (_, e) =>
            {
                if (e.ColumnIndex != 3) AdjustColumnWidths();
            };
            Shown += (_, _) => { AdjustColumnWidths(); AdjustSearchBoxWidth(); };
            Resize += (_, _) => AdjustSearchBoxWidth();

            // Context Menu (Dark Glass)
            _contextMenu = new ContextMenuStrip
            {
                Renderer = new GlassMenuRenderer(),
                ShowImageMargin = false,
                Font = GlassTheme.CreateUiFont(9f)
            };
            var mnuShare = new ToolStripMenuItem("Share in Selected Profile", null, (_, _) => SetSelectedProjectsExclusion(false));
            var mnuExclude = new ToolStripMenuItem("Exclude from Selected Profile", null, (_, _) => SetSelectedProjectsExclusion(true));
            var mnuShareAll = new ToolStripMenuItem("Share Across ALL Profiles && Sync", null, (_, _) => ApplyGlobalScopeForSelected(keepOnlyHere: false));
            var mnuKeepHereOnly = new ToolStripMenuItem("Keep ONLY in Selected Profile", null, (_, _) => ApplyGlobalScopeForSelected(keepOnlyHere: true));
            var mnuArchive = new ToolStripMenuItem("Archive Globally", null, OnArchiveRestoreClick);
            var mnuCheckAll = new ToolStripMenuItem("Check All Visible", null, (_, _) => SetAllVisibleChecked(true));
            var mnuClearChecks = new ToolStripMenuItem("Uncheck All", null, (_, _) => SetAllVisibleChecked(false));
            var mnuOpen = new ToolStripMenuItem("Open Workspace Folder", null, OnOpenFolderClick);

            _contextMenu.Items.AddRange(new ToolStripItem[]
            {
                mnuShare,
                mnuExclude,
                new ToolStripSeparator(),
                mnuShareAll,
                mnuKeepHereOnly,
                new ToolStripSeparator(),
                mnuArchive,
                new ToolStripSeparator(),
                mnuCheckAll,
                mnuClearChecks,
                new ToolStripSeparator(),
                mnuOpen
            });

            _contextMenu.Opening += (_, _) =>
            {
                var targets = GetTargetProjects();
                bool hasTargets = targets.Count > 0;
                bool hasActive = targets.Any(t => !t.IsArchived);
                bool onlyArchived = hasTargets && targets.All(t => t.IsArchived);

                mnuShare.Enabled = hasActive;
                mnuExclude.Enabled = hasActive;
                mnuShareAll.Enabled = hasActive;
                mnuKeepHereOnly.Enabled = hasActive;
                mnuKeepHereOnly.Text = $"Keep ONLY in '{_currentProfileName}' (Exclude Others)";

                mnuArchive.Enabled = hasTargets;
                mnuArchive.Text = onlyArchived ? "Restore from Archive" : "Archive Globally";

                mnuOpen.Enabled = targets.Count == 1 &&
                                  !string.IsNullOrEmpty(targets[0].FolderPath) &&
                                  Directory.Exists(targets[0].FolderPath);
            };
            _lvProjects.ContextMenuStrip = _contextMenu;

            rootLayout.Controls.Add(_lvProjects, 0, 2);

            // 4. Hint Strip
            var hintStrip = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(30),
                Padding = new Padding(0, Dpi(6), 0, Dpi(4)),
                Margin = Padding.Empty
            };
            hintStrip.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, 0, hintStrip.Width, 0);
            };
            _lblCountFoot = new Label
            {
                Name = "lblPmCountFoot",
                Text = "All = 0 active + 0 archived",
                Dock = DockStyle.Right,
                AutoSize = true,
                UseMnemonic = false,
                Padding = new Padding(Dpi(14), 0, 0, 0),
                Font = GlassTheme.TypeScale.MonoSmall,
                ForeColor = GlassTheme.TextMid,
                TextAlign = ContentAlignment.MiddleRight
            };
            var lblHint = new Label
            {
                Text = "Checked boxes override row selection and persist across filters. Right-click a row for Share Across All or Keep Only Here.",
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                Font = GlassTheme.CreateUiFont(8.25f),
                ForeColor = GlassTheme.TextLo,
                TextAlign = ContentAlignment.MiddleLeft
            };
            hintStrip.Controls.Add(lblHint);
            hintStrip.Controls.Add(_lblCountFoot);
            rootLayout.Controls.Add(hintStrip, 0, 3);

            // 5. Footer Action Bar
            var actionPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Height = Dpi(44),
                Padding = new Padding(0, Dpi(10), 0, 0),
                Margin = Padding.Empty
            };
            actionPanel.Paint += (_, e) =>
            {
                using var pen = new Pen(GlassTheme.Hairline, 1f);
                e.Graphics.DrawLine(pen, 0, 0, actionPanel.Width, 0);
            };

            var leftActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _btnToggle = new GlassButton
            {
                Name = "btnToggleExclude",
                Text = Localization.T("pm_btn_exclude"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(168), Dpi(31)),
                Enabled = false,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _btnToggle.Width = MeasureGlassButtonWidth(_btnToggle, Dpi(148));
            _btnToggle.Click += OnToggleExcludeClick;

            _btnArchiveRestore = new GlassButton
            {
                Name = "btnArchiveRestore",
                Text = Localization.T("btn_archive"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(152), Dpi(31)),
                Enabled = false,
                Margin = new Padding(0, 0, Dpi(6), 0)
            };
            _btnArchiveRestore.Width = MeasureGlassButtonWidth(_btnArchiveRestore, Dpi(136));
            _btnArchiveRestore.Click += OnArchiveRestoreClick;

            _btnOpenFolder = new GlassButton
            {
                Name = "btnOpenFolder",
                Text = Localization.T("pm_btn_open_folder"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(112), Dpi(31)),
                Enabled = false,
                Margin = Padding.Empty
            };
            _btnOpenFolder.Width = MeasureGlassButtonWidth(_btnOpenFolder, Dpi(104));
            _btnOpenFolder.Click += OnOpenFolderClick;

            leftActions.Controls.Add(_btnToggle);
            leftActions.Controls.Add(_btnArchiveRestore);
            leftActions.Controls.Add(_btnOpenFolder);

            var rightActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _btnSave = new GlassButton
            {
                Name = "btnSaveAndSync",
                AccessibleName = "Save and Sync All",
                Text = Localization.T("pm_btn_save_sync"),
                Variant = ButtonVariant.Luminous,
                Size = new Size(Dpi(140), Dpi(31)),
                Font = GlassTheme.TypeScale.ButtonCta,
                Margin = new Padding(0, 0, Dpi(8), 0)
            };
            _btnSave.Width = MeasureGlassButtonWidth(_btnSave, Dpi(130));
            _btnSave.Click += OnSaveClick;

            _btnClose = new GlassButton
            {
                Name = "btnCloseProjects",
                Text = Localization.T("btn_close"),
                Variant = ButtonVariant.Secondary,
                Size = new Size(Dpi(82), Dpi(31)),
                DialogResult = DialogResult.Cancel,
                Margin = Padding.Empty
            };
            _btnClose.Width = MeasureGlassButtonWidth(_btnClose, Dpi(78));

            rightActions.Controls.Add(_btnSave);
            rightActions.Controls.Add(_btnClose);

            actionPanel.Controls.Add(rightActions);
            actionPanel.Controls.Add(leftActions);
            rootLayout.Controls.Add(actionPanel, 0, 4);

            CancelButton = _btnClose;
            Controls.Add(rootLayout);
            Controls.Add(hdrStrip);
        }

        private GlassButton CreatePillButton(string text, FilterMode mode, Color? dotColor)
        {
            var btn = new GlassButton
            {
                Name = $"btnFilter{mode}",
                Text = text,
                Variant = ButtonVariant.Pill,
                DotColor = dotColor,
                Height = Dpi(26),
                Width = Dpi(96),
                Font = GlassTheme.CreateUiFont(8.25f),
                Margin = new Padding(0, 0, Dpi(6), 0),
                Tag = mode
            };
            btn.Click += (_, _) =>
            {
                _currentFilter = mode;
                ApplyFilterAndRender();
            };
            return btn;
        }

        private void ResizePillToFit(GlassButton btn)
        {
            var sz = TextRenderer.MeasureText(btn.Text, btn.Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            int extra = btn.DotColor.HasValue ? Dpi(32) : Dpi(22);
            btn.Width = Math.Max(Dpi(72), sz.Width + extra);
        }

        private void UpdatePillStyles(int unsyncedCount)
        {
            _btnPillUnsynced.DotColor = unsyncedCount > 0 ? GlassTheme.Warn : GlassTheme.TextLo;
            UpdatePillStyle(_btnPillAll, FilterMode.All, highlightAlert: false);
            UpdatePillStyle(_btnPillShared, FilterMode.Shared, highlightAlert: false);
            UpdatePillStyle(_btnPillUnsynced, FilterMode.Unsynced, highlightAlert: unsyncedCount > 0);
            UpdatePillStyle(_btnPillExcluded, FilterMode.Excluded, highlightAlert: false);
            UpdatePillStyle(_btnPillArchived, FilterMode.Archived, highlightAlert: false);
        }

        private void UpdatePillStyle(GlassButton btn, FilterMode mode, bool highlightAlert)
        {
            if (_currentFilter == mode)
                btn.Variant = ButtonVariant.PillActive;
            else if (highlightAlert)
                btn.Variant = ButtonVariant.PillAlert;
            else
                btn.Variant = ButtonVariant.Pill;

            ResizePillToFit(btn);
        }

        private void OnProfileChanged(object? sender, EventArgs e)
        {
            if (_isUpdatingProfileCombo) return;
            string? sel = _cbProfile.SelectedItem?.ToString();
            if (!string.IsNullOrEmpty(sel) && sel != _currentProfileName)
            {
                _currentProfileName = sel;
                _checkedProjectIds.Clear();
                UpdateProfilePath();
                ApplyFilterAndRender();
            }
        }

        private void ExecuteSyncAll(bool showSuccessMessage)
        {
            SaveAllExclusionsToDisk();
            var res = AntigravityCore.SyncAllProfiles();
            _checkedProjectIds.Clear();
            ReloadAllFromDisk();
            ApplyFilterAndRender();

            if (showSuccessMessage)
            {
                string msg = (res.FilesCopied > 0 || res.FilesRemoved > 0)
                    ? $"Synchronized projects across {res.ProfilesTouched} profile(s):\n• Copied/Updated: {res.FilesCopied}\n• Removed (excluded/archived): {res.FilesRemoved}" +
                      (res.SyncedProjectNames.Count > 0 ? $"\n\nProjects synced: {string.Join(", ", res.SyncedProjectNames)}" : "")
                    : $"All {_profiles.Count} profiles are already synchronized ({_activeProjects.Count} active projects).";

                MessageBox.Show(this, msg, "Sync All Profiles - AgVerse", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void OnSyncAllClick(object? sender, EventArgs e)
        {
            ExecuteSyncAll(showSuccessMessage: true);
        }

        private void OnRefreshClick(object? sender, EventArgs e)
        {
            if (_hasUnsavedChanges)
            {
                var saveAsk = MessageBox.Show(
                    this,
                    "You have unsaved exclusion edits in this window.\n\nSave them before reloading from disk?",
                    "Unsaved Changes - AgVerse",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question);

                if (saveAsk == DialogResult.Cancel) return;
                if (saveAsk == DialogResult.Yes) SaveAllExclusionsToDisk();
            }

            _checkedProjectIds.Clear();
            ReloadAllFromDisk();
            ApplyFilterAndRender();

            int unsyncedCount = CountUnsyncedActiveProjects();
            if (unsyncedCount > 0)
            {
                var syncAsk = MessageBox.Show(
                    this,
                    $"Projects reloaded from disk.\n\nDetected {unsyncedCount} unsynced project(s) across profiles (see the 'Unsynced' tab & 'Profiles' column).\n\nWould you like to sync all profiles right now?",
                    "Projects Refreshed - AgVerse",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information);

                if (syncAsk == DialogResult.Yes)
                {
                    ExecuteSyncAll(showSuccessMessage: true);
                }
            }
            else
            {
                MessageBox.Show(
                    this,
                    $"Projects reloaded from disk.\nAll {_profiles.Count} profiles are in sync ({_activeProjects.Count} active project(s)).",
                    "Projects Refreshed - AgVerse",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        private async void OnRefreshProfileTokenClick(object? sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_currentProfilePath) || !Directory.Exists(_currentProfilePath))
            {
                MessageBox.Show(this, "Profile directory not found.", Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var (success, message) = await TokenService.RefreshTokenForProfileAsync(_currentProfilePath, _currentProfileName);
            if (success)
            {
                MessageBox.Show(this, message, "Token Refreshed", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                    var (authSuccess, authMsg) = await TokenService.AuthenticateInBrowserAsync(_currentProfilePath, _currentProfileName);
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

        private (string presenceText, bool isUnsyncedGlobally) EvaluateProjectPresence(ProjectInfo p)
        {
            if (p.IsArchived)
            {
                return ("Archived (Global)", false);
            }

            int total = _profiles.Count;
            var presentSet = _projectPresenceMap.TryGetValue(p.Id, out var s) ? s : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var excludedProfiles = new List<string>();
            var missingExpected = new List<string>();
            bool presentWhileExcluded = false;

            foreach (var prof in _profiles)
            {
                bool isExcl = GetProfileExclusions(prof.Name).Contains(p.Id);
                bool isOnDisk = presentSet.Contains(prof.Name);

                if (isExcl)
                {
                    excludedProfiles.Add(prof.Name);
                    if (isOnDisk) presentWhileExcluded = true;
                }
                else if (!isOnDisk)
                {
                    missingExpected.Add(prof.Name);
                }
            }

            bool isUnsynced = missingExpected.Count > 0 || presentWhileExcluded;

            if (presentSet.Count == total && excludedProfiles.Count == 0 && !isUnsynced)
            {
                return ($"All ({total}/{total})", false);
            }

            if (presentSet.Count == 1 && missingExpected.Count > 0)
            {
                string onlyProf = presentSet.First();
                return ($"1/{total} (Only: {onlyProf})", true);
            }

            if (excludedProfiles.Count > 0 && !isUnsynced)
            {
                return ($"{presentSet.Count}/{total} ({excludedProfiles.Count} excl.)", false);
            }

            if (isUnsynced)
            {
                return ($"{presentSet.Count}/{total} ({missingExpected.Count} missing)", true);
            }

            return ($"{presentSet.Count}/{total}", false);
        }

        private int CountUnsyncedActiveProjects()
        {
            int count = 0;
            foreach (var p in _activeProjects.Values)
            {
                if (EvaluateProjectPresence(p).isUnsyncedGlobally) count++;
            }
            return count;
        }

        private (string statusText, Color statusColor) EvaluateTargetProfileStatus(
            ProjectInfo p,
            HashSet<string> targetExclusions,
            bool isUnsyncedGlobally)
        {
            if (p.IsArchived)
            {
                return ("Archived", GlassTheme.TextLo);
            }

            bool isExcl = targetExclusions.Contains(p.Id);
            bool presentHere = _projectPresenceMap.TryGetValue(p.Id, out var set) && set.Contains(_currentProfileName);

            if (isExcl)
            {
                return presentHere
                    ? ("Excl. (On Disk)", GlassTheme.Warn)
                    : ("Excluded", GlassTheme.Warn);
            }

            if (!presentHere)
            {
                return ("Pending Sync", GlassTheme.Info);
            }

            if (isUnsyncedGlobally)
            {
                return ("Partial Sync", GlassTheme.Info);
            }

            return ("Shared", GlassTheme.Live);
        }

        private void ApplyFilterAndRender()
        {
            var exclusions = GetCurrentProfileExclusions();

            int totalActive = _activeProjects.Count;
            int totalArchived = _archivedProjects.Count;
            int excludedCount = _activeProjects.Keys.Count(k => exclusions.Contains(k));
            int sharedCount = totalActive - excludedCount;
            int unsyncedCount = CountUnsyncedActiveProjects();

            int onDiskInCurrent = _activeProjects.Values.Count(p =>
                _projectPresenceMap.TryGetValue(p.Id, out var set) && set.Contains(_currentProfileName));
            Text = Localization.T("pm_title_profile", _currentProfileName, onDiskInCurrent);
            _lblWinSubtitle.Text = $"{_currentProfileName} · {onDiskInCurrent} on disk";
            _lblCountFoot.Text = $"All = {totalActive} active + {totalArchived} archived";

            _btnPillAll.Text = $"All ({totalActive + totalArchived})";
            _btnPillShared.Text = $"Shared ({sharedCount})";
            _btnPillUnsynced.Text = $"Unsynced ({unsyncedCount})";
            _btnPillExcluded.Text = $"Excluded ({excludedCount})";
            _btnPillArchived.Text = $"Archived ({totalArchived})";
            UpdatePillStyles(unsyncedCount);

            if (unsyncedCount > 0)
            {
                _btnSyncAll.Text = $"{Localization.T("btn_sync_all")} ({unsyncedCount})";
                _btnSyncAll.Variant = ButtonVariant.PillAlert;
            }
            else
            {
                _btnSyncAll.Text = Localization.T("btn_sync_all");
                _btnSyncAll.Variant = ButtonVariant.Secondary;
            }
            _btnSyncAll.Width = MeasureGlassButtonWidth(_btnSyncAll, Dpi(96));

            var rows = new List<DisplayRow>();

            foreach (var p in _activeProjects.Values)
            {
                bool isExcluded = exclusions.Contains(p.Id);
                var (presenceText, isUnsyncedGlobally) = EvaluateProjectPresence(p);

                if (_currentFilter == FilterMode.Shared && isExcluded) continue;
                if (_currentFilter == FilterMode.Excluded && !isExcluded) continue;
                if (_currentFilter == FilterMode.Unsynced && !isUnsyncedGlobally) continue;
                if (_currentFilter == FilterMode.Archived) continue;

                if (!MatchesSearch(p, presenceText)) continue;

                var (statusText, statusColor) = EvaluateTargetProfileStatus(p, exclusions, isUnsyncedGlobally);
                bool missingFolder = !string.IsNullOrEmpty(p.FolderPath) && !Directory.Exists(p.FolderPath);
                string folderDisplay = string.IsNullOrEmpty(p.FolderPath)
                    ? "(Unknown path)"
                    : (missingFolder ? "[Missing] " + p.FolderPath : p.FolderPath);

                rows.Add(new DisplayRow
                {
                    Project = p,
                    StatusText = statusText,
                    StatusColor = statusColor,
                    PresenceText = presenceText,
                    FolderText = folderDisplay,
                    FolderMissing = missingFolder,
                    IsUnsynced = isUnsyncedGlobally
                });
            }

            if (_currentFilter == FilterMode.All || _currentFilter == FilterMode.Archived)
            {
                foreach (var p in _archivedProjects.Values)
                {
                    if (!MatchesSearch(p, "Archived")) continue;
                    bool missingFolder = !string.IsNullOrEmpty(p.FolderPath) && !Directory.Exists(p.FolderPath);
                    string folderDisplay = string.IsNullOrEmpty(p.FolderPath)
                        ? "(Unknown path)"
                        : (missingFolder ? "[Missing] " + p.FolderPath : p.FolderPath);

                    rows.Add(new DisplayRow
                    {
                        Project = p,
                        StatusText = "Archived",
                        StatusColor = GlassTheme.TextLo,
                        PresenceText = "Archived (Global)",
                        FolderText = folderDisplay,
                        FolderMissing = missingFolder,
                        IsUnsynced = false
                    });
                }
            }

            SortRows(rows);

            _isPopulating = true;
            try
            {
                _lvProjects.BeginUpdate();
                _lvProjects.Items.Clear();

                for (int i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    var p = row.Project;

                    var item = new ListViewItem(row.StatusText)
                    {
                        UseItemStyleForSubItems = false,
                        Tag = row,
                        Checked = _checkedProjectIds.Contains(p.Id)
                    };
                    item.SubItems.Add(p.Name);
                    item.SubItems.Add(row.PresenceText);
                    item.SubItems.Add(row.FolderText);
                    item.SubItems.Add(p.Id.Length > 8 ? p.Id.Substring(0, 8) + "..." : p.Id);

                    _lvProjects.Items.Add(item);
                }

                _lvProjects.EndUpdate();
            }
            finally
            {
                _isPopulating = false;
            }

            _lvProjects.Invalidate();
            AdjustColumnWidths();
            UpdateActionButtons();
        }

        private void OnColumnClick(object? sender, ColumnClickEventArgs e)
        {
            if (e.Column == _sortColumn)
            {
                _sortOrder = _sortOrder == SortOrder.Ascending ? SortOrder.Descending : SortOrder.Ascending;
            }
            else
            {
                _sortColumn = e.Column;
                _sortOrder = SortOrder.Ascending;
            }
            ApplyFilterAndRender();
        }

        private void SortRows(List<DisplayRow> rows)
        {
            Comparison<DisplayRow> cmp = _sortColumn switch
            {
                0 => (a, b) => string.Compare(a.StatusText, b.StatusText, StringComparison.OrdinalIgnoreCase),
                2 => (a, b) => string.Compare(a.PresenceText, b.PresenceText, StringComparison.OrdinalIgnoreCase),
                3 => (a, b) => string.Compare(a.Project.FolderPath, b.Project.FolderPath, StringComparison.OrdinalIgnoreCase),
                4 => (a, b) => string.Compare(a.Project.Id, b.Project.Id, StringComparison.OrdinalIgnoreCase),
                _ => (a, b) => string.Compare(a.Project.Name, b.Project.Name, StringComparison.OrdinalIgnoreCase)
            };

            rows.Sort((a, b) =>
            {
                int res = cmp(a, b);
                if (res == 0)
                {
                    res = string.Compare(a.Project.Name, b.Project.Name, StringComparison.OrdinalIgnoreCase);
                }
                return _sortOrder == SortOrder.Descending ? -res : res;
            });
        }

        private void OnItemChecked(object? sender, ItemCheckedEventArgs e)
        {
            if (_isPopulating || _isRealizingHandle || !_lvProjects.IsHandleCreated) return;
            if (e.Item?.Tag is DisplayRow row)
            {
                if (e.Item.Checked) _checkedProjectIds.Add(row.Project.Id);
                else _checkedProjectIds.Remove(row.Project.Id);
            }
            UpdateActionButtons();
        }

        private void SetAllVisibleChecked(bool check)
        {
            _isPopulating = true;
            _lvProjects.BeginUpdate();
            try
            {
                foreach (ListViewItem item in _lvProjects.Items)
                {
                    item.Checked = check;
                    if (item.Tag is DisplayRow row)
                    {
                        if (check) _checkedProjectIds.Add(row.Project.Id);
                        else _checkedProjectIds.Remove(row.Project.Id);
                    }
                }
            }
            finally
            {
                _lvProjects.EndUpdate();
                _isPopulating = false;
            }
            UpdateActionButtons();
        }

        private void AdjustColumnWidths()
        {
            if (_isAdjustingColumns || _lvProjects == null || _lvProjects.Columns.Count < 5) return;
            try
            {
                _isAdjustingColumns = true;
                int w = _lvProjects.ClientSize.Width;
                if (w <= 100) return;
                int usable = Math.Max(100, w);
                int c0 = Math.Max(Dpi(130), (int)(usable * 0.16));
                int c1 = Math.Max(Dpi(155), (int)(usable * 0.21));
                int c2 = Math.Max(Dpi(118), (int)(usable * 0.14));
                int c4 = Math.Max(Dpi(80), (int)(usable * 0.10));
                int c3 = Math.Max(Dpi(140), usable - c0 - c1 - c2 - c4);
                _lvProjects.Columns[0].Width = c0;
                _lvProjects.Columns[1].Width = c1;
                _lvProjects.Columns[2].Width = c2;
                _lvProjects.Columns[3].Width = c3;
                _lvProjects.Columns[4].Width = c4;
            }
            catch { }
            finally
            {
                _isAdjustingColumns = false;
            }
        }

        private void AdjustSearchBoxWidth()
        {
            // Managed automatically by topGrid column 1 (100% flex fill)
        }

        private bool MatchesSearch(ProjectInfo p, string extraText)
        {
            if (string.IsNullOrEmpty(_searchFilter)) return true;
            return p.Name.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase) ||
                   p.FolderPath.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase) ||
                   p.Id.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase) ||
                   extraText.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase);
        }

        private void OnSelectedProjectChanged(object? sender, EventArgs e)
        {
            UpdateActionButtons();
        }

        private List<ProjectInfo> GetTargetProjects()
        {
            var list = new List<ProjectInfo>();

            if (_checkedProjectIds.Count > 0)
            {
                foreach (var id in _checkedProjectIds)
                {
                    if (_activeProjects.TryGetValue(id, out var p)) list.Add(p);
                    else if (_archivedProjects.TryGetValue(id, out var ap)) list.Add(ap);
                }
            }

            if (list.Count == 0 && _lvProjects.SelectedItems.Count > 0)
            {
                foreach (ListViewItem item in _lvProjects.SelectedItems)
                {
                    if (item.Tag is DisplayRow row) list.Add(row.Project);
                }
            }

            return list;
        }

        private ProjectInfo? GetSelectedProject()
        {
            var list = GetTargetProjects();
            return list.Count > 0 ? list[0] : null;
        }

        private void UpdateBatchSummaryLabel()
        {
            if (_lblBatchSummary == null) return;
            if (_checkedProjectIds.Count > 0)
            {
                var visibleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (ListViewItem item in _lvProjects.Items)
                {
                    if (item.Tag is DisplayRow row) visibleIds.Add(row.Project.Id);
                }
                int hidden = _checkedProjectIds.Count(id => !visibleIds.Contains(id));
                _lblBatchSummary.Text = hidden > 0
                    ? $"{_checkedProjectIds.Count} checked · {hidden} hidden"
                    : $"{_checkedProjectIds.Count} checked";
            }
            else if (_lvProjects.SelectedItems.Count > 0)
            {
                _lblBatchSummary.Text = $"{_lvProjects.SelectedItems.Count} selected";
            }
            else
            {
                _lblBatchSummary.Text = "0 targeted";
            }
        }

        private void UpdateActionButtons()
        {
            UpdateBatchSummaryLabel();

            var targets = GetTargetProjects();
            if (targets.Count == 0)
            {
                _btnToggle.Enabled = false;
                _btnToggle.Text = Localization.T("pm_btn_exclude");
                _btnToggle.Variant = ButtonVariant.Secondary;
                _btnArchiveRestore.Enabled = false;
                _btnArchiveRestore.Text = Localization.T("btn_archive");
                _btnArchiveRestore.Variant = ButtonVariant.Secondary;
                _btnOpenFolder.Enabled = false;
                return;
            }

            _btnOpenFolder.Enabled = (targets.Count == 1) &&
                                     !string.IsNullOrEmpty(targets[0].FolderPath) &&
                                     Directory.Exists(targets[0].FolderPath);

            var exclusions = GetCurrentProfileExclusions();
            int activeCount = targets.Count(t => !t.IsArchived);
            int archivedCount = targets.Count(t => t.IsArchived);
            int excludedCount = targets.Count(t => !t.IsArchived && exclusions.Contains(t.Id));
            int sharedCount = targets.Count(t => !t.IsArchived && !exclusions.Contains(t.Id));

            if (activeCount > 0)
            {
                _btnToggle.Enabled = true;
                if (targets.Count == 1)
                {
                    var p = targets[0];
                    if (exclusions.Contains(p.Id))
                    {
                        _btnToggle.Text = Localization.T("pm_btn_share");
                        _btnToggle.Variant = ButtonVariant.Secondary;
                    }
                    else
                    {
                        _btnToggle.Text = Localization.T("pm_btn_exclude");
                        _btnToggle.Variant = ButtonVariant.Secondary;
                    }
                }
                else
                {
                    _btnToggle.Text = sharedCount > 0
                        ? $"Exclude Checked ({sharedCount})"
                        : $"Share Checked ({excludedCount})";
                    _btnToggle.Variant = ButtonVariant.Secondary;
                }
            }
            else
            {
                _btnToggle.Enabled = false;
                _btnToggle.Text = Localization.T("pm_btn_exclude");
                _btnToggle.Variant = ButtonVariant.Secondary;
            }

            if (targets.Count == 1)
            {
                var p = targets[0];
                _btnArchiveRestore.Enabled = true;
                if (p.IsArchived)
                {
                    _btnArchiveRestore.Text = "Restore from Archive";
                    _btnArchiveRestore.Variant = ButtonVariant.Secondary;
                }
                else
                {
                    _btnArchiveRestore.Text = Localization.T("btn_archive");
                    _btnArchiveRestore.Variant = ButtonVariant.Secondary;
                }
            }
            else
            {
                _btnArchiveRestore.Enabled = true;
                if (activeCount > 0 && archivedCount == 0)
                    _btnArchiveRestore.Text = $"Archive Checked ({activeCount})";
                else if (archivedCount > 0 && activeCount == 0)
                    _btnArchiveRestore.Text = $"Restore Checked ({archivedCount})";
                else
                    _btnArchiveRestore.Text = $"Archive/Restore ({targets.Count})";
                _btnArchiveRestore.Variant = ButtonVariant.Secondary;
            }

            _btnToggle.Width = MeasureGlassButtonWidth(_btnToggle, Dpi(148));
            _btnArchiveRestore.Width = MeasureGlassButtonWidth(_btnArchiveRestore, Dpi(136));
        }

        private void OnToggleExcludeClick(object? sender, EventArgs e)
        {
            var targets = GetTargetProjects().Where(t => !t.IsArchived).ToList();
            if (targets.Count == 0) return;

            var exclusions = GetCurrentProfileExclusions();
            if (targets.Count == 1)
            {
                var p = targets[0];
                if (exclusions.Contains(p.Id)) exclusions.Remove(p.Id);
                else exclusions.Add(p.Id);
            }
            else
            {
                bool anyShared = targets.Any(t => !exclusions.Contains(t.Id));
                foreach (var t in targets)
                {
                    if (anyShared) exclusions.Add(t.Id);
                    else exclusions.Remove(t.Id);
                }
                _checkedProjectIds.Clear();
            }

            _hasUnsavedChanges = true;
            ApplyFilterAndRender();
        }

        private void SetSelectedProjectsExclusion(bool exclude)
        {
            var targets = GetTargetProjects().Where(t => !t.IsArchived).ToList();
            if (targets.Count == 0) return;

            var exclusions = GetCurrentProfileExclusions();
            foreach (var t in targets)
            {
                if (exclude) exclusions.Add(t.Id);
                else exclusions.Remove(t.Id);
            }
            _checkedProjectIds.Clear();
            _hasUnsavedChanges = true;

            ApplyFilterAndRender();
        }

        private void ApplyGlobalScopeForSelected(bool keepOnlyHere)
        {
            var targets = GetTargetProjects().Where(t => !t.IsArchived).ToList();
            if (targets.Count == 0) return;

            string confirmMsg = keepOnlyHere
                ? $"Keep {targets.Count} selected project(s) ONLY in '{_currentProfileName}' and exclude/remove from all other profiles?"
                : $"Share {targets.Count} selected project(s) across ALL {_profiles.Count} profiles and sync immediately?";

            if (MessageBox.Show(this, confirmMsg, Localization.T("t_confirma"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            foreach (var prof in _profiles)
            {
                var set = GetProfileExclusions(prof.Name);
                bool isTargetProfile = string.Equals(prof.Name, _currentProfileName, StringComparison.OrdinalIgnoreCase);

                foreach (var t in targets)
                {
                    if (keepOnlyHere && !isTargetProfile) set.Add(t.Id);
                    else set.Remove(t.Id);
                }
            }

            SaveAllExclusionsToDisk();
            AntigravityCore.SyncAllProfiles();
            _checkedProjectIds.Clear();
            ReloadAllFromDisk();
            ApplyFilterAndRender();
        }

        private void OnArchiveRestoreClick(object? sender, EventArgs e)
        {
            var targets = GetTargetProjects();
            if (targets.Count == 0) return;

            var activeTargets = targets.Where(t => !t.IsArchived).ToList();
            var archivedTargets = targets.Where(t => t.IsArchived).ToList();

            if (activeTargets.Count > 0 && archivedTargets.Count == 0)
            {
                string msg = activeTargets.Count == 1
                    ? Localization.T("confirma_archive", activeTargets[0].Name)
                    : $"Are you sure you want to archive {activeTargets.Count} project(s) globally?\nThey will be removed from Antigravity across ALL profiles.";

                if (MessageBox.Show(this, msg, Localization.T("t_confirma"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    int count = 0;
                    foreach (var t in activeTargets)
                    {
                        if (AntigravityCore.ArchiveProject(t.Id)) count++;
                    }
                    _checkedProjectIds.Clear();
                    ReloadAllFromDisk();
                    ApplyFilterAndRender();
                    MessageBox.Show(this, $"{count} project(s) archived successfully.", Localization.T("t_sucesso"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else if (archivedTargets.Count > 0 && activeTargets.Count == 0)
            {
                string msg = archivedTargets.Count == 1
                    ? Localization.T("confirma_unarchive", archivedTargets[0].Name)
                    : $"Restore {archivedTargets.Count} project(s) to active status?\nThey will be available across all profiles again.";

                if (MessageBox.Show(this, msg, Localization.T("t_confirma"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    int count = 0;
                    foreach (var t in archivedTargets)
                    {
                        if (AntigravityCore.UnarchiveProject(t.Id)) count++;
                    }
                    _checkedProjectIds.Clear();
                    ReloadAllFromDisk();
                    ApplyFilterAndRender();
                    MessageBox.Show(this, $"{count} project(s) restored successfully.", Localization.T("t_sucesso"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else
            {
                var confirm = MessageBox.Show(this,
                    $"Process {targets.Count} project(s)?\n- {activeTargets.Count} will be archived\n- {archivedTargets.Count} will be restored",
                    Localization.T("t_confirma"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (confirm == DialogResult.Yes)
                {
                    foreach (var t in activeTargets) AntigravityCore.ArchiveProject(t.Id);
                    foreach (var t in archivedTargets) AntigravityCore.UnarchiveProject(t.Id);
                    _checkedProjectIds.Clear();
                    ReloadAllFromDisk();
                    ApplyFilterAndRender();
                    MessageBox.Show(this, "Batch archive/restore completed successfully.", Localization.T("t_sucesso"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void OnOpenFolderClick(object? sender, EventArgs e)
        {
            var p = GetSelectedProject();
            if (p == null || string.IsNullOrEmpty(p.FolderPath)) return;

            if (Directory.Exists(p.FolderPath))
            {
                try
                {
                    Process.Start("explorer.exe", p.FolderPath);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Could not open folder: " + ex.Message, Localization.T("t_erro"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show(this, "Workspace directory does not exist on disk:\n" + p.FolderPath, Localization.T("t_aviso"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SaveAllExclusionsToDisk()
        {
            foreach (var (profName, exSet) in _profileExclusionsMap)
            {
                string profPath = Path.Combine(AntigravityCore.ProfilesDir, profName);
                if (Directory.Exists(profPath))
                {
                    AntigravityCore.SaveExclusions(profPath, exSet);
                }
            }
            _hasUnsavedChanges = false;
        }

        private void OnSaveClick(object? sender, EventArgs e)
        {
            SaveAllExclusionsToDisk();
            var res = AntigravityCore.SyncAllProfiles();

            string details = (res.FilesCopied > 0 || res.FilesRemoved > 0)
                ? $"\n\nSynced {res.FilesCopied} project file(s) and removed {res.FilesRemoved} excluded/archived file(s) across {res.ProfilesTouched} profile(s)."
                : "";

            MessageBox.Show(
                this,
                "All project exclusions and sharing settings saved and synced!" + details,
                Localization.T("t_sucesso"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            DialogResult = DialogResult.OK;
            Close();
        }

        private void OnFormClosingPromptUnsaved(object? sender, FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.OK || !_hasUnsavedChanges) return;

            var ask = MessageBox.Show(
                this,
                "You have unsaved project exclusion changes.\n\nSave and sync across all profiles before closing?",
                "Unsaved Changes - AgVerse",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (ask == DialogResult.Cancel)
            {
                e.Cancel = true;
            }
            else if (ask == DialogResult.Yes)
            {
                SaveAllExclusionsToDisk();
                AntigravityCore.SyncAllProfiles();
                DialogResult = DialogResult.OK;
            }
        }
    }
}
