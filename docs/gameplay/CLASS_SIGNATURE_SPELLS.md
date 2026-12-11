# Four signature active spells

One distinct active spell per class, configured using the existing MagicInfo
records. Existing combat rules, normal spell costs, cooldowns, class checks,
attack permissions, ordinary defenses/resistance and existing art are reused.
No new DB columns, packet classes or asset files.

## Rallying Cry — Warrior (139)

Cast on yourself. After 250 ms, self plus up to three nearby living group
members on the same map, within radius 3, receive +DCPercent, +MCPercent and
+SCPercent for six seconds. Nearest members are selected first, with ObjectID
as a stable tiebreaker. Rank 3 gives +5 percentage points each. Configured
power is clamped to 0–8. This is a stat bonus, not a final damage multiplier.
A weaker cast cannot replace a stronger unexpired buff; equal/stronger
casts refresh instead of stacking. Expires normally and is removed on death,
logout or successful hostile Purification. No direct damage.

## Mana Siphon — Wizard (249)

Select an enemy within normal magic range. After 500 ms it receives one
Wind magic attack (160% rolled MC at rank 3 before defenses, capped
configurable power at 200%). Players and player-owned pets receive 45%
of raw power; they never restore mana to the caster or lose their own MP.
When hitting a wild monster (including a boss), return 20% of actually
removed HP, capped at 5% of caster maximum MP and missing MP. No credit
for overkill, shielded damage or a zero-damage attack. Normal mana cost
is charged on cast.

Example: with 10,000 max MP, a hit that removes 1,000 HP restores 200 MP;
a hit that removes 4,000 HP restores at most 500 MP. Actual HP lost
and reported damage are both checked. This is not a free spell.

## Spirit Relay — Taoist (356)

Select an enemy within normal magic range with one living owned combat pet
adjacent to that enemy; the pet must also be within the Taoist's normal
magic range and on the same map. The nearest eligible pet is selected
with ObjectID as a stable tiebreaker. After 500 ms, the same pet and target
must still meet the conditions: one holy hit originating logically from the
Taoist (190% rolled SC at rank 3, configurable power capped at 230%).
Player/player-owned pet targets take 45% raw power. No extra pet damage,
automatic movement, pet dismount, summon or poison. Experience and drops
follow ordinary Taoist attribution. The pet acts only as a conduit;
PetMode is not changed. The spell works with existing owned combat pets.
No own pet may be the enemy target.

## Shadow Flank — Assassin (459)

Select an adjacent enemy, including diagonal. After 350 ms, remain adjacent
and attack once. Determine the three rear directions relative to the
target's current facing. At rank 3, base raw damage is 130% rolled DC;
a rear attack adds 80 percentage points (210% raw DC total). Base power
is clamped to 0–180%, so the total cap is 260% raw DC. Players and
player-owned pets receive 50% raw power. No teleport, stealth requirement,
guaranteed accuracy, execution, or defense bypass. Target may turn to
counter the bonus. Ordinary gear and passives, including the existing
bounded Massacre passive on eligible monster kills, may still activate.

Targeted spells reject invalid targets before consuming MP, and recheck
caster life, current map, class/skill validity, attack permissions and
range before the delayed impact. Damage-redirection proxies (Doll and
BlockingObject) are excluded, so a proxy cannot bypass target checks.
A paid cast is not refunded if it fails to land. Each release performs
one attack or one group buff event; no recursive casts.

## Recommended MagicInfo entries

| Field | Rallying Cry | Mana Siphon | Spirit Relay | Shadow Flank |
| --- | --- | --- | --- | --- |
| Name | Rallying Cry | Mana Siphon | Spirit Relay | Shadow Flank |
| Magic | RallyingCry (139) | ManaSiphon (249) | SpiritRelay (356) | ShadowFlank (459) |
| RequiredClass | Warrior | Wizard | Taoist | Assassin |
| School | Active | Wind | Holy | Physical |
| Property | Active | Active | Active | Active |
| MinBasePower / MaxBasePower | 2 / 2 | 100 / 100 | 130 / 130 | 100 / 100 |
| MinLevelPower / MaxLevelPower | 3 / 3 | 60 / 60 | 60 / 60 | 30 / 30 |
| BaseCost / LevelCost | 20 / 15 | 15 / 9 | 25 / 15 | 20 / 12 |
| Delay (ms) | 30000 | 12000 | 8000 | 6000 |
| NeedLevel1 / 2 / 3 | 80 / 90 / 100 | 80 / 90 / 100 | 80 / 90 / 100 | 80 / 90 / 100 |
| Experience1 / 2 / 3 | 100 / 200 / 300 | 100 / 200 / 300 | 100 / 200 / 300 | 100 / 200 / 300 |
| Icon | Existing valid Warrior icon | Existing Wind icon | Existing Holy icon | Existing Assassin icon |

| Rank | Cry bonus | Siphon raw MC | Relay raw SC | Flank front/rear raw DC |
| --- | --- | --- | --- | --- |
| 0 | 2% | 100% | 130% | 100 / 180% |
| 1 | 3% | 120% | 150% | 110 / 190% |
| 2 | 4% | 140% | 170% | 120 / 200% |
| 3 | 5% | 160% | 190% | 130 / 210% |

All raw spell percentages are pre-defense; normal elemental bonuses,
resistances, AC/MR, crits and other existing combat rules apply.

Create the four MagicInfo entries using the updated server editor and
optionally create corresponding ItemInfo books with the exact names above.
For each book use ItemType Book and the actual MagicInfo.Index as Shape,
not the enum number unless they happen to match. Assign suitable icon,
drop/level rules and required class. Save and distribute System.db and
matching LibraryCore, server/editor, client builds. The new BuffType
RallyingCry (108) and four appended Effect values are supported by the
new client. Earlier branch changes add a packet type. Do not mix builds.

## Staging tests

- All four learn, cast and train under their own class, never another class.
- Invalid targets, wrong attack mode, safe-zone PvP and map/range changes
  are rejected; no cost on rejected initial target, no damage on invalid
  delayed target. Normal paid cooldown on accepted cast.
- Cry: solo self; with 5 nearby and 1 distant members, self and 3 nearest
  eligible allies only. Stronger existing buff preserved, equal cast
  refreshes; check +5 points and remove on expiry/death/logout/Purification.
- Siphon: with rank 3 and fixed 1000 MC, raw PvE 1600, PvP 720. With
  10,000 max MP and 1,000 actual HP removed, restore 200, with 4,000
  restore 500. With a 10-HP enemy, no more than 2 even if overkill is huge.
  Player/pet/blocked attacks restore zero. Never exceeds maximum MP.
- Relay: no pet, dead pet, far pet or pet off-map rejected. Select one
  valid pet; walking out of radius before release cancels. Exactly one
  SC hit (1900 raw at SC 1000, 855 PvP). No pet commands or stat changes.
- Flank: test all 8 target facing directions and all 8 caster positions.
  Only relative offsets 3/4/5 receive bonus. Exact adjacent enemy, no
  same-tile target, and target facing sampled at impact. For DC 1000:
  raw front 1300 / rear 2100; PvP front 650 / rear 1050.
- Proxy targets rejected; existing class spells, damage passives,
  pet combat, EXP, PvP, buff UI, icons, animations unaffected.

No .NET SDK is available in the editing environment; build and test on
a disposable DB before deploying.
