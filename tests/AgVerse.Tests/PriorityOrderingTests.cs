using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace AgVerse.Tests
{
    public class PriorityOrderingTests
    {
        [Fact]
        public void PriorityOrder_SaveAndLoad_DeduplicatesCaseInsensitivelyAndTrims()
        {
            using var sandbox = new TestSandbox();

            Assert.Empty(AntigravityCore.GetProfilePriorityOrder());

            AntigravityCore.SaveProfilePriorityOrder(new[] { " Work ", "Personal", "work", "", "Client-A", "PERSONAL" });
            var loaded = AntigravityCore.GetProfilePriorityOrder();

            Assert.Equal(new[] { "Work", "Personal", "Client-A" }, loaded);
        }

        [Fact]
        public void SortMode_DefaultsToPriority_AndNormalizesInvalidValues()
        {
            using var sandbox = new TestSandbox();

            Assert.Equal("priority", AntigravityCore.GetProfileSortMode());

            AntigravityCore.SetProfileSortMode("alpha");
            Assert.Equal("alpha", AntigravityCore.GetProfileSortMode());

            AntigravityCore.SetProfileSortMode("ALPHA");
            Assert.Equal("alpha", AntigravityCore.GetProfileSortMode());

            AntigravityCore.SetProfileSortMode("invalid-mode");
            Assert.Equal("priority", AntigravityCore.GetProfileSortMode());
        }

        [Fact]
        public void OrderProfiles_HandlesPriorityVsAlpha_PrunesMissing_AppendsNewAlphabetically()
        {
            var profiles = new[]
            {
                new ProfileInfo("Work", 2, "C:\\AgVerse\\profiles\\Work"),
                new ProfileInfo("Personal", 1, "C:\\AgVerse\\profiles\\Personal"),
                new ProfileInfo("Sandbox", 0, "C:\\AgVerse\\profiles\\Sandbox"),
                new ProfileInfo("Client-A", 3, "C:\\AgVerse\\profiles\\Client-A"),
            };

            var priority = new[] { "Personal", "MissingProfile", "work", "PERSONAL" };

            var orderedPriority = AntigravityCore.OrderProfiles(profiles, priority, "priority")
                .Select(p => p.Name)
                .ToList();
            Assert.Equal(new[] { "Personal", "Work", "Client-A", "Sandbox" }, orderedPriority);

            var orderedAlpha = AntigravityCore.OrderProfiles(profiles, priority, "alpha")
                .Select(p => p.Name)
                .ToList();
            Assert.Equal(new[] { "Client-A", "Personal", "Sandbox", "Work" }, orderedAlpha);
        }

        [Fact]
        public void MoveProfileInPriority_ClampsAtBounds_AndHandlesFirstRunMaterialization()
        {
            using var sandbox = new TestSandbox();
            sandbox.CreateSyntheticProfile("Work");
            sandbox.CreateSyntheticProfile("Personal");
            sandbox.CreateSyntheticProfile("Client-A");

            // Simulate first-run where priority config has not been saved yet
            AntigravityCore.SaveProfilePriorityOrder(Array.Empty<string>());

            var initial = AntigravityCore.OrderProfiles(
                    AntigravityCore.GetProfiles(syncVault: false),
                    AntigravityCore.GetProfilePriorityOrder(),
                    "priority")
                .Select(p => p.Name)
                .ToList();
            Assert.Equal(new[] { "Client-A", "Personal", "Work" }, initial);

            // Clamping at top and bottom
            Assert.Equal(initial, AntigravityCore.MoveProfileInPriority(initial, "Client-A", -1));
            Assert.Equal(initial, AntigravityCore.MoveProfileInPriority(initial, "Work", +1));

            // Move Work up one step -> [Client-A, Work, Personal]
            var movedUp = AntigravityCore.MoveProfileInPriority(initial, "Work", -1);
            Assert.Equal(new[] { "Client-A", "Work", "Personal" }, movedUp);

            // Move Client-A down one step -> [Work, Client-A, Personal]
            var movedDown = AntigravityCore.MoveProfileInPriority(movedUp, "Client-A", +1);
            Assert.Equal(new[] { "Work", "Client-A", "Personal" }, movedDown);

            // Unknown profile or delta 0 returns unchanged
            Assert.Equal(movedDown, AntigravityCore.MoveProfileInPriority(movedDown, "NonExistent", -1));
            Assert.Equal(movedDown, AntigravityCore.MoveProfileInPriority(movedDown, "Work", 0));

            AntigravityCore.SaveProfilePriorityOrder(movedDown);
            Assert.Equal(movedDown, AntigravityCore.GetOrderedProfiles(syncVault: false).Select(p => p.Name).ToList());
        }

        [Fact]
        public void CreateRenameDeleteProfile_MaintainPriorityOrder_IncludingCaseOnlyRename()
        {
            using var sandbox = new TestSandbox();

            AntigravityCore.CreateProfile("Personal");
            AntigravityCore.CreateProfile("work");
            AntigravityCore.CreateProfile("Client-A");

            AntigravityCore.SaveProfilePriorityOrder(new[] { "work", "Personal", "Client-A" });

            // Case-only rename keeps exact rank 1
            AntigravityCore.RenameProfile("work", "Work");
            Assert.Equal(new[] { "Work", "Personal", "Client-A" }, AntigravityCore.GetProfilePriorityOrder());
            Assert.True(Directory.Exists(Path.Combine(sandbox.ProfilesDir, "Work")));

            // Non-case rename preserves rank 2
            AntigravityCore.RenameProfile("Personal", "Research");
            Assert.Equal(new[] { "Work", "Research", "Client-A" }, AntigravityCore.GetProfilePriorityOrder());

            // Delete removes rank
            AntigravityCore.DeleteProfile("Research");
            Assert.Equal(new[] { "Work", "Client-A" }, AntigravityCore.GetProfilePriorityOrder());
            Assert.False(Directory.Exists(Path.Combine(sandbox.ProfilesDir, "Research")));
        }
    }
}
