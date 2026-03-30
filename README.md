# True Relations — Bannerlord Mod

Dynamic, action-driven relationships for Mount & Blade II: Bannerlord. Inspired by the [True Relations](https://www.nexusmods.com/mountandblade2bannerlord/mods/2000) mod.

Your reputation with NPCs changes based on what you actually do — fight bandits near a settlement, battle alongside lords, defeat enemy nobles, and win tournaments.

## Features

- **Bandit defeat → notable approval:** Clearing bandits near a settlement boosts your relation with its notables (+1 each)
- **Battle allies recognized:** Lords who fight alongside you gain relation (+2 each)
- **Enemies remember you:** Enemy lords you defeat in battle lose relation (-2 each, bandits excluded)
- **Tournament fame:** Winning a tournament boosts relation with notables in the host town and its bound villages (+3 each)
- **Zero configuration:** Works automatically with sensible defaults
- **No save dependency:** Can be added or removed at any point without affecting saves

## How It Works

1. **Defeat bandits** — Notables in settlements within 30 map units of the battle gain +1 relation
2. **Win a battle with allied lords** — Each allied lord who fought alongside you gets +2 relation
3. **Defeat enemy lords** — Each enemy (non-bandit) lord in the losing side gets -2 relation
4. **Win a tournament** — Notables in the tournament town and its bound villages get +3 relation

All relation changes use the game's native `ChangeRelationAction.ApplyPlayerRelation`, which propagates to related heroes and shows standard notifications.

## Prerequisites

- **Mount & Blade II: Bannerlord** (Steam version)
- **.NET Framework 4.7.2 targeting pack** (comes with Visual Studio)
- **Visual Studio 2022** or the **.NET SDK** with `dotnet build` support
- Bannerlord installed at the expected path, or update the path in the `.csproj`

## Project Structure

```
TrueRelations/
├── TrueRelations.sln
├── deploy.ps1                          # Build & deploy script
├── Module/
│   └── SubModule.xml                   # Bannerlord module definition
├── src/
│   └── TrueRelations/
│       ├── TrueRelations.csproj
│       ├── SubModule.cs                # Mod entry point (Harmony init + behavior registration)
│       └── TrueRelationsBehavior.cs    # Core logic: battle/tournament relation changes
└── tests/
    └── TrueRelations.Tests/
        ├── TrueRelations.Tests.csproj
        └── TrueRelationsBehaviorTests.cs
```

## Setup & Build

### 1. Verify your game path

Open `src/TrueRelations/TrueRelations.csproj` and verify the `<GameFolder>` property
points to your Bannerlord installation:

```xml
<GameFolder>C:\Games\steamapps\common\Mount &amp; Blade II Bannerlord</GameFolder>
```

### 2. Build

```powershell
dotnet build src\TrueRelations\TrueRelations.csproj -c Release
```

### 3. Deploy

```powershell
.\deploy.ps1
```

Or with a custom game path:

```powershell
.\deploy.ps1 -GameFolder "D:\SteamLibrary\steamapps\common\Mount & Blade II Bannerlord"
```

### 4. Enable in-game

1. Launch Bannerlord
2. Go to **Mods** and enable **True Relations**
3. Start or load a campaign
4. Fight bandits, join battles, and win tournaments to see relationships evolve

## Tuning

Relation change amounts are defined as constants in `TrueRelationsBehavior.cs`:

| Constant | Default | Description |
|---|---|---|
| `BanditDefeatNotableBoost` | +1 | Per notable when defeating bandits nearby |
| `BattleAllyBoost` | +2 | Per allied lord who fought alongside you |
| `BattleEnemyPenalty` | -2 | Per enemy lord you defeated in battle |
| `TournamentWinBoost` | +3 | Per notable in the tournament town |
| `NearbyDistanceSquared` | 900 | Max detection range² (30 map units) |
