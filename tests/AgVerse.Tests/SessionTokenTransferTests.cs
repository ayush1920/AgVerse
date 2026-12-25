using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Xunit;

namespace AgVerse.Tests
{
    public class SessionTokenTransferTests
    {
        [Fact]
        public void ExportSingleAllAndDefaultIdeToken_UseIsolatedPathsAndProduceV2Bundles()
        {
            using var sandbox = new TestSandbox();
            sandbox.CreateSyntheticProfile("Work", "work@example.com");
            sandbox.CreateSyntheticProfile("Personal", "personal@example.com");
            sandbox.CreateSyntheticProfile("EmptyProfile", email: null);

            VaultBridge.SetActiveProfile("Work", Path.Combine(sandbox.ProfilesDir, "Work"));

            // Also write a distinct default IDE token
            Directory.CreateDirectory(Path.GetDirectoryName(sandbox.DefaultIdeTokenPath)!);
            File.WriteAllText(
                sandbox.DefaultIdeTokenPath,
                TestSandbox.CreateSyntheticTokenObject("ide-default@example.com").ToJsonString(),
                new UTF8Encoding(false));

            Assert.Equal(2, SessionTokenTransfer.CountExportableProfiles());
            Assert.True(SessionTokenTransfer.HasDefaultIdeToken());

            // 1. Export single profile
            string singlePath = Path.Combine(sandbox.RootDir, "single.json");
            var singleRes = SessionTokenTransfer.ExportSingleProfile("Work", singlePath);
            Assert.True(singleRes.Success);
            Assert.Equal(1, singleRes.ExportedCount);

            var singleJson = JsonNode.Parse(File.ReadAllText(singlePath))!.AsObject();
            Assert.Equal(SessionTokenTransfer.FormatId, singleJson["format"]?.ToString());
            Assert.Equal(SessionTokenTransfer.FormatVersion, singleJson["version"]?.GetValue<int>());
            var singleArr = singleJson["profiles"]!.AsArray();
            Assert.Single(singleArr);
            Assert.Equal("Work", singleArr[0]!["profile_name"]?.ToString());
            Assert.Equal("work@example.com", singleArr[0]!["email"]?.ToString());
            Assert.True(singleArr[0]!["is_default"]!.GetValue<bool>());

            // 2. Export all profiles (includes Work, Personal, and distinct Default IDE token)
            string allPath = Path.Combine(sandbox.RootDir, "all.json");
            var allRes = SessionTokenTransfer.ExportAllProfiles(allPath);
            Assert.True(allRes.Success);
            Assert.Equal(3, allRes.ExportedCount);

            // 3. Export default IDE token
            string defPath = Path.Combine(sandbox.RootDir, "default-ide.json");
            var defRes = SessionTokenTransfer.ExportDefaultIdeToken(defPath);
            Assert.True(defRes.Success);
            Assert.Equal(1, defRes.ExportedCount);
            var defJson = JsonNode.Parse(File.ReadAllText(defPath))!.AsObject();
            Assert.Equal("ide-default@example.com", defJson["profiles"]![0]!["email"]?.ToString());
        }

        [Fact]
        public async Task ImportFromFileAsync_SupportsV2V1SingleWrappedAndRawFormats_WithEmailDedupAndDefaultLogic()
        {
            using var sandbox = new TestSandbox();

            // Pre-seed one existing profile with an expired token for work@example.com
            // and one existing profile with a valid (newer) token for personal@example.com
            // without populating vault.dat yet so no active default exists before import.
            sandbox.CreateSyntheticProfile("Work", "work@example.com", expired: true, syncIntoVault: false);
            sandbox.CreateSyntheticProfile("Personal", "personal@example.com", expired: false, syncIntoVault: false);

            // Format A: v2 bundle with:
            //  - work@example.com (newer non-expired -> UpdatedExisting)
            //  - personal@example.com (older expired -> AlreadyExists, kept newer local token)
            //  - clienta@example.com (new account -> AddedNew, marked is_default=true)
            //  - invalid entry (no access/refresh -> skipped by parser or SkippedInvalid)
            var v2Bundle = new JsonObject
            {
                ["format"] = SessionTokenTransfer.FormatId,
                ["version"] = 2,
                ["profiles"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["profile_name"] = "WorkRenamed",
                        ["email"] = "work@example.com",
                        ["is_default"] = false,
                        ["token"] = TestSandbox.CreateSyntheticTokenObject("work@example.com", expired: false, accessToken: "updated-work-access")
                    },
                    new JsonObject
                    {
                        ["profile_name"] = "Personal",
                        ["email"] = "personal@example.com",
                        ["is_default"] = false,
                        ["token"] = TestSandbox.CreateSyntheticTokenObject("personal@example.com", expired: true, accessToken: "older-personal-access")
                    },
                    new JsonObject
                    {
                        ["profile_name"] = "Client-A",
                        ["email"] = "clienta@example.com",
                        ["is_default"] = true,
                        ["token"] = TestSandbox.CreateSyntheticTokenObject("clienta@example.com", expired: false)
                    }
                }
            };

