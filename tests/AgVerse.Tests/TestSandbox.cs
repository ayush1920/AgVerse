using System;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Windows.Forms;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace AgVerse.Tests
{
    internal sealed class TestSandbox : IDisposable
    {
        public string RootDir { get; }
        public string ConfigDir { get; }
        public string ProfilesDir { get; }
        public string MasterProjectsDir { get; }
        public string MasterAntigravityDir { get; }
        public string ArchivedProjectsDir { get; }
        public string VaultDir { get; }
        public string RcStateDir { get; }
        public string DefaultIdeTokenPath { get; }
        public string WorkspacesDir { get; }

        public TestSandbox()
        {
            RootDir = Path.Combine(Path.GetTempPath(), "AgVerse_Tests_" + Guid.NewGuid().ToString("N"));
            ConfigDir = Path.Combine(RootDir, "config");
            ProfilesDir = Path.Combine(RootDir, "profiles");
            MasterProjectsDir = Path.Combine(RootDir, "master", "config", "projects");
            MasterAntigravityDir = Path.Combine(RootDir, "master", "antigravity");
            ArchivedProjectsDir = Path.Combine(RootDir, "archived");
            VaultDir = Path.Combine(RootDir, "vault");
            RcStateDir = Path.Combine(RootDir, "rc_state");
            DefaultIdeTokenPath = Path.Combine(RootDir, "default_gemini", "jetski-standalone-oauth-token");
            WorkspacesDir = Path.Combine(RootDir, "workspaces");

            Directory.CreateDirectory(ConfigDir);
            Directory.CreateDirectory(ProfilesDir);
            Directory.CreateDirectory(MasterProjectsDir);
            Directory.CreateDirectory(MasterAntigravityDir);
            Directory.CreateDirectory(ArchivedProjectsDir);
            Directory.CreateDirectory(VaultDir);
            Directory.CreateDirectory(RcStateDir);
            Directory.CreateDirectory(WorkspacesDir);

            AntigravityCore.ConfigurePathsForTesting(
                ConfigDir,
                ProfilesDir,
                MasterProjectsDir,
                ArchivedProjectsDir,
                MasterAntigravityDir);
            VaultBridge.ConfigureVaultDirForTesting(VaultDir);
            RemoteControlService.ConfigureStateDirForTesting(RcStateDir);
            SessionTokenTransfer.ConfigureDefaultIdeTokenPathForTesting(DefaultIdeTokenPath);

            Localization.Initialize(AntigravityCore.ConfigFile);
        }

        public string CreateSyntheticProfile(
            string name,
            string? email = null,
            bool expired = false,
            bool rcEnabled = false,
            string? rcHostname = null,
            bool syncIntoVault = true)
        {
            string profilePath = Path.Combine(ProfilesDir, name);
            if (!Directory.Exists(profilePath))
            {
                AntigravityCore.CreateProfile(name);
            }

            if (!string.IsNullOrWhiteSpace(email))
            {
                string tokPath = TokenService.GetTokenFilePath(profilePath);
                Directory.CreateDirectory(Path.GetDirectoryName(tokPath)!);
                var tokObj = CreateSyntheticTokenObject(email, expired);
                string raw = tokObj.ToJsonString(new JsonSerializerOptions { WriteIndented = false });
                File.WriteAllText(tokPath, raw, new UTF8Encoding(false));

                if (syncIntoVault)
                {
                    long expUnix = DateTimeOffset.UtcNow.AddHours(expired ? -1 : 1).ToUnixTimeSeconds();
                    VaultBridge.UpdateOrAddAccount(
                        email,
                        name,
                        tokObj["token"]!["access_token"]!.ToString(),
                        tokObj["token"]!["refresh_token"]!.ToString(),
                        tokObj["id_token"]!.ToString(),
                        expUnix,
                        raw,
                        isManualReauth: false);
                }
            }

            if (rcEnabled || !string.IsNullOrWhiteSpace(rcHostname))
            {
                AntigravityCore.SetRemoteControlSettings(profilePath, rcEnabled, rcHostname);
            }

            return profilePath;
        }

        public ProjectInfo CreateSyntheticProject(
            string id,
            string name,
            bool createFolderOnDisk = true,
            bool archived = false,
            string? explicitFolder = null)
        {
            string folderPath = explicitFolder ?? Path.Combine(WorkspacesDir, id);
            if (createFolderOnDisk)
            {
                Directory.CreateDirectory(folderPath);
            }

            string filename = id + ".json";
            string destDir = archived ? ArchivedProjectsDir : MasterProjectsDir;
            Directory.CreateDirectory(destDir);
            string filePath = Path.Combine(destDir, filename);

            string uri = "file:///" + folderPath.Replace('\\', '/');
            var obj = new JsonObject
            {
                ["id"] = id,
                ["name"] = name,
                ["projectResources"] = new JsonObject
                {
                    ["resources"] = new JsonArray
                    {
                        new JsonObject
                        {
                            ["gitFolder"] = new JsonObject
                            {
                                ["folderUri"] = uri
                            }
                        }
                    }
                }
            };
            File.WriteAllText(filePath, obj.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            return new ProjectInfo(id, name, filename, filePath, folderPath, archived);
        }

        public static JsonObject CreateSyntheticTokenObject(
            string email,
            bool expired = false,
            string accessToken = "synthetic-access-token",
            string refreshToken = "synthetic-refresh-token")
        {
            var expiry = DateTimeOffset.UtcNow.AddHours(expired ? -2 : 2);
            return new JsonObject
            {
                ["token"] = new JsonObject
                {
                    ["access_token"] = accessToken,
                    ["token_type"] = "Bearer",
                    ["refresh_token"] = refreshToken,
                    ["expiry"] = expiry.ToString("o"),
                    ["expires_in"] = 3600
                },
                ["auth_method"] = "consumer",
                ["writer_id"] = "synthetic-writer-001",
                ["id_token"] = BuildSyntheticJwt(email),
                ["id_token_email"] = email
            };
        }

        public static string BuildSyntheticJwt(string email)
        {
            static string B64Url(string s) =>
                Convert.ToBase64String(Encoding.UTF8.GetBytes(s))
                    .Replace("+", "-")
                    .Replace("/", "_")
                    .TrimEnd('=');

            string header = B64Url("{\"alg\":\"none\",\"typ\":\"JWT\"}");
            string payload = B64Url(JsonSerializer.Serialize(new { email, sub = "synthetic-sub" }));
            return $"{header}.{payload}.synthetic";
        }

        public void Dispose()
        {
            try { RemoteControlService.StopAll(); } catch { }

            SessionTokenTransfer.ConfigureDefaultIdeTokenPathForTesting(null);
            RemoteControlService.ConfigureStateDirForTesting(null);
            VaultBridge.ConfigureVaultDirForTesting(null);
            AntigravityCore.ConfigurePathsForTesting(null, null, null, null, null);

            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    if (Directory.Exists(RootDir))
                    {
                        AntigravityCore.SafeDeleteDirectory(RootDir);
                    }
                    break;
                }
                catch
                {
                    Thread.Sleep(50);
                }
            }
        }
    }

    internal static class StaTestRunner
    {
        public static void Run(Action action)
        {
            ExceptionDispatchInfo? captured = null;
            var thread = new Thread(() =>
            {
                try
                {
                    Application.OleRequired();
                    action();
                }
                catch (Exception ex)
                {
                    captured = ExceptionDispatchInfo.Capture(ex);
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            captured?.Throw();
        }

        public static T Run<T>(Func<T> func)
        {
            T result = default!;
            Run(() => result = func());
            return result;
        }
    }
}
