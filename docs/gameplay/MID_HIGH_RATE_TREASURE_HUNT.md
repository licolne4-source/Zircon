# TH1 — Treasure Hunt

Optional exploration system using existing map Area regions. No new item template, map, NPC, pet or crafting recipe. Default OFF. Initial implementation uses a virtual treasure search and fixed Gold, not a physical chest or a spawned guardian.

## Player flow

Open **Shift+T** (Settings > Windows > Treasure Hunt Window). If a custom key occupies Shift+T, bind manually; T and Ctrl+T still trade. At character level 40+, start in a safe zone when not fighting (5 s), trading, fishing or crafting. One randomly assigned route per account per UTC day (00:00 UTC reset), bound to the starting character; no abandon/reroll. Hunter XP and level are account-wide and persist through expiry. A route has consecutive clues on distinct eligible maps. The window shows the map name and administrator-written landmark clue, not secret region coordinates. Travel there, use Refresh to obtain a 30-second action token, then Search in the area. Wrong tiles do not advance. On final clue, return to a safe zone and Refresh/Claim once before reset. Search requires outside safe zone and real server-side cell membership. Dead, observer, GM, superman, flagged bot, instance and out-of-level players cannot advance. No damage/kill requirement, no automatic teleport, no changes to drop tables.

| Rarity | Hunter unlock | Maps/clues | Gold | Hunter XP | Weight |
|---|---:|---:|---:|---:|---:|
| Common | 1 | 2 | 75000 | 30 | 55 |
| Rare | 4 | 3 | 110000 | 40 | 27 |
| Epic | 8 | 3 | 170000 | 50 | 12 |
| Legendary | 12 | 4 | 250000 | 70 | 5 |
| Mythic | 16 | 5 | 375000 | 100 | 1 |

Hunter levels 1–20, 100 XP per promotion, lifetime cap 1900. Hunter level unlocks rarity rather than combat stats. Rarity weights are normalized over unlocked, available tiers; 55/27/12/5/1 percent only when all five tiers are available. At least two eligible distinct maps required; tiers with too few maps are excluded. Gold and XP snapshots lock on acceptance; expiry discards the unclaimed rewards only. Rewards are not multiplied. Hunter XP is separate from EXP, Mastery and Daily/Weekly contracts. No automatic payout, no item dependency. Lifetime XP is awarded only on successful claim.

## MidHighRate.ini

```ini
[TreasureHunt]
TreasureHuntEnabled=False
TreasureMinimumLevel=40
TreasureSiteRules=
TreasureGoldRewards=75000,110000,170000,250000,375000
TreasureXPRewards=30,40,50,70,100
```

Set TreasureSiteRules to semicolon-delimited rules: exact MapInfo.FileName|unique MapRegion.Description|human landmark clue. Example shape only (not actual DB names): `MAP_A|Ruined tower survey area|Find the ruined tower near the old stone wall;MAP_B|Bridge survey area|Look for a narrow bridge beside the winding river`. Replace with real records. Configure 5+ distinct, reachable world maps with Area regions (small enough to make exploration meaningful) available at intended player levels. Map minimum/maximum levels checked at start and search; no forced map loading at startup. Invalid, missing, duplicate or empty non-Area definitions disable the system. Physical walkability, accessibility, non-safe-zone cells and hint correctness must be verified manually on DB copy; definition validation cannot prove that a map file is installed or route is playable. Do not remove/reassign configured region identities during a day; a missing active site causes the route to stop until reset. Keep Gold economy, map accessibility and route duration under review. Values are independently configurable, 1–500000 Gold/day and 1–200 Hunter XP/route, nondecreasing by rarity.

## Implementation and tests

AccountInfo.TreasureHuntState (string) stores lifetime XP, day, character, tier, ordered region IDs, step, reward snapshot and claim flag together. Request/response packets use server-only target identity, 30-second one-use token, 250 ms throttle, state/map/day binding, authoritative cell check. Claim sets snapshot before Gold credit; atomic persistence of two DB objects on crash is not proven. Matching client/server/editor build required (packet reflection ordering), backup and migration on a copy of user DB. System OFF does not create data or advance existing routes.

- Run `dotnet run --project Tests/MidHighRateChecks/MidHighRateChecks.csproj` on .NET 10; policy checks added.
- Staging: confirm old account blank field and OFF regression; custom keybind and T/Ctrl+T unchanged; actual sites on each map outside safe zones and available at level boundaries; two-map common / five-map mythic; random no repeats on the same route; correct map and region, wrong tile, instance, safe zone, invalid/removed region, lower level after DeLevel, dead/GM/observer/bot; no map auto-load, no forced movement.
- Start/claim in town; action quote stale/map change/day rollover/replay; same account alt, another account, relog/restart and XP retention; fixed Gold and XP cap; changed reward configuration keeps accepted snapshot; balance overflow; crash between state and Gold save; audit daily and weekly combined Gold.
- UI layout, clue wrap, refresh, claim, server restart and rollback. No runtime test or production DB migration in this change.

TH2 proposal only: optional guardian encounter (requires tested spawn ownership, no duplicate native rewards and safe cleanup) and physical treasure-map items/crafting, deferred rather than modifying existing item/monster definitions.
