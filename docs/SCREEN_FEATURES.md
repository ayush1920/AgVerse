# AgVerse — Complete Per-Screen Feature Inventory

**Target Application**: `AgVerse` (`src/AgVerse/AgVerse.csproj`, `net9.0-windows`, WinForms, v2.3.5)  
**Source Files Audited**: `Program.cs`, `MainForm.cs`, `RemoteControlForm.cs`, `ProjectsManagerForm.cs`, `RemoteControlService.cs`, `SessionTokenTransfer.cs`, `TokenService.cs`, `VaultBridge.cs`, `AntigravityCore.cs`, `Localization.cs`.  
**Privacy Note**: All paths, emails, and hostnames in this document use synthetic placeholders (`C:\AgVerse\profiles`, `*@example.com`, `workstation-*`).

---

## Legend: Baseline vs. R3 Enhancements

- **[Baseline]**: Existing behavior verified directly in the current C# source (`src/AgVerse/*.cs`). All baseline data formats, CLI switches, mutex/IPC, DPAPI vault syncing, OAuth flows, and Remote Control supervision remain 100% intact.
- **[R3 Enhancement]**: Requested Stitch Take UI/UX enhancements added atop baseline parity (priority playlist ordering, separate signal-icon `Refresh RC`, expanded profile context menu, and native Obsidian Glass WinForms styling without WebView2).

---

## 1. Entrypoint, CLI & Lifecycle (`Program.cs`, `AntigravityCore.cs`)

| Feature / Mechanism | Tag | Behavior & Technical Details |
|---|---|---|
| **Startup Initialization** | [Baseline] | `AntigravityCore.Initialize()` runs before GUI or `--launch`: ensures `ProfilesDir` exists, loads `Localization` from `config.json` (`lang`), registers `ProfilesDir` in `%LOCALAPPDATA%\AntigravityQuota\{agverse_profiles.txt, multigravity_profiles.txt}`, syncs `VaultBridge.SyncAllAccountsAndProfiles()`, and runs `AntigravityCore.SyncAllProfiles()`. |
| **Headless Shortcut Launch (`--launch` / `-l`)** | [Baseline] | `AgVerse.exe --launch "<ProfileName>"` or `-l "<ProfileName>"` invokes `AntigravityCore.LaunchProfile(profileName)` and exits immediately without opening the GUI (displays `MessageBox` on failure). |
| **Single-Instance Mutex** | [Baseline] | Acquires `Local\AgVerseSingleInstanceMutex`. Secondary GUI launches locate an existing `AgVerse` process with `MainWindowHandle != IntPtr.Zero`, invoke `ShowWindow(SW_RESTORE)` + `SetForegroundWindow`, or show `"AgVerse is already running. Check the taskbar or system tray."` |
| **Profiles Root Resolution (`DetermineProfilesDir`)** | [Baseline] | Resolves in order: (1) `config.json` `profiles_dir`, (2) `%LOCALAPPDATA%\AntigravityQuota\{agverse_profiles.txt, multigravity_profiles.txt}`, (3) `<BaseDir>\profiles`, (4) active `USERPROFILE` `\profiles\<name>\home` inference, (5) standard user home locations (`C:\AgVerse\profiles`, etc.). |
| **Profile Launch (`LaunchProfile`)** | [Baseline] | Creates `<profile>\data` and `<profile>\home`, syncs projects (`SyncProfileProjects`), creates `.gemini\antigravity` junction (`EnsureAntigravityJunction`), applies verbose mode + permission preset, syncs token from `vault.dat`, and launches `Antigravity.exe --user-data-dir="<dataDir>"` with `USERPROFILE=<homeDir>`, `SSH_CONNECTION=127.0.0.1 1234 127.0.0.1 22`, `SSH_CLIENT=127.0.0.1 1234 22`. |
| **Fatal Unhandled Exception Dialog** | [Baseline] | Wraps `Application.Run(new MainForm())` and displays `"Fatal AgVerse Error:\n..."` `MessageBox` on startup exceptions. |

---

## 2. Screen 1: Main Window (`MainForm.cs`)

### 2.1 Window Shell & Responsive Layout
- **Title**: `Localization.T("title")` (`"AgVerse - Multi-Profile Manager for Antigravity"`). [Baseline]
- **App Icon**: Embedded `icon.ico` loaded from resource / `BaseDir`. [Baseline]
- **Sizing & Responsive Mode**:
  - [Baseline] `580×756` minimum-friendly stacked layout, `MinimumSize = 520×610`.
  - [R3 Enhancement] Default `1000×660` 2-pane Stitch Take layout (`316px` left playlist sidebar + flexible right inspector) with native Windows dark titlebar (`DwmSetWindowAttribute` `DWMWA_USE_IMMERSIVE_DARK_MODE=20`, no duplicate client caption min/max/close buttons); automatically switches to stacked scrollable layout when `ClientSize.Width < 760` (`580×756`, `520×610`) so zero controls clip.

### 2.2 Global Header Bar
| Control | Tag | Action / Behavior | States & Shortcuts |
|---|---|---|---|
| **Brand & Live Summary** | [R3 Enhancement] | Displays `AgVerse` · `Multi-Profile Manager` + live aggregate `<totalLive> live · <headlessCount> headless (<totalRam> MB)` from `RemoteControlService`. | Updates on `RemoteControlService.StatusChanged` and `Refresh RC`. |
| **`Sync Projects` (`btn_sync_refresh`)** | [Baseline] | Runs `AntigravityCore.SyncAllProfiles()`, updates `_lastAutoSyncUtc`, reloads profile list, and shows `MessageBox` summary (`ProfilesTouched`, `FilesCopied`, `FilesRemoved`, `SyncedProjectNames`) or `"All profiles and projects are already up-to-date and in sync!"`. | Displays error `MessageBox` if sync throws. |
| **`GitHub` Icon Button** | [Baseline] | Renders DPI-aware embedded `github_16/20/24/32.png` and opens `https://github.com/ayush1920/AgVerse` via shell execute. | Tooltip: repository URL. |

