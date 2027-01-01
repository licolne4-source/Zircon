# Boss System — stage 5A (opt-in world-boss pilot)

## Decisions
Existing boss AIs and all DB stat/drop records stay intact. The pilot affects **only named monster/map pairs** selected by the administrator. The three tiers are assigned per spawn profile, not recalculated per party size, and do not enforce a minimum party or level difference. Solo is still allowed where a player can legitimately survive. Pet stats/AI, player class spell strengths, base item stats, base loot and existing EXP rates are unchanged.

| Tier | Suggested audience | HP (% after existing map/buff/growth/vengeance math) | Phase 1 power | Phase 2 power | Phase 3 power |
|---|---|---:|---:|---:|---:|
| Regional | Solo / duo | 100% | 100% | 105% | 110% |
| Elite | Duo / 2–3 | 125% | 105% | 115% | 125% |
| Raid | 3–5+ | 150% | 110% | 125% | 140% |

Phase 1 begins at spawn; phase 2 at <=70% HP; phase 3 at <=35% HP. A 2-second system-chat warning precedes each increase. Phases do not go backward on regen. If the boss loses both thresholds rapidly, higher phase supersedes pending phase. Death skips pending escalation. Attack percentages are **power before native AC/MR, resistance, crit and shield calculations**, only for the common `MonsterObject.Attack(MapObject,int,Element)` pipeline. Custom boss attacks that bypass this function, direct poison/DoT, and special direct-damage effects are intentionally not scaled. Existing boss attacks still run on their own schedules. No new area attacks, teleport-to-player, invulnerable phase or hard enrage timer in this version. Individual boss telegraphs/ground markers and attack-specific balancing need the next stage on the test client.

## Configuration (.\\MidHighRate.ini, test only)

```ini
[BossSystem]
BossEnabled=False
BossPursuitEnabled=False
BossPursuitTrace=False
BossBonusLootEnabled=False
BossRules=
```

All opt-in switches are OFF by default. Choose actual `MonsterInfo.MonsterName` and `MapInfo.FileName` directly from the test DB; each needs an exact (case-insensitive) unique record. Do not copy placeholder names. Syntax, one line with semicolon separators:

```ini
BossRules=TEST_BOSS_NAME|TEST_MAP_FILENAME|Regional||0;ANOTHER_BOSS|ANOTHER_MAP|Elite|Boss Forge Crest|20
```

Fields = MonsterName | MapFileName | Tier | bonus ItemName (blank if disabled) | chance integer 0..100. Use Regional, Elite, Raid (not numeric). Duplicate pair, invalid tier/chance, missing/duplicate DB record, tameable or nonboss template, guard/castle AI, or invalid material disables the complete module at startup. Empty rule list affects no monsters. Configure one test boss at a time; when ready set BossEnabled=True, then optionally BossPursuitEnabled=True, BossBonusLootEnabled=True. Restart test environment to bind settings; no live schema change.

Eligibility also requires a normal world respawn (SpawnInfo on same non-instance map), not pet, minion, harvest/passive or event mob. Instance/script/admin-spawned and tameable bosses are intentionally outside pilot. Profile binds per spawn, phases are in-memory and reset on next normal respawn. Config per exact map avoids applying a profile to unrelated variants of same boss. If a custom AI overrides RefreshStats or Attack and skips base, its affected stat/attack path needs a separate audit.

## Safe-spot pursuit
Base MoveTo uses native greedy walking. On an opted-in boss only, after three movable attempts without reducing distance to the same stationary legal player/pet target, try a bounded local eight-direction search (radius 12 cells, <=256 visited walkable cells, at most once per 4 seconds per boss). Follow only legal adjacent Walk steps with live blockers, no teleport, no transitions, no new safe-zone traversal, no CC bypass, no speed changes and no automatic invulnerability or instant healing. Target movement or invalid context invalidates cached route; the normal AI resumes whenever search is unavailable. BossPursuitTrace optionally logs a failed bounded search at most every 30 seconds; this is a geometry-review signal, not proof of an exploit. Legitimate Wizard kiting and Taoist/Warrior/Assassin mechanics remain possible. A genuinely unreachable boss is not force-reset in this version; inspect flagged geometry and custom AI before adding a leash.

## Bonus loot
Use one unique noncurrency stackable Ore or Consumable ItemInfo per desired material: CanDrop=True, ItemEffect=None, StackSize > 1, no intrinsic stats. Suggested new DB names (not auto-created) are:

| Tier | Suggested material | Initial bonus chance per kill |
|---|---|---:|
| Regional | Boss Forge Fragment | 10% |
| Elite | Boss Forge Crest | 20% |
| Raid | Boss Forge Seal | 35% |

Use these in future crafting recipes for higher grade Forge stones (Normal/Rare/Epic/Legendary); no recipe or stone quality change now. One independent RNG roll after normal YieldReward, once per profiled real death even if the Drop/YieldReward path is re-entered. No per-party multiplication, DropRate/Fortune bonus, automatic currency or guaranteed free inventory grant. Requires valid living non-GM EXPOwner, active legacy tag timer, same map within min(12, Config.MaxViewRange), not in safe zone, not ItemBot/GoldBot. This pilot uses the existing first-tag owner policy, not a new damage-credit or personal reward distribution. Success gives one temporary native floor item with usual ownership, pickup and group-loot behavior; a missing/invalid template or failed spawn never gives a second roll. Existing boss drop tables, loot, quests and gold untouched. No new DB templates, spawn changes, or drops installed in production.

## Test gate
1. Build on .NET 10; run `dotnet run --project Tests/MidHighRateChecks/MidHighRateChecks.csproj`. Pure policy checks cover tiers, phase thresholds, overflow, parser, exact probability, duplicate attempts, path around wall, unreachable/adjacent/far target and bounded search.
2. On DB copy: OFF and empty rules leave existing mobs, boss stats, EXP/loot and AI equivalent. Test invalid/duplicate rows; wrong map; natural spawn, pet/minion, event and instance exclusion.
3. For each tier, verify full HP at spawn, no HP compounding on RefreshStats, 70/35 boundaries including big hit, healing, death, respawn, delayed attack after death, map change and custom AI attacks. Capture actual DPS and incoming damage (not just power).
4. Pursuit OFF then ON: stationary obstacle, temporary live blocker, rooted/slowed/chain/fear, legal kite with moving Wizard, target changes, sealed obstacle, safe zone/doorway and map edges. Boss must not teleport, cross transitions, ignore CC or move faster. Check trace throttling and CPU with multiple bosses.
5. Bonus loot OFF/ON, 0/10/20/35/100% test profiles, exact material and one physical item, full inventory, competing party members, relog, disconnect, owner out of range/dead/expired tag and bot flags, duplicate reward entry, no duplicate rolls. Verify legacy drop counts separately. Test at least 1000 kills in harness or test simulation for measured probabilities, no production farming to test.
6. Compare equal gear Warrior/Wizard/Taoist/Assassin against regional, elite and raid, solo/duo/group. Record time-to-kill, death rate, HP consumption, resource usage and loot/h. Target balanced role differences rather than one strict universal solo limit.
7. Only then add individual phases (telegraphed ground attacks, summoning, shield/counter windows), hard pathing/leash reset where proven necessary, and an encounter contribution system for group rewards. No production deployment until accepted.


## Stage 5B follow-up
The optional individual mechanics described in step 7 are now implemented separately in [Boss encounter mechanics](MID_HIGH_RATE_BOSS_MECHANICS.md), disabled by default. Stage 5A's hard pathing and group reward contribution work remain test-gated.
