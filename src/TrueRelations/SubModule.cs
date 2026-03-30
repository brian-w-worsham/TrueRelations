using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace TrueRelations
{
    /// <summary>
    /// Entry point for the TrueRelations mod. Registers campaign behaviors
    /// that make NPC relationships more dynamic and action-driven.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        /// <summary>Harmony instance used to apply and revert all patches.</summary>
        private Harmony _harmony;

        /// <summary>
        /// Called when the module is first loaded. Applies Harmony patches
        /// and displays a confirmation message.
        /// </summary>
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            try
            {
                _harmony = new Harmony("com.truerelations.bannerlord");
                _harmony.PatchAll();
                InformationManager.DisplayMessage(
                    new InformationMessage("TrueRelations: Loaded — dynamic relationships enabled!", Colors.Green));
            }
            catch (System.Exception ex)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"TrueRelations load error: {ex.Message}", Colors.Red));
            }
        }

        /// <summary>
        /// Called when a game starts. Registers the <see cref="TrueRelationsBehavior"/>
        /// so it can listen for battle and tournament events during a campaign.
        /// </summary>
        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            base.OnGameStart(game, gameStarterObject);
            if (game.GameType is Campaign)
            {
                CampaignGameStarter campaignStarter = (CampaignGameStarter)gameStarterObject;
                campaignStarter.AddBehavior(new TrueRelationsBehavior());
            }
        }

        /// <summary>
        /// Called when the module is unloaded. Reverts all Harmony patches.
        /// </summary>
        protected override void OnSubModuleUnloaded()
        {
            base.OnSubModuleUnloaded();
            _harmony?.UnpatchAll("com.truerelations.bannerlord");
        }
    }
}