### 2.3 Left Sidebar — Profiles Playlist
| Control | Tag | Action / Behavior | States & Shortcuts |
|---|---|---|---|
| **Header & Count Badge** | [R3 Enhancement] | Shows `Profiles` (`frame_perfis`) and tabular count `N`. | Reflects total profiles (or visible count). |
| **`Refresh RC` (`btn_refresh_rc`)** | [R3 Enhancement] | Runs `RemoteControlService.RefreshDesktopAppCache(true)` asynchronously (`Task.Run`) and invalidates row/summary RC states **without** running `AntigravityCore.SyncAllProfiles()`. Uses crisp signal/broadcast vector icon. | Non-blocking UI thread. |
| **`+` Icon Button (`btnNewProfile`)** | [R3 Enhancement] | `28×28` icon-only `+` button with `"Create Profile"` (`dlg_new_profile_title`) tooltip; opens themed `Create Profile` modal dialog (`dlg_new_profile_title` / `dlg_new_profile_prompt`) validating non-empty, invalid filename chars, and duplicates before calling `AntigravityCore.CreateProfile(name)`. | `Enter` confirms, `Escape` cancels; selects newly created profile and appends to priority list. |
| **Search Filter (`Filter profiles…`)** | [R3 Enhancement] | Real-time case-insensitive filter of profile rows by name. | When non-empty, reordering controls (drag, hover arrows, `Alt+Up/Down`) disable with tooltip `tip_reorder_filtered`. |
| **Sort Mode Toggle (`Priority` / `A–Z`)** | [R3 Enhancement] | Toggles `profile_sort_mode` between `"priority"` (persisted `profile_priority_order`) and `"alpha"` (case-insensitive alphabetical). | Persists across restarts; hides drag grip & hover arrows in `A–Z` mode. |
| **Profile List (`_lstProfiles`)** | [Baseline] + [R3 Enhancement] | Displays all profiles with `ProjectCount` and right-aligned RC status. [Baseline]: Default active IDE profile highlighted in green (`#86EFAC`) bold + star; single-click selects; double-click launches; right-click selects hovered row and opens Profile Context Menu. [R3]: Fixed `38px` row height, drag grip (`Priority` mode), `1–9` tabular rank (`·` for 10+), fixed `34px` opacity-only up/down buttons (`mini-arrow`), dot+text RC status (`Live`, `App RC`, `App`, `Starting`, `Retrying`, `Auth err`, `RC Err`, `RC Off`, or blank when disabled). | **Shortcuts**: `Enter` = Launch selected profile; `Double-click` = Launch; `Up`/`Down` = Navigate selection; `Alt+Up` / `Alt+Down` = Move priority up/down (`Priority` mode, unfiltered); Drag-and-drop = Reorder priority (`Priority` mode, unfiltered). |
| **Profiles Folder Footer** | [Baseline] | Displays `AntigravityCore.ProfilesDir` (`C:\AgVerse\profiles`) with ellipsis & full-path tooltip, plus `Change…` link/button opening `FolderBrowserDialog` -> `SetProfilesDir`, `SyncAllProfiles`, `LoadProfiles`. | Sets `_isModalOpen = true` while dialog is open. |

### 2.4 Right Inspector — Zone 1: Selected Profile
| Control | Tag | Action / Behavior | States & Shortcuts |
|---|---|---|---|
| **Profile Title + Inline Rename** | [Baseline] + [R3 Enhancement] | Displays selected profile name (`24px` semibold). [R3]: Pencil icon toggles inline `TextBox` + `Save` + `Cancel` (`Enter` saves, `Escape` cancels) calling `AntigravityCore.RenameProfile(oldName, newName)` (supports case-only rename, stops running RC host, retargets symlinks, updates Vault label & priority order). | Protected against concurrent background refreshes (`StatusChanged`/`Activated`) during active edit. |
| **RC Status Readout** | [Baseline] + [R3 Enhancement] | Dot + label reflecting `RcRuntimeState`: `RC Live` (`Connected`/`RunningAttached`), `App RC` / `App` (`RunningDesktopApp`), `Starting`, `Retrying`, `Auth Err`, `RC Err`, `RC Off (enabled)`, hidden/dim when disabled. | Live updates via `StatusChanged`. |
| **`Set as Default (IDE Active)` (`btn_set_default`)** | [Baseline] | Calls `VaultBridge.SetActiveProfile(name, profilePath)`, updates `vault.dat`, writes `~/.gemini/jetski-standalone-oauth-token`, calls `CredWrite("gemini:antigravity")`, triggers Rainmeter bridge sync, and shows `msg_default_set`. | Shows `Default (IDE Active)` when active; clickable whenever a profile is selected (shows error `MessageBox` if no linked token). |
| **Account, Token & Host Metadata** | [Baseline] + [R3 Enhancement] | Displays email (`TokenService.GetTokenSummary` or `"No account linked"`), token expiry (`Active (Xm left)`, `Active (Xh Ym left)`, `Expired`, `No token found`), inline `Refresh Token` recovery link (visible when expired or no token), static RC hostname (`<prefix>-<profile>` in monospace), and `28×28` **Copy Host** button (`Clipboard.SetText`). | When no profile is selected: shows `"No profile selected"` and disables all per-profile actions. |
| **`Launch Profile` (`btn_abrir`)** | [Baseline] + [R3 Enhancement] | Luminous primary CTA (`#F4F5F7` bg, `#0B0C10` ink). Calls `AntigravityCore.LaunchProfile(name)`. | Disabled if no profile selected. |
| **RC Toggle (`Start RC` / `Stop RC` / `Live in App`)** | [Baseline] | Starts or stops headless `language_server.exe` via `RemoteControlService.StartProfile` / `StopProfile` on background task; shows warning `MessageBox` on failure (e.g., missing token). | Disabled when `RunningDesktopApp` (`Live in App`) or no profile selected. |
| **`Manage Projects` (`btn_proj`)** | [Baseline] | Opens `ProjectsManagerForm(selectedProfile)` modal (`_isModalOpen = true`); reloads profile list & project counts on close. | Shows project count badge (`12`). |
| **`Refresh Token` (`btn_refresh_token`)** | [Baseline] | Calls `TokenService.RefreshTokenForProfileAsync`. On failure/missing token, prompts `Yes/No` for browser PKCE OAuth (`TokenService.AuthenticateInBrowserAsync` on `localhost:51121`). | Shows `"Refreshing token..."` / `"Waiting for browser sign-in..."` while active. |
| **`Desktop Shortcut` (`btn_atalho`)** | [Baseline] | Calls `AntigravityCore.CreateDesktopShortcut(name)`: writes `<profile>\launch.vbs` fallback and `<Desktop>\Antigravity - <name>.lnk` pointing to `AgVerse.exe --launch "<name>"`. | Shows `sucesso_atalho` `MessageBox`. |
| **`Delete Profile` (`btn_del`)** | [Baseline] | Prompts `confirma_del`; on `Yes`, stops headless RC, calls `AntigravityCore.DeleteProfile(name)` (safely removes junctions first), calls `VaultBridge.RemoveAccount` (only if no other profile shares email), removes from priority order, and reloads list. | Destructive rose styling. |

