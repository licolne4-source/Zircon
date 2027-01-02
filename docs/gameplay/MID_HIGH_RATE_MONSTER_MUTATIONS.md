# MM1 — Monster Mutations

Optional world-spawn variations on ordinary natural monsters only. Default OFF. No new monster definition, art, item, pet, dungeon, or database field. Each eligible natural respawn rolls once; no repeated roll when a player enters vision or RefreshStats runs. One mutation at most. Existing CustomName field and normal name colour display a prefix such as [Legendary] without editing MonsterInfo.

## Default rates

3% per eligible spawn (300 basis points); minimum monster level 35, explicitly listed map/monster pair. The following percentages are weights among mutated spawns; at default 3% they result in 0.9%, 0.75%, 0.6%, 0.6%, 0.15% of eligible spawns.

| Mutation | Weight | HP | Mechanic | EXP pool | Bonus Gold |
|---|---:|---:|---|---:|---:|
| Vampiric | 30% | 115% | Heal 8% actual direct player HP loss, max 2% own HP per hit, no resurrection | 125% | 3000 |
| Berserker | 25% | 120% | At or below 35% HP, +25% direct attack power against players | 135% | 4000 |
| Frozen | 20% | 120% | Native short Slow (200 ms action delay, about 2 seconds), at most once per 8s per mob, resistance applies, does not overwrite existing slow | 130% | 4000 |
| Explosive | 20% | 125% | At or below 35% HP, once while alive, 3×3 telegraph around recent live tag owner, 2.5 seconds to move, raw fire power ≤8% target max HP | 145% | 6000 |
| Legendary | 5% | 150% | +15% direct attack power against players | 175% | 12000 |

HP is based on the monster's current per-instance refreshed Stats (including map modifiers), bounded and noncompounding. Unmodified template. Direct-power changes take effect before native AC/MR and resistance. The blast is not a death explosion: the owner alone sees the native marker/chat; warning cancelled on death, despawn, tag/owner/map change, unsafe target or a timer more than 500 ms late. Only the warned owner in a marked safe-to-hit cell may take damage, using MR/fire resistance and native Attacked processing; no crit/reflect and no extra damage against pets or third parties. Native HP changes/defences still apply. Frozen does not paralyse or stun and extra effects are not applied to pet targets.

Only base AI 0, non-tameable, moving and attacking, rewarding, non-boss natural respawns explicitly configured in DB. Exclude event spawn definitions, manually forced spawn passes, seasonal event mobs, dungeon maps, instances, helpers, summons, pets, passive/harvest mobs and safe-zone cells. Bosses and native combat, spawn counts/timers and loot tables are unchanged. Mutation health stays with the individual in its original map; no clone/respawn farming reroll.

## Rewards

Validated living, recent, in-range direct EXP tag owner on the original map, no GM/observer/superman/flagged bot, outside safe zone, at most 15 levels above monster. Owned pet tag follows existing EXP ownership, not a pet bonus. One extra EXP multiplier on the existing monster EXP pool before cap and legacy/active party distribution; no additional EXP grant, no separate per-party mutation roll, existing level penalty applies to each recipient where enabled. One fixed Gold credit only to the same eligible tag owner's account (not multiplied, no item drop, no additional group loot). Gold credit is direct and not a new persistent payout queue; revalidate before credit. Invalid currency/balance skips Gold. Existing mastery, hunt contracts and weekly challenge hooks see one ordinary kill. Measure total economy: at default expected bonus Gold 135 per eligible spawn slain under reward conditions, before any variance.

## MidHighRate.ini

```ini
[MonsterMutations]
MonsterMutationsEnabled=False
MutationChanceBasisPoints=300
MutationMinimumMonsterLevel=35
MutationRules=
MutationWeights=30,25,20,20,5
MutationExperiencePercent=125,135,130,145,175
MutationGoldRewards=3000,4000,4000,6000,12000
```

Set MutationRules to real unique MapInfo.FileName|MonsterInfo.MonsterName pairs, separated by semicolons. Example shape only: `MAP_A|EligibleMonsterA;MAP_B|EligibleMonsterB`. No guessed DB names. Verify AI=0, non-tameable, natural rewarding respawn, positive movement/attack delay, outside safe zone; invalid or missing config leaves OFF. Chance cap 10% (1–1000 bp), min mob lvl 20–100, five positive weights 1–1000, EXP 100–200% and Gold 0–50000 per mutation. Gold 0 disables extra Gold for that tier. Nonzero Gold requires unique Gold currency definition. Read-only **Shift+V** guide shows server-configured values and whether current map is enabled; V remains minimap. If Shift+V custom binding occupied, rebind Settings > Windows. No active inputs to affect rolls or rewards.

## Tests before deployment

- Pure policy cases in `dotnet run --project Tests/MidHighRateChecks/MidHighRateChecks.csproj`: chance and weight boundaries; HP/rage/leech/burst/level caps, invalid config, no repeated attempt.
- Staging: configure one proven natural base AI=0 spawn; sample many spawns by tier, relog/reconnect/refresh Stats and verify label/HP not compounded. OFF regression (no new RNG draw), validate spawn count/timer, no event/forced/instance/dungeon/boss/tameable/helper/pet mutations.
- Direct hit vs miss, shield, resist, overkill, reflect, pet target, native poison & slow; Berserker 36%/35%; Vampiric no overheal/resurrection; Explosive telegraph and dodge, stale timer, kill before detonation, tag transfer, walk out/change map, unrelated player/pet untouched; Legendary direct attack. Test all four classes and normal boss behaviour. Mutations do not modify native monster definitions.
- EXP pool once in solo/party, inactive tag, 15/16 level gap, no added bonus on summoned/helper spawns; owner credit from pet attacks only if normal EXP tag qualifies, one Gold credit, no other drop changes, no overflow, no repeat award, measure combined reward economy. Test guide/colour/CustomName and hotkey collision. New guide packet types require matching client/server/editor build; no new DB fields. No live compile/runtime test performed here, no production deployment.
