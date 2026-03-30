# TrueRelations — Copilot Instructions

## Project Overview

Bannerlord mod that makes NPC relationships dynamic and action-driven. Uses a `CampaignBehaviorBase` to listen for `MapEventEnded` (battles) and `TournamentFinished` events, then applies relation changes via `ChangeRelationAction.ApplyPlayerRelation`. Notables approve of bandit kills, lords recognize battle contributions, enemies remember defeats, and tournaments boost local fame. No game files are modified.

## Tech Stack

- **Language:** C# 9.0 targeting .NET Framework 4.7.2
- **Game SDK:** TaleWorlds Mount & Blade II: Bannerlord (TaleWorlds.Core, TaleWorlds.CampaignSystem, TaleWorlds.Library, TaleWorlds.MountAndBlade)
- **Patching:** Harmony 2.2.2 for runtime method patching
- **Testing:** xUnit 2.6.6
- **Nullable:** Disabled project-wide

## Build, Test & Deploy Commands

```powershell
# Build
dotnet build src\TrueRelations\TrueRelations.csproj -c Release

# Run tests
dotnet test tests\TrueRelations.Tests\TrueRelations.Tests.csproj

# Deploy to game
./deploy.ps1
```

## Architecture

| File | Role |
|------|------|
| `SubModule.cs` | Mod entry point — applies Harmony patches on load, registers `TrueRelationsBehavior` on campaign start |
| `TrueRelationsBehavior.cs` | `CampaignBehaviorBase` — listens for `MapEventEnded` and `TournamentFinished`, applies relation changes |

### Key Design Decisions

- **CampaignBehaviorBase pattern:** `TrueRelationsBehavior` is registered via `CampaignGameStarter.AddBehavior()` in `OnGameStart`, not through Harmony patches. This is the standard Bannerlord API for reacting to campaign events.
- **MapEventEnded guard chain:** `OnMapEventEnded` checks `IsPlayerMapEvent`, `HasWinner`, and `WinningSide == PlayerSide` before processing. All three guards must pass.
- **Bandit detection:** `HasBanditParty()` checks `MapFaction.IsBanditFaction` on enemy-side parties to determine if the battle was against bandits.
- **Proximity-based notable rewards:** `ApplyBanditDefeatRelations` iterates `Settlement.All` and uses squared-distance comparison (`NearbyDistanceSquared = 900f`, i.e. 30 map units) against `settlement.GatePosition` to find nearby settlements.
- **CampaignVec2 handling:** `MapEvent.Position` returns `CampaignVec2` (not `Vec2`), which uses uppercase `.X` / `.Y` properties. `Settlement.GatePosition` also returns `CampaignVec2`. Never use `Vec2` for campaign map positions.
- **Tournament scope:** `ApplyTournamentWinRelations` applies to notables in both the host town and its `BoundVillages`.
- **All relation changes via native API:** Uses `ChangeRelationAction.ApplyPlayerRelation()` exclusively — this handles notifications and propagation to related heroes automatically.
- **No persistent state:** `SyncData` is a no-op — the behavior has no save/load data.
- **Single Harmony ID:** `"com.truerelations.bannerlord"` for clean bulk unpatching.

### Tunable Constants

| Constant | Default | Description |
|---|---|---|
| `BanditDefeatNotableBoost` | +1 | Per notable when defeating bandits nearby |
| `BattleAllyBoost` | +2 | Per allied lord who fought alongside player |
| `BattleEnemyPenalty` | -2 | Per enemy lord defeated in battle |
| `TournamentWinBoost` | +3 | Per notable in tournament town and villages |
| `NearbyDistanceSquared` | 900f | Max detection range² (30 map units) |

## Code Conventions

- **Namespace:** `TrueRelations` at root
- **XML documentation:** All public and internal types and methods must have `<summary>`, `<param>`, and `<returns>` XML doc comments
- **Error handling:** `SubModule.OnSubModuleLoad` wraps `PatchAll()` in try-catch and displays colored messages via `InformationManager.DisplayMessage`
- **Null safety:** Use `?.` for `MapFaction`, `LeaderHero`, `Settlement`, and other game objects that may be null

## Module Metadata

`Module/SubModule.xml` defines the mod for Bannerlord's launcher:
- **Id:** `TrueRelations`
- **Dependencies:** Native, SandBoxCore, Sandbox, StoryMode
- **Entry point:** `TrueRelations.SubModule`

Keep `SubModule.xml` in sync with any namespace or class name changes.

## Post-Change Workflow

After making any code changes, always follow these steps in order:

1. **Build:** `dotnet build src\TrueRelations\TrueRelations.csproj -c Release` — confirm the project compiles
2. **Write tests:** Add or update tests covering the new or changed code
3. **Test:** `dotnet test tests\TrueRelations.Tests\TrueRelations.Tests.csproj` — confirm all tests pass before proceeding
4. **Deploy:** `./deploy.ps1` — copies the built DLL and SubModule.xml to the game's module folder

Do not deploy if the build fails or any tests are failing.

## Testing Guidelines

- Tests use `InternalsVisibleTo` to access `internal` methods
- Pure helper methods (`GetEnemySide`, `IsWithinRange`) are tested directly with known inputs
- Constants are validated for expected sign (positive boosts, negative penalties)
- Structural tests verify inheritance, namespace, visibility, and field types
- Full integration tests (relation changes, settlement iteration) require a live campaign context with valid `Hero`, `Settlement`, and `MapEvent` instances
- `IsWithinRange` uses float coordinates (not `Vec2` or `CampaignVec2`) to keep tests independent of game types