### 2.5 Right Inspector — Zone 2: Global Remote Control & Session Tokens
| Control | Tag | Action / Behavior | States |
|---|---|---|---|
| **`Keep PC awake` Toggle + Visible Helper Copy** | [Baseline] + [R3 Enhancement] | Toggle switch bound to `GetRcKeepAwakeConfig`/`SetRcKeepAwakeConfig` + `UpdatePowerKeepAwake()` (`SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED)` while `ActiveCount > 0`). Displays visible helper text **`Prevents Wi-Fi sleep on battery`** cleanly inline without cramped padding. | Released (`ES_CONTINUOUS`) when all hosts stop or app closes. |
| **`Run Profile with Admin Rights`** | [R3 Enhancement] | Grouped directly below **`Keep PC awake`**. Toggle switch bound to `GetRunProfileAsAdminConfig`/`SetRunProfileAsAdminConfig` (`run_profile_as_admin`). When AgVerse is not elevated, the switch shows OFF & visually disabled (preserving any saved `true` value for the next elevated run) and clicking it displays `"Agverse is not running with admin rights."`. When elevated, the previous ON/OFF state is automatically restored; ON inherits elevation (`UseShellExecute = false`), while OFF explicitly de-elevates via Explorer's shell token (`CreateProcessWithTokenW`, stripping `__COMPAT_LAYER`). | Default `false`. Preserves `USERPROFILE` and `SSH_CONNECTION` isolation in both modes. |
| **RC Aggregate Metrics** | [Baseline] + [R3 Enhancement] | Displays `<H> headless · <RAM> MB | <live> live · <app> app RC · <retry> retrying · <start> starting · <err> auth err` (includes `AuthError` + `Error` counts). | Updated on `StatusChanged` & `Refresh RC`. |
| **`Remote Control (<totalLive>)…`** | [Baseline] | Opens `RemoteControlForm` (`Owner = this`); refreshes RC buttons, power state, token info, and list on close. | Shows live count when `> 0`. |
| **Token Vault Row** | [Baseline] + [R3 Enhancement] | Dedicated row labeled `Token Vault` · `JSON backup · dedup by email` with `Export Token(s) ▾` and `Import Token(s)`. | — |
| **`Export Token(s)` (`btn_export_token`)** | [Baseline] | Opens anchored dropdown menu (`Export Selected Profile`, `Export All Signed-in Profiles (N)`, `Export Default IDE Token (~/.gemini)`), then `SaveFileDialog` (`*.json`) writing `agverse-session-tokens` v2 bundle. | Warns if no exportable tokens exist. |
| **`Import Token(s)` (`btn_import_token`)** | [Baseline] | Opens `OpenFileDialog` (`*.json`) -> `SessionTokenTransfer.ImportFromFileAsync(path, autoRefreshExpired: true, activateDefaultIfNone: true)`. Supports v2 bundle, v1 bundle, single wrapped profile, and raw `jetski-standalone-oauth-token`. Deduplicates by email, refreshes expired tokens, shows outcome summary, and prompts `Set Default Profile` if `SuggestedDefaultProfile != null`. | Shows `"Importing..."` while running. |

### 2.6 Right Inspector — Zone 3: Global IDE Defaults (`All profiles + Master (~/.gemini)`)
| Control | Tag | Action / Behavior | States |
|---|---|---|---|
| **`Verbose Mode`** | [Baseline] | Toggle switch bound to `GetVerboseModeConfig`/`SetVerboseModeConfig` + `SetVerboseModeForAllProfiles` (`userSettings.verboseConversationSteps`). | Immediate persistence. |
| **`Context & quota indicator`** | [Baseline] | Toggle switch bound to `GetContextQuotaIndicatorConfig`/`SetContextQuotaIndicatorConfig` (updates `userSettings.contextUsageIndicatorEnabled` & `data/app_storage.json` via `SyncAllProfiles()`). | Default `true`. |
| **`Conversation width`** | [Baseline] | Dropdown with 4 values: `Narrow` (`CONVERSATION_WIDTH_NARROW`), `Default` (`CONVERSATION_WIDTH_DEFAULT`), `Wide` (`CONVERSATION_WIDTH_WIDE`), `Fill` (`CONVERSATION_WIDTH_FILL`). | Persists via `SetConversationWidthConfig` + `SyncAllProfiles()`. |
| **`Default permissions`** | [Baseline] | Dropdown with 3 values: `Turbo (All profiles)` (`PresetTurbo`), `Auto (Sandboxed)` (`PresetAuto`), `Request Review` (`PresetRequestReview`). Calls `SetPermissionPresetConfig(preset, resetProjectOverrides: true)`. | Shows amber warning `Turbo = full access` only when index `0` (`Turbo`) is selected; helper note `Changing this resets per-project overrides`. |
| **`Group by`** | [R3 Enhancement] | Dropdown controlling `projectsGroupBy` in every profile's `data/app_storage.json` + Master `%APPDATA%\Antigravity\app_storage.json`: `Project` (`project`, default), `Repo` (`repo`), `Status` (`status`). | Persists via `SetProjectsGroupByConfig` + `SyncAllProfiles()`. |
| **`Sort by`** | [R3 Enhancement] | Dropdown controlling `projectsFolderSortBy` in every profile's `data/app_storage.json` + Master `%APPDATA%\Antigravity\app_storage.json`: `Last Updated` (`last_updated`, default), `Last User Prompt` (`last_user_prompt`), `Custom` (`custom`). | Persists via `SetProjectsSortByConfig` + `SyncAllProfiles()`. |

