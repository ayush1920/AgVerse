using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Xunit;

namespace AgVerse.Tests
{
    public class WinFormsUiTests
    {
        [Fact]
        public void Assembly_DoesNotContainMenusAndTraySpecForm()
        {
            var forms = typeof(MainForm).Assembly
                .GetTypes()
                .Where(t => typeof(Form).IsAssignableFrom(t))
                .Select(t => t.Name)
                .ToList();

            Assert.DoesNotContain(forms, n => n.Contains("MenusAndTraySpec", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void MainForm_BindsProfiles_Expired_NoSelection_Empty_AndResponsiveLayouts()
        {
            using var sandbox = new TestSandbox();
            sandbox.CreateSyntheticProfile("Personal", "personal@example.com", expired: false);
            sandbox.CreateSyntheticProfile("Work", "work@example.com", expired: false, rcEnabled: true, rcHostname: "workstation-1-work");
            sandbox.CreateSyntheticProfile("Client-A", "clienta@example.com", expired: true, rcEnabled: true, rcHostname: "workstation-1-client-a");
            sandbox.CreateSyntheticProject("proj-1", "Project Alpha");
            AntigravityCore.SyncAllProfiles();
            AntigravityCore.SaveProfilePriorityOrder(new[] { "Personal", "Work", "Client-A" });
            VaultBridge.SetActiveProfile("Work", Path.Combine(sandbox.ProfilesDir, "Work"));

            StaTestRunner.Run(() =>
            {
                using var form = new MainForm();
                form.Show();
                Application.DoEvents();

                // 1. Verify initial priority order and default badge on Work
                var playlist = GetField<MainForm.ProfilePlaylistControl>(form, "_playlist");
                var items = GetField<List<MainForm.PlaylistItemData>>(playlist, "_items");
                Assert.Equal(new[] { "Personal", "Work", "Client-A" }, items.Select(i => i.Name).ToArray());
                Assert.True(items.Single(i => i.Name == "Work").IsDefault);
                Assert.False(items.Single(i => i.Name == "Personal").IsDefault);

                // Select Work (default)
                SelectProfileInForm(form, "Work");
                Assert.Equal("Work", GetField<Label>(form, "_lblHeroName").Text);
                Assert.Equal("work@example.com", GetField<Label>(form, "_lblMetaEmail").Text);
                Assert.Equal(Localization.T("btn_default_active"), GetField<GlassButton>(form, "_btnSetDefault").Text);
                Assert.False(GetField<LinkLabel>(form, "_lnkTokenRecover").Visible);
                Assert.True(GetField<GlassButton>(form, "_btnCopyHost").Visible);
                Assert.True(GetField<GlassButton>(form, "_btnCopyHost").Width >= 28);
                Assert.True(GetField<GlassButton>(form, "_btnCopyHost").Height >= 28);

                // Copy Host copies static hostname to clipboard
                GetField<GlassButton>(form, "_btnCopyHost").PerformClick();
                Assert.Equal("workstation-1-work", Clipboard.GetText());

                // Select Client-A (expired account) -> inline recovery link visible
                SelectProfileInForm(form, "Client-A");
                Assert.Equal("Client-A", GetField<Label>(form, "_lblHeroName").Text);
                Assert.Equal("Expired", GetField<Label>(form, "_lblMetaToken").Text);
                Assert.True(GetField<LinkLabel>(form, "_lnkTokenRecover").Visible);

                // No selection state
                SelectProfileInForm(form, null);
                Assert.Equal(Localization.T("lbl_no_profile_selected"), GetField<Label>(form, "_lblHeroName").Text);
                Assert.False(GetField<GlassButton>(form, "_btnLaunch").Enabled);
                Assert.False(GetField<GlassButton>(form, "_btnManageProjects").Enabled);
                Assert.False(GetField<GlassButton>(form, "_btnDelete").Enabled);

                // Responsive layout checks: 1000x660 (2-pane), 580x756 (stacked), 520x610 (min stacked)
                SelectProfileInForm(form, "Work");
                foreach (var sz in new[] { new Size(1000, 660), new Size(580, 756), new Size(520, 610) })
                {
                    form.Size = sz;
                    Application.DoEvents();
                    bool twoPane = GetField<bool>(form, "_isTwoPaneLayout");
                    Assert.Equal(sz.Width >= 760, twoPane);
                    AssertAllVisibleControlsHaveValidBounds(form);
                }

                // Keep PC awake toggle persists (helper text moved to tooltip)
                var swKeepAwake = GetField<GlassToggleSwitch>(form, "_swKeepAwake");
                bool beforeAwake = swKeepAwake.Checked;
                swKeepAwake.Checked = !beforeAwake;
                Assert.Equal(!beforeAwake, AntigravityCore.GetRcKeepAwakeConfig());
                swKeepAwake.Checked = beforeAwake;

                // Permission consequence note stays visible; highlights warning color on Turbo
                var cbPerm = GetField<GlassComboBox>(form, "_cbPermissionPreset");
                var lblResetNote = GetField<Label>(form, "_lblPermResetNote");
                cbPerm.SelectedIndex = 0;
                Assert.True(lblResetNote.Visible);
                Assert.Equal(GlassTheme.Warn, lblResetNote.ForeColor);
                cbPerm.SelectedIndex = 1;
                Assert.True(lblResetNote.Visible);
                Assert.Equal(GlassTheme.TextLo, lblResetNote.ForeColor);
                cbPerm.SelectedIndex = 2;
                Assert.True(lblResetNote.Visible);
                Assert.Equal(GlassTheme.TextLo, lblResetNote.ForeColor);

                // Expanded 8-item profile context menu + Tray menu items
                var ctxMenu = GetField<ContextMenuStrip>(form, "_profileContextMenu");
                Assert.Equal(8, ctxMenu.Items.Count);
                var ctxTexts = ctxMenu.Items.OfType<ToolStripMenuItem>().Select(m => m.Text).ToList();
                Assert.Contains(Localization.T("ctx_launch_app"), ctxTexts);
                Assert.Contains(Localization.T("ctx_rc_mgr"), ctxTexts);
                Assert.Contains(Localization.T("btn_refresh_token"), ctxTexts);
                Assert.Contains(Localization.T("btn_shortcut_short"), ctxTexts);
                Assert.Contains(Localization.T("btn_del"), ctxTexts);

                var tray = GetField<NotifyIcon>(form, "_trayIcon");
                Assert.NotNull(tray.ContextMenuStrip);
                var trayTexts = tray.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>().Select(m => m.Text).ToList();
                Assert.Contains(Localization.T("tray_open"), trayTexts);
                Assert.Contains(Localization.T("tray_start_all"), trayTexts);
                Assert.Contains(Localization.T("tray_stop_all"), trayTexts);
                Assert.Contains(Localization.T("tray_exit_keep"), trayTexts);
                Assert.Contains(Localization.T("tray_exit_stop"), trayTexts);

                form.Close();
            });

            // Empty profiles directory state (also remove from isolated vault so SyncAllAccountsAndProfiles doesn't re-provision them)
            foreach (var name in new[] { "Personal", "Work", "Client-A" })
            {
                AntigravityCore.DeleteProfile(name);
                VaultBridge.RemoveAccount(null, name);
            }

            StaTestRunner.Run(() =>
            {
                using var emptyForm = new MainForm();
                emptyForm.Show();
                Application.DoEvents();
                Assert.Equal("0", GetField<Label>(emptyForm, "_lblProfileCount").Text);
                Assert.Equal(Localization.T("lbl_no_profile_selected"), GetField<Label>(emptyForm, "_lblHeroName").Text);
                Assert.False(GetField<GlassButton>(emptyForm, "_btnLaunch").Enabled);
                emptyForm.Close();
            });
        }

        [Fact]
        public void MainForm_PrioritySortToggle_AltUpDown_FilterLock_InlineRename_AndRefreshRc()
        {
            using var sandbox = new TestSandbox();
            sandbox.CreateSyntheticProfile("Work", "work@example.com");
            sandbox.CreateSyntheticProfile("Personal", "personal@example.com");
            sandbox.CreateSyntheticProfile("Client-A", "clienta@example.com");
            AntigravityCore.SaveProfilePriorityOrder(new[] { "Personal", "Work", "Client-A" });

            StaTestRunner.Run(() =>
            {
                using var form = new MainForm();
                form.Show();
                Application.DoEvents();

                var playlist = GetField<MainForm.ProfilePlaylistControl>(form, "_playlist");
                var txtFilter = GetField<GlassTextBox>(form, "_txtFilter");

                // 1. Default priority order (numbered rows communicate order; Priority toggle button removed)
                Assert.Null(form.GetType().GetField("_btnSortMode", BindingFlags.NonPublic | BindingFlags.Instance));
                var prioNames = GetField<List<MainForm.PlaylistItemData>>(playlist, "_items").Select(i => i.Name).ToArray();
                Assert.Equal(new[] { "Personal", "Work", "Client-A" }, prioNames);

                // 2. Alt+Up / Alt+Down priority reorder
                InvokeMethod(playlist, "SelectIndex", 1); // selects "Work" inside playlist control
                InvokeKeyDown(playlist, Keys.Alt | Keys.Up);
                Assert.Equal(new[] { "Work", "Personal", "Client-A" }, AntigravityCore.GetProfilePriorityOrder());

                InvokeKeyDown(playlist, Keys.Alt | Keys.Down);
                Assert.Equal(new[] { "Personal", "Work", "Client-A" }, AntigravityCore.GetProfilePriorityOrder());

                // 3. Active filter locks priority reordering
                txtFilter.Text = "Work";
                Application.DoEvents();
                Assert.False(GetField<bool>(playlist, "_reorderAllowed"));
                InvokeKeyDown(playlist, Keys.Alt | Keys.Up);
                Assert.Equal(new[] { "Personal", "Work", "Client-A" }, AntigravityCore.GetProfilePriorityOrder());
                txtFilter.Text = "";
                Application.DoEvents();

                // 4. Inline rename: Escape cancels, Save commits
                SelectProfileInForm(form, "Client-A");
                InvokeMethod(form, "BeginInlineRename");
                var pnlRename = GetField<Panel>(form, "_pnlRenameBox");
                var txtRename = GetField<GlassTextBox>(form, "_txtRename");
                Assert.True(pnlRename.Visible);
                txtRename.Text = "ShouldNotSave";
                InvokeKeyDown(txtRename.InnerTextBox, Keys.Escape);
                Assert.False(pnlRename.Visible);
                Assert.True(Directory.Exists(Path.Combine(sandbox.ProfilesDir, "Client-A")));

                InvokeMethod(form, "BeginInlineRename");
                txtRename.Text = "Research";
                using (new DialogAutoDismiss())
                {
                    GetField<GlassButton>(form, "_btnRenameSave").PerformClick();
                }
                Assert.False(pnlRename.Visible);
                Assert.True(Directory.Exists(Path.Combine(sandbox.ProfilesDir, "Research")));
                Assert.Equal(new[] { "Personal", "Work", "Research" }, AntigravityCore.GetProfilePriorityOrder());

                // 5. Refresh RC button does NOT sync new master projects onto profiles
                sandbox.CreateSyntheticProject("unsynced-proj", "Unsynced Project");
                var btnRefreshRc = GetField<GlassButton>(form, "_btnRefreshRc");
                btnRefreshRc.PerformClick();
                Application.DoEvents();
                string workProjFile = Path.Combine(sandbox.ProfilesDir, "Work", "home", ".gemini", "config", "projects", "unsynced-proj.json");
                Assert.False(File.Exists(workProjFile));

                form.Close();
            });
        }

        [Fact]
        public void RemoteControlForm_BindsAtSizes_PreservesSelection_PrefixPreview_ButtonRules_AndLifecycle()
        {
            using var sandbox = new TestSandbox();
            sandbox.CreateSyntheticProfile("Work", "work@example.com", expired: false, rcEnabled: true, rcHostname: "workstation-1-work");
            sandbox.CreateSyntheticProfile("NoToken", email: null, rcEnabled: false, rcHostname: "workstation-1-notoken");
            AntigravityCore.SaveProfilePriorityOrder(new[] { "Work", "NoToken" });

            StaTestRunner.Run(() =>
            {
                using var form = new RemoteControlForm();
                form.Show();
                Application.DoEvents();

                foreach (var sz in new[] { new Size(980, 668), new Size(760, 470) })
                {
                    form.Size = sz;
                    Application.DoEvents();
                    AssertAllVisibleControlsHaveValidBounds(form);
                }

                // Prefix preview
                var txtPrefix = GetField<GlassTextBox>(form, "_txtPrefix");
                var lblPreview = GetField<Label>(form, "_lblHostPreview");
                txtPrefix.Text = "lab-node";
                Assert.Contains("lab-node-", lblPreview.Text);

                // Lifecycle checkboxes & Keep PC awake visible helper copy
                var chkKeepAwake = GetField<GlassCheckBox>(form, "_chkKeepAwake");
                var lblHint = FindControlByName<Label>(form, "lblKeepAwakeHint");
                Assert.NotNull(lblHint);
                Assert.True(lblHint!.Visible);
                Assert.Contains("Wi-Fi", lblHint.Text);

                bool oldKeep = chkKeepAwake.Checked;
                chkKeepAwake.Checked = !oldKeep;
                Assert.Equal(!oldKeep, AntigravityCore.GetRcKeepAwakeConfig());
                chkKeepAwake.Checked = oldKeep;

                // Start All Enabled is luminous CTA
                var btnStartAll = GetField<GlassButton>(form, "_btnStartAll");
                Assert.Equal(ButtonVariant.Luminous, btnStartAll.Variant);

                // Start/Stop enabling rules + Copy Host + selection preservation across refresh
                var lv = GetField<GlassListView>(form, "_lv");
                var btnStart = GetField<GlassButton>(form, "_btnStartSel");
                var btnStop = GetField<GlassButton>(form, "_btnStopSel");
                var btnCopyHost = GetField<GlassButton>(form, "_btnCopyHost");

                // Work has token and is stopped -> Start enabled, Stop disabled
                lv.Items[0].Selected = true;
                Application.DoEvents();
                Assert.True(btnStart.Enabled);
                Assert.False(btnStop.Enabled);
                Assert.True(btnCopyHost.Enabled);
                btnCopyHost.PerformClick();
                Assert.Equal("workstation-1-work", Clipboard.GetText());

                // NoToken has no token -> Start disabled, Stop disabled
                lv.Items[1].Selected = true;
                Application.DoEvents();
                Assert.False(btnStart.Enabled);
                Assert.False(btnStop.Enabled);

                // Selection preservation across PopulateRows
                InvokeMethod(form, "PopulateRows", false);
                Assert.Single(lv.SelectedItems);
                Assert.Equal(1, lv.SelectedItems[0].Index);

                form.Close();
            });
        }

        [Fact]
        public void ProjectsManagerForm_BindsAtSizes_ExactFilterMath_PersistentChecks_OpenFolder_AndSyncFlows()
        {
            using var sandbox = new TestSandbox();
            sandbox.CreateSyntheticProfile("Work", "work@example.com");
            sandbox.CreateSyntheticProfile("Personal", "personal@example.com");
            sandbox.CreateSyntheticProfile("Client-A", "clienta@example.com");

            // 3 active projects + 1 archived project
            var pShared = sandbox.CreateSyntheticProject("proj-shared", "Alpha Shared", createFolderOnDisk: true);
            var pExcluded = sandbox.CreateSyntheticProject("proj-excl", "Beta Excluded", createFolderOnDisk: true);
            var pUnsynced = sandbox.CreateSyntheticProject("proj-unsynced", "Gamma Unsynced", createFolderOnDisk: false);
            var pArchived = sandbox.CreateSyntheticProject("proj-arch", "Delta Archived", createFolderOnDisk: true, archived: true);

            // Exclude proj-excl in Work before initial sync
            AntigravityCore.SaveExclusions(Path.Combine(sandbox.ProfilesDir, "Work"), new[] { pExcluded.Id });
            AntigravityCore.SyncAllProfiles();

            // Delete proj-unsynced from Client-A on disk so it becomes unsynced (missing on Client-A)
            string clientAUnsyncedFile = Path.Combine(sandbox.ProfilesDir, "Client-A", "home", ".gemini", "config", "projects", pUnsynced.Filename);
            File.Delete(clientAUnsyncedFile);

            StaTestRunner.Run(() =>
            {
                using var form = new ProjectsManagerForm("Work");
                form.Show();
                Application.DoEvents();

                foreach (var sz in new[] { new Size(980, 640), new Size(800, 500) })
                {
                    form.Size = sz;
                    Application.DoEvents();
                    AssertAllVisibleControlsHaveValidBounds(form);
                }

                // Exact filter math: All(4) = 3 active + 1 archived, Shared(2), Unsynced(1), Excluded(1), Archived(1)
                Assert.Equal("All (4)", GetField<GlassButton>(form, "_btnPillAll").Text);
                Assert.Equal("Shared (2)", GetField<GlassButton>(form, "_btnPillShared").Text);
                Assert.Equal("Unsynced (1)", GetField<GlassButton>(form, "_btnPillUnsynced").Text);
                Assert.Equal("Excluded (1)", GetField<GlassButton>(form, "_btnPillExcluded").Text);
                Assert.Equal("Archived (1)", GetField<GlassButton>(form, "_btnPillArchived").Text);
                Assert.Equal("All = 3 active + 1 archived", GetField<Label>(form, "_lblCountFoot").Text);

                var lv = GetField<GlassListView>(form, "_lvProjects");
                var checkedSet = GetField<HashSet<string>>(form, "_checkedProjectIds");
                var btnOpenFolder = GetField<GlassButton>(form, "_btnOpenFolder");
                var lblBatch = GetField<Label>(form, "_lblBatchSummary");

                // Switch to Shared filter -> 2 rows (Alpha Shared, Gamma Unsynced)
                GetField<GlassButton>(form, "_btnPillShared").PerformClick();
                Assert.Equal(2, lv.Items.Count);

                // Check Alpha Shared (exists on disk) -> Open Folder enabled; Gamma Unsynced (missing dir) -> Open Folder disabled
                lv.Items[0].Checked = true;
                Application.DoEvents();
                Assert.True(btnOpenFolder.Enabled);

                // Switch to Excluded filter -> checked Alpha Shared persists & shows "1 checked · 1 hidden"
                GetField<GlassButton>(form, "_btnPillExcluded").PerformClick();
                Assert.Single(lv.Items);
                Assert.Contains(pShared.Id, checkedSet);
                Assert.Equal("1 checked · 1 hidden", lblBatch.Text);

                // Check All visible -> adds Beta Excluded (now 2 checked -> Open Folder disabled because count != 1)
                GetField<GlassButton>(form, "_btnCheckAll").PerformClick();
                Assert.Equal(2, checkedSet.Count);
                Assert.False(btnOpenFolder.Enabled);

                // Clear visible -> removes Beta Excluded only, leaving hidden Alpha Shared checked
                GetField<GlassButton>(form, "_btnClearChecks").PerformClick();
                Assert.Single(checkedSet);
                Assert.Contains(pShared.Id, checkedSet);

                // Toggle exclusion marks _hasUnsavedChanges dirty
                Assert.False(GetField<bool>(form, "_hasUnsavedChanges"));
                GetField<GlassButton>(form, "_btnToggle").PerformClick();
                Assert.True(GetField<bool>(form, "_hasUnsavedChanges"));

                // Sync All (stay) saves exclusions, clears dirty flag, syncs disk, and stays open
                using (new DialogAutoDismiss())
                {
                    GetField<GlassButton>(form, "_btnSyncAll").PerformClick();
                }
                Assert.False(form.IsDisposed);
                Assert.False(GetField<bool>(form, "_hasUnsavedChanges"));
                Assert.True(File.Exists(clientAUnsyncedFile));

                // Save & Sync All closes with DialogResult.OK
                GetField<GlassButton>(form, "_btnPillExcluded").PerformClick();
                lv.Items[0].Checked = true;
                GetField<GlassButton>(form, "_btnToggle").PerformClick();
                Assert.True(GetField<bool>(form, "_hasUnsavedChanges"));

                using (new DialogAutoDismiss())
                {
                    GetField<GlassButton>(form, "_btnSave").PerformClick();
                }
                Assert.Equal(DialogResult.OK, form.DialogResult);
            });
        }

        [Fact]
        public void MainForm_LayoutAndI18nInvariants_NoClippingDoubleStarOrButtonTruncation_AcrossSizesAndLanguages()
        {
            using var sandbox = new TestSandbox();
            sandbox.CreateSyntheticProfile("VeryLongProfileNameForTruncationCheck", "longemail@example.com", expired: false, rcEnabled: true, rcHostname: "workstation-1-long");
            sandbox.CreateSyntheticProfile("Work", "work@example.com");

            StaTestRunner.Run(() =>
            {
                using var form = new MainForm();
                form.Show();
                Application.DoEvents();

                var cbLang = GetField<GlassComboBox>(form, "_cbLanguage");
                var sizes = new[]
                {
                    new Size(1250, 825),
                    new Size(1000, 660),
                    new Size(970, 825),
                    new Size(580, 756),
                    new Size(520, 610)
                };
                var buttonFields = new[]
                {
                    "_btnSyncRefresh", "_btnSetDefault",
                    "_btnLaunch", "_btnRcToggle", "_btnManageProjects", "_btnRefreshToken",
                    "_btnShortcut", "_btnRemoteControl", "_btnExportToken", "_btnImportToken",
                    "_btnRenameSave", "_btnRenameCancel"
                };

                try
                {
                    using var g = form.CreateGraphics();
                    var langSequence = Localization.LanguageOptions.Keys.Concat(new[] { "English" }).ToList();
                    foreach (string langName in langSequence)
                    {
                        cbLang.SelectedItem = langName;
                        Application.DoEvents();

                        var btnSetDefault = GetField<GlassButton>(form, "_btnSetDefault");
                        Assert.DoesNotContain("⭐", btnSetDefault.Text);

                        foreach (var sz in sizes)
                        {
                            form.Size = sz;
                            Application.DoEvents();

                            // 1. Long profile hero title remains single-line and unclipped vertically
                            var lblHero = GetField<Label>(form, "_lblHeroName");
                            var heroTop = GetField<Panel>(form, "_heroTop");
                            var heroIdentity = GetField<FlowLayoutPanel>(form, "_heroIdentity");
                            Assert.True(lblHero.Bottom <= heroTop.ClientSize.Height, $"[{langName} @{sz}] _lblHeroName vertically clipped: {lblHero.Bounds} vs heroTop {heroTop.ClientSize}");
                            Assert.True(lblHero.Right <= heroIdentity.ClientSize.Width, $"[{langName} @{sz}] _lblHeroName horizontally clipped: {lblHero.Bounds} vs heroIdentity {heroIdentity.ClientSize}");

                            // 2. Inline rename box fits within _heroIdentity without overlapping _btnSetDefault or clipping Save/Cancel
                            InvokeMethod(form, "BeginInlineRename");
                            Application.DoEvents();
                            var pnlRename = GetField<Panel>(form, "_pnlRenameBox");
                            var txtRename = GetField<GlassTextBox>(form, "_txtRename");
                            var btnRenameSave = GetField<GlassButton>(form, "_btnRenameSave");
                            var btnRenameCancel = GetField<GlassButton>(form, "_btnRenameCancel");
                            Assert.True(pnlRename.Visible);
                            Assert.True(pnlRename.Right <= heroIdentity.ClientSize.Width, $"[{langName} @{sz}] _pnlRenameBox clipped: {pnlRename.Bounds} vs heroIdentity {heroIdentity.ClientSize}");
                            Assert.True(btnRenameCancel.Right <= pnlRename.ClientSize.Width, $"[{langName} @{sz}] _btnRenameCancel clipped");
                            Assert.True(btnRenameSave.Right <= btnRenameCancel.Left, $"[{langName} @{sz}] _btnRenameSave overlaps _btnRenameCancel");
                            Assert.True(txtRename.Right <= btnRenameSave.Left, $"[{langName} @{sz}] _txtRename overlaps _btnRenameSave");
                            InvokeMethod(form, "CancelInlineRename");
                            Application.DoEvents();

                            // 3. Session tokens row, RC metrics, and CTA row fit without clipping or overlap
                            var pnlTokens = GetField<Panel>(form, "_pnlTokensRow");
                            var lblTok = GetField<Label>(form, "_lblTokenVault");
                            var tokBtns = GetField<FlowLayoutPanel>(form, "_tokenBtnGroup");
                            var btnImportTok = GetField<GlassButton>(form, "_btnImportToken");
                            Assert.True(lblTok.Bottom <= pnlTokens.ClientSize.Height, $"[{langName} @{sz}] _lblTokenVault clipped in _pnlTokensRow");
                            Assert.True(tokBtns.Right <= pnlTokens.ClientSize.Width, $"[{langName} @{sz}] _tokenBtnGroup overflows right edge: {tokBtns.Bounds} vs {pnlTokens.ClientSize}");
                            Assert.True(tokBtns.Bottom <= pnlTokens.ClientSize.Height, $"[{langName} @{sz}] _tokenBtnGroup overflows bottom: {tokBtns.Bounds} vs {pnlTokens.ClientSize}");
                            Assert.True(btnImportTok.Right <= tokBtns.ClientSize.Width, $"[{langName} @{sz}] _btnImportToken clipped in _tokenBtnGroup: {btnImportTok.Bounds} vs {tokBtns.ClientSize}");
                            Assert.True(tokBtns.Height <= GlassTheme.Dpi(form, 32), $"[{langName} @{sz}] _tokenBtnGroup bloated height {tokBtns.Height}px (GrowOnly regression)");

                            var rcRow = GetField<Panel>(form, "_rcMetricRow");
                            var btnRc = GetField<GlassButton>(form, "_btnRemoteControl");
                            Assert.True(btnRc.Right <= rcRow.ClientSize.Width, $"[{langName} @{sz}] _btnRemoteControl overflows _rcMetricRow");

                            // 4. Secondary CTA row and Zone 3 labels do not clip
                            var secRow = GetField<Panel>(form, "_secondaryCtaRow");
                            var btnDel = GetField<GlassButton>(form, "_btnDelete");
                            Assert.True(btnDel.Bottom <= secRow.ClientSize.Height, $"[{langName} @{sz}] _btnDelete clipped vertically in _secondaryCtaRow");

                            var verboseCell = GetField<Panel>(form, "_verboseCell");
                            var lblVerbose = GetField<Label>(form, "_lblVerboseTitle");
                            var quotaCell = GetField<Panel>(form, "_quotaCell");
                            var lblQuota = GetField<Label>(form, "_lblQuotaTitle");
                            Assert.True(lblVerbose.Bottom <= verboseCell.ClientSize.Height, $"[{langName} @{sz}] _lblVerboseTitle clipped");
                            Assert.True(lblQuota.Bottom <= quotaCell.ClientSize.Height, $"[{langName} @{sz}] _lblQuotaTitle clipped");

                            // 5. All localized buttons have enough width to avoid text truncation
                            foreach (string fname in buttonFields)
                            {
                                var gb = GetField<GlassButton>(form, fname);
                                if (!gb.Visible && fname is not "_btnRenameSave" and not "_btnRenameCancel") continue;
                                int iconW = gb.IconPainter != null ? GlassTheme.Dpi(form, 13) + GlassTheme.Dpi(form, 6) : 0;
                                int badgeW = !string.IsNullOrEmpty(gb.BadgeText)
                                    ? TextRenderer.MeasureText(g, gb.BadgeText, gb.Font, Size.Empty, TextFormatFlags.NoPadding).Width + GlassTheme.Dpi(form, 6)
                                    : 0;
                                int textW = TextRenderer.MeasureText(g, gb.Text, gb.Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                                int needed = GlassTheme.Dpi(form, 12) + iconW + textW + badgeW;
                                Assert.True(needed <= gb.Width, $"[{langName} @{sz}] Button {fname} ('{gb.Text}') truncated: needed {needed}px > width {gb.Width}px");
                            }
                        }
                    }
                }
                finally
                {
                    cbLang.SelectedItem = "English";
                    Localization.SetLanguage("en", AntigravityCore.ConfigFile);
                }

                form.Close();
            });
        }

        [Fact]
        public void MainForm_ResizeCycle_StackedToTwoPane_NeverLeavesHorizontalOrDefaultVerticalScrollbar()
        {
            using var sandbox = new TestSandbox();
            sandbox.CreateSyntheticProfile("Personal", "personal@example.com", expired: false, rcEnabled: true, rcHostname: "workstation-1-personal");
            sandbox.CreateSyntheticProfile("Work", "work@example.com", expired: false, rcEnabled: true, rcHostname: "workstation-1-work");

            StaTestRunner.Run(() =>
            {
                using var form = new MainForm();
                form.Show();
                Application.DoEvents();

                var scroll = GetField<ScrollableControl>(form, "_inspectorScrollPanel");
                var content = GetField<Panel>(form, "_inspectorContent");
                Size defaultSize = new Size(GlassTheme.Dpi(form, 1000), GlassTheme.Dpi(form, 660));

                void AssertNoHorizontalAndCleanWidth(string stage)
                {
                    Assert.False(scroll.HorizontalScroll.Visible, $"[{stage}] Horizontal scrollbar unexpectedly visible");
                    Assert.Equal(scroll.ClientSize.Width, content.Width);
                    Assert.Equal(0, content.Left);
                }

                void AssertDefaultFitsWithoutScrollbars(string stage)
                {
                    AssertNoHorizontalAndCleanWidth(stage);
                    Assert.False(scroll.VerticalScroll.Visible, $"[{stage}] Vertical scrollbar unexpectedly visible at {form.Size} (content.H={content.Height}, scroll.ClientH={scroll.ClientSize.Height})");
                    Assert.Equal(Point.Empty, scroll.AutoScrollPosition);
                    Assert.Equal(Point.Empty, content.Location);
                }

                // 1. Default size fits cleanly without scrollbars
                AssertDefaultFitsWithoutScrollbars("initial-default");

                // 2. Shrink to minimum stacked size (520x610) and scroll down
                form.Size = new Size(520, 610);
                Application.DoEvents();
                AssertNoHorizontalAndCleanWidth("stacked-520x610");
                Assert.True(scroll.VerticalScroll.Visible, "Expected vertical scrollbar in stacked minimum size");
                scroll.AutoScrollPosition = new Point(0, 200);
                Application.DoEvents();
                AssertNoHorizontalAndCleanWidth("stacked-520x610-scrolled");

                // 3. Restore to default size -> scrollbars and scroll offset must clear
                form.Size = defaultSize;
                Application.DoEvents();
                AssertDefaultFitsWithoutScrollbars("restored-from-520x610");

                // 4. Shrink to 580x756, scroll, resize through raw 1000x660, then back to defaultSize
                form.Size = new Size(580, 756);
                Application.DoEvents();
                AssertNoHorizontalAndCleanWidth("stacked-580x756");
                scroll.AutoScrollPosition = new Point(0, 150);
                Application.DoEvents();

                form.Size = new Size(1000, 660);
                Application.DoEvents();
                AssertNoHorizontalAndCleanWidth("raw-1000x660");

                form.Size = defaultSize;
                Application.DoEvents();
                AssertDefaultFitsWithoutScrollbars("restored-from-580x756");

                // 5. Maximize -> Normal restore cycle
                form.WindowState = FormWindowState.Maximized;
                Application.DoEvents();
                AssertDefaultFitsWithoutScrollbars("maximized");

                form.WindowState = FormWindowState.Normal;
                form.Size = defaultSize;
                Application.DoEvents();
                AssertDefaultFitsWithoutScrollbars("restored-from-maximized");

                form.Close();
            });
        }

        private static void AssertAllVisibleControlsHaveValidBounds(Control root)
        {
            foreach (Control c in root.Controls)
            {
                if (!c.Visible) continue;
                Assert.True(c.Width > 0 && c.Height > 0, $"Visible control '{c.Name}' ({c.GetType().Name}) has non-positive size {c.Size}");
                AssertAllVisibleControlsHaveValidBounds(c);
            }
        }

        private static void SelectProfileInForm(MainForm form, string? name)
        {
            InvokeMethod(form, "OnPlaylistSelectionChanged", name);
        }

        private static void InvokeKeyDown(Control control, Keys keyData)
        {
            var m = control.GetType().GetMethod("OnKeyDown", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(m);
            m!.Invoke(control, new object[] { new KeyEventArgs(keyData) });
        }

        [Fact]
        public void ThemeToggle_PersistsAndUpdatesAllThreeFormsLive()
        {
            using var sandbox = new TestSandbox();
            sandbox.CreateSyntheticProfile("Personal", "personal@example.com", expired: false, rcEnabled: true, rcHostname: "workstation-personal");
            sandbox.CreateSyntheticProject("proj-1", "Project Alpha");
            AntigravityCore.SyncAllProfiles();

            try
            {
                Assert.Equal("dark", AntigravityCore.GetThemeMode());
                StaTestRunner.Run(() =>
                {
                    using var main = new MainForm();
                    using var rc = new RemoteControlForm();
                    using var pm = new ProjectsManagerForm("Personal");
                    main.Show();
                    rc.Show();
                    pm.Show();
                    Application.DoEvents();

                    Assert.Equal(ThemeMode.Dark, GlassTheme.Mode);
                    Assert.Equal(GlassTheme.DarkPalette.Shell, main.BackColor);

                    var toggle = GetField<GlassButton>(main, "_btnThemeToggle");
                    toggle.PerformClick();
                    Application.DoEvents();

                    Assert.Equal("light", AntigravityCore.GetThemeMode());
                    Assert.Equal(ThemeMode.Light, GlassTheme.Mode);
                    Assert.Equal(GlassTheme.LightPalette.Shell, main.BackColor);
                    Assert.Equal(GlassTheme.LightPalette.Shell, rc.BackColor);
                    Assert.Equal(GlassTheme.LightPalette.Shell, pm.BackColor);

                    // Toggle back to dark
                    toggle.PerformClick();
                    Application.DoEvents();

                    Assert.Equal("dark", AntigravityCore.GetThemeMode());
                    Assert.Equal(ThemeMode.Dark, GlassTheme.Mode);
                    Assert.Equal(GlassTheme.DarkPalette.Shell, main.BackColor);
                    Assert.Equal(GlassTheme.DarkPalette.Shell, rc.BackColor);
                    Assert.Equal(GlassTheme.DarkPalette.Shell, pm.BackColor);
                });
            }
            finally
            {
                GlassTheme.SetMode(ThemeMode.Dark);
            }
        }

        [Fact]
        public void ProjectsGroupAndSortDefaults_PersistPropagateAndBindInMainForm()
        {
            using var sandbox = new TestSandbox();
            sandbox.CreateSyntheticProfile("Work", "work@example.com");
            sandbox.CreateSyntheticProfile("Personal", "personal@example.com");

            // Simulate an older profile with "status" and missing projectsFolderSortBy + unrelated key
            string personalStorage = Path.Combine(sandbox.ProfilesDir, "Personal", "data", "app_storage.json");
            Directory.CreateDirectory(Path.GetDirectoryName(personalStorage)!);
            File.WriteAllText(personalStorage, "{\"projectsGroupBy\":\"status\",\"customKeep\":\"yes\"}");

            // Simulate Master app_storage.json inside the sandbox (never touches real %APPDATA%)
            string masterStorage = Path.Combine(Path.GetDirectoryName(sandbox.MasterProjectsDir)!, "app_storage.json");
            File.WriteAllText(masterStorage, "{\"projectsGroupBy\":\"status\",\"masterKeep\":\"ok\"}");

            // Defaults before any user override
            Assert.Equal(AntigravityCore.GroupByProject, AntigravityCore.GetProjectsGroupByConfig());
            Assert.Equal(AntigravityCore.SortByLastUpdated, AntigravityCore.GetProjectsSortByConfig());

            // SyncAllProfiles creates missing app_storage.json on Work, migrates Personal, updates Master, preserves unrelated keys
            AntigravityCore.SyncAllProfiles();
            string workStorage = Path.Combine(sandbox.ProfilesDir, "Work", "data", "app_storage.json");
            Assert.True(File.Exists(workStorage));

            foreach (string path in new[] { workStorage, personalStorage, masterStorage })
            {
                using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
                Assert.Equal("project", doc.RootElement.GetProperty("projectsGroupBy").GetString());
                Assert.Equal("last_updated", doc.RootElement.GetProperty("projectsFolderSortBy").GetString());
            }
            using (var pDoc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(personalStorage)))
                Assert.Equal("yes", pDoc.RootElement.GetProperty("customKeep").GetString());
            using (var mDoc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(masterStorage)))
                Assert.Equal("ok", mDoc.RootElement.GetProperty("masterKeep").GetString());

            // Invalid config values safely fall back to defaults
            AntigravityCore.SaveConfigProperty("projects_group_by", System.Text.Json.Nodes.JsonValue.Create("invalid"));
            AntigravityCore.SaveConfigProperty("projects_sort_by", System.Text.Json.Nodes.JsonValue.Create("bogus"));
            Assert.Equal(AntigravityCore.GroupByProject, AntigravityCore.GetProjectsGroupByConfig());
            Assert.Equal(AntigravityCore.SortByLastUpdated, AntigravityCore.GetProjectsSortByConfig());

            // UI dropdowns bind defaults and propagate changes across all profiles + Master
            StaTestRunner.Run(() =>
            {
                using var form = new MainForm();
                form.Show();
                Application.DoEvents();

                var cbGroup = GetField<GlassComboBox>(form, "_cbGroupBy");
                var cbSort = GetField<GlassComboBox>(form, "_cbSortBy");
                Assert.Equal(0, cbGroup.SelectedIndex);
                Assert.Equal(0, cbSort.SelectedIndex);

                cbGroup.SelectedIndex = 1; // Repo
                cbSort.SelectedIndex = 1;  // Last User Prompt
                Application.DoEvents();

                Assert.Equal(AntigravityCore.GroupByRepo, AntigravityCore.GetProjectsGroupByConfig());
                Assert.Equal(AntigravityCore.SortByLastUserPrompt, AntigravityCore.GetProjectsSortByConfig());

                foreach (string path in new[] { workStorage, personalStorage, masterStorage })
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
                    Assert.Equal("repo", doc.RootElement.GetProperty("projectsGroupBy").GetString());
                    Assert.Equal("last_user_prompt", doc.RootElement.GetProperty("projectsFolderSortBy").GetString());
                }

                // Switch language and verify SelectedIndex preserved without overwriting config
                var cbLang = GetField<GlassComboBox>(form, "_cbLanguage");
                try
                {
                    cbLang.SelectedItem = "Español";
                    Application.DoEvents();
                    Assert.Equal(1, cbGroup.SelectedIndex);
                    Assert.Equal(1, cbSort.SelectedIndex);
                    Assert.Equal(AntigravityCore.GroupByRepo, AntigravityCore.GetProjectsGroupByConfig());
                    Assert.Equal(AntigravityCore.SortByLastUserPrompt, AntigravityCore.GetProjectsSortByConfig());
                }
                finally
                {
                    cbLang.SelectedItem = "English";
                    Localization.SetLanguage("en", AntigravityCore.ConfigFile);
                }

                form.Close();
            });
        }

        [Fact]
        public void RunProfileAsAdmin_DisabledWhenNonAdmin_PreservesSavedSetting_AndRestoresWhenAdmin()
        {
            using var sandbox = new TestSandbox();
            sandbox.CreateSyntheticProfile("Work", "work@example.com");

            var prevOverride = AntigravityCore.IsRunningAsAdminOverrideForTesting;
            try
            {
                // 1. Non-admin: defaults false, toggle is visually disabled + OFF, click shows error without saving true
                AntigravityCore.IsRunningAsAdminOverrideForTesting = () => false;
                Assert.False(AntigravityCore.GetRunProfileAsAdminConfig());
                Assert.False(AntigravityCore.ShouldLaunchProfileAsAdmin());

                var exSet = Assert.Throws<InvalidOperationException>(() => AntigravityCore.SetRunProfileAsAdminConfig(true));
                Assert.Equal("Agverse is not running with admin rights.", exSet.Message);
                Assert.False(AntigravityCore.GetRunProfileAsAdminConfig());

                StaTestRunner.Run(() =>
                {
                    using var form = new MainForm();
                    form.Show();
                    Application.DoEvents();

                    var sw = GetField<GlassToggleSwitch>(form, "_swRunAsAdmin");
                    var lbl = GetField<Label>(form, "_lblRunAsAdmin");
                    Assert.False(sw.Checked);
                    Assert.True(sw.VisuallyDisabled);
                    Assert.Equal(GlassTheme.TextLo, lbl.ForeColor);

                    using (new DialogAutoDismiss())
                    {
                        InvokeMethod(sw, "OnClick", EventArgs.Empty);
                        Application.DoEvents();
                    }

                    Assert.False(sw.Checked);
                    Assert.True(sw.VisuallyDisabled);
                    Assert.False(AntigravityCore.GetRunProfileAsAdminConfig());
                    form.Close();
                });

                // 2. Admin: toggle is enabled, enabling succeeds and persists
                AntigravityCore.IsRunningAsAdminOverrideForTesting = () => true;
                AntigravityCore.SetRunProfileAsAdminConfig(true);
                Assert.True(AntigravityCore.GetRunProfileAsAdminConfig());
                Assert.True(AntigravityCore.ShouldLaunchProfileAsAdmin());

                StaTestRunner.Run(() =>
                {
                    using var form = new MainForm();
                    form.Show();
                    Application.DoEvents();
                    var sw = GetField<GlassToggleSwitch>(form, "_swRunAsAdmin");
                    var lbl = GetField<Label>(form, "_lblRunAsAdmin");
                    Assert.True(sw.Checked);
                    Assert.False(sw.VisuallyDisabled);
                    Assert.Equal(GlassTheme.TextHi, lbl.ForeColor);
                    form.Close();
                });

                // 3. Reopened non-admin with true saved: UI shows OFF + visually disabled, click shows error, saved true is PRESERVED
                AntigravityCore.IsRunningAsAdminOverrideForTesting = () => false;
                Assert.False(AntigravityCore.ShouldLaunchProfileAsAdmin());
                Assert.True(AntigravityCore.GetRunProfileAsAdminConfig());

                StaTestRunner.Run(() =>
                {
                    using var form = new MainForm();
                    form.Show();
                    Application.DoEvents();
                    var sw = GetField<GlassToggleSwitch>(form, "_swRunAsAdmin");
                    var lbl = GetField<Label>(form, "_lblRunAsAdmin");
                    Assert.False(sw.Checked);
                    Assert.True(sw.VisuallyDisabled);
                    Assert.Equal(GlassTheme.TextLo, lbl.ForeColor);

                    using (new DialogAutoDismiss())
                    {
                        InvokeMethod(sw, "OnClick", EventArgs.Empty);
                        Application.DoEvents();
                    }

                    Assert.False(sw.Checked);
                    Assert.True(AntigravityCore.GetRunProfileAsAdminConfig());
                    form.Close();
                });

                // 4. Reopened again as admin: previous ON state is automatically restored
                AntigravityCore.IsRunningAsAdminOverrideForTesting = () => true;
                Assert.True(AntigravityCore.ShouldLaunchProfileAsAdmin());

                StaTestRunner.Run(() =>
                {
                    using var form = new MainForm();
                    form.Show();
                    Application.DoEvents();
                    var sw = GetField<GlassToggleSwitch>(form, "_swRunAsAdmin");
                    Assert.True(sw.Checked);
                    Assert.False(sw.VisuallyDisabled);
                    Assert.Equal(GlassTheme.TextHi, GetField<Label>(form, "_lblRunAsAdmin").ForeColor);

                    // Turning OFF in admin mode persists false
                    sw.Checked = false;
                    Application.DoEvents();
                    Assert.False(AntigravityCore.GetRunProfileAsAdminConfig());
                    form.Close();
                });
            }
            finally
            {
                AntigravityCore.IsRunningAsAdminOverrideForTesting = prevOverride;
            }
        }

        [Fact]
        public void FramelessChrome_PersistentSidebarWidth_PriorityButtonBg_AndNoRowArrows()
        {
            using var sandbox = new TestSandbox();
            sandbox.CreateSyntheticProfile("Personal", "personal@example.com", expired: false, rcEnabled: true, rcHostname: "workstation-personal");
            sandbox.CreateSyntheticProfile("Work", "work@example.com");
            sandbox.CreateSyntheticProject("proj-1", "Project Alpha");
            AntigravityCore.SyncAllProfiles();

            // Sidebar width default & clamping
            Assert.Equal(316, AntigravityCore.GetSidebarWidth());
            AntigravityCore.SetSidebarWidth(120);
            Assert.Equal(240, AntigravityCore.GetSidebarWidth());
            AntigravityCore.SetSidebarWidth(900);
            Assert.Equal(520, AntigravityCore.GetSidebarWidth());
            AntigravityCore.SetSidebarWidth(380);
            Assert.Equal(380, AntigravityCore.GetSidebarWidth());

            // ProfilePlaylistControl no longer exposes row up/down arrow rects
            Assert.Null(typeof(MainForm.ProfilePlaylistControl).GetMethod("GetArrowRects", BindingFlags.NonPublic | BindingFlags.Instance));

            try
            {
                StaTestRunner.Run(() =>
                {
                    using var main = new MainForm();
                    using var rc = new RemoteControlForm();
                    using var pm = new ProjectsManagerForm("Personal");
                    main.Show();
                    rc.Show();
                    pm.Show();
                    Application.DoEvents();

                    // All 3 windows are frameless GlassForm with custom GlassWindowControls
                    Assert.IsAssignableFrom<GlassForm>(main);
                    Assert.IsAssignableFrom<GlassForm>(rc);
                    Assert.IsAssignableFrom<GlassForm>(pm);

                    var wcMain = FindControlByName<GlassWindowControls>(main, "windowControlsMain");
                    var wcRc = FindControlByName<GlassWindowControls>(rc, "windowControlsRc");
                    var wcPm = FindControlByName<GlassWindowControls>(pm, "windowControlsPm");
                    Assert.NotNull(wcMain);
                    Assert.NotNull(wcRc);
                    Assert.NotNull(wcPm);
                    Assert.True(wcMain!.ShowMaximizeButton);
                    Assert.True(wcRc!.ShowMaximizeButton);
                    Assert.True(wcPm!.ShowMaximizeButton);

                    // Sidebar restores saved 380 logical px width in two-pane mode & shows splitter
                    var sidebar = GetField<Panel>(main, "_sidebarPanel");
                    var splitter = GetField<Panel>(main, "_sidebarSplitter");
                    int expectedW = GlassTheme.Dpi(main, 380);
                    Assert.True(splitter.Visible);
                    Assert.Equal(expectedW, sidebar.Width);

                    // Narrow stacked mode hides splitter
                    main.Size = new Size(GlassTheme.Dpi(main, 580), GlassTheme.Dpi(main, 756));
                    Application.DoEvents();
                    Assert.False(splitter.Visible);

                    // Back to two-pane restores persisted width
                    main.Size = new Size(GlassTheme.Dpi(main, 1060), GlassTheme.Dpi(main, 680));
                    Application.DoEvents();
                    Assert.True(splitter.Visible);
                    Assert.Equal(expectedW, sidebar.Width);

                    // Sidebar icon buttons resolve GlassTheme.Sidebar (NOT Shell) in Dark & Light modes
                    var btnRefreshRc = GetField<GlassButton>(main, "_btnRefreshRc");
                    var btnNew = GetField<GlassButton>(main, "_btnNewProfile");
                    var btnChangeDir = GetField<GlassButton>(main, "_btnChangeDir");
                    Assert.Equal(GlassTheme.DarkPalette.Sidebar, GlassTheme.ResolveOpaqueParentBackColor(btnRefreshRc));
                    Assert.Equal(GlassTheme.DarkPalette.Sidebar, GlassTheme.ResolveOpaqueParentBackColor(btnNew));
                    Assert.Equal(GlassTheme.DarkPalette.Sidebar, GlassTheme.ResolveOpaqueParentBackColor(btnChangeDir));

                    // Clean header: no subtitle or live/headless/MB summary in title bar
                    Assert.Null(main.GetType().GetField("_lblBrandSub", BindingFlags.NonPublic | BindingFlags.Instance));
                    Assert.Null(main.GetType().GetField("_lblHeaderSummary", BindingFlags.NonPublic | BindingFlags.Instance));

                    // Real profile hostname stays visible on the selected profile & Projects button has resolved localized label
                    Assert.Equal("workstation-personal", GetField<Label>(main, "_lblMetaHost").Text);
                    Assert.StartsWith("Projects · ", GetField<GlassButton>(main, "_btnManageProjects").Text);

                    // Shared app icon stays valid across multiple independent window closes/opens
                    using var testIco = GlassTheme.LoadAppIcon();
                    Assert.NotNull(testIco);
                    Assert.True(testIco!.Width > 0);

                    GlassTheme.SetMode(ThemeMode.Light);
                    Application.DoEvents();
                    Assert.Equal(GlassTheme.LightPalette.Sidebar, GlassTheme.ResolveOpaqueParentBackColor(btnRefreshRc));
                    Assert.Equal(GlassTheme.LightPalette.Sidebar, GlassTheme.ResolveOpaqueParentBackColor(btnNew));
                    Assert.Equal(GlassTheme.LightPalette.Sidebar, GlassTheme.ResolveOpaqueParentBackColor(btnChangeDir));
                    Assert.NotEqual(GlassTheme.LightPalette.Shell, GlassTheme.ResolveOpaqueParentBackColor(btnRefreshRc));
                });
            }
            finally
            {
                GlassTheme.SetMode(ThemeMode.Dark);
            }
        }

        private static T GetField<T>(object target, string name)
        {
            var f = target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(f);
            return (T)f!.GetValue(target)!;
        }

        private static T? FindControlByName<T>(Control root, string name) where T : Control
        {
            foreach (Control c in root.Controls)
            {
                if (c is T match && string.Equals(c.Name, name, StringComparison.Ordinal))
                    return match;
                var nested = FindControlByName<T>(c, name);
                if (nested != null) return nested;
            }
            return null;
        }

        private static void InvokeMethod(object target, string name, params object?[]? args)
        {
            var m = target.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(m);
            m!.Invoke(target, args);
        }

        private sealed class DialogAutoDismiss : IDisposable
        {
            private readonly System.Windows.Forms.Timer _timer;
            private readonly uint _threadId;

            [DllImport("kernel32.dll")]
            private static extern uint GetCurrentThreadId();

            [DllImport("user32.dll")]
            private static extern bool EnumThreadWindows(uint dwThreadId, EnumWindowsProc lpfn, IntPtr lParam);

            [DllImport("user32.dll", CharSet = CharSet.Unicode)]
            private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

            [DllImport("user32.dll")]
            private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

            private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

            private const uint WM_COMMAND = 0x0111;
            private const uint WM_CLOSE = 0x0010;

            public DialogAutoDismiss()
            {
                _threadId = GetCurrentThreadId();
                _timer = new System.Windows.Forms.Timer { Interval = 25 };
                _timer.Tick += (_, _) => DismissIfOpen();
                _timer.Start();
            }

            private void DismissIfOpen()
            {
                EnumThreadWindows(_threadId, (hwnd, _) =>
                {
                    var sb = new StringBuilder(64);
                    if (GetClassName(hwnd, sb, sb.Capacity) > 0 && sb.ToString() == "#32770")
                    {
                        SendMessage(hwnd, WM_COMMAND, new IntPtr(1), IntPtr.Zero); // IDOK
                        SendMessage(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    }
                    return true;
                }, IntPtr.Zero);
            }

            public void Dispose()
            {
                _timer.Stop();
                _timer.Dispose();
            }
        }
    }
}
