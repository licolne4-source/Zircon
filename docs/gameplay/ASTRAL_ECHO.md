# Astral Echo (Taoist toggle)

A new offensive toggle, independent of Parasite, Infection, poison and pets.
Switch ON/OFF using the assigned spell key. A green border and 0/3–3/3 charge
indicator on the magic bar use authoritative server state.

## Combat rules

- A positive primary direct magic hit against an eligible wild monster builds
  one charge, at most once every 750 ms per caster. Supported source spells:
  EvilSlayer, GreaterEvilSlayer, ExplosiveTalisman, ImprovedExplosiveTalisman,
  SearingLight, BrainStorm and HeavenlySky. Secondary splash hits, pet attacks,
  melee, unrelated magic and PvP do not build charges.
- Upon the third charge, Astral Echo automatically releases a holy burst at
  the original impact tile, radius 2, up to 3 nearest valid wild monsters
  (with stable object-ID ties). The original target may already have died.
  If no eligible target remains, keep 3/3 and try again on a subsequent eligible hit.
- Burst base power equals rolled SC multiplied by this skill's MagicInfo power
  percentage (0–300). It is fresh power, not a copy of the previous hit/critical.
  Bosses receive 50% base burst power. Normal MR, HolyResistance, shields,
  invincibility, normal monster damage/EXP/drop ownership and death rules still
  apply; no separate critical roll and no additional generic status-effect rolls.
- The burst never charges Astral Echo itself. No additional auto-cast, auto-target,
  or ability to affect players/pets.
- Pay MagicInfo cost only when a burst actually releases. Apply MagicInfo.Delay
  as cooldown (milliseconds, clamped to 0–60000). If MP or cooldown prevents
  release, retain 3/3; only a new eligible hit can release it.
- Charges expire 12 seconds after the last eligible credited hit and reset when
  disabled, on death, map change or relog. The ON/OFF preference survives
  relog/death, starts OFF by default, and costs nothing while idle.
- Skill experience is gained on a burst dealing positive damage to at least
  one monster. Existing normal magic rank requirements apply.

The visual reuses the known holy Searing Light impact frames at the burst
location, with a new Effect value appended to the shared enum. No new art or
sound files are required.

## Suggested MagicInfo settings

| Field | Suggested value |
| --- | --- |
| Name | Astral Echo |
| Magic | AstralEcho (353) |
| RequiredClass | Taoist |
| School | Toggle |
| Property | Toggle |
| MinBasePower / MaxBasePower | 60 / 60 |
| MinLevelPower / MaxLevelPower | 60 / 60 |
| BaseCost / LevelCost | 12 / 12 |
| Delay | 4000 |
| NeedLevel1 / 2 / 3 | 80 / 90 / 100 (adjust to progression) |
| Experience1 / 2 / 3 | 100 / 200 / 300 |
| Icon | Copy an existing valid holy Taoist icon from your own MagicInfo record |
| Description | Every third successful direct offensive hit releases a holy echo against up to three nearby monsters. |

With these values, rank 0/1/2/3 grants 60/80/100/120% of rolled SC as raw burst
power per target and spends 12/16/20/24 MP per burst. Boss raw power is half;
the actual damage varies with MR, HolyResistance and combat modifiers.
Power/cost/cooldown are editable in the database; no config file entry required.

Optional book:
- ItemInfo.ItemName = Astral Echo
- ItemType = Book
- RequiredClass = Taoist
- Shape = actual **MagicInfo.Index** of Astral Echo (not enum value 353 unless
  that is also the database-assigned index).
- Copy valid image, durability and level requirements from a similar book.
- Set drop/shop distribution as desired.

Save and distribute System.db to the client after rebuilding the editor/client.
Users.db gets a new bool CharacterInfo.CanAstralEcho; back up and verify default
and save/reload behavior on representative data.

## Deployment and manual staging tests

This feature adds an S.AstralEchoCharges packet. Packet IDs are derived from
reflected packet type names, so all clients, server and editor must use matching
LibraryCore builds. Do not mix the old client with the new server.

| Test | Expected |
| --- | --- |
| Learn and toggle ON/OFF | Green border and authoritative 0/3 meter; no normal cast or MP cost |
| Three spaced supported primary hits | 1/3, 2/3, then holy burst, meter 0/3 |
| Same-frame pack impacts | Only one charge on same 750-ms interval |
| Burst with 4 nearby valid targets | Nearest three hit; fourth untouched |
| Third hit kills primary target | Nearby eligible monsters hit around original tile; if none, retain 3/3 |
| Third hit while mana insufficient or on cooldown | Hold 3/3, no mana or burst until another valid hit |
| 12 seconds without an eligible hit | Meter resets |
| Death, relog, map change, toggle off | Meter resets, preference persisted except explicit off |
| Player, own/foreign pet, guard | No charge or burst target |
| Boss with fixed SC | Half raw burst power, defenses apply |
| Invincible mob, miss, block | No charge from nonpositive hits; no burst to invincible target |
| Unlisted spell, poison tick, melee/pet attack | No charge |
| Successful burst kill | Existing monster reward/ownership flow, no extra on-hit status or echo recursion |
| Spell set change, reconnect, UI resize | Correct label visibility and border |
| Other toggle and prior Taoist skills | Existing behavior unaffected |

Build LibraryCore, ServerLibrary, Server (editor), Client and the chosen server
host together. Test on a disposable DB copy before production deployment.

## Integration
Independent of the poison logic; this commit does not change Infection,
Parasite, Venomous Pact or MapObject.ProcessPoison. The separate unmerged
Spell Upgrade branch modifies PlayerObject.MagicAttack and therefore must
be reconciled when combining branches.