### 2.7 Window Footer & Background Lifecycle
- **Info Note**: `Localization.T("info_default_shared")` (`All projects are shared by default · Exclusions configured per profile`). [Baseline]
- **Language Selector**: Dropdown (`English`, `Português`, `Español`, `Русский`) -> `Localization.SetLanguage(code, ConfigFile)`, invokes `UpdateLocalizedTexts()` (preserving `ComboBox.SelectedIndex` without triggering writes) and `LoadProfiles()`. [Baseline]
- **Version**: `v2.3.5`. [R3 Enhancement]
- **Auto-Start RC on `Shown`**: If `GetRcAutoStartConfig()`, runs `Task.Run(RemoteControlService.StartAllEnabled)`. [Baseline]
- **Auto-Sync on `Activated`**: If `!_isModalOpen` and `>= 3s` since `_lastAutoSyncUtc`, runs `SyncAllProfiles()` and reloads profiles if counts/files changed. [Baseline]
- **Close / Minimize to Tray (`FormClosing`)**: If `ActiveCount > 0` and `!_forceExit`: minimizes to tray with balloon tip if `GetRcMinimizeToTrayConfig()` is `true`; otherwise prompts `Yes/No/Cancel` (`Keep running in background` / `Stop all hosts and exit` / `Stay open`). Releases `ES_CONTINUOUS` and disposes `NotifyIcon` on actual exit. [Baseline]

---

## 3. Contextual Menus & System Tray (`MainForm.cs`)

### 3.1 Profile Row Context Menu (`BuildProfileContextMenu`)
| Item | Tag | Behavior |
|---|---|---|
| `Launch Desktop App` | [Baseline] | Calls `OnLaunchProfileClick` for right-clicked/selected profile. |
| `Start Headless RC` / `Stop Headless RC` / `Live in Desktop App` | [Baseline] + [R3 Enhancement] | State-derived label and enabled state from `RemoteControlService.GetSnapshot(profile)`. Calls `OnToggleSelectedRcClick`. |
| *(Separator)* | | |
| `Remote Control Manager…` | [Baseline] | Opens `RemoteControlForm` (`OnOpenRemoteControlClick`). |
| *(Separator)* | | |
| `Refresh Token` | [R3 Enhancement] | Wired to `OnRefreshTokenClick` for selected profile. |
| `Create Desktop Shortcut` | [R3 Enhancement] | Wired to `OnCreateShortcutClick` for selected profile. |
| `Delete Profile` | [R3 Enhancement] | Destructive styling; wired to `OnDeleteProfileClick`. |

### 3.2 Export Token(s) Dropdown Menu (`OnExportTokenClick`)
- `Export Selected Profile ('<name>')` (enabled iff selected profile has token) [Baseline]
- `Export All Signed-in Profiles (<N>)` (enabled iff `exportableCount > 0 || hasDefaultIdeToken`) [Baseline]
- *(Separator + conditional)* `Export Default IDE Token (~/.gemini)` (shown iff `HasDefaultIdeToken()`) [Baseline]

### 3.3 System Tray Menu (`InitializeTrayIcon`)
- **Tooltip**: `"AgVerse"` or `"AgVerse (<N> RC host(s) live)"`. Double-click restores `MainForm` (`ShowFromTray`). [Baseline]
- **Menu Items**:
  1. `Open AgVerse` -> `ShowFromTray()` [Baseline]
  2. *(Separator)*
  3. `Start All Enabled RC` -> `Task.Run(RemoteControlService.StartAllEnabled)` [Baseline]
  4. `Stop All Headless RC` -> `Task.Run(RemoteControlService.StopAll)` [Baseline]
  5. *(Separator)*
  6. `Exit (Keep RC Running)` -> sets `_forceExit = true`, hides tray, closes [Baseline]
  7. `Exit (Stop All RC)` -> calls `RemoteControlService.StopAll()`, sets `_forceExit = true`, hides tray, closes [Baseline]

---

## 4. Screen 2: Remote Control Manager (`RemoteControlForm.cs` + `RemoteControlService.cs`)

### 4.1 Window, Header & Guidance
- **Dialog**: `Remote Control — Multi-Profile Manager (Headless)`. Default `980×668` (baseline `860×580`), `MinimumSize = 760×470`. Dark titlebar, `Owner.Icon`. [Baseline] + [R3 Enhancement]
- **Header Live Summary**: `<live> live · <headless> headless (<totalRam> MB priv)`. [R3 Enhancement]
- **Lead Info Banner**: Explains headless `language_server.exe --standalone --headless` (~140 MB private RAM/profile, reuses Desktop App login, shared conversations, static `<prefix>-<profile>` hostname). [Baseline]

