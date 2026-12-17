using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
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
        public static string MasterProjectsDir { get; } = Path.Combine(RealUserHome, ".gemini", "config", "projects");
        public static string MasterAntigravityDir { get; } = Path.Combine(RealUserHome, ".gemini", "antigravity");
        public static string BaseDir { get; } = DetermineBaseDir();
        public static string ConfigFile { get; } = Path.Combine(BaseDir, "config.json");
        public static string ProfilesDir { get; private set; } = DetermineProfilesDir();
        public static string ArchivedProjectsDir { get; } = DetermineArchivedProjectsDir();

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
            var files = new List<string> { ConfigFile };
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                files.Add(Path.Combine(localApp, "AntigravityQuota", "agverse_config.json"));
                files.Add(Path.Combine(localApp, "AgVerse", "config.json"));
            }
            catch { }

            foreach (string file in files.Distinct())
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
            var files = new List<string> { ConfigFile };
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                files.Add(Path.Combine(localApp, "AntigravityQuota", "agverse_config.json"));
                files.Add(Path.Combine(localApp, "AgVerse", "config.json"));
            }
            catch { }

            foreach (string file in files.Distinct())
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
                string masterCfg = Path.Combine(RealUserHome, ".gemini", "config", "config.json");
                if (File.Exists(masterCfg))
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
                string masterCfg = Path.Combine(RealUserHome, ".gemini", "config", "config.json");
                if (File.Exists(masterCfg))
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

        public static string AntigravityExePath { get; } = FindAntigravityExe();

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
                if (File.Exists(appStoragePath))
                {
                    string targetStr = GetContextQuotaIndicatorConfig() ? "true" : "false";
                    var appRoot = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(appStoragePath)) as System.Text.Json.Nodes.JsonObject;
                    if (appRoot != null && appRoot["contextUsageIndicatorEnabled"]?.ToString() != targetStr)
                    {
                        appRoot["contextUsageIndicatorEnabled"] = targetStr;
                        File.WriteAllText(appStoragePath, appRoot.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                    }
                }
            }
            catch { }
        }

        public static string GetConversationWidthConfig()
        {
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string cfg = Path.Combine(localApp, "AntigravityQuota", "agverse_config.json");
                if (File.Exists(cfg))
                {
                    var node = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(cfg)) as System.Text.Json.Nodes.JsonObject;
                    string? val = node?["conversation_width"]?.ToString();
                    if (!string.IsNullOrEmpty(val)) return val;
                }
            }
            catch { }
            return "CONVERSATION_WIDTH_WIDE";
        }

        public static void SetConversationWidthConfig(string width)
        {
            SaveConfigProperty("conversation_width", JsonValue.Create(width));
            SyncAllProfiles();
        }

        public static bool GetContextQuotaIndicatorConfig()
        {
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string cfg = Path.Combine(localApp, "AntigravityQuota", "agverse_config.json");
                if (File.Exists(cfg))
                {
                    var node = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(cfg)) as System.Text.Json.Nodes.JsonObject;
                    if (node?["context_quota_indicator"] != null)
                    {
                        return node["context_quota_indicator"]!.GetValue<bool>();
                    }
                }
            }
            catch { }
            return true;
        }

        public static void SetContextQuotaIndicatorConfig(bool enabled)
        {
            SaveConfigProperty("context_quota_indicator", JsonValue.Create(enabled));
            SyncAllProfiles();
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

            Directory.CreateDirectory(Path.Combine(profilePath, "data"));
            Directory.CreateDirectory(Path.Combine(profilePath, "home", ".gemini", "config", "projects"));

            EnsureAntigravityJunction(profilePath);
            SaveExclusions(profilePath, Array.Empty<string>());
            SyncProfileProjects(profilePath);

            if (GetVerboseModeConfig())
            {
                SetVerboseMode(profilePath, true);
            }
        }

        public static void DeleteProfile(string name)
        {
            string profilePath = Path.Combine(ProfilesDir, name);
            if (Directory.Exists(profilePath))
            {
                SafeDeleteDirectory(profilePath);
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
        }

        public static void LaunchProfile(string name)
        {
            string profilePath = Path.Combine(ProfilesDir, name);
            string dataDir = Path.Combine(profilePath, "data");
            string homeDir = Path.Combine(profilePath, "home");

            Directory.CreateDirectory(dataDir);
            Directory.CreateDirectory(homeDir);

            // Sync all projects (accounting for exclusions) and ensure junctions before launch
            SyncProfileProjects(profilePath);
            EnsureAntigravityJunction(profilePath);
            SetVerboseMode(profilePath, GetVerboseModeConfig());
            VaultBridge.SyncProfileTokenFromVault(profilePath, name);

            var psi = new ProcessStartInfo
            {
                FileName = AntigravityExePath,
                Arguments = $"--user-data-dir=\"{dataDir}\"",
                WorkingDirectory = Path.GetDirectoryName(AntigravityExePath) ?? "",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            psi.Environment["USERPROFILE"] = homeDir;
            psi.Environment["SSH_CONNECTION"] = "127.0.0.1 1234 127.0.0.1 22";
            psi.Environment["SSH_CLIENT"] = "127.0.0.1 1234 22";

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
