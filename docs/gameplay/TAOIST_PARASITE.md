# Taoist Parasite / Infection rework

Server-only change. Existing MagicType, PoisonType, visual effects and spell definitions
are reused; no System.db or Users.db schema or client packet changes.

## Rules

* Primary Parasite: 6–9 ticks (skill level 0–3), one tick every two seconds.
  Each tick starts with the existing database spell power plus 25% of rolled SC,
  calculated once when the projectile lands. Poison resistance still applies on application.
* Wild non-boss monsters can die from primary and copied Parasite ticks and copied
  green poison. Their existing EXP owner is preserved and refreshed when appropriate.
  Ordinary Poison Dust remains nonlethal; bosses retain existing immunity to poison damage.
* Infection is passive: an eligible primary Parasite spreads to the nearest uninfected
  wild non-boss monsters within two cells, 1–2 successful infections per tick and
  3–6 total per original cast (total depends on Parasite level; per-tick count on
  Infection level). Copies deal 60% of the original tick for 4–5 ticks and never
  spread or explode. Own green/red Poison Dust may also spread without overriding
  existing poison. Green copies deal 60% of the original green damage; red retains
  its original effect. Neither foreign nor unrelated poisons are copied.
* Primary Parasite detonates at expiry or when its own tick kills the wild target.
  It hits wild monsters within one cell of the infected target via normal magic
  damage, including MR/physical resistance. A target killed by another attack cancels
  the remaining effect as before.
* Against players and combat pets: 35% tick damage, nonlethal tick, no Infection,
  and a single-target expiration detonation at 50% normal base explosion power
  (normal combat defenses still apply; the explosion can kill).
* Repeated casts cannot overwrite a living Parasite (including an Infection copy).
  Owner death, despawn, map change, excessive distance, or loss of attack eligibility
  cancels the effect. Do not copy effects to pets or bosses.

## Server.ini

Values are percentages (clamped to 0–1000; use 0–100 for reductions).
Defaults are used when the section is absent. Restart server after editing.

```ini
[TaoistParasite]
ParasiteSCDamagePercent=25
ParasitePvPTickPercent=35
ParasitePvPExplosionPercent=50
InfectionDamagePercent=60
```

All existing MagicInfo power, cost and cooldown settings remain relevant. No new
item, magic or database record is required.

## Manual staging verification

Run against disposable test data; use fixed SC/spell power when comparing damage.

| Case | Expected |
| --- | --- |
| Cast at normal 1 HP mob | First positive tick can kill; existing EXP/drop rules apply |
| Cast on fresh mob, no other attacker | Tick establishes owner before death; XP/drop once |
| Mob previously tagged by another player | Existing owner is never overwritten |
| Parasite level 0 / 3 | Exactly 6 / 9 ticks absent early death; 12 / 18 seconds |
| Infection level 0 / 3 | 1 / 2 copies per nonfinal tick; 4 / 5 copy ticks |
| Dense pack | At most 3–6 total successful copies per cast, nearest first; no grandchildren |
| Spread target already poisoned | Existing same-type effects unchanged |
| Source has another Taoist's poison or a stun | No transfer of foreign poisons or unrelated status |
| Boss / pet / guard | No copy onto these; boss tick immunity preserved |
| Player in allowed PvP | 35% tick damage before rounding, HP floor 1; single-target explosion |
| Change attack mode or enter safe zone in PvP | No further ticks or explosion if attack no longer allowed |
| Owner dies/logs out/teleports/out of range | No subsequent damage or spread |
| Target moves away from Taoist before detonation | Explosion centred on target, not Taoist |
| Target killed by primary tick | One explosion; no second delayed explosion |
| Target killed by another attack | No detonation; poison cleared |
| Invincible target / poison resistance | Existing immunity/resistance behavior respected |
| Taoist without Infection | Primary effect and explosion only |
| Recast before expiry | No timer refresh, duplicate poison or extra spread budget |
| Other poison types | Existing nonlethal/boss rules and unrelated spells unchanged |

## Separate feature branches

This change targets master. The unmerged `feature/spell-upgrade-3-6` branch adds
`Poison.DamageSpell` and `Poison.DamageMagic` and modifies Infection and the poison
damage path; integration requires resolving those overlaps and assigning the correct
spell identity to primary Parasite and copied Infection damage so upgrade multipliers
apply once. Do not assume both feature branches are already integrated.
