# W1 — Weekly Challenges

Optional account-wide weekly goals, independent of Daily Hunt Contracts, Mastery and Milestones. Default OFF. No pet or item-template changes, NPC, material, crafting recipe or new monster required.

## Player flow

Open **Shift+W** (Settings > Windows > Weekly Challenges Window; if a custom binding occupies Shift+W, assign your own). Preview the weekly profile, join in safe zone at level 40+, then hunt. One character per account, no reroll; claims and join require no trade and 5 seconds outside combat. Refresh when moving to town or after the 30-second action token expires.

| Profile | Normal kills | Bosses | Active days | Hunt Gold | Boss Gold | Days Gold | Bonus | Total |
|---|---:|---:|---|---:|---:|---:|---:|---:|
| Slayer | 600 | 3 | 3 × 25 kills | 250000 | 250000 | 150000 | 150000 | 800000 |
| BossHunter | 350 | 6 | 3 × 25 kills | 200000 | 350000 | 150000 | 150000 | 850000 |
| Pathfinder | 450 | 3 | 5 × 30 kills | 225000 | 250000 | 250000 | 150000 | 875000 |

Profiles rotate Monday 00:00 UTC in listed order, based on a continuous week number. Normal kills advance hunt and the daily threshold; bosses advance the boss counter only. Multiple kills in one day cannot earn multiple active days. All three rewards must be claimed to unlock the completion bonus. Unclaimed rewards expire at reset. UI timers are snapshots; Refresh updates. No multipliers on rewards. The starting profile depends on the calendar week, not installation date.

Natural reward-bearing spawns only, no event mobs, summons, helpers, instances, passive/harvest mobs or player kills. Character may be at most 15 levels above the mob. Credit only to the eligible, living recent tag owner in range (or eligible active party members when PartyEnabled=True). Credit to a character via owned pet tags follows existing EXP ownership, without modifying pets. Account bot flags, observers, GMs, dead characters and safe-zone progress excluded. Current level must meet minimum for credit/claim. DeLevel does not reset or duplicate weekly rewards. No automatic claim.

## MidHighRate.ini

```ini
[WeeklyChallenges]
WeeklyChallengesEnabled=False
WeeklyMinimumLevel=40
WeeklyProfiles=Slayer|600|3|3|25|250000|250000|150000|150000;BossHunter|350|6|3|25|200000|350000|150000|150000;Pathfinder|450|3|5|30|225000|250000|250000|150000
```

Profile: Key|HuntGoal|BossGoal|DaysGoal|KillsPerDay|HuntGold|BossGold|DaysGold|BonusGold. 2–12 unique profiles; level 20–100 and reachable; hunt 1–5000, boss 1–50, activity 1–7 days, kills/day 1–500, each reward 1–500000 Gold, total max 1200000 per account/week. Invalid config leaves module OFF. Changes take effect at initialization; already joined accounts retain the saved goal/reward snapshot. Minimum-level gate follows current policy. Gold payouts require exactly one Gold currency and valid balance. Measure Gold inflation before enabling.

## Files and test plan

- AccountInfo.WeeklyChallengeState (string) must migrate on a copy of the user DB; old empty accounts remain eligible. Snapshot validates field counts, bounds, date and claim consistency. Current week/future malformed records fail closed. No manual edits to live account data.
- MidHighWeeklyChallengePolicy, PlayerObject/MonsterObject partials, WeeklyChallengePackets, WeeklyChallengesDialog, keybind and connection handlers. Shared packet set changes: build matching client, server and editor together. No production migration or deployment.
- Run `dotnet run --project Tests/MidHighRateChecks/MidHighRateChecks.csproj` on .NET 10; pure policy checks added, not executed here.
- On staging: OFF unchanged; keybind collision/custom bind; join level 39/40, safe zone vs combat/trade; alt account character; eligible and level-gap monsters; pet owner, active vs inactive party, boss helpers, event/instance and repeated death; live UI/refresh, stale/replayed/wrong-character/wrong-week action; daily threshold and Monday rollover, restart/save before and after each claim; Gold overflow; bonus gate; DeLevel below min; DB backup and restart; test shutdown/crash between state and Gold save (atomic cross-object durability not proven).
- Coordinate with Daily Hunt Contracts and boss drop tests to verify combined economic reward. No additional item reward or craft integration in W1.
