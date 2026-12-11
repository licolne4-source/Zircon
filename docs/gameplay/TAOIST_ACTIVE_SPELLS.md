# Taoist active spells: Celestial Rift and Spirit Sanctuary

Two new manually cast spells, not toggles. They do not require or depend on the
existing poison, pet or Astral Echo mechanics. Both use the normal server mana,
cast timing and cooldown checks, existing spell animations and known effect art.

## Celestial Rift (offensive)

Aim at a valid map tile within ordinary magic range and cast.
A visible holy marker appears at that tile. After one second the marked
5x5 area (Chebyshev radius 2) erupts. The impact stays on the marked tile;
moving out of the area avoids the hit. The spell cancels the impact if the
caster dies, changes map or leaves ordinary cast range before release.

- At most five attempted targets, selected nearest to the marked tile (stable
  object ID breaks ties), of which at most two may be players/player-owned pets.
- The inner 3x3 area receives full raw spell power; the outer ring receives 65%.
- Raw spell power is a fresh rolled SC times the MagicInfo power percentage
  (clamped to 0–300%). PvP targets receive 45% of that raw power, multiplied by
  the inner/outer area factor. Normal holy element bonuses, resistance, MR,
  attack mode, safe zone, critical, shield and monster reward rules still apply.
  Targets must be within ordinary caster range when the rift erupts.
- No explicit new poison/debuff. Normal engine on-hit rules remain active.
  Astral Echo does not charge from this spell. Training occurs once per
  successful casting, not for each affected target.
- One paid cast, one delayed impact; no repeated damage pulses.

### MagicInfo suggested values

| Field | Value |
| --- | --- |
| Name | Celestial Rift |
| Magic | CelestialRift (354) |
| RequiredClass | Taoist |
| School | Holy |
| Property | Active |
| MinBasePower / MaxBasePower | 140 / 140 |
| MinLevelPower / MaxLevelPower | 90 / 90 |
| BaseCost / LevelCost | 30 / 30 |
| Delay | 7000 |
| NeedLevel1 / 2 / 3 | 90 / 100 / 110 (adjust for your progression) |
| Experience1 / 2 / 3 | 100 / 200 / 300 |
| Icon | Copy a valid Holy Taoist skill icon from your System.db |
| Description | Mark a location, then unleash holy energy against up to five enemies. |

| Rank | Inner raw power | Outer raw power | MP |
| --- | ---: | ---: | ---: |
| 0 | 140% SC | 91% SC | 30 |
| 1 | 170% SC | 110.5% SC | 40 |
| 2 | 200% SC | 130% SC | 50 |
| 3 | 230% SC | 149.5% SC | 60 |

Power is integer-rounded in game. Raw power is not the final damage; the
existing combat pipeline then calculates element, defenses and other modifiers.

## Spirit Sanctuary (defensive)

Cast on yourself: after 250 ms, the caster and up to three nearby living
group members in radius 3 receive a protective buff for 8 seconds.
No target selection is needed. It protects against direct player and monster
attacks, not poison ticks or environmental HP loss. Against players and
player-owned pets the reduction is halved using integer percentages.

- Does not stack with itself. A weaker Sanctuary cannot replace a stronger
  unexpired one. Equal/stronger casts refresh the duration.
- Works with other shields using the normal incoming-damage order, but attacks
  explicitly bypassing shields also bypass Sanctuary.
- Buff is temporary, disappears on expiry, death, logout, or successful hostile
  Purification. Leaving the group after the ability lands does not remove a
  currently applied short buff.
- Recipients see an existing-art protection effect and a buff icon with the
  actual percentage and remaining duration. The caster trains once per cast.

### MagicInfo suggested values

| Field | Value |
| --- | --- |
| Name | Spirit Sanctuary |
| Magic | SpiritSanctuary (355) |
| RequiredClass | Taoist |
| School | Active |
| Property | Active |
| MinBasePower / MaxBasePower | 15 / 15 |
| MinLevelPower / MaxLevelPower | 15 / 15 |
| BaseCost / LevelCost | 40 / 30 |
| Delay | 35000 |
| NeedLevel1 / 2 / 3 | 85 / 95 / 105 (adjust for your progression) |
| Experience1 / 2 / 3 | 100 / 200 / 300 |
| Icon | Copy a valid defensive Taoist icon from your System.db |
| Description | Protect yourself and nearby group members from direct damage for eight seconds. |

| Rank | PvE reduction | PvP reduction | MP |
| --- | ---: | ---: | ---: |
| 0 | 15% | 7% | 40 |
| 1 | 20% | 10% | 50 |
| 2 | 25% | 12% | 60 |
| 3 | 30% | 15% | 70 |

Power is configurable in MagicInfo and capped at 50% PvE / 25% PvP.
The same existing BuffInfo.Extra field carries the applied percentage to clients.
No new persisted schema fields or packet classes are needed for these two spells.

## Learning and deployment

Create both MagicInfo records in the updated server editor, then optionally
create two ItemInfo Book records named Celestial Rift and Spirit Sanctuary.
For every book, use the relevant actual **MagicInfo.Index** as ItemInfo.Shape,
not the enum number 354/355 unless that also happens to be the DB-assigned index.
Use Taoist as RequiredClass and suitable level, icon, durability and drop rules.

Save and distribute System.db to client; use matching LibraryCore, ServerLibrary,
server/editor and client builds. Earlier commits on this branch already add a
packet class, so old clients cannot be mixed with updated server. No new
art libraries or external resources required.

## Manual staging tests

| Scenario | Expected |
| --- | --- |
| Aim valid tile and cast Rift | Marker, one-second delay, burst at original tile |
| Invalid tile or too far | Rejected before scheduling or consuming MP |
| Caster dies/teleports/out of cast range before impact | No burst damage |
| Target moves out/in before impact | Exactly targets present at impact are considered |
| Six eligible mobs on marked tiles | At most five nearest targeted |
| Inner and outer tiles with fixed SC | Inner 100% and outer 65% raw spell power |
| Three players + pet + mobs | At most 2 PvP-classified targets and 5 total, existing attack modes apply |
| Ordinary player in safe zone | No PvP hit |
| Sanctuary solo | Only caster receives 8-second buff |
| Group with four nearby allies and one distant ally | Self + 3 nearest valid members; distant/dead players excluded |
| Fixed 1000 incoming damage, rank 3 Sanctuary | 700 PvE or 850 PvP damage before any subsequent shield absorption |
| Ignore-shield attack / poison tick | No Sanctuary reduction |
| Weaker second cast | Stronger active buff not replaced |
| Equal/stronger cast | Refresh, no additive stacking |
| Hostile Purification, death, logout, expiry | Buff removed |
| Client spell key, target position, animation, buff icon and tooltip | Normal input, server-authoritative results and visible effects |
| Other spells, existing toggles, skills and shields | Unchanged behavior |

Build and test both client and server on a disposable DB first.
The separate unmerged Spell Upgrade branch changes PlayerObject combat paths;
resolve those overlaps during integration.
