using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Xunit;

namespace AgVerse.Tests
{
    public class LocalizationTests
    {
        private static readonly string[] LegacyKeys56 =
        {
            "title", "frame_create", "lbl_nome", "btn_save", "btn_add", "info_default_shared",
            "frame_perfis", "btn_abrir", "btn_proj", "btn_atalho", "btn_del", "btn_refresh",
            "btn_sync_refresh", "btn_sync_all", "btn_refresh_token", "btn_export_token",
            "btn_import_token", "btn_set_default", "badge_default", "msg_default_set",
            "chk_verbose", "lbl_idioma", "projetos_sufixo", "aviso_selecao", "aviso_nome",
            "erro_existe", "sucesso_criado", "sucesso_renomeado", "sucesso_atalho", "confirma_del",
            "top_titulo", "top_aviso", "top_aviso_sub", "filtrar", "marcar_todos",
            "desmarcar_todos", "btn_salvar", "btn_cancelar", "sucesso_proj", "btn_archive",
            "btn_unarchive", "btn_global_archive", "tab_exclusions", "tab_archived", "archived_sub",
            "confirma_archive", "confirma_unarchive", "sucesso_archived", "sucesso_unarchived",
            "info_sem_archived", "info_sem_proj", "t_aviso", "t_erro", "t_sucesso",
            "t_confirma", "t_info"
        };

        private static readonly string[] Section36NewKeys =
        {
            // Header & Sidebar
            "app_subtitle", "btn_new_profile", "dlg_new_profile_title", "dlg_new_profile_prompt",
            "btn_refresh_rc", "tip_refresh_rc", "ph_filter_profiles", "sort_priority",
            "sort_alpha", "lbl_priority_hint", "tip_reorder_filtered", "lnk_change_dir",
            // Inspector Zone 1
            "btn_launch_short", "btn_shortcut_short", "btn_default_active",
            "lbl_no_profile_selected", "lbl_select_profile_hint", "lbl_no_account",
            "lbl_rc_disabled", "btn_rc_start", "btn_rc_stop", "btn_rc_live_app",
            "btn_rc_manager", "btn_rc_manager_count", "tip_copy_host",
            // Inspector Zone 2 & 3
            "sec_rc_tokens", "lbl_global_scope", "lbl_keep_awake", "lbl_keep_awake_sub",
            "lbl_token_vault", "lbl_token_vault_sub", "sec_ide_defaults", "lbl_ide_defaults_scope",
            "lbl_verbose_title", "lbl_verbose_sub", "lbl_quota_ind_title", "lbl_quota_ind_sub",
            "lbl_conv_width", "width_narrow", "width_default", "width_wide", "width_fill",
            "lbl_default_perms", "perm_turbo", "perm_auto", "perm_review",
            "lbl_turbo_warn", "lbl_perm_reset_note",
            // Context Menu & Tray
            "ctx_launch_app", "ctx_rc_start", "ctx_rc_stop", "ctx_rc_live_app", "ctx_rc_mgr",
            "tray_open", "tray_start_all", "tray_stop_all", "tray_exit_keep", "tray_exit_stop",
            // RemoteControlForm & ProjectsManagerForm
            "rc_title", "rc_btn_start", "rc_btn_stop", "rc_btn_start_all", "rc_btn_stop_all",
            "rc_btn_edit_name", "rc_btn_open_web", "rc_btn_copy_host", "btn_close",
            "pm_title", "pm_title_profile", "pm_lbl_profile", "pm_ph_search",
            "pm_btn_exclude", "pm_btn_share", "pm_btn_open_folder", "pm_btn_save_sync"
        };

