# Stage 5B — optional boss encounter mechanics

Adds individual mechanics to the stage 5A explicitly configured natural world boss profiles. No replacement of existing AI, pet stats, item stats, ordinary boss loot or progression. No new packets/art or actual DB rows. Defaults to OFF. Native combat and cooldowns continue normally.

## Activation (test environment only)

```ini
[BossSystem]
BossEnabled=False
BossMechanicsEnabled=False
BossMechanicRules=
```

Use existing valid 5A BossRules first; then explicitly opt in specific monster/map pairs in BossMechanicRules (semicolon-separated). Example names below are placeholders, not actual DB rows:

```ini
BossEnabled=True
BossRules=Example Regional Boss|ExampleMap|Regional||0;Example Raid Boss|RaidMap|Raid||0
BossMechanicsEnabled=True
BossMechanicRules=Example Regional Boss|ExampleMap|GroundStrike,Barrier|;Example Raid Boss|RaidMap|GroundStrike,Barrier,Adds|Boss Encounter Guardian
```

Each row: MonsterName|MapFileName|comma-separated mechanics|HelperMonsterName. Names case insensitive, exact after trimming. Valid flags: GroundStrike, Barrier, Adds. Helper required only for Adds. Unknown/duplicate flags, numeric flags, duplicate boss/map, no base profile or invalid helper disable all of 5B without disabling 5A. Empty configuration is a no-op. Restart the test server after edits. For rollback set BossMechanicsEnabled=False and restart.

## Mechanics

| Mechanic | Phase | Regional | Elite | Raid |
| --- | --- | --- | --- | --- |
| Ground strike | 2+ | 8% max player HP raw, 18s cast interval | 12%, 16s | 16%, 14s |
| Barrier | 2+ once/spawn | 40% direct damage reduction for 7s | same | same |
| Adds | 3 once/spawn | up to 2 | up to 3 | up to 4 |

* Phase activation follows 5A 70% / 35% HP thresholds and 2s warning. Effects only run with a live, nearby, tagged encounter owner; phase flags do not reset on heal/disengage. Sudden phase skip can activate both one-shot mechanics.
* Ground strike: fixed 3×3 square centered on an eligible participant within 8 tiles (prefer actual target or pet owner). Native FireWallSmoke floor effect (3500ms) on every walkable, non-safe, non-transition tile; only the warned owner and group members are eligible to take the strike. Move off the marked tiles before impact. One pending warning per boss. Native BurningFireExplode at center on impact. Resolution checks map, original owner, current group, alive/visible player, distance, exact marked tile and safe zone; cancelled when inactive or >500ms late. No new stun, poison, crit, reflection or life steal added. Damage is percentage of each player's maximum HP BEFORE magical defence, fire resistance and native player damage modifiers, so final HP loss can be lower or zero (or increased by vulnerabilities); not a guaranteed percent of HP. Does not directly damage pets. Test marker visibility in actual client, network delays and blocked tiles; existing effect may be visually similar to other spells.
* Barrier: once per spawn, reduces direct positive damage after normal crit and MagicShield reduction, before superior shield/HP; cannot make a positive hit become zero. Does not block damage-over-time paths that bypass Attacked(), does not grant invincibility, announced in system chat. Existing boss native shields stay unchanged.
* Adds: one bounded wave, radius 2–3 around boss, no blocking/safe/transition cells, fewer or zero if no legal tile. Temporary helper objects are independent from native boss MinionList, use generic AI, attack only originally eligible active participants or their pets, check ownership and expiry again on delayed hit. Despawn on death/despawn of boss, inactive encounter, owner transfer or after 30s when processed. No legacy EXP, gold, loot, normal MONSTERDIE event, vengeance or damage/kill milestone credit; no mid/high party activity credit. Ordinary combat still can train native skills or trigger unrelated external/custom systems, which need auditing before enabling.

## Helper template (create only in test DB)

Suggested unique MonsterInfo.MonsterName: Boss Encounter Guardian. Use a valid existing image and tested low HP / DC / AC / MR appropriate to the encounter. AI=0 (or 15), IsBoss=False, CanTame=False, Experience=0, positive Health/MoveDelay/AttackDelay; no DropInfo, RespawnInfo, MonsterEventTrigger or QuestTaskMonsterDetails associations. Do not reuse a reward-bearing monster. Use ordinary flags and modest attack stats; template is validated at initialization and at summon. No new DB schema needed for 5B. Future crafting uses original 5A optional boss material; guardians never provide materials.

## Build and test gate

1. Build matched .NET 10 server/client; run `dotnet run --project Tests/MidHighRateChecks/MidHighRateChecks.csproj`. Pure tests: parsing, rule separation, duplicate and invalid flags, damage/cooldown/count, bounded tile geometry, expiry, one-shot phase behavior. These checks do not substitute for runtime combat tests.
2. On DB copy: 5B OFF, empty config, invalid helper, wrong map/invalid profiles, enable one mechanic at a time; ordinary boss and pets unaffected. No DB changes until manually adding test template.
3. Ground strike: stay vs move, edge/wall/safe/transition, disconnect, death, group join/leave, changed tag, simultaneous encounters, high tick delay, normal evasion/MR/resistance, no double impact. Check floor marker and sound on the client.
4. Barrier: measure identical physical and magic hits before/during/after, tiny hit, poison/DoT, native shields, skipped phase, healing and respawn. Verify 7s expiry, no permanent buff or duplicate shield.
5. Adds: each tier, blocked cells, simultaneous deaths, boss death/despawn, 30s expiry, tag transfer/disconnect, safe-zone and unrelated players, delayed hit after expiry, helper kill by pet or player. Audit reward counters (EXP, gold, drops, quest, guild, bestiary, achievements, party and skill training), respawn counts, no leaked active objects or native minions modified.
6. Compare equal gear Warrior/Wizard/Taoist/Assassin solo, duo and party. Record deaths, raw/actual damage, time-to-kill, resources, frame/tick time. Adjust values only after measurements; avoid global nerfs to a class or pet.
7. Do not merge or deploy before build, migration tests of previous stages and closed playtest.
