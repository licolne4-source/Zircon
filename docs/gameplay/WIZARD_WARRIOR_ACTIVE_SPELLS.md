# Wizard and Warrior: Arcane Lance and Iron Reprisal

Two new active single-target spells. Neither is a toggle or an additional
passive proc. No new persisted DB fields, packet classes or art files.
Existing attack pipelines handle damage, defenses, resistances, crits,
normal on-hit effects, XP/drop attribution and one training event per hit.

## Arcane Lance (Wizard)

Select an enemy within ordinary magic range (10 tiles). One lightning hit
lands after 600 ms. Distance is evaluated at impact: moving away can
increase the raw power, but leaving magic range cancels the hit. Distance is
Chebyshev distance, like other Zircon range checks. The target must still
be attackable and on the same map. It cannot change target or chain.

Raw power = rolled MC × MagicInfo power percentage × range factor.
The range factors are 60% at 0–3 tiles, 100% at 4–6 and 140% at 7–10.
Players and player-owned pets receive 45% of that raw power (before ordinary
elemental bonuses, defenses and other combat modifiers).
MagicInfo power is clamped to 0–250%.

## Iron Reprisal (Warrior)

Aim at an adjacent enemy (including diagonal) and cast. A single physical
attack occurs after 350 ms if the opponent is still adjacent. No dash,
pull, guaranteed hit or defense bypass. Current HP is sampled at impact.

Raw power = rolled DC × (MagicInfo power percentage + bonus) / 100.
Bonus is 80 × the missing HP fraction, capped at 60 percentage points.
Players and player-owned pets receive 50% of raw power, before ordinary
physical defenses, elements and other modifiers. MagicInfo power is
clamped to 0–240%; total multiplier never exceeds 300%.

Both abilities reject an invalid target before consuming MP, apply the
standard paid cast/cooldown and use one delayed attack. At impact they
recheck life, map, attack permission, class/skill validity and range.
Damage-redirection proxy monsters (Doll and BlockingObject) are excluded:
target the actual enemy instead. This prevents a proxy from bypassing the
distance or PvP checks. No extra stuns, shields, poisons, or auto-executions
are introduced; ordinary gear passives still apply.

## MagicInfo entries (suggested balance)

| Field | Arcane Lance | Iron Reprisal |
| --- | --- | --- |
| Name | Arcane Lance | Iron Reprisal |
| Magic | ArcaneLance (248) | IronReprisal (138) |
| RequiredClass | Wizard | Warrior |
| School | Lightning | Physical |
| Property | Active | Active |
| MinBasePower / MaxBasePower | 140 / 140 | 120 / 120 |
| MinLevelPower / MaxLevelPower | 60 / 60 | 60 / 60 |
| BaseCost / LevelCost | 35 / 30 | 25 / 15 |
| Delay | 8000 | 10000 |
| NeedLevel1 / 2 / 3 | 85 / 95 / 105 | 85 / 95 / 105 |
| Experience1 / 2 / 3 | 100 / 200 / 300 | 100 / 200 / 300 |
| Icon | Copy an existing valid Lightning icon | Copy an existing valid physical skill icon |
| Description | Lightning lance that gains power with distance. | Retaliatory strike that gains power as your HP falls. |

| Rank | Lance at 1–3 / 4–6 / 7–10 (PvE raw % MC) | Reprisal at 100 / 75 / 50 / 25% HP (PvE raw % DC) |
| --- | --- | --- |
| 0 | 84 / 140 / 196 | 120 / 140 / 160 / 180 |
| 1 | 96 / 160 / 224 | 140 / 160 / 180 / 200 |
| 2 | 108 / 180 / 252 | 160 / 180 / 200 / 220 |
| 3 | 120 / 200 / 280 | 180 / 200 / 220 / 240 |

These are pre-defense percentages, not guaranteed final damage. Adjust
the MagicInfo power, cost, required levels and cooldown for your server.

## Learning and deployment

Create both MagicInfo records in the updated editor. Optionally add
ItemInfo books named exactly 'Arcane Lance' and 'Iron Reprisal'. Set
ItemType to Book, appropriate RequiredClass and RequiredLevel, and Shape
to the actual MagicInfo.Index (not the magic enum value except if they
coincidentally match). Distribute the updated System.db and matching
LibraryCore, server/editor and client builds. Existing lightning and
physical effects are reused; two appended Effect values identify impacts.
Earlier commits on this branch add a packet, so do not mix client/server
versions.

## Test checklist

- Correct class can learn/cast; the other classes cannot.
- Spell key and book work; no toggle or queued next-attack mode.
- Invalid/null target, out-of-range target, wrong PvP mode or protected target
  rejected server-side before MP/cooldown. Delayed cast cannot bypass checks.
- Cast on a valid target; leave range, change map, die, or enter a safe
  zone before impact: no damage to an invalid target. Paid cast not refunded.
- Lance: fixed MC 1000, rank 3, 0 MR/resistance and other bonuses: expected
  pre-defense 1200, 2000, 2800 at 3, 6, 10 tiles. At 4 and 7 tiles the
  factor switches. PvP raw 540, 900, 1260.
- Reprisal: fixed DC 1000, rank 3, HP 100/75/50/25/1%: expected raw
  1800/2000/2200/2400/2400; PvP raw 900/1000/1100/1200/1200.
- Reprisal samples HP at impact; heal during wind-up to reduce bonus.
- Reprisal misses if normal accuracy/defenses dictate. Lance uses MR and
  lightning resistance; both obey ordinary shield and crit handling.
- One paid cast, one hit, one skill XP event on successful damage. No
  additional hit or chain. Player-owned pets use PvP raw scaling.
- Proxy targets rejected. Inspect cast and impact FX with matched clients.
- Existing spell training, Taoist spells, Massacre and normal attacks unchanged.

No .NET SDK was available in the editing environment; perform full build
and staging tests before deploying.