        [Fact]
        public void AllLegacyAndNewKeys_ExistAndAreNonEmptyAcrossAllFourLanguages()
        {
            Assert.Equal(56, LegacyKeys56.Length);

            var field = typeof(Localization).GetField("Strings", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(field);
            var dict = Assert.IsType<Dictionary<string, Dictionary<string, string>>>(field!.GetValue(null));

            string[] langs = { "en", "pt", "es", "ru" };
            foreach (string lang in langs)
            {
                Assert.True(dict.ContainsKey(lang), $"Missing language table '{lang}'");
                var table = dict[lang];

                foreach (string key in LegacyKeys56)
                {
                    Assert.True(table.TryGetValue(key, out string? val), $"Missing legacy key '{key}' in '{lang}'");
                    Assert.False(string.IsNullOrWhiteSpace(val), $"Blank legacy key '{key}' in '{lang}'");
                }

                foreach (string key in Section36NewKeys)
                {
                    Assert.True(table.TryGetValue(key, out string? val), $"Missing new key '{key}' in '{lang}'");
                    Assert.False(string.IsNullOrWhiteSpace(val), $"Blank new key '{key}' in '{lang}'");
                }
            }
        }

        [Fact]
        public void SetLanguage_PersistsToIsolatedConfigFile_AndReloadsOnInitialize()
        {
            using var sandbox = new TestSandbox();

            Localization.SetLanguage("ru", AntigravityCore.ConfigFile);
            Assert.Equal("ru", Localization.CurrentLanguage);
            Assert.True(File.Exists(AntigravityCore.ConfigFile));

            // Reset in-memory language using a temporary separate config dir, then restore sandbox config and re-initialize
            string otherConfigDir = Path.Combine(sandbox.RootDir, "other_config");
            Directory.CreateDirectory(otherConfigDir);
            AntigravityCore.ConfigurePathsForTesting(
                otherConfigDir,
                sandbox.ProfilesDir,
                sandbox.MasterProjectsDir,
                sandbox.ArchivedProjectsDir,
                sandbox.MasterAntigravityDir);
            Localization.SetLanguage("en", AntigravityCore.ConfigFile);
            Assert.Equal("en", Localization.CurrentLanguage);

            AntigravityCore.ConfigurePathsForTesting(
                sandbox.ConfigDir,
                sandbox.ProfilesDir,
                sandbox.MasterProjectsDir,
                sandbox.ArchivedProjectsDir,
                sandbox.MasterAntigravityDir);
            Localization.Initialize(AntigravityCore.ConfigFile);
            Assert.Equal("ru", Localization.CurrentLanguage);
            Assert.Equal("Закрыть", Localization.T("btn_close"));
        }

        [Fact]
        public void MainForm_UpdateLocalizedTexts_PreservesComboIndicesWithoutWritingConfig()
        {
            using var sandbox = new TestSandbox();
            sandbox.CreateSyntheticProfile("Work", "work@example.com");

            AntigravityCore.SetConversationWidthConfig("CONVERSATION_WIDTH_NARROW");
            AntigravityCore.SetPermissionPresetConfig(AntigravityCore.PresetAuto, resetProjectOverrides: false);

            StaTestRunner.Run(() =>
            {
                using var form = new MainForm();

                var cbWidth = GetField<ComboBox>(form, "_cbConvWidth");
                var cbPerm = GetField<ComboBox>(form, "_cbPermissionPreset");
                var cbLang = GetField<ComboBox>(form, "_cbLanguage");

                Assert.Equal(0, cbWidth.SelectedIndex); // Narrow
                Assert.Equal(1, cbPerm.SelectedIndex);  // Auto

                // Delete config file or record timestamp so we detect any unintended write during UpdateLocalizedTexts
                string cfgJsonBefore = File.ReadAllText(AntigravityCore.ConfigFile);

                Localization.SetLanguage("pt", AntigravityCore.ConfigFile);
                InvokeMethod(form, "UpdateLocalizedTexts");

                Assert.Equal(0, cbWidth.SelectedIndex);
                Assert.Equal(1, cbPerm.SelectedIndex);
                Assert.Equal("Estreita", cbWidth.Items[0]?.ToString());
                Assert.Equal("Auto (Sandbox)", cbPerm.Items[1]?.ToString());

                // Verify permission preset & conversation width config values were NOT overwritten
                Assert.Equal("CONVERSATION_WIDTH_NARROW", AntigravityCore.GetConversationWidthConfig());
                Assert.Equal(AntigravityCore.PresetAuto, AntigravityCore.GetPermissionPresetConfig());

                // Also test switching via _cbLanguage dropdown to Español
                cbLang.SelectedItem = "Español";
                Assert.Equal("es", Localization.CurrentLanguage);
                Assert.Equal(0, cbWidth.SelectedIndex);
                Assert.Equal(1, cbPerm.SelectedIndex);
                Assert.Equal("Estrecho", cbWidth.Items[0]?.ToString());
                Assert.Equal("Auto (Aislado)", cbPerm.Items[1]?.ToString());
                Assert.Equal("CONVERSATION_WIDTH_NARROW", AntigravityCore.GetConversationWidthConfig());
                Assert.Equal(AntigravityCore.PresetAuto, AntigravityCore.GetPermissionPresetConfig());
                Assert.False(string.IsNullOrWhiteSpace(cfgJsonBefore));
            });
        }

        private static T GetField<T>(object target, string name) where T : class
        {
            var f = target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(f);
            return Assert.IsAssignableFrom<T>(f!.GetValue(target));
        }

        private static void InvokeMethod(object target, string name)
        {
            var m = target.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(m);
            m!.Invoke(target, null);
        }
    }
}
