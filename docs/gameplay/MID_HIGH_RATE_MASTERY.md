# M1 — Mastery Specializations

A character-based specialization system, independent of Hermit, Codex, Forge, Rebirth and DeLevel. Open with **Shift+M** (rebind in Settings > Windows; existing Mount M and custom bindings preserved). Native game window: lifetime/daily credits, earned and unspent points, five rank rows with actual configured bonuses, next point, reset and refresh. No NPC or new item templates.

## Rules and suggested test settings

Unlock at 60. Five branches, five ranks each, only ten points in total. The build remains on the character; bonuses are inactive below the minimum or in instances. Rebirth does not grant another set of points, and DeLevel does not refund progression. The game checks the current level again on every application. No item or pet stat changes.

| Branch | Default per rank | Maximum at rank 5 | Scope |
| --- | ---: | ---: | --- |
| Offensive | +2% | +10% | Direct physical/magic player attack power vs ordinary qualified natural monsters |
| Defensive | -1% | -5% | Incoming power through PlayerObject.Attacked from qualified natural monsters (including bosses) |
| Hunting | +2% | +10% | Character EXP only on qualified monster reward, applied after ordinary EXP rate |
| Boss | +2% | +10% | Direct physical/magic player attack power vs qualified natural bosses, instead of Offensive |
| PvP | +1% | +5% | Direct player attack power vs players on non-instance maps; no player-kill credit |

Power changes are bounded percentages at the existing physical and magic attack hooks (after SkillDamage, before target Attacked and its defenses). They are not tooltip stats and do not universally alter final damage, heals, pet damage, independent DoT or separate proc paths; native defense/crit/shields still apply. Some effects derived from those main hits may naturally change. Defense affects the native Attacked path, not every separate source of HP loss. No bonus applies to safe-zone targets. Hunting does not modify weapon EXP, HuntGold, drops, skill, crafting or Companion. It does not bypass the DeLevel EXP Lock or level cap.

A point costs 200 credits, one ordinary kill = 1, one boss = 5, max 300 credits per UTC day and 2000 lifetime (at least seven UTC days by default). Eligible natural wild spawn with EXP and reward flag; no summons/pets, helpers, harvest/passive mobs, GM/event spawns, instances, safe zones or a monster more than 15 levels below character. Credit once per death to live recent nearby EXP tag owner; when the 1B party policy is enabled, active qualified party members who receive that share can gain their own credit. No automatic legacy party/AFK credit. A Taoist's existing pet tag may contribute to owner credit, without increasing the pet's stats. Credits are separate from EXP: can earn at max level or while EXP Lock is active, but no positive EXP bonus while locked. Player kills never award points; no PvP trading incentive. A cap is not an anti-bot system.

One-use server quotes for spend/reset (30 seconds, exact saved credit/build and map, server-authoritative branch and budget, 200 ms request throttle). Allocate and reset in safe zone outside instances; live non-GM/observer/bot character, no trade/craft/fishing/mount/pending actions, at least 5 seconds after combat. Reset all ranks for free every 72 hours (cooldown begins when used), retains earned credits, no other reward. Invalid saved state fails closed. If changing credits per point makes a build overspent, bonuses are suspended until natural earnings or reset restore the budget.

```ini
[Mastery]
MasteryEnabled=False
MasteryMinimumLevel=60
MasteryCreditsPerPoint=200
MasteryDailyCreditCap=300
MasteryResetHours=72
MasteryOffensivePercent=2
MasteryDefensivePercent=1
MasteryHuntingPercent=2
MasteryBossPercent=2
MasteryPvPPercent=1
```

Allowed min level 20..100 and reachable server cap; credits/point 10..5000, daily 1..5000, reset 1..720 hours, rates 0..2 per rank, PvP 0..1. No need to edit production database. Configuration invalid => Mastery OFF. OFF disables benefits and progress, preserves saved credits and ranks.

## Persistence and tests

Two new long fields on CharacterInfo (old DB default zero). MasteryCreditState = UTC day index * 10,000,000,000 + daily credits * 100,000 + lifetime credits; both counters are updated together. MasteryBuildState = last reset UTC seconds since DateTime epoch * 32768 + packed ranks (five 3-bit ranks in branch order); rank update/reset timestamp are one saved value. Do not edit these numbers manually. Validate existing DB migration and crash/restart behavior; packed values prevent logical partial state within each property, not general filesystem/DB crash guarantees.

1. Compile matching client, server and editor (.NET 10); packet IDs sorted by type name, do not mix binaries. Run MidHighRateChecks tests for progress, daily/lifetime caps, level gap, invalid state, ranks, budget, reset/clock and scaling. Check old and custom key bindings, hotkey/close/reopen, window refresh and server response. Legacy OFF unchanged.
2. Kill at level 59/60/100, mob gap 15/16, boss 5 credits, UTC reset with partial boss credit, cap 300, goal 2000. Verify natural spawn only; summon/helper/harvest/event/GM/instance, no duplicate death, pet tag, party active support/tank/inactive member. Verify rewards are non-transferable, relog/restart and allocation persistence.
3. Spend 0/1/10 points, rank 5; invalid enum, stale/replayed quote, map change, trade, combat, insufficient credits, quick request sequence; reset and cooldown, no reset from field. Configuration price changes, re-enable after OFF. DeLevel below 60 and recover; no extra points from Rebirth.
4. Quantify all four classes with equal gear: PvE ordinary vs boss (no Offensive+Boss stack), Defense incoming from natural monster vs player/pet/independent damage, PvP 0 vs +5%, SkillDamage/Forge interactions; Hunting +10% only character EXP (weapon/HuntGold unaffected), solo and party, cap/EXP lock, existing reward pathways. Start with PvP=0 if balance uncertain. No live use before migration, compile and testing.