### 4.2 Naming & Lifecycle Controls
- **Laptop Prefix + `Rename All (<prefix>-<profile>)`**: `TextBox` initialized from `GetRcPrefixConfig()`; sanitizes slug (`[a-z0-9-]+`), updates all profiles via `RenameAllRcHostnames(prefix)`, shows confirmation `MessageBox` reminding to restart running hosts. Includes live `Preview: <prefix>-<selected>` readout. [Baseline] + [R3 Enhancement]
- **Checkbox 1**: `Keep running in system tray when AgVerse closes` (`GetRcMinimizeToTrayConfig` / `SetRcMinimizeToTrayConfig`). [Baseline]
- **Checkbox 2**: `Auto-start enabled profiles when AgVerse opens` (`GetRcAutoStartConfig` / `SetRcAutoStartConfig`). [Baseline]
- **Checkbox 3**: `Keep PC awake while hosts run` + visible helper copy `helps prevent Wi-Fi disconnect on battery (screen can still turn off)` (`GetRcKeepAwakeConfig` / `SetRcKeepAwakeConfig` + `Owner.UpdatePowerKeepAwake()`). [Baseline]

### 4.3 5-Column Profile Table (`ListView`, `CheckBoxes = true`)
- **Columns**:
  1. `Enable / Profile` — Checkbox toggles `remoteControlEnabled` in profile `config.json`; shows default star for active IDE profile.
  2. `Account Email` — Linked email or `(no account)`.
  3. `Static Host Name` — Monospace hostname.
  4. `Status` — Covers all 8 `RcRuntimeState` values:
     - `Connected` -> `Connected` (emerald)
     - `Starting` -> `Starting` (sky/blue)
     - `Reconnecting` -> `Reconnecting` (amber)
     - `RunningAttached` -> `Live (<PID>)` (emerald)
     - `RunningDesktopApp` -> `App (RC On)` / `App (RC Off)` (sky)
     - `AuthError` -> `Auth Expired` (red)
     - `Error` -> `Error` (red)
     - `Stopped` -> `Stopped` (if enabled) / `Off` (if disabled)
  5. `RAM (Priv)` — Right-aligned monospace `<N> MB` or `—`.
- **Interactions**: Click selects; checkbox toggles `remoteControlEnabled`; double-click opens `Edit Name…`. [Baseline]
- **Live Polling**: 2000ms timer (`RefreshDesktopAppCache(false)` on background task + in-place row update without flicker) plus `RemoteControlService.StatusChanged` marshaled via `BeginInvoke`. [Baseline]

### 4.4 Detail Strip & Footer Actions
- **Detail Strip**: Shows `<profile> · <hostname> · PID <pid> (<ram> MB priv) · <lastMessage>`, contextual mobile instruction (`Sign in via Refresh Token…` / `Check the box…` / `Phone: switch Antigravity Mobile to <email> → select "<host>"`), plus `Copy Host` button. [Baseline] + [R3 Enhancement]
- **Left Actions (Selected Profile)**:
  - `Edit Name…`: Opens themed modal dialog (`Edit Remote Control Name — <profile>`) with `Reset Default` (`BuildRcHostname(prefix, name)`), `Save`, `Cancel` (`Enter` saves, `Escape` cancels). Prompts to restart if host is currently running. [Baseline]
  - `Start`: Enabled iff `hasToken && !snap.IsLiveAnywhere`. Starts headless host asynchronously. [Baseline]
  - `Stop`: Enabled iff `snap.IsRunning`. Stops headless host asynchronously. [Baseline]
  - `Open Web`: Opens `https://antigravity.google.com`. [Baseline]
- **Right Actions (Batch / Dialog)**:
  - `Start All Enabled`: Luminous primary CTA (`#F4F5F7` bg, `#0B0C10` ink). Runs `StartAllEnabled()` asynchronously and displays summary (`Started`, `Already live / skipped`, `Errors`). [Baseline] + [R3 Enhancement]
  - `Stop All`: Stops all headless hosts (`StopAll()`); Desktop App windows stay open. [Baseline]
  - `Close`: Closes dialog. [Baseline]

---

## 5. Screen 3: Manage Projects (`ProjectsManagerForm.cs`)

### 5.1 Window & Top Toolbar
- **Dialog**: `Manage Projects - AgVerse  [<ProfileName>: <onDisk> on disk]`. Default `980×640` (baseline `920×610`), `MinimumSize = 800×500`. Dark titlebar. [Baseline] + [R3 Enhancement]
- **Left Toolbar**:
  - `Target Profile:` dropdown (`_cbProfile`) switching inspected profile (clears `_checkedProjectIds` on switch while preserving unsaved edits in `_profileExclusionsMap`). [Baseline]
  - `Refresh Token` button for current target profile with browser OAuth fallback. [Baseline]
- **Right Toolbar**:
  - `Search project or folder…` real-time filter matching project `Name`, `FolderPath`, `Id`, or `PresenceText`. [Baseline]
  - `Sync All` (`btn_sync_all`): Highlights when `unsyncedCount > 0` (`Sync All (N)`), saves all exclusions, calls `SyncAllProfiles()`, clears checks, reloads from disk, stays open, and shows summary `MessageBox`. [Baseline]
  - `Refresh` (`btn_refresh`): Prompts `Yes/No/Cancel` if `_hasUnsavedChanges`, reloads from disk, and if `unsyncedCount > 0` offers `Yes/No` to sync immediately. [Baseline]

### 5.2 Filter Pills & Persistent Checkbox Targeting
- **5 Filter Pills**:
  1. `All (totalActive + totalArchived)`
  2. `Shared (sharedCount)` — active projects not excluded in target profile
  3. `Unsynced (unsyncedCount)` — active projects where disk presence across profiles mismatches exclusion rules (amber alert highlight when `> 0`)
  4. `Excluded (excludedCount)` — active projects excluded in target profile
  5. `Archived (totalArchived)` — globally archived projects
