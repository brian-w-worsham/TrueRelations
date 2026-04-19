using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace TrueRelations
{
    /// <summary>
    /// Campaign behavior that makes NPC relationships more dynamic.
    /// <list type="bullet">
    ///   <item>Defeating bandits boosts relation with nearby settlement notables.</item>
    ///   <item>Fighting alongside lords increases mutual relation.</item>
    ///   <item>Defeating enemy lords incurs a relation penalty with them.</item>
    ///   <item>Winning tournaments boosts relation with local notables.</item>
    /// </list>
    /// </summary>
    public class TrueRelationsBehavior : CampaignBehaviorBase
    {
        /// <summary>Relation boost per notable when player defeats bandits nearby.</summary>
        internal const int BanditDefeatNotableBoost = 1;

        /// <summary>Relation boost per allied lord after fighting together.</summary>
        internal const int BattleAllyBoost = 2;

        /// <summary>Relation penalty per enemy lord after fighting against them.</summary>
        internal const int BattleEnemyPenalty = -2;

        /// <summary>Relation boost per notable when player wins a tournament.</summary>
        internal const int TournamentWinBoost = 3;

        /// <summary>
        /// Maximum squared distance (campaign map units) from the battle position
        /// to a settlement for its notables to receive a relation boost.
        /// Equivalent to 30 map units.
        /// </summary>
        internal const float NearbyDistanceSquared = 900f;

        /// <summary>
        /// Registers event listeners for map events (battles) and tournaments.
        /// </summary>
        public override void RegisterEvents()
        {
            CampaignEvents.MapEventEnded.AddNonSerializedListener(this, OnMapEventEnded);
            CampaignEvents.TournamentFinished.AddNonSerializedListener(this, OnTournamentFinished);
        }

        /// <summary>
        /// Synchronizes persistent data for save/load. This behavior has no
        /// persistent state, so this is a no-op.
        /// </summary>
        public override void SyncData(IDataStore dataStore) { }

        /// <summary>
        /// Called when any map event (battle) ends. Applies relation changes
        /// based on whether the player fought bandits or other lords.
        /// </summary>
        internal void OnMapEventEnded(MapEvent mapEvent)
        {
            if (mapEvent == null)
                return;

            if (!mapEvent.IsPlayerMapEvent)
                return;
            if (!mapEvent.HasWinner)
                return;
            if (mapEvent.WinningSide != mapEvent.PlayerSide)
                return;

            BattleSideEnum enemySideEnum = GetEnemySide(mapEvent.PlayerSide);
            MapEventSide enemySide = mapEvent.GetMapEventSide(enemySideEnum);
            if (enemySide == null)
                return;

            if (HasBanditParty(enemySide))
            {
                var pos = mapEvent.Position;
                ApplyBanditDefeatRelations(pos.X, pos.Y);
            }

            ApplyBattleLordRelations(mapEvent);
        }

        /// <summary>
        /// Called when a tournament finishes. If the player won, boosts
        /// relation with notables in the tournament town and its bound villages.
        /// </summary>
        internal void OnTournamentFinished(
            CharacterObject winner,
            MBReadOnlyList<CharacterObject> participants,
            Town town,
            ItemObject prize)
        {
            if (winner != Hero.MainHero?.CharacterObject)
                return;

            ApplyTournamentWinRelations(town);
        }

        /// <summary>
        /// Boosts relation with notables in settlements near the battle position
        /// after defeating bandits.
        /// </summary>
        internal static void ApplyBanditDefeatRelations(float battleX, float battleY)
        {
            foreach (Settlement settlement in Settlement.All)
            {
                var gatePos = settlement.GatePosition;
                if (!IsWithinRange(gatePos.X, gatePos.Y, battleX, battleY))
                    continue;

                foreach (Hero notable in settlement.Notables)
                {
                    ChangeRelationAction.ApplyPlayerRelation(notable, BanditDefeatNotableBoost);
                }
            }
        }

        /// <summary>
        /// Adjusts relation with lords who fought alongside or against the player.
        /// Allied lords get a positive boost; enemy (non-bandit) lords get a penalty.
        /// </summary>
        internal static void ApplyBattleLordRelations(MapEvent mapEvent)
        {
            if (mapEvent == null)
                return;

            MapEventSide allySide = mapEvent.GetMapEventSide(mapEvent.PlayerSide);
            BattleSideEnum enemySideEnum = GetEnemySide(mapEvent.PlayerSide);
            MapEventSide enemySide = mapEvent.GetMapEventSide(enemySideEnum);
            if (allySide == null || enemySide == null)
                return;

            // Allied lords gain relation
            foreach (var partyInfo in allySide.Parties)
            {
                Hero leader = partyInfo.Party?.LeaderHero;
                if (leader == null || leader == Hero.MainHero)
                    continue;

                ChangeRelationAction.ApplyPlayerRelation(leader, BattleAllyBoost);
            }

            // Enemy lords lose relation (skip bandits — handled separately)
            foreach (var partyInfo in enemySide.Parties)
            {
                Hero leader = partyInfo.Party?.LeaderHero;
                if (leader == null)
                    continue;
                if (leader.MapFaction?.IsBanditFaction == true)
                    continue;

                ChangeRelationAction.ApplyPlayerRelation(leader, BattleEnemyPenalty);
            }
        }

        /// <summary>
        /// Boosts relation with notables in the tournament town and its bound villages.
        /// </summary>
        internal static void ApplyTournamentWinRelations(Town town)
        {
            if (town?.Settlement == null)
                return;

            foreach (Hero notable in town.Settlement.Notables)
            {
                ChangeRelationAction.ApplyPlayerRelation(notable, TournamentWinBoost);
            }

            foreach (Village village in town.Settlement.BoundVillages)
            {
                if (village?.Settlement == null)
                    continue;

                foreach (Hero notable in village.Settlement.Notables)
                {
                    ChangeRelationAction.ApplyPlayerRelation(notable, TournamentWinBoost);
                }
            }
        }

        /// <summary>
        /// Checks whether any party on the given side belongs to a bandit faction.
        /// </summary>
        internal static bool HasBanditParty(MapEventSide side)
        {
            if (side == null)
            {
                return false;
            }

            foreach (var party in side.Parties)
            {
                if (party.Party?.MapFaction?.IsBanditFaction == true)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Returns the opposing battle side.
        /// </summary>
        internal static BattleSideEnum GetEnemySide(BattleSideEnum playerSide)
        {
            return playerSide == BattleSideEnum.Attacker
                ? BattleSideEnum.Defender
                : BattleSideEnum.Attacker;
        }

        /// <summary>
        /// Returns true if the squared distance between two map positions
        /// is within <see cref="NearbyDistanceSquared"/>.
        /// </summary>
        internal static bool IsWithinRange(float ax, float ay, float bx, float by)
        {
            float dx = ax - bx;
            float dy = ay - by;
            return (dx * dx + dy * dy) <= NearbyDistanceSquared;
        }
    }
}
