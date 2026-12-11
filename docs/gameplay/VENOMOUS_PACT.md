# Venomous Pact (Taoist toggle)

A learnable, persistent toggle for PvE poison builds. Press its assigned spell key
once to enable and again to disable; no target or repeated casting required.
The normal MagicToggle packet is reused and the server is authoritative.
The client shows a green quickbar border and an ON/OFF chat hint.
The preference is saved per character (off by default for existing/new characters).
The toggle survives reconnect and death; a dead owner cannot enhance ticks.

## Mechanics
- Only the Taoist's own Green (including normal Poison Dust) and Parasite ticks,
  including Infection copies, can be enhanced. The bonus is applied once at tick
  time, never to the stored poison value and never to the explosion.
- The bonus uses the toggle spell's MagicInfo power as a percentage (0–100).
  The mana cost uses its MagicInfo cost, paid separately for each actually
  enhanced damage tick. No mana is spent if inactive, idle, out of mana,
  ineligible, immune, already at the damage cap, or if rounding adds no damage.
- Wild non-boss mobs only. Players, pets and bosses gain no bonus.
  Existing immunity, attack eligibility, lethal/nonlethal floors and EXP rules
  remain unchanged. Green Poison Dust still cannot kill unless originally allowed
  by Infection. Existing poisons react immediately to the toggle changing.
- Skill experience is gained on a successful enhanced tick at most once per
  two seconds per caster. Normal rank/level checks remain in Player.LevelMagic.
- When MP runs out, ordinary ticks continue. The toggle remains ON and resumes
  when enough MP is available. There is no automatic casting or target selection.

## System.db setup

Rebuild the server/editor and client against the same LibraryCore before adding
the new enum value. In the server editor's MagicInfo list create ONE record:

| Field | Suggested value |
| --- | --- |
| Name | Venomous Pact |
| Magic | VenomousPact (352) |
| RequiredClass | Taoist |
| School | Toggle |
| Property | Toggle |
| MinBasePower / MaxBasePower | 10 / 10 |
| MinLevelPower / MaxLevelPower | 15 / 15 |
| BaseCost / LevelCost | 4 / 6 |
| NeedLevel1 / 2 / 3 | 70 / 80 / 90 (adjust to your server) |
| Experience1 / 2 / 3 | 100 / 200 / 300 (suggested) |
| Delay | 0 (client uses the existing 1-second toggle guard) |
| Icon | Copy an existing valid Taoist poison icon from your own MagicInfo record |
| Description | Toggle to enhance your own poison ticks against normal monsters in exchange for MP. |

With these power/cost values, ranks 0–3 grant 10%, 15%, 20%, 25% extra damage and
cost 4, 6, 8, 10 MP per enhanced tick. Higher ranks follow the existing power/cost
formula; the damage bonus caps at 100%.

To distribute via a skill book, create an ItemInfo record:

* ItemName = Venomous Pact
* ItemType = Book
* RequiredClass = Taoist (and appropriate level requirement)
* Shape = the **actual MagicInfo Index** of Venomous Pact, NOT the enum number
  352 unless the editor happened to assign that database Index.
* Set a valid book image and durability/drop/shop rules using an existing Taoist
  book as a reference. Learning uses the existing book durability success logic.

Save System.db and distribute the updated system data to the client. Back up
Users.db before replacing the server; verify the new CharacterInfo boolean
defaults to false on existing data and persists after save/reload.
No new packet class, packet field or art is required.

## Staging checks

| Test | Expected |
| --- | --- |
| Assign skill key, press twice | Server acknowledges ON then OFF; green border only while ON |
| Relog and change spell set | Saved state restored; border follows the icon |
| Die/respawn | Setting retained; no bonus while owner dead |
| Learn at rank 0, fixed power 10 and tick 100 | 110 damage, 4 MP spent |
| Rank 3, fixed power 25 and tick 100 | 125 damage, 10 MP spent |
| Several infected targets tick at same time | Each successful enhancement pays MP independently; training throttled |
| Not enough MP | Unmodified damage, no MP spent; resumes once possible |
| Toggle off mid-poison | Next tick returns to its normal damage |
| Plain Green at 1 HP | No damage or extra mana cost; cannot kill |
| Lethal Parasite at low HP | Damage bounded by current HP; no unnecessary bonus cost |
| PvP / pets / boss / another player's poison | No Venomous Pact bonus |
| Resistance / invincibility / out of range | Existing cancellation or immunity unchanged |
| Malformed ordinary Magic cast request | No normal cast effect or consumption |
| Other toggle skills | Existing states/visuals unchanged |

Build LibraryCore, ServerLibrary, Server (editor) and Client before staging.
Since the enum and character persistence are new, test with matching builds
and a disposable copy of the real databases.

## Integration
This implementation extends the Parasite/Infection rework branch.
The separate unmerged spell-upgrade branch still needs conflict resolution in
MapObject.ProcessPoison. Venomous Pact intentionally modifies the final eligible
tick once, after any future spell-specific balance/upgrade modifiers and caps.