            string v2Path = Path.Combine(sandbox.RootDir, "import-v2.json");
            File.WriteAllText(v2Path, v2Bundle.ToJsonString());

            // No active default existed yet -> Client-A (is_default: true) should be auto-activated
            var v2Res = await SessionTokenTransfer.ImportFromFileAsync(v2Path, autoRefreshExpired: false, activateDefaultIfNone: true);
            Assert.True(v2Res.Success);
            Assert.Equal("Client-A", v2Res.ActivatedDefaultProfile);
            Assert.Null(v2Res.SuggestedDefaultProfile);

            Assert.Contains(v2Res.Outcomes, o => o.Email == "work@example.com" && o.Action == ImportedProfileAction.UpdatedExisting && o.ProfileName == "Work");
            Assert.Contains(v2Res.Outcomes, o => o.Email == "personal@example.com" && o.Action == ImportedProfileAction.AlreadyExists && o.ProfileName == "Personal");
            Assert.Contains(v2Res.Outcomes, o => o.Email == "clienta@example.com" && o.Action == ImportedProfileAction.AddedNew && o.ProfileName == "Client-A");

            // Format B: v1 bundle while an active default ALREADY exists -> SuggestedDefaultProfile should be populated
            var v1Bundle = new JsonObject
            {
                ["format"] = SessionTokenTransfer.FormatId,
                ["version"] = 1,
                ["profiles"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["label"] = "Research",
                        ["email"] = "research@example.com",
                        ["is_default"] = true,
                        ["token"] = TestSandbox.CreateSyntheticTokenObject("research@example.com", expired: false)
                    }
                }
            };
            string v1Path = Path.Combine(sandbox.RootDir, "import-v1.json");
            File.WriteAllText(v1Path, v1Bundle.ToJsonString());

            var v1Res = await SessionTokenTransfer.ImportFromFileAsync(v1Path, autoRefreshExpired: false, activateDefaultIfNone: true);
            Assert.True(v1Res.Success);
            Assert.Null(v1Res.ActivatedDefaultProfile);
            Assert.Equal("Research", v1Res.SuggestedDefaultProfile);
            Assert.Contains(v1Res.Outcomes, o => o.ProfileName == "Research" && o.Action == ImportedProfileAction.AddedNew);

            // Format C: single wrapped profile object
            var singleWrapped = new JsonObject
            {
                ["profile_name"] = "Staging",
                ["email"] = "staging@example.com",
                ["token"] = TestSandbox.CreateSyntheticTokenObject("staging@example.com", expired: false)
            };
            string singleWrappedPath = Path.Combine(sandbox.RootDir, "single-wrapped.json");
            File.WriteAllText(singleWrappedPath, singleWrapped.ToJsonString());

            var singleRes = await SessionTokenTransfer.ImportFromFileAsync(singleWrappedPath, autoRefreshExpired: false, activateDefaultIfNone: true);
            Assert.True(singleRes.Success);
            Assert.Equal("Staging", singleRes.SuggestedDefaultProfile);
            Assert.Contains(singleRes.Outcomes, o => o.ProfileName == "Staging" && o.Action == ImportedProfileAction.AddedNew);

            // Format D: raw jetski-standalone-oauth-token file
            string rawPath = Path.Combine(sandbox.RootDir, "Sandbox.json");
            File.WriteAllText(rawPath, TestSandbox.CreateSyntheticTokenObject("sandbox@example.com", expired: false).ToJsonString());

            var rawRes = await SessionTokenTransfer.ImportFromFileAsync(rawPath, autoRefreshExpired: false, activateDefaultIfNone: true);
            Assert.True(rawRes.Success);
            Assert.Contains(rawRes.Outcomes, o => o.ProfileName == "Sandbox" && o.Email == "sandbox@example.com" && o.Action == ImportedProfileAction.AddedNew);

            // Format E: invalid/empty JSON token file
            string invalidPath = Path.Combine(sandbox.RootDir, "invalid.json");
            File.WriteAllText(invalidPath, "{\"foo\":\"bar\"}");
            var invalidRes = await SessionTokenTransfer.ImportFromFileAsync(invalidPath, autoRefreshExpired: false, activateDefaultIfNone: true);
            Assert.False(invalidRes.Success);
        }
    }
}