- **Batch Bar**:
  - Live target readout (`<N> checked · <H> hidden` / `<N> checked` / `1 selected` / `0 targeted`). [R3 Enhancement]
  - `Check All` / `Clear` operate on **visible** rows only; checked IDs in `_checkedProjectIds` persist across filter changes and take precedence over row selection in `GetTargetProjects()`. [Baseline]

### 5.3 5-Column Sortable Table (`ListView`, `CheckBoxes = true`)
- **Columns** (click header toggles ascending `▲` / descending `▼` sort):
  1. `Status` (checkbox + status indicator: `Shared`, `Pending Sync`, `Partial Sync`, `Excluded`, `Excl. (On Disk)`, `Archived`)
  2. `Project Name`
  3. `Profiles` (`All (N/N)`, `N/M (K excl.)`, `1/N (Only: X)`, `N/M (K missing)`, `Archived (Global)`)
  4. `Workspace Folder` (auto-expands to fill remaining width; flags missing folders with `[Missing]`)
  5. `ID` (`8-char...`)
- **Double-Click**: Opens workspace folder in `explorer.exe` (when single valid folder). [Baseline]

### 5.4 Projects Context Menu
- `Share in Selected Profile` (enabled if any target active) [Baseline]
- `Exclude from Selected Profile` (enabled if any target active) [Baseline]
- *(Separator)*
- `Share Across ALL Profiles & Sync` (confirms, clears exclusions across all profiles, saves & syncs immediately) [Baseline]
- `Keep ONLY in '<profile>' (Exclude Others)` (confirms, excludes from all other profiles, saves & syncs immediately) [Baseline]
- *(Separator)*
- `Archive Globally` / `Restore from Archive` (context-aware label; confirms, moves between `archived_projects` and `MasterProjectsDir` + syncs) [Baseline]
- *(Separator)*
- `Check All Visible` / `Uncheck All` [Baseline]
- *(Separator)*
- `Open Workspace Folder` (enabled iff `targets.Count == 1` and directory exists on disk) [Baseline]

### 5.5 Footer Actions & Unsaved Prompt
- **Left Actions**: `Exclude from Profile` / `Share in Profile` (batch-aware counts), `Archive Globally` / `Restore from Archive` (batch-aware counts), `Open Folder` (1 valid directory). [Baseline]
- **Right Actions**:
  - `Save & Sync All`: Luminous primary CTA (`#F4F5F7` bg, `#0B0C10` ink). Saves all profile exclusions, runs `SyncAllProfiles()`, shows summary, closes with `DialogResult.OK`. [Baseline] + [R3 Enhancement]
  - `Close` (`Cancel`): Prompts `Yes/No/Cancel` (`Save and sync / Discard / Cancel`) on `FormClosing` if `_hasUnsavedChanges`. [Baseline]

---

## 6. Dialogs & Popups Summary

| Dialog / Popup | Parent | Controls & Behavior |
|---|---|---|
| **Create Profile Dialog** (`New Profile`) | `MainForm` (`+` icon button) [R3] | Modal prompt (`Create Profile`, `Profile name:`, `Add` [`btn_add`], `Cancel` [`btn_cancelar`]), validates non-empty, invalid filename chars, and duplicates. `Enter` = OK, `Escape` = Cancel. |
| **Inline Profile Rename** | `MainForm` (Pencil) [R3] | Inline `TextBox` + `Save` + `Cancel` replacing hero title; `Enter` = Save, `Escape` = Cancel. |
| **Edit Remote Control Name** (`Edit Hostname`) | `RemoteControlForm` (`Edit Name…` / double-click) | Modal `FixedDialog`: `Static host name`, `TextBox`, `Reset Default`, `Save`, `Cancel`. Prompts to restart if host is running. |
| **Export Token(s) Menu & `SaveFileDialog`** | `MainForm` (`Export Token(s)`) | Dropdown menu -> `SaveFileDialog` (`*.json`, default `AgVerse-Token-<name>.json` / `AgVerse-Tokens-All-YYYYMMDD.json` / `AgVerse-Token-Default-IDE.json`) -> privacy reminder `MessageBox`. |
| **Import Token(s) `OpenFileDialog` & Default Prompt** | `MainForm` (`Import Token(s)`) | `OpenFileDialog` (`*.json`) -> async import & auto-refresh -> outcome `MessageBox` -> optional `Yes/No` `Set Default Profile` prompt. |
| **Sync Result Dialog** | `MainForm` / `ProjectsManagerForm` | `MessageBox` summarizing touched profiles, files copied/removed, and synced project names. |
| **Confirmations & Unsaved Prompts** | `MainForm` / `ProjectsManagerForm` / `RemoteControlForm` | `Delete Profile`, `Archive/Restore Globally`, `Keep ONLY in Profile` / `Share Across ALL`, `Unsaved Changes` (`Yes/No/Cancel`), `Remote Control Active` on exit (`Yes/No/Cancel`), `Browser OAuth Fallback` (`Yes/No`). |
| **FolderBrowserDialog (`Change…`)** | `MainForm` (Sidebar footer) | Selects new `ProfilesDir`, calls `SetProfilesDir`, `SyncAllProfiles()`, `LoadProfiles()`. |

---

## 7. Complete Localization Inventory (`Localization.cs`)

Languages supported: **`en`** (English), **`pt`** (Português), **`es`** (Español), **`ru`** (Русский).

### 7.1 All 56 Baseline Keys (Preserved Unchanged)

