# Assassin Massacre rework

The previous implementation appended Massacre to the shared attack type list
and queued normal physical attacks against neighbors. Those kills invoked the
same passive again, and the overkill damage could be amplified by subsequent
combat bonuses. It could propagate across a map.

## New behavior

- Keep Massacre as the original learned passive (MagicType 439). A positive
  primary direct physical attack that overkills a normal wild monster can
  trigger it. Secondary Flame Splash hits, Massacre hits, PvP targets, pets,
  bosses and invincible monsters cannot trigger the wave.
- After 600 ms, one wave hits at most three nearby eligible monsters by default.
  The center is the original kill tile; targets are selected nearest first at
  the time of impact, with ObjectID as a stable tiebreaker.
- The wave must stay near the Assassin: the caster must remain within two
  tiles of the original kill, on the same map, alive. Each hit is validated
  again, including attack eligibility and range.
- Default per-caster cooldown is two seconds, even if the wave finds no target.
- Wave damage is derived from the existing MagicInfo overkill percentage,
  clamped to 0–100%, then capped at 100% of rolled DC by default. Normal target
  AC and physical resistance apply.
- Per target the final base monster combat damage is additionally limited to
  35% of its maximum HP by default, after shields. It can finish wounded
  monsters but cannot individually kill a full-health normal monster.
  The original attack already included rebirth/red-poison bonuses; the splash
  does not multiply them again and cannot roll a critical.
- Wave damage uses the normal monster hit/death and reward path, never
  Player.Attack. It does not invoke additional physical lifesteal, item wear,
  generic status-effect rolls or AttackCompletePassive. Therefore no recursive
  Massacre chain or copied attack skill list exists. Other independent monster
  mechanics remain as before.
- Skill experience is gained once per wave dealing positive damage.

## Server.ini

No new MagicInfo or item is necessary. Keep existing Massacre record and book.
The existing MagicInfo.GetPower value remains the overkill percentage.
Defaults apply if the following section is absent.

```ini
[AssassinMassacre]
MassacreRadius=1
MassacreMaxTargets=3
MassacreCooldownMs=2000
MassacreMaxDamagePercentOfDC=100
MassacreMaxTargetHPPercent=35
```

Safety clamps: radius 1–2, targets 1–5, cooldown 500–30000 ms, DC cap 0–300%,
HP cap 1–50%. A DC cap of 0 disables the damage proc. These limits prevent
accidentally restoring the whole-map cascade even with aggressive settings.

Example: 10,000 overkill, 60% MagicInfo power, 2,000 rolled DC, 100% DC cap,
target has 5,000 max HP. Raw power is min(6,000,2,000) = 2,000. After AC and
resistance, the final splash is at most 1,750 (35% of target max HP).
With 1,000 current HP it may kill the target, but that kill cannot trigger
a second wave. Existing shields may reduce/absorb damage further.

## Staging checks

| Scenario | Expected |
| --- | --- |
| Kill mob with no overkill (HP exactly 0) | No wave |
| Primary overkill in dense pack | One delayed wave, maximum 3 targets at default settings |
| Wave kills three wounded mobs | No new Massacre actions |
| High rebirth/critical, huge overkill, weak neighbors | Damage clamped by DC and per-target max HP; no second crit/rebirth bonus |
| Same original attack has shared AoE skill list | List remains unchanged; secondary kills do not trigger |
| Multiple primary kills in same time window | At most one wave per cooldown per caster |
| Two Assassins | Independent cooldowns |
| Boss, player, summon/pet or invincible target | Not eligible as source or wave victim |
| Target moves out of source radius | Not hit at impact |
| Caster dies, teleports, runs away before wave | Wave canceled |
| High AC/resistance, shields | Normal damage reduction/absorption applies |
| Kill via wave | Ordinary monster EXP/drop ownership; one skill training per successful wave |
| Other melee classes, Flame Splash, Karma, Shuriken | Ordinary physical attack branch unchanged |

Build ServerLibrary and the actual server host. No client or protocol change
in this commit. The branch also contains earlier client changes, so deploy
matching builds when adopting the entire branch. The unmerged Spell Upgrade
branch touches PlayerObject.Attack; merge and reevaluate the balance together.
