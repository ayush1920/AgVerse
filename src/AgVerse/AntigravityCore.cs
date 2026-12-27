using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace AgVerse
{
    public record ProjectInfo(string Id, string Name, string Filename, string SourcePath, string FolderPath = "", bool IsArchived = false);
    public record ProfileInfo(string Name, int ProjectCount, string Path);
    public record SyncResult(int FilesCopied, int FilesRemoved, int ProfilesTouched, List<string> SyncedProjectNames);

    public static class AntigravityCore
    {
        public static string RealUserHome { get; } = GetRealUserHome();
        public static string BaseDir { get; } = DetermineBaseDir();

        private static string? _testConfigDir;
        private static string? _testProfilesDir;
        private static string? _testMasterProjectsDir;
        private static string? _testArchivedProjectsDir;
        private static string? _testMasterAntigravityDir;

        internal static bool IsTestingMode =>
            _testConfigDir != null ||
            _testProfilesDir != null ||
            _testMasterProjectsDir != null ||
            _testArchivedProjectsDir != null ||
            _testMasterAntigravityDir != null;

        private static readonly string _prodMasterProjectsDir = Path.Combine(RealUserHome, ".gemini", "config", "projects");
        private static readonly string _prodMasterAntigravityDir = Path.Combine(RealUserHome, ".gemini", "antigravity");
        private static readonly string _prodConfigFile = Path.Combine(BaseDir, "config.json");
        private static readonly Lazy<string> _prodArchivedProjectsDir = new(DetermineArchivedProjectsDir);
        private static readonly Lazy<string> _prodProfilesDir = new(DetermineProfilesDir);
        private static string? _prodProfilesDirOverride;

        public static string MasterProjectsDir =>
            _testMasterProjectsDir ?? (_testConfigDir != null ? Path.Combine(_testConfigDir, "master_projects") : _prodMasterProjectsDir);
        public static string MasterAntigravityDir =>
            _testMasterAntigravityDir ?? (_testConfigDir != null ? Path.Combine(_testConfigDir, "master_antigravity") : _prodMasterAntigravityDir);
        public static string ConfigFile => _testConfigDir != null ? Path.Combine(_testConfigDir, "config.json") : _prodConfigFile;
        public static string ProfilesDir
        {
            get => _testProfilesDir ?? _prodProfilesDirOverride ?? _prodProfilesDir.Value;
            private set
            {
                if (_testProfilesDir != null)
                {
                    _testProfilesDir = value;
                }
                else
                {
                    _prodProfilesDirOverride = value;
                }
            }
        }
        public static string ArchivedProjectsDir =>
            _testArchivedProjectsDir ?? (_testConfigDir != null ? Path.Combine(_testConfigDir, "archived_projects") : _prodArchivedProjectsDir.Value);

        internal static void ConfigurePathsForTesting(
            string? configDir,
            string? profilesDir,
            string? masterProjectsDir = null,
            string? archivedProjectsDir = null,
            string? masterAntigravityDir = null)
        {
            _testConfigDir = configDir;
            _testProfilesDir = profilesDir;
            _testMasterProjectsDir = masterProjectsDir;
            _testArchivedProjectsDir = archivedProjectsDir;
            _testMasterAntigravityDir = masterAntigravityDir;
        }

        private static IEnumerable<string> GetConfigFiles()
        {
            if (_testConfigDir != null)
            {
                return new[] { Path.Combine(_testConfigDir, "config.json") };
            }

            var files = new List<string> { ConfigFile };
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrEmpty(localApp))
                {
                    files.Add(Path.Combine(localApp, "AntigravityQuota", "agverse_config.json"));
                    files.Add(Path.Combine(localApp, "AgVerse", "config.json"));
                }
            }
            catch { }
            return files.Distinct(StringComparer.OrdinalIgnoreCase);
        }

        private static string? GetMasterConfigPath()
        {
            if (_testMasterProjectsDir != null)
            {
                string? cfgDir = Path.GetDirectoryName(_testMasterProjectsDir);
                return string.IsNullOrEmpty(cfgDir) ? null : Path.Combine(cfgDir, "config.json");
            }
            if (IsTestingMode)
            {
                return null;
            }
            return Path.Combine(RealUserHome, ".gemini", "config", "config.json");
        }

        private static string? GetMasterAppStoragePath()
        {
            if (_testMasterProjectsDir != null)
            {
                string? cfgDir = Path.GetDirectoryName(_testMasterProjectsDir);
                return string.IsNullOrEmpty(cfgDir) ? null : Path.Combine(cfgDir, "app_storage.json");
            }
            if (IsTestingMode)
            {
                return null;
            }
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return string.IsNullOrEmpty(appData) ? null : Path.Combine(appData, "Antigravity", "app_storage.json");
        }

        private static string DetermineArchivedProjectsDir()
        {
            string target = Path.Combine(BaseDir, "archived_projects");
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrEmpty(localApp))
                {
                    string shared = Path.Combine(localApp, "AgVerse", "archived_projects");
                    string legacy = Path.Combine(BaseDir, "archived_projects");
                    // Migrate any legacy archived files from BaseDir so installed/portable builds share one archive.
                    if (!string.Equals(legacy, shared, StringComparison.OrdinalIgnoreCase) && Directory.Exists(legacy))
                    {
                        Directory.CreateDirectory(shared);
                        foreach (string f in Directory.GetFiles(legacy, "*.json"))
                        {
                            string dest = Path.Combine(shared, Path.GetFileName(f));
                            if (!File.Exists(dest))
                            {
                                try { File.Copy(f, dest, false); } catch { }
                            }
                        }
                    }
                    target = shared;
                }
            }
            catch { }
            return target;
        }

        public static string GetRealUserHome()
        {
            string username = Environment.UserName;
            if (!string.IsNullOrEmpty(username))
            {
                string sysDrive = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
                string p = Path.Combine(sysDrive, "Users", username);
                if (Directory.Exists(p)) return p;
            }
            return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }

        private static string DetermineBaseDir()
        {
            string appDir = AppDomain.CurrentDomain.BaseDirectory;
            if (Directory.Exists(Path.Combine(appDir, "profiles")))
                return appDir;
            string? parent = Directory.GetParent(appDir)?.FullName;
            if (parent != null && Directory.Exists(Path.Combine(parent, "profiles")))
                return parent;
            return appDir;
        }

        private static string DetermineProfilesDir()
        {
            // 1. Check if configured in config.json
            try
            {
                if (File.Exists(ConfigFile))
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(ConfigFile));
                    if (doc.RootElement.TryGetProperty("profiles_dir", out var p) && p.GetString() is { Length: > 0 } customPath)
                    {
                        if (Directory.Exists(customPath)) return customPath;
                    }
                }
            }
            catch { }

            // 2. Check pointer files in AntigravityQuota vault directory
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string[] ptrs = [
                    Path.Combine(localApp, "AntigravityQuota", "agverse_profiles.txt"),
                    Path.Combine(localApp, "AntigravityQuota", "multigravity_profiles.txt")
                ];
                foreach (var ptr in ptrs)
                {
                    if (File.Exists(ptr))
                    {
                        string saved = File.ReadAllText(ptr).Trim();
                        if (Directory.Exists(saved) && Directory.GetDirectories(saved).Length > 0)
                        {
                            SaveProfilesDirConfig(saved);
                            return saved;
                        }
                    }
                }
            }
            catch { }

            // 3. Check local profiles folder in BaseDir (only if it has existing profile folders)
            string localProfiles = Path.Combine(BaseDir, "profiles");
            if (Directory.Exists(localProfiles) && Directory.GetDirectories(localProfiles).Length > 0)
            {
                return localProfiles;
            }

            // 4. Check if running inside an active profile (e.g. USERPROFILE contains \profiles\<name>\home)
            string envProfile = Environment.GetEnvironmentVariable("USERPROFILE") ?? "";
            int idx = envProfile.IndexOf(@"\profiles\", StringComparison.OrdinalIgnoreCase);
            if (idx > 0)
            {
                string activeProfilesDir = envProfile.Substring(0, idx + @"\profiles".Length);
                if (Directory.Exists(activeProfilesDir) && Directory.GetDirectories(activeProfilesDir).Length > 0)
                {
                    SaveProfilesDirConfig(activeProfilesDir);
                    return activeProfilesDir;
                }
            }

            // 5. Auto-detect existing AgVerse profiles on the system
            string userProfile = RealUserHome ?? GetRealUserHome();
            string[] commonLocations = new[]
            {
                Path.Combine(userProfile, "Downloads", "Programs", "profiles"),
                Path.Combine(userProfile, "Downloads", "AgVerse", "profiles"),
                Path.Combine(userProfile, "Desktop", "AgVerse", "profiles"),
                Path.Combine(userProfile, "AgVerse", "profiles"),
                Path.Combine(userProfile, "Downloads", "MultiGravity", "profiles"),
                Path.Combine(userProfile, "MultiGravity", "profiles")
            };

            foreach (string loc in commonLocations)
            {
                if (Directory.Exists(loc) && Directory.GetDirectories(loc).Length > 0)
                {
                    SaveProfilesDirConfig(loc);
                    return loc;
                }
            }

            // 6. Default fallback
            // If installed in Program Files or AppData\Local\Programs, put default profiles in user's home
            if (BaseDir.Contains("Program Files", StringComparison.OrdinalIgnoreCase) ||
                BaseDir.Contains("Programs", StringComparison.OrdinalIgnoreCase))
            {
                string homeProfiles = Path.Combine(userProfile, "AgVerse", "profiles");
                Directory.CreateDirectory(homeProfiles);
                SaveProfilesDirConfig(homeProfiles);
                return homeProfiles;
            }

            Directory.CreateDirectory(localProfiles);
            return localProfiles;
        }

        public static void SetProfilesDir(string path)
        {
            if (Directory.Exists(path))
            {
                ProfilesDir = path;
                SaveProfilesDirConfig(path);
            }
        }

        public static void SaveConfigProperty(string key, JsonNode? value)
        {
            foreach (string file in GetConfigFiles())
            {
                try
                {
                    string dir = Path.GetDirectoryName(file) ?? "";
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }

                    JsonObject root;
                    if (File.Exists(file))
                    {
                        try
                        {
                            string raw = File.ReadAllText(file);
                            root = JsonNode.Parse(raw)?.AsObject() ?? new JsonObject();
                        }
                        catch { root = new JsonObject(); }
                    }
                    else
                    {
                        root = new JsonObject();
                    }

                    root[key] = value?.DeepClone();
                    File.WriteAllText(file, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                }
                catch { }
            }
        }

        private static void SaveProfilesDirConfig(string path)
        {
            SaveConfigProperty("profiles_dir", JsonValue.Create(path));
        }

        public static bool GetVerboseModeConfig()
        {
            foreach (string file in GetConfigFiles())
            {
                try
                {
                    if (File.Exists(file))
                    {
                        using var doc = JsonDocument.Parse(File.ReadAllText(file));
                        if (doc.RootElement.TryGetProperty("verbose_mode", out var v))
                        {
                            return v.GetBoolean();
                        }
                    }
                }
                catch { }
            }

            // Fallback: check master .gemini/config/config.json
            try
            {
                string? masterCfg = GetMasterConfigPath();
                if (!string.IsNullOrEmpty(masterCfg) && File.Exists(masterCfg))
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(masterCfg));
                    if (doc.RootElement.TryGetProperty("userSettings", out var us) &&
                        us.TryGetProperty("verboseConversationSteps", out var v))
                    {
                        return v.GetBoolean();
                    }
                }
            }
            catch { }

            return false;
        }

        public static void SetVerboseModeConfig(bool verbose)
        {
            SaveConfigProperty("verbose_mode", JsonValue.Create(verbose));
        }

        public static void SetVerboseMode(string profilePath, bool verbose)
        {
            try
            {
                string configDir = Path.Combine(profilePath, "home", ".gemini", "config");
                Directory.CreateDirectory(configDir);
                string cfgFile = Path.Combine(configDir, "config.json");

                JsonObject root;
                if (File.Exists(cfgFile))
                {
                    string raw = File.ReadAllText(cfgFile);
                    root = JsonNode.Parse(raw)?.AsObject() ?? new JsonObject();
                }
                else
                {
                    root = new JsonObject();
                }

                if (!root.ContainsKey("userSettings") || root["userSettings"] is not JsonObject)
                {
                    root["userSettings"] = new JsonObject();
                }

                var userSettings = root["userSettings"]!.AsObject();
                userSettings["verboseConversationSteps"] = verbose;

                File.WriteAllText(cfgFile, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        public static void SetVerboseModeForAllProfiles(bool verbose)
        {
            if (Directory.Exists(ProfilesDir))
            {
                foreach (string prof in Directory.GetDirectories(ProfilesDir))
                {
                    SetVerboseMode(prof, verbose);
                }
            }

            // Also synchronize master .gemini if present
            try
            {
                string? masterCfg = GetMasterConfigPath();
                if (!string.IsNullOrEmpty(masterCfg) && File.Exists(masterCfg))
                {
                    string raw = File.ReadAllText(masterCfg);
                    var root = JsonNode.Parse(raw)?.AsObject() ?? new JsonObject();
                    if (!root.ContainsKey("userSettings") || root["userSettings"] is not JsonObject)
                    {
                        root["userSettings"] = new JsonObject();
                    }
                    root["userSettings"]!["verboseConversationSteps"] = verbose;
                    File.WriteAllText(masterCfg, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                }
            }
            catch { }
        }

        private static readonly Lazy<string> _antigravityExePath = new(FindAntigravityExe);
        public static string AntigravityExePath => _antigravityExePath.Value;

        private static string FindAntigravityExe()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string p1 = Path.Combine(localAppData, "Programs", "antigravity", "Antigravity.exe");
            if (File.Exists(p1)) return p1;

            string progFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string p2 = Path.Combine(progFiles, "Antigravity", "Antigravity.exe");
            if (File.Exists(p2)) return p2;

            return p1;
        }

        public static void Initialize()
        {
            Directory.CreateDirectory(ProfilesDir);
            Localization.Initialize(ConfigFile);
            VaultBridge.RegisterProfilesDir(ProfilesDir);
            VaultBridge.SyncAllAccountsAndProfiles();
            SyncAllProfiles();
        }

        private static bool IsSpecialProjectFilename(string filename)
        {
            return filename.Equals("outside-of-project.json", StringComparison.OrdinalIgnoreCase) ||
                   filename.Equals("default-cli-project.json", StringComparison.OrdinalIgnoreCase);
        }

        public static bool TryReadProjectFile(string file, out ProjectInfo? info)
        {
            info = null;
            string filename = Path.GetFileName(file);
            if (IsSpecialProjectFilename(filename)) return false;

            try
            {
                using var stream = File.OpenRead(file);
                using var doc = JsonDocument.Parse(stream);
                var root = doc.RootElement;

                // Filter out sidecars and swarm boards
                if (root.TryGetProperty("sidecar", out _)) return false;

                if (root.TryGetProperty("name", out var nameProp) &&
                    nameProp.GetString() == "swarm/swarm_board")
                {
                    return false;
                }

                // Filter out non-workspace entries without projectResources.resources
                if (!root.TryGetProperty("projectResources", out var resProp) ||
                    !resProp.TryGetProperty("resources", out var arrProp) ||
                    arrProp.ValueKind != JsonValueKind.Array ||
                    arrProp.GetArrayLength() == 0)
                {
                    return false;
                }

                string name = nameProp.GetString() ?? Path.GetFileNameWithoutExtension(filename);
                string id = root.TryGetProperty("id", out var idProp) ? (idProp.GetString() ?? filename) : filename;
                string folderPath = ExtractFolderPath(root);

                info = new ProjectInfo(id, name, filename, file, folderPath, false);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static Dictionary<string, ProjectInfo> GetAllProjects()
        {
            var projects = new Dictionary<string, ProjectInfo>(StringComparer.OrdinalIgnoreCase);
            var bestTimestamps = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
            var archived = GetArchivedProjects();
            var searchDirs = new List<string> { MasterProjectsDir };

            if (Directory.Exists(ProfilesDir))
            {
                foreach (string p in Directory.GetDirectories(ProfilesDir))
                {
                    string d = Path.Combine(p, "home", ".gemini", "config", "projects");
                    if (Directory.Exists(d)) searchDirs.Add(d);
                }
            }

            foreach (string dir in searchDirs)
            {
                if (!Directory.Exists(dir)) continue;

                foreach (string file in Directory.GetFiles(dir, "*.json"))
                {
                    if (!TryReadProjectFile(file, out var info) || info == null) continue;
                    if (archived.ContainsKey(info.Id)) continue;

                    DateTime mtime = File.GetLastWriteTimeUtc(file);
                    if (!projects.TryGetValue(info.Id, out var existing))
                    {
                        projects[info.Id] = info;
                        bestTimestamps[info.Id] = mtime;
                    }
                    else
                    {
                        // Prefer project copy whose workspace folder actually exists on disk; tie-break by newest write time.
                        bool existingDirOk = !string.IsNullOrEmpty(existing.FolderPath) && Directory.Exists(existing.FolderPath);
                        bool candidateDirOk = !string.IsNullOrEmpty(info.FolderPath) && Directory.Exists(info.FolderPath);

                        if ((candidateDirOk && !existingDirOk) ||
                            (candidateDirOk == existingDirOk && mtime > bestTimestamps[info.Id]))
                        {
                            projects[info.Id] = info;
                            bestTimestamps[info.Id] = mtime;
                        }
                    }
                }
            }

            return projects;
        }

        public static Dictionary<string, HashSet<string>> GetProjectPresenceMap()
        {
            var presence = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            if (!Directory.Exists(ProfilesDir)) return presence;

            var archived = GetArchivedProjects();
            foreach (string profDir in Directory.GetDirectories(ProfilesDir))
            {
                string profName = Path.GetFileName(profDir);
                string projDir = Path.Combine(profDir, "home", ".gemini", "config", "projects");
                if (!Directory.Exists(projDir)) continue;

                foreach (string file in Directory.GetFiles(projDir, "*.json"))
                {
                    if (!TryReadProjectFile(file, out var info) || info == null) continue;
                    if (archived.ContainsKey(info.Id)) continue;

                    if (!presence.TryGetValue(info.Id, out var set))
                    {
                        set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        presence[info.Id] = set;
                    }
                    set.Add(profName);
                }
            }

            return presence;
        }

        public static string ExtractFolderPathFromUri(string? uri)
        {
            if (string.IsNullOrWhiteSpace(uri)) return "";
            try
            {
                // VS Code / Antigravity encodes drive colons as %3A (e.g. file:///c%3A/Users/...),
                // causing Uri.LocalPath to return "/c:/Users/..." instead of "c:\Users\...".
                string normalized = Regex.Replace(uri.Trim(), @"^file://+/([a-zA-Z])%3A", "file:///$1:", RegexOptions.IgnoreCase);

                string path;
                if (Uri.TryCreate(normalized, UriKind.Absolute, out var parsedUri) && parsedUri.IsFile)
                {
                    path = parsedUri.LocalPath;
                }
                else
                {
                    path = Uri.UnescapeDataString(normalized.Replace("file:///", "").Replace("file://", ""));
                }

                if (path.Length >= 3 && path[0] == '/' && char.IsLetter(path[1]) && path[2] == ':')
                {
                    path = path.Substring(1);
                }

                return path.Replace('/', Path.DirectorySeparatorChar);
            }
            catch
            {
                return "";
            }
        }

        private static string ExtractFolderPath(JsonElement root)
        {
            if (root.TryGetProperty("projectResources", out var resProp) &&
                resProp.TryGetProperty("resources", out var arrProp) &&
                arrProp.ValueKind == JsonValueKind.Array &&
                arrProp.GetArrayLength() > 0)
            {
                var first = arrProp[0];
                string? uri = null;
                if (first.TryGetProperty("gitFolder", out var gf) && gf.TryGetProperty("folderUri", out var fu))
                {
                    uri = fu.GetString();
                }
                else if (first.TryGetProperty("folderUri", out var fu2))
                {
                    uri = fu2.GetString();
                }

                return ExtractFolderPathFromUri(uri);
            }
            return "";
        }

        public static Dictionary<string, ProjectInfo> GetArchivedProjects()
        {
            var archived = new Dictionary<string, ProjectInfo>(StringComparer.OrdinalIgnoreCase);
            if (!Directory.Exists(ArchivedProjectsDir)) return archived;

            foreach (string file in Directory.GetFiles(ArchivedProjectsDir, "*.json"))
            {
                string filename = Path.GetFileName(file);
                try
                {
                    using var stream = File.OpenRead(file);
                    using var doc = JsonDocument.Parse(stream);
                    var root = doc.RootElement;
                    string name = root.TryGetProperty("name", out var np) ? (np.GetString() ?? filename) : filename;
                    string id = root.TryGetProperty("id", out var ip) ? (ip.GetString() ?? filename) : filename;
                    string folderPath = ExtractFolderPath(root);
                    if (!archived.ContainsKey(id))
                    {
                        archived[id] = new ProjectInfo(id, name, filename, file, folderPath, true);
                    }
                }
                catch { }
            }
            return archived;
        }

        public static bool ArchiveProject(string projectId)
        {
            var all = GetAllProjects();
            if (!all.TryGetValue(projectId, out var pinfo)) return false;

            Directory.CreateDirectory(ArchivedProjectsDir);
            string dest = Path.Combine(ArchivedProjectsDir, pinfo.Filename);

            // 1. Copy to archived_projects directory
            try { File.Copy(pinfo.SourcePath, dest, true); } catch { return false; }

            // 2. Remove from MasterProjectsDir
            string masterFile = Path.Combine(MasterProjectsDir, pinfo.Filename);
            if (File.Exists(masterFile))
            {
                try { File.Delete(masterFile); } catch { }
            }

            // 3. Remove from all profiles
            if (Directory.Exists(ProfilesDir))
            {
                foreach (string prof in Directory.GetDirectories(ProfilesDir))
                {
                    string f = Path.Combine(prof, "home", ".gemini", "config", "projects", pinfo.Filename);
                    if (File.Exists(f))
                    {
                        try { File.Delete(f); } catch { }
                    }

                    // Also remove from profile exclusions if present
                    var ex = GetExclusions(prof);
                    if (ex.Remove(projectId))
                    {
                        SaveExclusions(prof, ex);
                    }
                }
            }

            // 4. Sync all profiles to ensure clean state
            SyncAllProfiles();
            return true;
        }

        public static bool UnarchiveProject(string projectId)
        {
            var archived = GetArchivedProjects();
            if (!archived.TryGetValue(projectId, out var pinfo)) return false;

            Directory.CreateDirectory(MasterProjectsDir);
            string dest = Path.Combine(MasterProjectsDir, pinfo.Filename);

            try
            {
                File.Copy(pinfo.SourcePath, dest, true);
                File.Delete(pinfo.SourcePath);
            }
            catch { return false; }

            // Restore across all profiles via sync
            SyncAllProfiles();
            return true;
        }

        public static SyncResult SyncAllProfiles()
        {
            int totalCopied = 0;
            int totalRemoved = 0;
            int profilesTouched = 0;
            var syncedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var archived = GetArchivedProjects();
            var allProjects = GetAllProjects();

            // Clean any leftover archived files from Master and mirror active projects back to Master
            try
            {
                ApplyAppStorageDefaultsToMaster();

                if (Directory.Exists(MasterProjectsDir))
                {
                    foreach (var ap in archived.Values)
                    {
                        string mf = Path.Combine(MasterProjectsDir, ap.Filename);
                        if (File.Exists(mf))
                        {
                            try { File.Delete(mf); } catch { }
                        }
                    }

                    foreach (var pinfo in allProjects.Values)
                    {
                        string masterFile = Path.Combine(MasterProjectsDir, pinfo.Filename);
                        if (!string.Equals(pinfo.SourcePath, masterFile, StringComparison.OrdinalIgnoreCase))
                        {
                            if (!File.Exists(masterFile) ||
                                File.GetLastWriteTimeUtc(pinfo.SourcePath) > File.GetLastWriteTimeUtc(masterFile).AddSeconds(2))
                            {
                                try { File.Copy(pinfo.SourcePath, masterFile, true); } catch { }
                            }
                        }
                    }
                }
            }
            catch { }

            if (Directory.Exists(ProfilesDir))
            {
                foreach (string prof in Directory.GetDirectories(ProfilesDir))
                {
                    try
                    {
                        SyncProfileProjectsInternal(prof, allProjects, archived, out int c, out int r, syncedNames);
                        if (c > 0 || r > 0)
                        {
                            totalCopied += c;
                            totalRemoved += r;
                            profilesTouched++;
                        }
                    }
                    catch { }
                }
            }

            return new SyncResult(totalCopied, totalRemoved, profilesTouched, syncedNames.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList());
        }

        public static HashSet<string> GetExclusions(string profilePath)
        {
            string exFile = Path.Combine(profilePath, "exclusions.json");
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (File.Exists(exFile))
            {
                try
                {
                    string content = File.ReadAllText(exFile);
                    using var doc = JsonDocument.Parse(content);
                    if (doc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var el in doc.RootElement.EnumerateArray())
                        {
                            string? s = el.GetString();
                            if (!string.IsNullOrEmpty(s)) set.Add(s);
                        }
                    }
                }
                catch { }
            }

            return set;
        }

        public static void SaveExclusions(string profilePath, IEnumerable<string> exclusions)
        {
            string exFile = Path.Combine(profilePath, "exclusions.json");
            try
            {
                var list = exclusions.OrderBy(x => x).ToList();
                string json = JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(exFile, json);
            }
            catch { }
        }

        public static void EnsureAntigravityJunction(string profilePath)
        {
            if (!Directory.Exists(MasterAntigravityDir)) return;

            string homeDir = Path.Combine(profilePath, "home");
            string geminiDir = Path.Combine(homeDir, ".gemini");
            string agDir = Path.Combine(geminiDir, "antigravity");

            Directory.CreateDirectory(geminiDir);

            if (Directory.Exists(agDir))
            {
                var dirInfo = new DirectoryInfo(agDir);
                if (dirInfo.Attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    return; // Already a junction
                }

                string summaries = Path.Combine(agDir, "conversation_summaries.db");
                if (File.Exists(summaries) && new FileInfo(summaries).Length > 30000)
                {
                    return;
                }

                try
                {
                    Directory.Delete(agDir, true);
                }
                catch { }
            }

            try
            {
                using var p = Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c mklink /J \"{agDir}\" \"{MasterAntigravityDir}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
                p?.WaitForExit(3000);
            }
            catch { }

            // Fallback copy if mklink failed
            if (!Directory.Exists(agDir))
            {
                try
                {
                    Directory.CreateDirectory(agDir);
                    foreach (var f in new[] { "conversation_summaries.db", "antigravity_state.pbtxt" })
                    {
                        string src = Path.Combine(MasterAntigravityDir, f);
                        if (File.Exists(src)) File.Copy(src, Path.Combine(agDir, f), true);
                    }
                    foreach (var d in new[] { "conversations", "brain" })
                    {
                        string src = Path.Combine(MasterAntigravityDir, d);
                        string dst = Path.Combine(agDir, d);
                        if (Directory.Exists(src) && !Directory.Exists(dst))
                        {
                            CopyDirectory(src, dst);
                        }
                    }
                }
                catch { }
            }
        }

        public static void SyncProfileProjects(string profilePath)
        {
            var allProjects = GetAllProjects();
            var archivedProjects = GetArchivedProjects();
            var syncedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            SyncProfileProjectsInternal(profilePath, allProjects, archivedProjects, out _, out _, syncedNames);
        }

        private static void EnsureChatLayoutSettings(string profilePath)
        {
            try
            {
                string cfgDir = Path.Combine(profilePath, "home", ".gemini", "config");
                Directory.CreateDirectory(cfgDir);
                string cfgPath = Path.Combine(cfgDir, "config.json");

                System.Text.Json.Nodes.JsonObject root;
                if (File.Exists(cfgPath))
                {
                    try
                    {
                        root = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(cfgPath)) as System.Text.Json.Nodes.JsonObject
                               ?? new System.Text.Json.Nodes.JsonObject();
                    }
                    catch
                    {
                        root = new System.Text.Json.Nodes.JsonObject();
                    }
                }
                else
                {
                    root = new System.Text.Json.Nodes.JsonObject();
                }

                var userSettings = root["userSettings"] as System.Text.Json.Nodes.JsonObject;
                if (userSettings == null)
                {
                    userSettings = new System.Text.Json.Nodes.JsonObject();
                    root["userSettings"] = userSettings;
                }

                bool changed = !File.Exists(cfgPath);
                string targetWidth = GetConversationWidthConfig();
                bool targetIndicator = GetContextQuotaIndicatorConfig();
                if (userSettings["conversationWidth"]?.ToString() != targetWidth)
                {
                    userSettings["conversationWidth"] = targetWidth;
                    changed = true;
                }
                if (userSettings["contextUsageIndicatorEnabled"]?.GetValue<bool>() != targetIndicator)
                {
                    userSettings["contextUsageIndicatorEnabled"] = targetIndicator;
                    changed = true;
                }

                if (changed)
                {
                    File.WriteAllText(cfgPath, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                }
            }
            catch { }

            try
            {
                string appStoragePath = Path.Combine(profilePath, "data", "app_storage.json");
                ApplyAppStorageSettingsToFile(
                    appStoragePath,
                    createIfMissing: true,
                    groupBy: GetProjectsGroupByConfig(),
                    sortBy: GetProjectsSortByConfig(),
                    contextIndicator: GetContextQuotaIndicatorConfig());
            }
            catch { }
        }

        public const string GroupByProject = "project";
        public const string GroupByRepo = "repo";
        public const string GroupByStatus = "status";

        public const string SortByLastUpdated = "last_updated";
        public const string SortByLastUserPrompt = "last_user_prompt";
        public const string SortByCustom = "custom";

        private static bool ApplyAppStorageSettingsToFile(
            string appStoragePath,
            bool createIfMissing,
            string? groupBy = null,
            string? sortBy = null,
            bool? contextIndicator = null)
        {
            try
            {
                bool exists = File.Exists(appStoragePath);
                if (!exists && !createIfMissing) return false;

                string? dir = Path.GetDirectoryName(appStoragePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                JsonObject appRoot;
                if (exists)
                {
                    try
                    {
                        appRoot = JsonNode.Parse(File.ReadAllText(appStoragePath)) as JsonObject ?? new JsonObject();
                    }
                    catch
                    {
                        // Do not overwrite corrupted/non-object app_storage.json blindly.
                        return false;
                    }
                }
                else
                {
                    appRoot = new JsonObject();
                }

                bool changed = !exists;

                if (contextIndicator.HasValue)
                {
                    string targetStr = contextIndicator.Value ? "true" : "false";
                    if (appRoot["contextUsageIndicatorEnabled"]?.ToString() != targetStr)
                    {
                        appRoot["contextUsageIndicatorEnabled"] = targetStr;
                        changed = true;
                    }
                }

                if (!string.IsNullOrEmpty(groupBy) && appRoot["projectsGroupBy"]?.ToString() != groupBy)
                {
                    appRoot["projectsGroupBy"] = groupBy;
                    changed = true;
                }

                if (!string.IsNullOrEmpty(sortBy) && appRoot["projectsFolderSortBy"]?.ToString() != sortBy)
                {
                    appRoot["projectsFolderSortBy"] = sortBy;
                    changed = true;
                }

                if (changed)
                {
                    File.WriteAllText(appStoragePath, appRoot.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                    return true;
                }
            }
            catch { }
            return false;
        }

        private static void ApplyAppStorageDefaultsToMaster()
        {
            try
            {
                string? masterAppStorage = GetMasterAppStoragePath();
                if (!string.IsNullOrEmpty(masterAppStorage) && File.Exists(masterAppStorage))
                {
                    ApplyAppStorageSettingsToFile(
                        masterAppStorage,
                        createIfMissing: false,
                        groupBy: GetProjectsGroupByConfig(),
                        sortBy: GetProjectsSortByConfig());
                }
            }
            catch { }
        }

        private static string NormalizeProjectsGroupBy(string? raw)
        {
            string val = (raw ?? "").Trim().ToLowerInvariant();
            return val switch
            {
                GroupByRepo => GroupByRepo,
                GroupByStatus => GroupByStatus,
                _ => GroupByProject
            };
        }

        private static string NormalizeProjectsSortBy(string? raw)
        {
            string val = (raw ?? "").Trim().ToLowerInvariant();
            return val switch
            {
                SortByLastUserPrompt => SortByLastUserPrompt,
                SortByCustom => SortByCustom,
                _ => SortByLastUpdated
            };
        }

        public static string GetProjectsGroupByConfig()
        {
            foreach (string cfg in GetConfigFiles())
            {
                try
                {
                    if (File.Exists(cfg))
                    {
                        var node = JsonNode.Parse(File.ReadAllText(cfg)) as JsonObject;
                        string? val = node?["projects_group_by"]?.ToString();
                        if (!string.IsNullOrWhiteSpace(val)) return NormalizeProjectsGroupBy(val);
                    }
                }
                catch { }
            }
            return GroupByProject;
        }

        public static void SetProjectsGroupByConfig(string groupBy)
        {
            string normalized = NormalizeProjectsGroupBy(groupBy);
            SaveConfigProperty("projects_group_by", JsonValue.Create(normalized));
            ApplyAppStorageDefaultsToMaster();
            SyncAllProfiles();
        }

        public static string GetProjectsSortByConfig()
        {
            foreach (string cfg in GetConfigFiles())
            {
                try
                {
                    if (File.Exists(cfg))
                    {
                        var node = JsonNode.Parse(File.ReadAllText(cfg)) as JsonObject;
                        string? val = node?["projects_sort_by"]?.ToString();
                        if (!string.IsNullOrWhiteSpace(val)) return NormalizeProjectsSortBy(val);
                    }
                }
                catch { }
            }
            return SortByLastUpdated;
        }

        public static void SetProjectsSortByConfig(string sortBy)
        {
            string normalized = NormalizeProjectsSortBy(sortBy);
            SaveConfigProperty("projects_sort_by", JsonValue.Create(normalized));
            ApplyAppStorageDefaultsToMaster();
            SyncAllProfiles();
        }

        public static string GetConversationWidthConfig()
        {
            foreach (string cfg in GetConfigFiles())
            {
                try
                {
                    if (File.Exists(cfg))
                    {
                        var node = JsonNode.Parse(File.ReadAllText(cfg)) as JsonObject;
                        string? val = node?["conversation_width"]?.ToString();
                        if (!string.IsNullOrEmpty(val)) return val;
                    }
                }
                catch { }
            }
            return "CONVERSATION_WIDTH_WIDE";
        }

        public static void SetConversationWidthConfig(string width)
        {
            SaveConfigProperty("conversation_width", JsonValue.Create(width));
            SyncAllProfiles();
        }

        public static bool GetContextQuotaIndicatorConfig()
        {
            foreach (string cfg in GetConfigFiles())
            {
                try
                {
                    if (File.Exists(cfg))
                    {
                        var node = JsonNode.Parse(File.ReadAllText(cfg)) as JsonObject;
                        if (node?["context_quota_indicator"] != null)
                        {
                            return node["context_quota_indicator"]!.GetValue<bool>();
                        }
                    }
                }
                catch { }
            }
            return true;
        }

        public static void SetContextQuotaIndicatorConfig(bool enabled)
        {
            SaveConfigProperty("context_quota_indicator", JsonValue.Create(enabled));
            SyncAllProfiles();
        }

        // --- Global Permission Preset (Turbo / Auto / Request Review) ---
        public const string PresetTurbo = "AGENT_PERMISSION_PRESET_TURBO";
        public const string PresetAuto = "AGENT_PERMISSION_PRESET_AUTO";
        public const string PresetRequestReview = "";

        public static string GetPermissionPresetConfig()
        {
            foreach (string file in GetConfigFiles())
            {
                try
                {
                    if (File.Exists(file))
                    {
                        using var doc = JsonDocument.Parse(File.ReadAllText(file));
                        if (doc.RootElement.TryGetProperty("default_permission_preset", out var p))
                        {
                            string val = p.GetString() ?? "";
                            if (val == PresetTurbo || val == PresetAuto || val == PresetRequestReview)
                                return val;
                        }
                    }
                }
                catch { }
            }

            // Default to Turbo mode so all folders open in Turbo by default
            return PresetTurbo;
        }

        public static void SetPermissionPresetConfig(string preset, bool resetProjectOverrides = false)
        {
            SaveConfigProperty("default_permission_preset", JsonValue.Create(preset));
            ApplyPermissionPresetToAllProfilesAndMaster(preset);
            if (resetProjectOverrides)
            {
                ResetAllProjectPermissionOverrides();
            }
            SyncAllProfiles();
        }

        public static bool ApplyPermissionPresetToConfigFile(string cfgPath, string preset)
        {
            try
            {
                string? dir = Path.GetDirectoryName(cfgPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                JsonObject root;
                if (File.Exists(cfgPath))
                {
                    try
                    {
                        root = JsonNode.Parse(File.ReadAllText(cfgPath)) as JsonObject ?? new JsonObject();
                    }
                    catch { root = new JsonObject(); }
                }
                else
                {
                    root = new JsonObject();
                }

                if (root["userSettings"] is not JsonObject us)
                {
                    us = new JsonObject();
                    root["userSettings"] = us;
                }

                string before = root.ToJsonString();

                if (preset == PresetTurbo)
                {
                    us["permissionPreset"] = PresetTurbo;
                    us["autoExecutionPolicy"] = "CASCADE_COMMANDS_AUTO_EXECUTION_EAGER";
                    us["enableTerminalSandbox"] = false;
                    us["nonWorkspaceFileAccessPolicy"] = "AGENT_SETTING_POLICY_ALLOW";
                    us["permissionGrantsV2Migrated"] = true;
                    us["sandboxEnabledAtV2Migration"] = false;
                }
                else if (preset == PresetAuto)
                {
                    us["permissionPreset"] = PresetAuto;
                    us["enableTerminalSandbox"] = true;
                    us.Remove("autoExecutionPolicy");
                    us.Remove("nonWorkspaceFileAccessPolicy");
                    us["permissionGrantsV2Migrated"] = true;
                }
                else
                {
                    us.Remove("permissionPreset");
                    us.Remove("autoExecutionPolicy");
                    us.Remove("enableTerminalSandbox");
                    us.Remove("nonWorkspaceFileAccessPolicy");
                }

                string after = root.ToJsonString();
                if (!File.Exists(cfgPath) || before != after)
                {
                    File.WriteAllText(cfgPath, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                    return true;
                }
            }
            catch { }
            return false;
        }

        public static void EnsurePermissionSettings(string profilePath)
        {
            string cfgPath = Path.Combine(profilePath, "home", ".gemini", "config", "config.json");
            ApplyPermissionPresetToConfigFile(cfgPath, GetPermissionPresetConfig());
        }

        public static void ApplyPermissionPresetToAllProfilesAndMaster(string preset)
        {
            if (Directory.Exists(ProfilesDir))
            {
                foreach (string prof in Directory.GetDirectories(ProfilesDir))
                {
                    string cfgPath = Path.Combine(prof, "home", ".gemini", "config", "config.json");
                    ApplyPermissionPresetToConfigFile(cfgPath, preset);
                }
            }

            try
            {
                string? masterCfg = GetMasterConfigPath();
                if (!string.IsNullOrEmpty(masterCfg) && File.Exists(masterCfg))
                {
                    ApplyPermissionPresetToConfigFile(masterCfg, preset);
                }
            }
            catch { }
        }

        /// <summary>
        /// Clears per-project permission overrides ("settings": {}) across Master and all profiles
        /// so every project cleanly inherits the global permission preset.
        /// </summary>
        public static int ResetAllProjectPermissionOverrides()
        {
            int cleared = 0;
            var dirs = new List<string>();
            if (Directory.Exists(MasterProjectsDir)) dirs.Add(MasterProjectsDir);
            if (Directory.Exists(ProfilesDir))
            {
                foreach (string prof in Directory.GetDirectories(ProfilesDir))
                {
                    string pdir = Path.Combine(prof, "home", ".gemini", "config", "projects");
                    if (Directory.Exists(pdir)) dirs.Add(pdir);
                }
            }

            foreach (string dir in dirs.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                foreach (string file in Directory.GetFiles(dir, "*.json"))
                {
                    if (IsSpecialProjectFilename(Path.GetFileName(file))) continue;
                    try
                    {
                        var node = JsonNode.Parse(File.ReadAllText(file)) as JsonObject;
                        if (node == null) continue;
                        if (node["settings"] is JsonObject settings && settings.Count > 0)
                        {
                            node["settings"] = new JsonObject();
                            File.WriteAllText(file, node.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                            cleared++;
                        }
                    }
                    catch { }
                }
            }

            return cleared;
        }

        // --- Per-Profile Remote Control Config Helpers (Option 2: headless language_server.exe) ---
        public record RemoteControlProfileSettings(bool Enabled, string Hostname);

        public static string SanitizeHostnameSlug(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "profile";
            string lower = raw.Trim().ToLowerInvariant();
            string replaced = Regex.Replace(lower, @"[^a-z0-9]+", "-").Trim('-');
            return string.IsNullOrEmpty(replaced) ? "profile" : replaced;
        }

        public static string GetDefaultRcPrefix()
        {
            string machine = Environment.MachineName;
            if (string.IsNullOrWhiteSpace(machine)) machine = "pc";
            return SanitizeHostnameSlug(machine);
        }

        public static string GetRcPrefixConfig()
        {
            string val = ReadConfigString("rc_hostname_prefix");
            return string.IsNullOrWhiteSpace(val) ? GetDefaultRcPrefix() : SanitizeHostnameSlug(val);
        }

        public static void SetRcPrefixConfig(string prefix)
        {
            string clean = SanitizeHostnameSlug(prefix);
            SaveConfigProperty("rc_hostname_prefix", JsonValue.Create(clean));
        }

        public static string BuildRcHostname(string prefix, string profileName)
        {
            string p = SanitizeHostnameSlug(prefix);
            string n = SanitizeHostnameSlug(profileName);
            string combined = $"{p}-{n}";
            return combined.Length > 63 ? combined.Substring(0, 63).TrimEnd('-') : combined;
        }

        public static bool GetRcMinimizeToTrayConfig() => ReadConfigBool("rc_minimize_to_tray", true);
        public static void SetRcMinimizeToTrayConfig(bool enabled) => SaveConfigProperty("rc_minimize_to_tray", JsonValue.Create(enabled));

        public static bool GetRcAutoStartConfig() => ReadConfigBool("rc_auto_start", false);
        public static void SetRcAutoStartConfig(bool enabled) => SaveConfigProperty("rc_auto_start", JsonValue.Create(enabled));

        public static bool GetRcKeepAwakeConfig() => ReadConfigBool("rc_keep_awake", true);
        public static void SetRcKeepAwakeConfig(bool enabled) => SaveConfigProperty("rc_keep_awake", JsonValue.Create(enabled));

        public const string NotAdminErrorMessage = "Agverse is not running with admin rights.";
        internal static Func<bool>? IsRunningAsAdminOverrideForTesting { get; set; }

        public static bool IsRunningAsAdmin()
        {
            if (IsRunningAsAdminOverrideForTesting != null)
                return IsRunningAsAdminOverrideForTesting();

            try
            {
                using var identity = WindowsIdentity.GetCurrent();
                var principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }

        public static bool GetRunProfileAsAdminConfig() => ReadConfigBool("run_profile_as_admin", false);

        public static bool ShouldLaunchProfileAsAdmin() =>
            IsRunningAsAdmin() && GetRunProfileAsAdminConfig();

        public static void SetRunProfileAsAdminConfig(bool enabled)
        {
            if (enabled && !IsRunningAsAdmin())
            {
                throw new InvalidOperationException(NotAdminErrorMessage);
            }
            SaveConfigProperty("run_profile_as_admin", JsonValue.Create(enabled));
        }

        private static string ReadConfigString(string key)
        {
            foreach (string file in GetConfigFiles())
            {
                try
                {
                    if (File.Exists(file))
                    {
                        using var doc = JsonDocument.Parse(File.ReadAllText(file));
                        if (doc.RootElement.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String)
                            return v.GetString() ?? "";
                    }
                }
                catch { }
            }
            return "";
        }

        private static bool ReadConfigBool(string key, bool fallback)
        {
            foreach (string file in GetConfigFiles())
            {
                try
                {
                    if (File.Exists(file))
                    {
                        using var doc = JsonDocument.Parse(File.ReadAllText(file));
                        if (doc.RootElement.TryGetProperty(key, out var v) &&
                            (v.ValueKind == JsonValueKind.True || v.ValueKind == JsonValueKind.False))
                            return v.GetBoolean();
                    }
                }
                catch { }
            }
            return fallback;
        }

        private static int ReadConfigInt(string key, int fallback)
        {
            foreach (string file in GetConfigFiles())
            {
                try
                {
                    if (File.Exists(file))
                    {
                        using var doc = JsonDocument.Parse(File.ReadAllText(file));
                        if (doc.RootElement.TryGetProperty(key, out var v) &&
                            v.ValueKind == JsonValueKind.Number &&
                            v.TryGetInt32(out int parsed))
                            return parsed;
                    }
                }
                catch { }
            }
            return fallback;
        }

        public static int GetSidebarWidth() =>
            Math.Clamp(ReadConfigInt("sidebar_width", 316), 240, 520);

        public static void SetSidebarWidth(int logicalWidth) =>
            SaveConfigProperty("sidebar_width", JsonValue.Create(Math.Clamp(logicalWidth, 240, 520)));

        // --- Profile Playlist Priority Ordering & Sort Mode ---
        public static List<string> GetProfilePriorityOrder()
        {
            foreach (string file in GetConfigFiles())
            {
                try
                {
                    if (File.Exists(file))
                    {
                        using var doc = JsonDocument.Parse(File.ReadAllText(file));
                        if (doc.RootElement.TryGetProperty("profile_priority_order", out var arr) &&
                            arr.ValueKind == JsonValueKind.Array)
                        {
                            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                            var result = new List<string>();
                            foreach (var el in arr.EnumerateArray())
                            {
                                string? s = el.GetString()?.Trim();
                                if (!string.IsNullOrEmpty(s) && seen.Add(s))
                                {
                                    result.Add(s);
                                }
                            }
                            return result;
                        }
                    }
                }
                catch { }
            }
            return new List<string>();
        }

        public static void SaveProfilePriorityOrder(IEnumerable<string> orderedNames)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var arr = new JsonArray();
            if (orderedNames != null)
            {
                foreach (string name in orderedNames)
                {
                    string trimmed = (name ?? "").Trim();
                    if (!string.IsNullOrEmpty(trimmed) && seen.Add(trimmed))
                    {
                        arr.Add(JsonValue.Create(trimmed));
                    }
                }
            }
            SaveConfigProperty("profile_priority_order", arr);
        }

        public static string GetProfileSortMode()
        {
            string val = ReadConfigString("profile_sort_mode");
            return string.Equals(val, "alpha", StringComparison.OrdinalIgnoreCase) ? "alpha" : "priority";
        }

        public static void SetProfileSortMode(string mode)
        {
            string normalized = string.Equals(mode, "alpha", StringComparison.OrdinalIgnoreCase) ? "alpha" : "priority";
            SaveConfigProperty("profile_sort_mode", JsonValue.Create(normalized));
        }

        public static string GetThemeMode()
        {
            string val = ReadConfigString("theme_mode");
            return string.Equals(val, "light", StringComparison.OrdinalIgnoreCase) ? "light" : "dark";
        }

        public static void SetThemeMode(string mode)
        {
            string normalized = string.Equals(mode, "light", StringComparison.OrdinalIgnoreCase) ? "light" : "dark";
            SaveConfigProperty("theme_mode", JsonValue.Create(normalized));
        }

        public static List<ProfileInfo> OrderProfiles(
            IEnumerable<ProfileInfo> profiles,
            IReadOnlyList<string> priorityOrder,
            string sortMode)
        {
            var list = profiles?.ToList() ?? new List<ProfileInfo>();
            if (string.Equals(sortMode, "alpha", StringComparison.OrdinalIgnoreCase))
            {
                return list.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
            }

            var byName = new Dictionary<string, ProfileInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in list)
            {
                byName.TryAdd(p.Name, p);
            }

            var ordered = new List<ProfileInfo>(list.Count);
            var added = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (priorityOrder != null)
            {
                foreach (string rawName in priorityOrder)
                {
                    string key = (rawName ?? "").Trim();
                    if (string.IsNullOrEmpty(key) || !added.Add(key)) continue;
                    if (byName.TryGetValue(key, out var match))
                    {
                        ordered.Add(match);
                    }
                }
            }

            var remaining = list
                .Where(p => !added.Contains(p.Name))
                .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase);

            ordered.AddRange(remaining);
            return ordered;
        }

        public static List<ProfileInfo> GetOrderedProfiles(bool syncVault = true)
        {
            var profiles = GetProfiles(syncVault);
            return OrderProfiles(profiles, GetProfilePriorityOrder(), GetProfileSortMode());
        }

        public static List<string> MoveProfileInPriority(
            IReadOnlyList<string> currentOrder,
            string profileName,
            int delta)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var list = new List<string>();
            if (currentOrder != null)
            {
                foreach (string item in currentOrder)
                {
                    string trimmed = (item ?? "").Trim();
                    if (!string.IsNullOrEmpty(trimmed) && seen.Add(trimmed))
                    {
                        list.Add(trimmed);
                    }
                }
            }

            if (delta == 0 || string.IsNullOrWhiteSpace(profileName) || list.Count <= 1)
                return list;

            int idx = list.FindIndex(x => string.Equals(x, profileName, StringComparison.OrdinalIgnoreCase));
            if (idx < 0)
                return list;

            int targetIdx = Math.Clamp(idx + delta, 0, list.Count - 1);
            if (targetIdx == idx)
                return list;

            string moved = list[idx];
            list.RemoveAt(idx);
            list.Insert(targetIdx, moved);
            return list;
        }

        public static RemoteControlProfileSettings GetRemoteControlSettings(string profilePath)
        {
            string profileName = Path.GetFileName(profilePath);
            string cfgPath = Path.Combine(profilePath, "home", ".gemini", "config", "config.json");
            bool enabled = false;
            string hostname = "";

            try
            {
                if (File.Exists(cfgPath))
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(cfgPath));
                    if (doc.RootElement.TryGetProperty("userSettings", out var us))
                    {
                        if (us.TryGetProperty("remoteControlEnabled", out var en) &&
                            (en.ValueKind == JsonValueKind.True || en.ValueKind == JsonValueKind.False))
                            enabled = en.GetBoolean();
                        if (us.TryGetProperty("remoteControlHostname", out var hn) && hn.ValueKind == JsonValueKind.String)
                            hostname = hn.GetString() ?? "";
                    }
                }
            }
            catch { }

            if (string.IsNullOrWhiteSpace(hostname))
                hostname = BuildRcHostname(GetRcPrefixConfig(), profileName);

            return new RemoteControlProfileSettings(enabled, hostname);
        }

        public static void SetRemoteControlSettings(string profilePath, bool? enabled, string? hostname)
        {
            try
            {
                string cfgDir = Path.Combine(profilePath, "home", ".gemini", "config");
                Directory.CreateDirectory(cfgDir);
                string cfgPath = Path.Combine(cfgDir, "config.json");

                JsonObject root;
                if (File.Exists(cfgPath))
                {
                    try { root = JsonNode.Parse(File.ReadAllText(cfgPath)) as JsonObject ?? new JsonObject(); }
                    catch { root = new JsonObject(); }
                }
                else
                {
                    root = new JsonObject();
                }

                if (root["userSettings"] is not JsonObject us)
                {
                    us = new JsonObject();
                    root["userSettings"] = us;
                }

                if (enabled.HasValue)
                    us["remoteControlEnabled"] = enabled.Value;

                if (!string.IsNullOrWhiteSpace(hostname))
                    us["remoteControlHostname"] = hostname.Trim();

                File.WriteAllText(cfgPath, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        public static int RenameAllRcHostnames(string prefix)
        {
            string cleanPrefix = SanitizeHostnameSlug(prefix);
            SetRcPrefixConfig(cleanPrefix);
            int count = 0;
            if (!Directory.Exists(ProfilesDir)) return 0;

            foreach (string prof in Directory.GetDirectories(ProfilesDir))
            {
                string name = Path.GetFileName(prof);
                string newHost = BuildRcHostname(cleanPrefix, name);
                SetRemoteControlSettings(prof, null, newHost);
                count++;
            }
            return count;
        }

        private static void SyncProfileProjectsInternal(
            string profilePath,
            Dictionary<string, ProjectInfo> allProjects,
            Dictionary<string, ProjectInfo> archivedProjects,
            out int copiedCount,
            out int removedCount,
            HashSet<string> syncedNames)
        {
            copiedCount = 0;
            removedCount = 0;

            EnsureChatLayoutSettings(profilePath);
            EnsurePermissionSettings(profilePath);

            string projDir = Path.Combine(profilePath, "home", ".gemini", "config", "projects");
            Directory.CreateDirectory(projDir);

            string outsideFile = Path.Combine(projDir, "outside-of-project.json");
            if (!File.Exists(outsideFile))
            {
                try
                {
                    File.WriteAllText(outsideFile, JsonSerializer.Serialize(new { id = "outside-of-project", name = "Outside of Project" }));
                }
                catch { }
            }

            // Clean out orphan sidecar files (e.g. swarm/swarm_board)
            if (Directory.Exists(projDir))
            {
                foreach (string file in Directory.GetFiles(projDir, "*.json"))
                {
                    string fname = Path.GetFileName(file);
                    if (IsSpecialProjectFilename(fname)) continue;

                    try
                    {
                        bool isSidecar = false;
                        using (var s = File.OpenRead(file))
                        using (var doc = JsonDocument.Parse(s))
                        {
                            if (doc.RootElement.TryGetProperty("sidecar", out _) ||
                                (doc.RootElement.TryGetProperty("name", out var n) && n.GetString() == "swarm/swarm_board"))
                            {
                                isSidecar = true;
                            }
                        }
                        if (isSidecar)
                        {
                            File.Delete(file);
                        }
                    }
                    catch { }
                }
            }

            // Clean out any archived projects that may still exist in profile
            foreach (var ap in archivedProjects.Values)
            {
                string af = Path.Combine(projDir, ap.Filename);
                if (File.Exists(af))
                {
                    try { File.Delete(af); removedCount++; } catch { }
                }
            }

            var exclusions = GetExclusions(profilePath);

            // Default-shared logic: every valid project is present UNLESS explicitly excluded
            foreach (var (pid, pinfo) in allProjects)
            {
                string destFile = Path.Combine(projDir, pinfo.Filename);
                if (exclusions.Contains(pid))
                {
                    if (File.Exists(destFile))
                    {
                        try { File.Delete(destFile); removedCount++; } catch { }
                    }
                }
                else if (!string.Equals(pinfo.SourcePath, destFile, StringComparison.OrdinalIgnoreCase))
                {
                    bool shouldCopy = !File.Exists(destFile) ||
                                      File.GetLastWriteTimeUtc(pinfo.SourcePath) > File.GetLastWriteTimeUtc(destFile).AddSeconds(2);
                    if (shouldCopy)
                    {
                        try
                        {
                            File.Copy(pinfo.SourcePath, destFile, true);
                            copiedCount++;
                            syncedNames.Add(pinfo.Name);
                        }
                        catch { }
                    }
                }
            }
        }

        public static List<ProfileInfo> GetProfiles(bool syncVault = true)
        {
            if (syncVault)
            {
                VaultBridge.SyncAllAccountsAndProfiles();
            }

            var list = new List<ProfileInfo>();
            if (!Directory.Exists(ProfilesDir)) return list;

            var archived = GetArchivedProjects();
            foreach (string dir in Directory.GetDirectories(ProfilesDir).OrderBy(d => Path.GetFileName(d)))
            {
                string name = Path.GetFileName(dir);
                string projDir = Path.Combine(dir, "home", ".gemini", "config", "projects");
                int count = 0;

                if (Directory.Exists(projDir))
                {
                    foreach (string file in Directory.GetFiles(projDir, "*.json"))
                    {
                        if (TryReadProjectFile(file, out var info) && info != null && !archived.ContainsKey(info.Id))
                        {
                            count++;
                        }
                    }
                }

                list.Add(new ProfileInfo(name, count, dir));
            }

            return list;
        }

        public static void CreateProfile(string name)
        {
            string profilePath = Path.Combine(ProfilesDir, name);
            if (Directory.Exists(profilePath))
            {
                throw new InvalidOperationException("Profile already exists");
            }

            var existingOrder = GetProfilePriorityOrder();
            if (existingOrder.Count == 0 && Directory.Exists(ProfilesDir))
            {
                existingOrder = Directory.GetDirectories(ProfilesDir)
                    .Select(Path.GetFileName)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Select(n => n!)
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            Directory.CreateDirectory(Path.Combine(profilePath, "data"));
            Directory.CreateDirectory(Path.Combine(profilePath, "home", ".gemini", "config", "projects"));

            EnsureAntigravityJunction(profilePath);
            SaveExclusions(profilePath, Array.Empty<string>());
            SyncProfileProjects(profilePath);

            if (GetVerboseModeConfig())
            {
                SetVerboseMode(profilePath, true);
            }

            if (!existingOrder.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                existingOrder.Add(name);
                SaveProfilePriorityOrder(existingOrder);
            }
        }

        public static void DeleteProfile(string name)
        {
            try { RemoteControlService.StopProfile(name); } catch { }
            string profilePath = Path.Combine(ProfilesDir, name);
            if (Directory.Exists(profilePath))
            {
                SafeDeleteDirectory(profilePath);
            }

            var order = GetProfilePriorityOrder();
            if (order.RemoveAll(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) > 0)
            {
                SaveProfilePriorityOrder(order);
            }
        }

        public static void SafeDeleteDirectory(string path)
        {
            var di = new DirectoryInfo(path);
            if (!di.Exists) return;

            // Remove reparse points (junctions / symlinks) from deepest to shallowest
            var subDirs = di.GetDirectories("*", SearchOption.AllDirectories)
                .OrderByDescending(d => d.FullName.Length)
                .ToList();

            foreach (var subDir in subDirs)
            {
                if (subDir.Attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    try { subDir.Delete(false); } catch { }
                }
            }

            foreach (var file in di.GetFiles("*", SearchOption.AllDirectories))
            {
                try { file.Attributes = FileAttributes.Normal; } catch { }
            }

            Directory.Delete(path, true);
        }

        public static void RenameProfile(string oldName, string newName)
        {
            if (string.IsNullOrWhiteSpace(oldName) || string.IsNullOrWhiteSpace(newName))
            {
                throw new ArgumentException("Profile name cannot be empty.");
            }

            if (oldName.Equals(newName, StringComparison.Ordinal))
            {
                return; // Nothing to change
            }

            if (Path.GetInvalidFileNameChars().Any(newName.Contains))
            {
                throw new ArgumentException("Profile name contains invalid characters.");
            }

            string oldPath = Path.Combine(ProfilesDir, oldName);
            string newPath = Path.Combine(ProfilesDir, newName);

            if (!Directory.Exists(oldPath))
            {
                throw new DirectoryNotFoundException($"Profile folder '{oldName}' does not exist.");
            }

            bool isCaseOnlyChange = string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase);
            if (!isCaseOnlyChange && Directory.Exists(newPath))
            {
                throw new InvalidOperationException($"A profile named '{newName}' already exists.");
            }

            // 0. Stop any headless Remote Control process locking this profile folder
            try { RemoteControlService.StopProfile(oldName); } catch { }

            // 1. Move directory
            if (isCaseOnlyChange)
            {
                string tempPath = Path.Combine(ProfilesDir, oldName + "_tmp_" + Guid.NewGuid().ToString("N").Substring(0, 4));
                Directory.Move(oldPath, tempPath);
                Directory.Move(tempPath, newPath);
            }
            else
            {
                Directory.Move(oldPath, newPath);
            }

            // Update auto-generated RC hostname to match the new profile name
            try
            {
                string prefix = GetRcPrefixConfig();
                var rc = GetRemoteControlSettings(newPath);
                string oldExpected = BuildRcHostname(prefix, oldName);
                if (string.Equals(rc.Hostname, oldExpected, StringComparison.OrdinalIgnoreCase))
                {
                    SetRemoteControlSettings(newPath, null, BuildRcHostname(prefix, newName));
                }
            }
            catch { }

            // 2. Retarget any symlinks in other profiles pointing to oldPath
            try
            {
                foreach (string otherProfDir in Directory.GetDirectories(ProfilesDir))
                {
                    if (string.Equals(otherProfDir, newPath, StringComparison.OrdinalIgnoreCase)) continue;

                    string skillsLink = Path.Combine(otherProfDir, "home", ".gemini", "config", "skills");
                    if (File.Exists(skillsLink) || Directory.Exists(skillsLink))
                    {
                        var info = new DirectoryInfo(skillsLink);
                        if (info.LinkTarget != null && info.LinkTarget.StartsWith(oldPath, StringComparison.OrdinalIgnoreCase))
                        {
                            string newTarget = newPath + info.LinkTarget.Substring(oldPath.Length);
                            try
                            {
                                Directory.Delete(skillsLink);
                                Directory.CreateSymbolicLink(skillsLink, newTarget);
                            }
                            catch { }
                        }
                    }

                    string mcpLink = Path.Combine(otherProfDir, "home", ".gemini", "config", "mcp_config.json");
                    if (File.Exists(mcpLink))
                    {
                        var info = new FileInfo(mcpLink);
                        if (info.LinkTarget != null && info.LinkTarget.StartsWith(oldPath, StringComparison.OrdinalIgnoreCase))
                        {
                            string newTarget = newPath + info.LinkTarget.Substring(oldPath.Length);
                            try
                            {
                                File.Delete(mcpLink);
                                File.CreateSymbolicLink(mcpLink, newTarget);
                            }
                            catch { }
                        }
                    }
                }
            }
            catch { }

            // 3. Update vault.dat Label and trigger Rainmeter sync
            try
            {
                VaultBridge.RenameAccountLabel(oldName, newName, newPath);
            }
            catch { }

            // 4. Preserve priority rank in profile_priority_order
            try
            {
                var order = GetProfilePriorityOrder();
                bool changed = false;
                for (int i = 0; i < order.Count; i++)
                {
                    if (string.Equals(order[i], oldName, StringComparison.OrdinalIgnoreCase))
                    {
                        order[i] = newName;
                        changed = true;
                    }
                }
                if (changed)
                {
                    SaveProfilePriorityOrder(order);
                }
            }
            catch { }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr ProcessHandle, uint DesiredAccess, out IntPtr TokenHandle);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool DuplicateTokenEx(IntPtr hExistingToken, uint dwDesiredAccess, IntPtr lpTokenAttributes, int ImpersonationLevel, int TokenType, out IntPtr phNewToken);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CreateProcessWithTokenW(IntPtr hToken, uint dwLogonFlags, string? lpApplicationName, string lpCommandLine, uint dwCreationFlags, IntPtr lpEnvironment, string lpCurrentDirectory, ref STARTUPINFO lpStartupInfo, out PROCESS_INFORMATION lpProcessInformation);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool GetTokenInformation(IntPtr TokenHandle, int TokenInformationClass, out int TokenInformation, int TokenInformationLength, out int ReturnLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct STARTUPINFO
        {
            public int cb;
            public string? lpReserved;
            public string? lpDesktop;
            public string? lpTitle;
            public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
            public short wShowWindow, cbReserved2;
            public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_INFORMATION
        {
            public IntPtr hProcess, hThread;
            public int dwProcessId, dwThreadId;
        }

        private const uint PROCESS_QUERY_INFORMATION = 0x0400;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint TOKEN_DUPLICATE = 0x0002;
        private const uint TOKEN_QUERY = 0x0008;
        private const uint MAXIMUM_ALLOWED = 0x02000000;
        private const int SecurityImpersonation = 2;
        private const int TokenPrimary = 1;
        private const int TokenElevation = 20;
        private const uint CREATE_UNICODE_ENVIRONMENT = 0x00000400;
        private const uint CREATE_NO_WINDOW = 0x08000000;
        private const int STARTF_USESHOWWINDOW = 0x00000001;
        private const short SW_SHOWNORMAL = 1;
        private const short SW_HIDE = 0;

        private static bool IsProcessHandleElevated(IntPtr hProcess)
        {
            if (!OpenProcessToken(hProcess, TOKEN_QUERY, out IntPtr hTok)) return false;
            try
            {
                return GetTokenInformation(hTok, TokenElevation, out int elevated, sizeof(int), out _) && elevated != 0;
            }
            finally
            {
                CloseHandle(hTok);
            }
        }

        /// <summary>
        /// Spawns a child process using Explorer's non-elevated primary shell token so toggling
        /// "Run Profile with Admin Rights" OFF actually launches non-elevated even when AgVerse is admin.
        /// Strips __COMPAT_LAYER so RunAsAdmin compatibility hints do not trigger ERROR_ELEVATION_REQUIRED (740).
        /// </summary>
        internal static bool TryLaunchDeElevated(
            string exePath,
            string arguments,
            string workingDirectory,
            IReadOnlyDictionary<string, string> envOverrides,
            bool hideWindow,
            out int processId,
            out int lastError)
        {
            processId = 0;
            lastError = 0;

            IntPtr shellWnd = GetShellWindow();
            if (shellWnd == IntPtr.Zero) return false;

            GetWindowThreadProcessId(shellWnd, out uint shellPid);
            if (shellPid == 0) return false;

            IntPtr hShell = OpenProcess(PROCESS_QUERY_INFORMATION, false, shellPid);
            if (hShell == IntPtr.Zero)
                hShell = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, shellPid);
            if (hShell == IntPtr.Zero)
            {
                lastError = Marshal.GetLastWin32Error();
                return false;
            }

            try
            {
                if (IsProcessHandleElevated(hShell))
                    return false;

                if (!OpenProcessToken(hShell, TOKEN_DUPLICATE | TOKEN_QUERY, out IntPtr hTok))
                {
                    lastError = Marshal.GetLastWin32Error();
                    return false;
                }

                try
                {
                    if (!DuplicateTokenEx(hTok, MAXIMUM_ALLOWED, IntPtr.Zero, SecurityImpersonation, TokenPrimary, out IntPtr hPrimary))
                    {
                        lastError = Marshal.GetLastWin32Error();
                        return false;
                    }

                    try
                    {
                        var env = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        foreach (DictionaryEntry de in Environment.GetEnvironmentVariables())
                        {
                            if (de.Key is string k && de.Value is string v)
                                env[k] = v;
                        }
                        env.Remove("__COMPAT_LAYER");
                        foreach (var kv in envOverrides)
                            env[kv.Key] = kv.Value;

                        var sb = new StringBuilder();
                        foreach (var kv in env)
                            sb.Append(kv.Key).Append('=').Append(kv.Value).Append('\0');
                        sb.Append('\0');

                        IntPtr pEnv = Marshal.StringToHGlobalUni(sb.ToString());
                        try
                        {
                            var si = new STARTUPINFO
                            {
                                cb = Marshal.SizeOf<STARTUPINFO>(),
                                dwFlags = STARTF_USESHOWWINDOW,
                                wShowWindow = hideWindow ? SW_HIDE : SW_SHOWNORMAL
                            };
                            uint flags = CREATE_UNICODE_ENVIRONMENT | (hideWindow ? CREATE_NO_WINDOW : 0u);
                            string cmdLine = string.IsNullOrEmpty(arguments)
                                ? $"\"{exePath}\""
                                : $"\"{exePath}\" {arguments}";
                            string cwd = string.IsNullOrEmpty(workingDirectory)
                                ? (Path.GetDirectoryName(exePath) ?? Environment.SystemDirectory)
                                : workingDirectory;

                            if (!CreateProcessWithTokenW(hPrimary, 0, exePath, cmdLine, flags, pEnv, cwd, ref si, out PROCESS_INFORMATION pi))
                            {
                                lastError = Marshal.GetLastWin32Error();
                                return false;
                            }

                            processId = pi.dwProcessId;
                            CloseHandle(pi.hThread);
                            CloseHandle(pi.hProcess);
                            return true;
                        }
                        finally
                        {
                            Marshal.FreeHGlobal(pEnv);
                        }
                    }
                    finally
                    {
                        CloseHandle(hPrimary);
                    }
                }
                finally
                {
                    CloseHandle(hTok);
                }
            }
            finally
            {
                CloseHandle(hShell);
            }
        }

        public static void LaunchProfile(string name)
        {
            // When elevated and run_profile_as_admin is ON, UseShellExecute=false inherits
            // AgVerse's admin token while keeping USERPROFILE / SSH_CONNECTION isolation intact.
            // When elevated and run_profile_as_admin is OFF, de-elevate via Explorer's shell token
            // so the child profile genuinely launches non-elevated with isolated env vars.
            string profilePath = Path.Combine(ProfilesDir, name);
            string dataDir = Path.Combine(profilePath, "data");
            string homeDir = Path.Combine(profilePath, "home");

            Directory.CreateDirectory(dataDir);
            Directory.CreateDirectory(homeDir);

            // Sync all projects (accounting for exclusions) and ensure junctions before launch
            SyncProfileProjects(profilePath);
            EnsureAntigravityJunction(profilePath);
            SetVerboseMode(profilePath, GetVerboseModeConfig());
            EnsurePermissionSettings(profilePath);
            VaultBridge.SyncProfileTokenFromVault(profilePath, name);

            string args = $"--user-data-dir=\"{dataDir}\"";
            string workDir = Path.GetDirectoryName(AntigravityExePath) ?? "";
            var envOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["USERPROFILE"] = homeDir,
                ["SSH_CONNECTION"] = "127.0.0.1 1234 127.0.0.1 22",
                ["SSH_CLIENT"] = "127.0.0.1 1234 22"
            };

            if (IsRunningAsAdmin() && !GetRunProfileAsAdminConfig())
            {
                if (TryLaunchDeElevated(AntigravityExePath, args, workDir, envOverrides, hideWindow: false, out _, out _))
                {
                    return;
                }
            }

            var psi = new ProcessStartInfo
            {
                FileName = AntigravityExePath,
                Arguments = args,
                WorkingDirectory = workDir,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            foreach (var kv in envOverrides)
            {
                psi.Environment[kv.Key] = kv.Value;
            }

            Process.Start(psi);
        }

        public static void CreateDesktopShortcut(string name)
        {
            string profilePath = Path.Combine(ProfilesDir, name);
            string dataDir = Path.Combine(profilePath, "data");
            string homeDir = Path.Combine(profilePath, "home");

            SyncProfileProjects(profilePath);
            EnsureAntigravityJunction(profilePath);
            SetVerboseMode(profilePath, GetVerboseModeConfig());
            VaultBridge.SyncProfileTokenFromVault(profilePath, name);

            // 1. Create launch.vbs runner script as fallback
            string runnerScript = Path.Combine(profilePath, "launch.vbs");
            string vbs = $@"Set WshShell = CreateObject(""WScript.Shell"")
Set objEnv = WshShell.Environment(""PROCESS"")
objEnv(""USERPROFILE"") = ""{homeDir}""
objEnv(""SSH_CONNECTION"") = ""127.0.0.1 1234 127.0.0.1 22""
objEnv(""SSH_CLIENT"") = ""127.0.0.1 1234 22""
WshShell.Run """"""{AntigravityExePath}"""" --user-data-dir=""""{dataDir}"""""", 1, False
";
            File.WriteAllText(runnerScript, vbs);

            // 2. Create Desktop Shortcut pointing directly to AgVerse --launch (with auto-sync)
            string currentExe = Process.GetCurrentProcess().MainModule?.FileName ?? Path.Combine(BaseDir, "AgVerse.exe");
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string shortcutPath = Path.Combine(desktop, $"Antigravity - {name}.lnk");

            string psScript = $@"
$sh = New-Object -ComObject WScript.Shell
$s = $sh.CreateShortcut('{shortcutPath.Replace("'", "''")}')
if (Test-Path '{currentExe.Replace("'", "''")}') {{
    $s.TargetPath = '{currentExe.Replace("'", "''")}'
    $s.Arguments = '--launch ""{name.Replace("'", "''")}""'
}} else {{
    $s.TargetPath = 'wscript.exe'
    $s.Arguments = '""{runnerScript.Replace("'", "''")}""'
}}
$s.WorkingDirectory = '{Path.GetDirectoryName(AntigravityExePath)?.Replace("'", "''")}'
$s.IconLocation = '{AntigravityExePath.Replace("'", "''")},0'
$s.Description = 'Antigravity - {name.Replace("'", "''")}'
$s.Save()
";
            using var ps = Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -Command \"{psScript}\"",
                CreateNoWindow = true,
                UseShellExecute = false
            });
            ps?.WaitForExit(5000);
        }

        private static void CopyDirectory(string sourceDir, string destinationDir)
        {
            Directory.CreateDirectory(destinationDir);
            foreach (string file in Directory.GetFiles(sourceDir))
            {
                File.Copy(file, Path.Combine(destinationDir, Path.GetFileName(file)), true);
            }
            foreach (string dir in Directory.GetDirectories(sourceDir))
            {
                CopyDirectory(dir, Path.Combine(destinationDir, Path.GetFileName(dir)));
            }
        }
    }
}
