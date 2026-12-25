using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AgVerse
{
    public enum RcRuntimeState
    {
        Stopped,
        Starting,
        Connected,
        Reconnecting,
        RunningAttached,
        RunningDesktopApp,
        AuthError,
        Error
    }

    public sealed class RcStatusSnapshot
    {
        public string ProfileName { get; init; } = "";
        public bool EnabledInConfig { get; init; }
        public string Hostname { get; init; } = "";
        public RcRuntimeState State { get; init; }
        public int Pid { get; init; }
        public double PrivateRamMb { get; init; }
        public double WorkingSetMb { get; init; }
        public string AuthEmail { get; init; } = "";
        public string LastMessage { get; init; } = "";
        public bool IsRunning => State is RcRuntimeState.Starting or RcRuntimeState.Connected or RcRuntimeState.Reconnecting or RcRuntimeState.RunningAttached;
        public bool IsLiveAnywhere => IsRunning || State == RcRuntimeState.RunningDesktopApp;
    }

    /// <summary>
    /// Supervises concurrent headless language_server.exe instances (Option 2).
    /// Reuses each profile's existing jetski-standalone-oauth-token, shared conversations,
    /// and static remoteControlHostname (~140 MB private RAM per profile, zero Electron overhead).
    /// </summary>
    public static class RemoteControlService
    {
        private sealed class PersistedHost
        {
            public int Pid { get; set; }
            public long StartTimeTicks { get; set; }
            public string Hostname { get; set; } = "";
            public DateTime StartedAtUtc { get; set; }
        }

        private sealed class ManagedHost
        {
            public string ProfileName { get; init; } = "";
            public string Hostname { get; set; } = "";
            public Process? Process { get; set; }
            public int Pid { get; set; }
            public long StartTimeTicks { get; set; }
            public RcRuntimeState State { get; set; } = RcRuntimeState.Starting;
            public string AuthEmail { get; set; } = "";
            public string LastMessage { get; set; } = "Starting…";
            public bool StopRequested { get; set; }
            public Queue<string> LogLines { get; } = new();
        }

        private static readonly object Sync = new();
        private static readonly Dictionary<string, ManagedHost> Hosts = new(StringComparer.OrdinalIgnoreCase);
        private static HashSet<string> _cachedDesktopProfiles = new(StringComparer.OrdinalIgnoreCase);
        private static DateTime _lastDesktopScanUtc = DateTime.MinValue;
        private static bool _initialized = false;

        private static string? _testStateDir;

        public static event Action? StatusChanged;

        private static string StateDir => _testStateDir ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AgVerse");

        internal static void ConfigureStateDirForTesting(string? stateDir)
        {
            lock (Sync)
            {
                _testStateDir = stateDir;
                _initialized = false;
                Hosts.Clear();
                _cachedDesktopProfiles.Clear();
                _lastDesktopScanUtc = DateTime.MinValue;
            }
        }

        private static string StateFile => Path.Combine(StateDir, "rc_state.json");
        private static string LogsDir => Path.Combine(StateDir, "rc_logs");

        public static string LanguageServerExePath
        {
            get
            {
                string agDir = Path.GetDirectoryName(AntigravityCore.AntigravityExePath) ?? "";
                return Path.Combine(agDir, "resources", "bin", "language_server.exe");
            }
        }

        public static string GetIdeVersion()
        {
            try
            {
                if (File.Exists(AntigravityCore.AntigravityExePath))
                {
                    var vi = FileVersionInfo.GetVersionInfo(AntigravityCore.AntigravityExePath);
                    if (!string.IsNullOrWhiteSpace(vi.ProductVersion))
                    {
                        var m = Regex.Match(vi.ProductVersion, @"\d+\.\d+\.\d+");
                        if (m.Success) return m.Value;
                    }
                }
            }
            catch { }
            return "2.43.0";
        }

        public static void Initialize()
        {
            lock (Sync)
            {
                if (_initialized) return;
                _initialized = true;
                ReattachPersistedLocked();
            }
        }

        public static int ActiveCount
        {
            get
            {
                Initialize();
                lock (Sync)
                {
                    PruneExitedLocked();
                    return Hosts.Values.Count(h => h.State is RcRuntimeState.Starting or RcRuntimeState.Connected or RcRuntimeState.Reconnecting or RcRuntimeState.RunningAttached);
                }
            }
        }

        public static int TotalLiveCount(IEnumerable<string> profileNames)
        {
            Initialize();
            lock (Sync)
            {
                PruneExitedLocked();
                int count = 0;
                foreach (string name in profileNames)
                {
                    if ((Hosts.TryGetValue(name, out var h) && h.State is RcRuntimeState.Starting or RcRuntimeState.Connected or RcRuntimeState.Reconnecting or RcRuntimeState.RunningAttached) ||
                        _cachedDesktopProfiles.Contains(name))
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public static bool IsDesktopAppRunning(string profileName, bool forceRefresh = false)
        {
            RefreshDesktopAppCache(forceRefresh);
            lock (Sync)
            {
                return _cachedDesktopProfiles.Contains(profileName);
            }
        }

        public static void RefreshDesktopAppCache(bool force = false)
        {
            if (!force && (DateTime.UtcNow - _lastDesktopScanUtc).TotalSeconds < 4)
                return;

            _lastDesktopScanUtc = DateTime.UtcNow;
            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                // Zero-NuGet WMI query via PowerShell to match --user-data-dir="<profiles>\<name>\data"
                string profilesRoot = AntigravityCore.ProfilesDir.TrimEnd('\\');
                string escapedRoot = profilesRoot.Replace("'", "''");
                string cmd = $"Get-CimInstance Win32_Process -Filter \"Name='Antigravity.exe'\" -ErrorAction SilentlyContinue | " +
                             $"ForEach-Object {{ $_.CommandLine }} | Where-Object {{ $_ -and $_.IndexOf('{escapedRoot}\\', [StringComparison]::OrdinalIgnoreCase) -ge 0 }}";

                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -NonInteractive -Command \"{cmd.Replace("\"", "\\\"")}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using var p = Process.Start(psi);
                if (p != null)
                {
                    string output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(3000);
                    string escapedRegexRoot = Regex.Escape(profilesRoot);
                    foreach (Match m in Regex.Matches(output, escapedRegexRoot + @"\\([^\\""\s]+)\\data", RegexOptions.IgnoreCase))
                    {
                        string name = m.Groups[1].Value.Trim();
                        if (!string.IsNullOrEmpty(name)) found.Add(name);
                    }
                }
            }
            catch { }

            lock (Sync)
            {
                _cachedDesktopProfiles = found;
            }
        }

        public static RcStatusSnapshot GetSnapshot(string profileName, bool forceDesktopRefresh = false, bool allowProcessScan = true)
        {
            Initialize();
            if (allowProcessScan)
                RefreshDesktopAppCache(forceDesktopRefresh);

            string profilePath = Path.Combine(AntigravityCore.ProfilesDir, profileName);
            var cfg = AntigravityCore.GetRemoteControlSettings(profilePath);

            lock (Sync)
            {
                PruneExitedLocked();

                if (Hosts.TryGetValue(profileName, out var h))
                {
                    double privMb = 0;
                    double wsMb = 0;
                    if (h.Pid > 0)
                    {
                        try
                        {
                            using var proc = Process.GetProcessById(h.Pid);
                            if (IsSameProcess(proc, h.StartTimeTicks))
                            {
                                privMb = proc.PrivateMemorySize64 / (1024.0 * 1024.0);
                                wsMb = proc.WorkingSet64 / (1024.0 * 1024.0);
                            }
                        }
                        catch { }
                    }

                    return new RcStatusSnapshot
                    {
                        ProfileName = profileName,
                        EnabledInConfig = cfg.Enabled,
                        Hostname = string.IsNullOrWhiteSpace(h.Hostname) ? cfg.Hostname : h.Hostname,
                        State = h.State,
                        Pid = h.Pid,
                        PrivateRamMb = Math.Round(privMb, 1),
                        WorkingSetMb = Math.Round(wsMb, 1),
                        AuthEmail = h.AuthEmail,
                        LastMessage = h.LastMessage
                    };
                }

                if (_cachedDesktopProfiles.Contains(profileName))
                {
                    return new RcStatusSnapshot
                    {
                        ProfileName = profileName,
                        EnabledInConfig = cfg.Enabled,
                        Hostname = cfg.Hostname,
                        State = RcRuntimeState.RunningDesktopApp,
                        LastMessage = cfg.Enabled
                            ? "Desktop App window is open (Remote Control enabled)"
                            : "Desktop App window is open (Remote Control off in config)"
                    };
                }

                return new RcStatusSnapshot
                {
                    ProfileName = profileName,
                    EnabledInConfig = cfg.Enabled,
                    Hostname = cfg.Hostname,
                    State = RcRuntimeState.Stopped,
                    LastMessage = cfg.Enabled ? "Stopped" : "Disabled"
                };
            }
        }

        public static (bool Ok, string Message) StartProfile(string profileName)
        {
            Initialize();
            string profilePath = Path.Combine(AntigravityCore.ProfilesDir, profileName);
            if (!Directory.Exists(profilePath))
                return (false, $"Profile folder not found: {profileName}");

            string lsPath = LanguageServerExePath;
            if (!File.Exists(lsPath))
                return (false, $"language_server.exe not found at:\n{lsPath}");

            string homeDir = Path.Combine(profilePath, "home");
            string gemDir = Path.Combine(homeDir, ".gemini");
            string tokPath = Path.Combine(gemDir, "jetski-standalone-oauth-token");

            // Try pulling token from vault first if missing
            VaultBridge.SyncProfileTokenFromVault(profilePath, profileName);
            if (!File.Exists(tokPath))
                return (false, $"Profile '{profileName}' has no linked Google account. Sign in via Refresh Token first.");

            RefreshDesktopAppCache(force: true);
            lock (Sync)
            {
                PruneExitedLocked();
                if (Hosts.TryGetValue(profileName, out var existing) &&
                    existing.State is RcRuntimeState.Starting or RcRuntimeState.Connected or RcRuntimeState.Reconnecting or RcRuntimeState.RunningAttached)
                {
                    return (true, $"'{profileName}' is already running (PID {existing.Pid}).");
                }
                if (_cachedDesktopProfiles.Contains(profileName))
                {
                    return (false, $"'{profileName}' is already open in the Desktop App. Close that window first or use the App directly.");
                }
            }

            // Ensure projects, junction, global Turbo/permission preset, and RC enabled + hostname
            AntigravityCore.SyncProfileProjects(profilePath);
            AntigravityCore.EnsureAntigravityJunction(profilePath);
            AntigravityCore.EnsurePermissionSettings(profilePath);

            var rcCfg = AntigravityCore.GetRemoteControlSettings(profilePath);
            string hostname = string.IsNullOrWhiteSpace(rcCfg.Hostname)
                ? AntigravityCore.BuildRcHostname(AntigravityCore.GetRcPrefixConfig(), profileName)
                : rcCfg.Hostname;
            AntigravityCore.SetRemoteControlSettings(profilePath, true, hostname);

            string ideVersion = GetIdeVersion();
            string args =
                $"--standalone --headless " +
                $"--override_ide_name antigravity " +
                $"--subclient_type hub " +
                $"--override_ide_version {ideVersion} " +
                $"--override_user_agent_name antigravity " +
                $"--https_server_port 0 --http_server_port 0 " +
                $"--app_data_dir antigravity " +
                $"--gemini_dir \"{gemDir}\" " +
                $"--config_dir config " +
                $"--api_server_url https://generativelanguage.googleapis.com " +
                $"--cloud_code_endpoint https://daily-cloudcode-pa.googleapis.com";

            var psi = new ProcessStartInfo
            {
                FileName = lsPath,
                Arguments = args,
                WorkingDirectory = Path.GetDirectoryName(lsPath) ?? "",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            psi.Environment["USERPROFILE"] = homeDir;
            psi.Environment["HOME"] = homeDir;
            psi.Environment["SSH_CONNECTION"] = "127.0.0.1 1234 127.0.0.1 22";
            psi.Environment["SSH_CLIENT"] = "127.0.0.1 1234 22";

            Process? proc;
            try
            {
                proc = Process.Start(psi);
            }
            catch (Exception ex)
            {
                return (false, $"Failed to start language_server.exe: {ex.Message}");
            }

            if (proc == null)
                return (false, "Failed to launch language_server.exe (null process).");

            long startTicks = 0;
            try { startTicks = proc.StartTime.ToUniversalTime().Ticks; } catch { }

            var host = new ManagedHost
            {
                ProfileName = profileName,
                Hostname = hostname,
                Process = proc,
                Pid = proc.Id,
                StartTimeTicks = startTicks,
                State = RcRuntimeState.Starting,
                LastMessage = "Starting headless host…"
            };

            lock (Sync)
            {
                Hosts[profileName] = host;
                SavePersistedLocked();
            }

            PrepareLogFile(profileName);

            proc.EnableRaisingEvents = true;
            proc.OutputDataReceived += (_, e) => HandleOutputLine(host, e.Data, false);
            proc.ErrorDataReceived += (_, e) => HandleOutputLine(host, e.Data, true);
            proc.Exited += (_, _) => HandleProcessExited(host);

            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();

            RaiseStatusChanged();
            return (true, $"Started '{profileName}' ({hostname}, PID {proc.Id}).");
        }

        public static bool StopProfile(string profileName)
        {
            Initialize();
            ManagedHost? host = null;
            lock (Sync)
            {
                if (!Hosts.TryGetValue(profileName, out host))
                    return false;
                host.StopRequested = true;
            }

            KillManagedHost(host);

            lock (Sync)
            {
                Hosts.Remove(profileName);
                SavePersistedLocked();
            }

            RaiseStatusChanged();
            return true;
        }

        public static (int Started, int Skipped, List<string> Errors) StartAllEnabled()
        {
            Initialize();
            int started = 0;
            int skipped = 0;
            var errors = new List<string>();

            var profiles = AntigravityCore.GetProfiles(syncVault: false);
            foreach (var p in profiles)
            {
                var cfg = AntigravityCore.GetRemoteControlSettings(p.Path);
                if (!cfg.Enabled) continue;

                var snap = GetSnapshot(p.Name);
                if (snap.IsLiveAnywhere)
                {
                    skipped++;
                    continue;
                }

                var (ok, msg) = StartProfile(p.Name);
                if (ok) started++;
                else errors.Add($"{p.Name}: {msg}");
            }

            return (started, skipped, errors);
        }

        public static int StopAll()
        {
            Initialize();
            List<ManagedHost> toStop;
            lock (Sync)
            {
                toStop = Hosts.Values.ToList();
                foreach (var h in toStop) h.StopRequested = true;
            }

            int stopped = 0;
            foreach (var h in toStop)
            {
                if (h.Pid > 0)
                {
                    KillManagedHost(h);
                    stopped++;
                }
            }

            lock (Sync)
            {
                Hosts.Clear();
                SavePersistedLocked();
            }

            RaiseStatusChanged();
            return stopped;
        }

        public static (bool Ok, string Message) RestartProfile(string profileName)
        {
            StopProfile(profileName);
            return StartProfile(profileName);
        }

        public static string GetLogTail(string profileName, int maxLines = 15)
        {
            lock (Sync)
            {
                if (Hosts.TryGetValue(profileName, out var h) && h.LogLines.Count > 0)
                {
                    return string.Join(Environment.NewLine, h.LogLines.TakeLast(maxLines));
                }
            }

            try
            {
                string logFile = GetLogFilePath(profileName);
                if (File.Exists(logFile))
                {
                    var lines = File.ReadAllLines(logFile);
                    return string.Join(Environment.NewLine, lines.TakeLast(maxLines));
                }
            }
            catch { }

            return "";
        }

        private static void HandleOutputLine(ManagedHost host, string? line, bool isErr)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            bool notify = false;

            lock (Sync)
            {
                string trimmed = line.Trim();
                bool keepForLog = trimmed.Contains("Authenticated", StringComparison.OrdinalIgnoreCase)
                    || trimmed.Contains("RemoteControl", StringComparison.OrdinalIgnoreCase)
                    || trimmed.Contains("remote_control", StringComparison.OrdinalIgnoreCase)
                    || trimmed.Contains("Connection status", StringComparison.OrdinalIgnoreCase)
                    || trimmed.Contains("initialized server", StringComparison.OrdinalIgnoreCase)
                    || trimmed.Contains("DesktopRC", StringComparison.OrdinalIgnoreCase)
                    || trimmed.Contains("auth", StringComparison.OrdinalIgnoreCase)
                    || trimmed.Contains("not signed in", StringComparison.OrdinalIgnoreCase)
                    || (isErr && trimmed.Contains(" E12", StringComparison.Ordinal))
                    || trimmed.Contains(" W12", StringComparison.Ordinal);

                if (keepForLog)
                {
                    string shortLine = trimmed.Length > 220 ? trimmed.Substring(0, 220) + "…" : trimmed;
                    host.LogLines.Enqueue(shortLine);
                    while (host.LogLines.Count > 50) host.LogLines.Dequeue();
                    AppendLogLine(host.ProfileName, shortLine);
                }

                var mAuth = Regex.Match(trimmed, @"authenticated as ""?([^\s""]+)""?", RegexOptions.IgnoreCase);
                if (mAuth.Success)
                {
                    host.AuthEmail = mAuth.Groups[1].Value;
                    if (host.State == RcRuntimeState.Starting)
                    {
                        host.LastMessage = $"Authenticated as {host.AuthEmail}, connecting…";
                        notify = true;
                    }
                }

                if (trimmed.Contains("Connection status: Connected", StringComparison.OrdinalIgnoreCase))
                {
                    host.State = RcRuntimeState.Connected;
                    host.LastMessage = string.IsNullOrEmpty(host.AuthEmail)
                        ? $"Connected as {host.Hostname}"
                        : $"Connected ({host.AuthEmail})";
                    notify = true;
                }
                else if (trimmed.Contains("Connection status: Disconnected", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.Contains("WebChannel OnClose callback triggered", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.Contains("Connection ended with error", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.Contains("Reconnecting", StringComparison.OrdinalIgnoreCase))
                {
                    if (!host.StopRequested && host.State != RcRuntimeState.AuthError)
                    {
                        host.State = RcRuntimeState.Reconnecting;
                        host.LastMessage = "Connection dropped — reconnecting…";
                        notify = true;
                    }
                }
                else if (trimmed.Contains("not signed in", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.Contains("invalid_grant", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.Contains("unauthorized_client", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.Contains("valid=false", StringComparison.OrdinalIgnoreCase))
                {
                    host.State = RcRuntimeState.AuthError;
                    host.LastMessage = "Auth expired — click Refresh Token on main window";
                    notify = true;
                }
                else if (trimmed.Contains("RemoteControlEnabled value: false", StringComparison.OrdinalIgnoreCase))
                {
                    host.LastMessage = "Remote Control disabled in config.json";
                    notify = true;
                }
            }

            if (notify) RaiseStatusChanged();
        }

        private static void HandleProcessExited(ManagedHost host)
        {
            int code = 0;
            try { code = host.Process?.ExitCode ?? 0; } catch { }

            lock (Sync)
            {
                if (host.StopRequested)
                {
                    Hosts.Remove(host.ProfileName);
                }
                else
                {
                    if (host.State != RcRuntimeState.AuthError)
                    {
                        host.State = RcRuntimeState.Error;
                        host.LastMessage = $"Exited unexpectedly (code {code})";
                    }
                    host.Pid = 0;
                    host.StartTimeTicks = 0;
                }
                SavePersistedLocked();
            }

            RaiseStatusChanged();
        }

        private static void KillManagedHost(ManagedHost host)
        {
            try
            {
                if (host.Process != null && !host.Process.HasExited)
                {
                    host.Process.Kill(entireProcessTree: true);
                    host.Process.WaitForExit(3000);
                    return;
                }
            }
            catch { }

            if (host.Pid > 0)
            {
                try
                {
                    using var p = Process.GetProcessById(host.Pid);
                    if (IsSameProcess(p, host.StartTimeTicks))
                    {
                        p.Kill(entireProcessTree: true);
                        p.WaitForExit(3000);
                    }
                }
                catch { }
            }
        }

        private static bool IsSameProcess(Process p, long expectedStartTicks)
        {
            try
            {
                if (!p.ProcessName.Equals("language_server", StringComparison.OrdinalIgnoreCase))
                    return false;
                if (expectedStartTicks == 0)
                    return true;
                return Math.Abs(p.StartTime.ToUniversalTime().Ticks - expectedStartTicks) < TimeSpan.FromSeconds(2).Ticks;
            }
            catch
            {
                return false;
            }
        }

        private static void PruneExitedLocked()
        {
            var deadKeys = new List<string>();
            bool changed = false;

            foreach (var kvp in Hosts)
            {
                var h = kvp.Value;
                if (h.State is RcRuntimeState.Error or RcRuntimeState.AuthError)
                {
                    if (h.Pid == 0) continue;
                }

                if (h.Pid <= 0)
                {
                    deadKeys.Add(kvp.Key);
                    continue;
                }

                bool alive = false;
                try
                {
                    using var p = Process.GetProcessById(h.Pid);
                    alive = !p.HasExited && IsSameProcess(p, h.StartTimeTicks);
                }
                catch { alive = false; }

                if (!alive)
                {
                    deadKeys.Add(kvp.Key);
                    changed = true;
                }
            }

            foreach (var k in deadKeys)
            {
                Hosts.Remove(k);
                changed = true;
            }

            if (changed) SavePersistedLocked();
        }

        private static void ReattachPersistedLocked()
        {
            try
            {
                if (!File.Exists(StateFile)) return;
                var map = JsonSerializer.Deserialize<Dictionary<string, PersistedHost>>(File.ReadAllText(StateFile));
                if (map == null) return;

                foreach (var kvp in map)
                {
                    try
                    {
                        using var p = Process.GetProcessById(kvp.Value.Pid);
                        if (!p.HasExited && IsSameProcess(p, kvp.Value.StartTimeTicks))
                        {
                            Hosts[kvp.Key] = new ManagedHost
                            {
                                ProfileName = kvp.Key,
                                Hostname = kvp.Value.Hostname,
                                Pid = kvp.Value.Pid,
                                StartTimeTicks = kvp.Value.StartTimeTicks,
                                State = RcRuntimeState.RunningAttached,
                                LastMessage = $"Running (re-attached PID {kvp.Value.Pid})"
                            };
                        }
                    }
                    catch { }
                }

                SavePersistedLocked();
            }
            catch { }
        }

        private static void SavePersistedLocked()
        {
            try
            {
                Directory.CreateDirectory(StateDir);
                var map = new Dictionary<string, PersistedHost>(StringComparer.OrdinalIgnoreCase);
                foreach (var kvp in Hosts)
                {
                    if (kvp.Value.Pid > 0 &&
                        kvp.Value.State is RcRuntimeState.Starting or RcRuntimeState.Connected or RcRuntimeState.Reconnecting or RcRuntimeState.RunningAttached)
                    {
                        map[kvp.Key] = new PersistedHost
                        {
                            Pid = kvp.Value.Pid,
                            StartTimeTicks = kvp.Value.StartTimeTicks,
                            Hostname = kvp.Value.Hostname,
                            StartedAtUtc = DateTime.UtcNow
                        };
                    }
                }
                File.WriteAllText(StateFile, JsonSerializer.Serialize(map, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        private static string GetLogFilePath(string profileName)
        {
            return Path.Combine(LogsDir, AntigravityCore.SanitizeHostnameSlug(profileName) + ".log");
        }

        private static void PrepareLogFile(string profileName)
        {
            try
            {
                Directory.CreateDirectory(LogsDir);
                File.WriteAllText(GetLogFilePath(profileName), $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Starting {profileName}{Environment.NewLine}");
            }
            catch { }
        }

        private static void AppendLogLine(string profileName, string line)
        {
            try
            {
                Directory.CreateDirectory(LogsDir);
                File.AppendAllText(GetLogFilePath(profileName), $"[{DateTime.Now:HH:mm:ss}] {line}{Environment.NewLine}");
            }
            catch { }
        }

        private static void RaiseStatusChanged()
        {
            try { StatusChanged?.Invoke(); } catch { }
        }
    }
}