| Key | `en` | `pt` | `es` | `ru` |
|---|---|---|---|---|
| `title` | AgVerse - Multi-Profile Manager for Antigravity | AgVerse - Gerenciador de Perfis Antigravity | AgVerse - Administrador de Perfiles Antigravity | AgVerse - Менеджер профилей Antigravity |
| `frame_create` | Create or Rename Profile | Criar ou Renomear Perfil | Crear o Renombrar Perfil | Создать или переименовать профиль |
| `lbl_nome` | Profile Name: | Nome do Perfil: | Nombre del Perfil: | Имя профиля: |
| `btn_save` | Save | Salvar | Guardar | Сохранить |
| `btn_add` | Add | Adicionar | Agregar | Добавить |
| `info_default_shared` | ℹ All projects are shared by default. Exclusions can be configured per profile. | ℹ Todos os projetos são compartilhados por padrão. Exclusões são gerenciadas por perfil. | ℹ Todos los proyectos se comparten por defecto. Exclusiones configurables por perfil. | ℹ Все проекты доступны по умолчанию. Исключения настраиваются для каждого профиля. |
| `frame_perfis` | Profiles | Perfis | Perfiles | Профили |
| `btn_abrir` | Launch Selected Profile | Abrir Perfil Selecionado | Abrir Perfil Seleccionado | Открыть выбранный профиль |
| `btn_proj` | Manage Projects | Gerenciar Projetos | Administrar Proyectos | Управление проектами |
| `btn_atalho` | Create Desktop Shortcut | Criar Atalho na Area de Trabalho | Crear Acceso Directo en el Escritorio | Создать ярлык на рабочем столе |
| `btn_del` | Delete Profile | Excluir Perfil | Eliminar Perfil | Удалить профиль |
| `btn_refresh` | Refresh | Atualizar | Actualizar | Обновить |
| `btn_sync_refresh` | Sync Projects | Sinc. Projetos | Sinc. Proyectos | Синхр. проекты |
| `btn_sync_all` | Sync All | Sinc. Tudo | Sinc. Todo | Синхр. все |
| `btn_refresh_token` | Refresh Token | Atualizar Token | Actualizar Token | Обновить токен |
| `btn_export_token` | Export Token(s) | Exportar Token(s) | Exportar Token(s) | Экспорт токенов |
| `btn_import_token` | Import Token(s) | Importar Token(s) | Importar Token(s) | Импорт токенов |
| `btn_set_default` | ⭐ Set as Default (IDE Active) | ⭐ Definir como Padrão (IDE Ativo) | ⭐ Establecer Predeterminado (IDE Activo) | ⭐ Сделать по умолч. (IDE активен) |
| `badge_default` | ⭐ [Default] | ⭐ [Padrão] | ⭐ [Predeterminado] | ⭐ [По умолч.] |
| `msg_default_set` | Profile '{0}' is now set as the active default IDE profile! | O perfil '{0}' agora está definido como o perfil padrão ativo da IDE! | ¡El perfil '{0}' ahora está establecido como el perfil predeterminado activo del IDE! | Профиль '{0}' установлен как активный профиль IDE по умолчанию! |
| `chk_verbose` | Verbose Mode (Conversation Steps: Verbose) | Modo Detalhado (Passos da Conversa: Verbose) | Modo Detallado (Pasos de Conversación: Verbose) | Подробный режим (Шаги диалога: Verbose) |
| `lbl_idioma` | Language: | Idioma: | Idioma: | Язык: |
| `projetos_sufixo` | projects | projetos | proyectos | проектов |
| `aviso_selecao` | Please select a profile from the list! | Selecione um perfil na lista! | ¡Selecciona un perfil de la lista! | Выберите профиль из списка! |
| `aviso_nome` | Please enter a profile name! | Digite um nome para o perfil! | ¡Introduce un nombre para el perfil! | Введите имя для профиля! |
| `erro_existe` | A profile with this name already exists! | Já existe um perfil com esse nome! | ¡Ya existe un perfil con ese nombre! | Профиль с таким именем уже существует! |
| `sucesso_criado` | Profile '{0}' created successfully! | Perfil '{0}' criado com sucesso! | ¡Perfil '{0}' creado con éxito! | Профиль '{0}' успешно создан! |
| `sucesso_renomeado` | Profile '{0}' renamed to '{1}' successfully! | Perfil '{0}' renomeado para '{1}' com sucesso! | ¡Perfil '{0}' renombrado a '{1}' con éxito! | Профиль '{0}' успешно переименован в '{1}'! |
| `sucesso_atalho` | Shortcut created on Desktop:\nAntigravity - {0}.lnk | Atalho criado na Área de Trabalho:\nAntigravity - {0}.lnk | Acceso directo creado en el Escritorio:\nAntigravity - {0}.lnk | Ярлык создан на рабочем столе:\nAntigravity - {0}.lnk |
| `confirma_del` | Are you sure you want to delete profile '{0}' and all its isolated data? | Tem certeza que deseja apagar o perfil '{0}' e todos os dados dele? | ¿Estás seguro de que deseas eliminar el perfil '{0}' y todos sus datos? | Вы уверены, что хотите удалить профиль '{0}' и все его данные? |
| `top_titulo` | Project Exclusions - {0} | Exclusões de Projetos - {0} | Exclusiones de Proyectos - {0} | Исключения проектов - {0} |
| `top_aviso` | Check projects to EXCLUDE (hide) from profile: {0} | Marque os projetos para EXCLUIR (ocultar) de: {0} | Marque los proyectos para EXCLUIR (ocultar) de: {0} | Отметьте проекты, которые нужно ИСКЛЮЧИТЬ (скрыть) для: {0} |
| `top_aviso_sub` | (All other projects are shared across profiles automatically) | (Todos os outros projetos são compartilhados automaticamente) | (Todos los demás proyectos se comparten automáticamente) | (Все остальные проекты доступны автоматически) |
| `filtrar` | Filter: | Filtrar: | Filtrar: | Фильтр: |
| `marcar_todos` | Exclude All | Excluir Todos | Excluir Todos | Исключить все |
| `desmarcar_todos` | Share All (Clear) | Compartilhar Todos | Compartir Todos | Сделать доступными все |
| `btn_salvar` | Save Changes | Salvar Alterações | Guardar Cambios | Сохранить изменения |
| `btn_cancelar` | Cancel | Cancelar | Cancelar | Отмена |
| `sucesso_proj` | Project exclusions for profile '{0}' updated successfully! | Exclusões do perfil '{0}' atualizadas com sucesso! | ¡Exclusiones del perfil '{0}' actualizadas con éxito! | Исключения проектов профиля '{0}' успешно обновлены! |
| `btn_archive` | Archive Globally | Arquivar Globalmente | Archivar Globalmente | Архивировать глобально |
| `btn_unarchive` | Restore Project | Restaurar Projeto | Restaurar Proyecto | Восстановить проект |
| `btn_global_archive` | Project Archive (Global) | Arquivo de Projetos (Global) | Archivo de Proyectos (Global) | Архив проектов (глобально) |
| `tab_exclusions` | Profile Exclusions | Exclusões do Perfil | Exclusiones del Perfil | Исключения профиля |
| `tab_archived` | Archived Projects ({0}) | Projetos Arquivados ({0}) | Proyectos Archivados ({0}) | Архив проектов ({0}) |
| `archived_sub` | Archived projects are hidden from all profiles. Restore to share again. | Projetos arquivados estão ocultos de todos os perfis. Restaure para compartilhar novamente. | Los proyectos archivados están ocultos de todos los perfiles. Restáurelos para compartir de nuevo. | Архированные проекты скрыты во всех профилях. Восстановите для повторного открытия. |
| `confirma_archive` | Are you sure you want to archive '{0}' globally?\nIt will be removed from Antigravity across ALL profiles. | Tem certeza que deseja arquivar '{0}' globalmente?\nEle será removido do Antigravity em TODOS os perfis. | ¿Está seguro de archivar '{0}' globalmente?\nSe eliminará de Antigravity en TODOS los perfiles. | Вы уверены, что хотите архивировать '{0}' глобально?\nОн будет удален из Antigravity во ВСЕХ профилях. |
| `confirma_unarchive` | Restore '{0}' to active status?\nIt will be available across all profiles again. | Restaurar '{0}' para o status ativo?\nEle voltará a ser compartilhado em todos os perfis. | ¿Restaurar '{0}' al estado activo?\nEstará disponible de nuevo en todos los perfiles. | Восстановить проект '{0}'?\nОн снова станет доступен во всех профилях. |
| `sucesso_archived` | Project '{0}' has been archived from all profiles. | Projeto '{0}' arquivado com sucesso de todos os perfis. | Proyecto '{0}' archivado de todos los perfiles. | Проект '{0}' успешно архивирован. |
| `sucesso_unarchived` | Project '{0}' has been restored to all profiles. | Projeto '{0}' restaurado para todos os perfis. | Proyecto '{0}' restaurado a todos los perfiles. | Проект '{0}' успешно восстановлен. |
| `info_sem_archived` | No archived projects found. | Nenhum projeto arquivado encontrado. | No se encontraron proyectos archivados. | Архивированные проекты отсутствуют. |
| `info_sem_proj` | No projects found on the system! | Nenhum projeto encontrado no sistema! | ¡No se encontraron proyectos en el sistema! | Проекты в системе не найдены! |
| `t_aviso` | Warning | Aviso | Aviso | Предупреждение |
| `t_erro` | Error | Erro | Error | Ошибка |
| `t_sucesso` | Success | Sucesso | Éxito | Успех |
| `t_confirma` | Confirm | Confirmar | Confirmar | Подтверждение |
| `t_info` | Information | Info | Info | Информация |

