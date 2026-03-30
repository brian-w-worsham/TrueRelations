using System.Reflection;
using HarmonyLib;
using TaleWorlds.Core;
using Xunit;

namespace TrueRelations.Tests
{
    /// <summary>
    /// Tests for <see cref="TrueRelationsBehavior"/> and <see cref="SubModule"/>.
    /// Full integration testing requires a running Bannerlord campaign.
    /// These tests verify guard logic, pure helper methods, constants, and structure.
    /// </summary>
    public class TrueRelationsBehaviorTests
    {
        // ── Instantiation ────────────────────────────────────────────────

        [Fact]
        public void CanInstantiateBehavior()
        {
            var behavior = new TrueRelationsBehavior();
            Assert.NotNull(behavior);
        }

        // ── GetEnemySide ─────────────────────────────────────────────────

        [Fact]
        public void GetEnemySide_WhenAttacker_ReturnsDefender()
        {
            var result = TrueRelationsBehavior.GetEnemySide(BattleSideEnum.Attacker);
            Assert.Equal(BattleSideEnum.Defender, result);
        }

        [Fact]
        public void GetEnemySide_WhenDefender_ReturnsAttacker()
        {
            var result = TrueRelationsBehavior.GetEnemySide(BattleSideEnum.Defender);
            Assert.Equal(BattleSideEnum.Attacker, result);
        }

        // ── IsWithinRange ────────────────────────────────────────────────

        [Fact]
        public void IsWithinRange_SamePosition_ReturnsTrue()
        {
            Assert.True(TrueRelationsBehavior.IsWithinRange(100f, 200f, 100f, 200f));
        }

        [Fact]
        public void IsWithinRange_WithinDistance_ReturnsTrue()
        {
            // distance ~28.28, squared = 800 < 900
            Assert.True(TrueRelationsBehavior.IsWithinRange(0f, 0f, 20f, 20f));
        }

        [Fact]
        public void IsWithinRange_OutsideDistance_ReturnsFalse()
        {
            // distance ~35.36, squared = 1250 > 900
            Assert.False(TrueRelationsBehavior.IsWithinRange(0f, 0f, 25f, 25f));
        }

        [Fact]
        public void IsWithinRange_ExactBoundary_ReturnsTrue()
        {
            // distance = 30, squared = 900 == 900
            Assert.True(TrueRelationsBehavior.IsWithinRange(0f, 0f, 30f, 0f));
        }

        [Fact]
        public void IsWithinRange_JustOutsideBoundary_ReturnsFalse()
        {
            // distance = 30.1, squared = 906.01 > 900
            Assert.False(TrueRelationsBehavior.IsWithinRange(0f, 0f, 30.1f, 0f));
        }

        // ── Constants ────────────────────────────────────────────────────

        [Fact]
        public void BanditDefeatNotableBoost_IsPositive()
        {
            Assert.True(TrueRelationsBehavior.BanditDefeatNotableBoost > 0);
        }

        [Fact]
        public void BattleAllyBoost_IsPositive()
        {
            Assert.True(TrueRelationsBehavior.BattleAllyBoost > 0);
        }

        [Fact]
        public void BattleEnemyPenalty_IsNegative()
        {
            Assert.True(TrueRelationsBehavior.BattleEnemyPenalty < 0);
        }

        [Fact]
        public void TournamentWinBoost_IsPositive()
        {
            Assert.True(TrueRelationsBehavior.TournamentWinBoost > 0);
        }

        [Fact]
        public void NearbyDistanceSquared_IsPositive()
        {
            Assert.True(TrueRelationsBehavior.NearbyDistanceSquared > 0f);
        }

        // ── SubModule structure ──────────────────────────────────────────

        [Fact]
        public void SubModule_InheritsFromMBSubModuleBase()
        {
            Assert.True(typeof(TaleWorlds.MountAndBlade.MBSubModuleBase)
                .IsAssignableFrom(typeof(SubModule)));
        }

        [Fact]
        public void SubModule_IsPublic()
        {
            Assert.True(typeof(SubModule).IsPublic);
        }

        [Fact]
        public void SubModule_IsInRootNamespace()
        {
            Assert.Equal("TrueRelations", typeof(SubModule).Namespace);
        }

        [Fact]
        public void SubModule_HasHarmonyField()
        {
            var field = typeof(SubModule).GetField("_harmony",
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.NotNull(field);
            Assert.Equal(typeof(Harmony), field.FieldType);
        }

        [Fact]
        public void SubModule_OverridesOnSubModuleLoad()
        {
            var method = typeof(SubModule).GetMethod("OnSubModuleLoad",
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.NotNull(method);
            Assert.True(method.IsFamily || method.IsFamilyOrAssembly,
                "OnSubModuleLoad should be protected.");
        }

        [Fact]
        public void SubModule_OverridesOnSubModuleUnloaded()
        {
            var method = typeof(SubModule).GetMethod("OnSubModuleUnloaded",
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.NotNull(method);
            Assert.True(method.IsFamily || method.IsFamilyOrAssembly,
                "OnSubModuleUnloaded should be protected.");
        }

        [Fact]
        public void SubModule_OverridesOnGameStart()
        {
            var method = typeof(SubModule).GetMethod("OnGameStart",
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.NotNull(method);
            Assert.True(method.IsFamily || method.IsFamilyOrAssembly,
                "OnGameStart should be protected.");
        }

        [Fact]
        public void SubModule_CanBeInstantiated()
        {
            var subModule = new SubModule();
            Assert.NotNull(subModule);
        }

        [Fact]
        public void SubModule_HarmonyField_IsNullBeforeLoad()
        {
            var subModule = new SubModule();
            var field = typeof(SubModule).GetField("_harmony",
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.Null(field.GetValue(subModule));
        }

        [Fact]
        public void SubModule_AssemblyExposesInternalsToTests()
        {
            var mainAssembly = typeof(SubModule).Assembly;
            var attrs = mainAssembly.GetCustomAttributes<
                System.Runtime.CompilerServices.InternalsVisibleToAttribute>();

            bool found = false;
            foreach (var attr in attrs)
            {
                if (attr.AssemblyName == "TrueRelations.Tests")
                {
                    found = true;
                    break;
                }
            }
            Assert.True(found,
                "TrueRelations assembly should have InternalsVisibleTo for TrueRelations.Tests.");
        }

        // ── Behavior structure ───────────────────────────────────────────

        [Fact]
        public void Behavior_InheritsFromCampaignBehaviorBase()
        {
            Assert.True(typeof(TaleWorlds.CampaignSystem.CampaignBehaviorBase)
                .IsAssignableFrom(typeof(TrueRelationsBehavior)));
        }

        [Fact]
        public void Behavior_IsPublic()
        {
            Assert.True(typeof(TrueRelationsBehavior).IsPublic);
        }

        [Fact]
        public void Behavior_IsInRootNamespace()
        {
            Assert.Equal("TrueRelations", typeof(TrueRelationsBehavior).Namespace);
        }
    }
}