### 7.2 R3 Localization Keys Added for Redesigned Surfaces (`en`, `pt`, `es`, `ru`)

- **Header & Sidebar**: `app_subtitle`, `btn_new_profile`, `dlg_new_profile_title`, `dlg_new_profile_prompt`, `btn_refresh_rc`, `tip_refresh_rc`, `ph_filter_profiles`, `sort_priority`, `sort_alpha`, `lbl_priority_hint`, `tip_reorder_filtered`, `lnk_change_dir`.
- **Inspector Zone 1**: `btn_launch_short`, `btn_shortcut_short`, `btn_default_active`, `lbl_no_profile_selected`, `lbl_select_profile_hint`, `lbl_no_account`, `lbl_rc_disabled`, `btn_rc_start`, `btn_rc_stop`, `btn_rc_live_app`, `btn_rc_manager`, `btn_rc_manager_count`, `tip_copy_host`.
- **Inspector Zone 2 & 3**: `sec_rc_tokens`, `lbl_global_scope`, `lbl_keep_awake`, `lbl_keep_awake_sub`, `lbl_token_vault`, `lbl_token_vault_sub`, `sec_ide_defaults`, `lbl_ide_defaults_scope`, `lbl_verbose_title`, `lbl_verbose_sub`, `lbl_quota_ind_title`, `lbl_quota_ind_sub`, `lbl_conv_width`, `width_narrow`, `width_default`, `width_wide`, `width_fill`, `lbl_default_perms`, `perm_turbo`, `perm_auto`, `perm_review`, `lbl_turbo_warn`, `lbl_perm_reset_note`.
- **Context Menu & Tray**: `ctx_launch_app`, `ctx_rc_start`, `ctx_rc_stop`, `ctx_rc_live_app`, `ctx_rc_mgr`, `tray_open`, `tray_start_all`, `tray_stop_all`, `tray_exit_keep`, `tray_exit_stop`.
- **Remote Control & Manage Projects**: `rc_title`, `rc_btn_start`, `rc_btn_stop`, `rc_btn_start_all`, `rc_btn_stop_all`, `rc_btn_edit_name`, `rc_btn_open_web`, `rc_btn_copy_host`, `btn_close`, `pm_title`, `pm_title_profile`, `pm_lbl_profile`, `pm_ph_search`, `pm_btn_exclude`, `pm_btn_share`, `pm_btn_open_folder`, `pm_btn_save_sync`.
