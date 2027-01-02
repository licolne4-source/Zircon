# WE1 — World Events: Invasion (Shift+E)

Optional scheduled cooperative event, separate from native EventInfo, respawns, dungeons and World Progress. No teleport, item templates, pet changes or production DB modifications. A matched .NET 10 server/client/editor build and test are mandatory. New packet types change the packet registry.

## Configuration — MidHighRate.ini

```ini
[WorldEvents]
WorldEventsEnabled=False
WorldEventMinimumLevel=40
WorldEventDurationMinutes=15
WorldEventClaimMinutes=10
WorldEventTimesUtc=12:00,18:00,21:00
WorldEventContribution=3,8,15
WorldEventGold=25000,50000,100000
WorldEventRules=
```

All times UTC (13:00/19:00/22:00 in Poland in winter, +2h in summer). Adjustable to 1–3 starts per day with non-overlapping combat+claim windows. One active event at a time; profiles rotate deterministically by date and slot. The server starts only within the first 10 seconds of the configured minute, with no catch-up/replay on startup. A missed slot is skipped. Clock regression cancels active event/claim, no duplicate schedule.

Each profile: `Name|MapFile|AreaRegionDescription|DedicatedMonsterName|Wave1,Wave2,Wave3`, separated by semicolons. **Example with placeholders only (not real DB names):**

```ini
WorldEventRules=Frontier Invasion|YOUR_MAP_FILE|YOUR_AREA|WE_FrontierInvader|12,16,20;Stronghold Siege|YOUR_SECOND_MAP_FILE|YOUR_SECOND_AREA|WE_SiegeInvader|10,15,20
```

1–8 distinct profiles; unique names and map/region; existing non-dungeon world map and one existing nonempty Area region. The Area must have at least the largest wave's number of normal spawn cells, maximum 4096 region points. Exclude safe zones/movements, check blocking. Choose a dedicated monster template using the existing editor on a COPY: exact unique name, AI 0, level >=20, non-boss, cannot tame, health/movement/attack positive, zero EXP, **no native drops, respawns, events or quests**. Use permitted existing visuals and tune stats separately; do not modify an ordinary live monster. No DB creation by code. Map level restrictions and template level ±15 must permit some players at required level. Invalid config leaves module OFF.

## Event flow

- Open **Shift+E** (rebind Settings > Windows; E and Ctrl+E unchanged). Window shows profile, map/region, wave, world count, own count, next event, deadline and reward; Refresh gives current state (snapshot, not a ticking UI). Announcements on start, wave transition, success/failure.
- Three waves; e.g. 12 / 16 / 20 mobs = 48 qualified kills total. Configurable strictly ascending 3–30 per wave, total <=75, 10s intermission; 15min overall. No ordinary map spawn mutation. Temporary [Event] mobs only target/accept damage or poison from eligible players and their owned pets inside the indicated Area, level >=40 and gap ±15, no GM/observer/Superman/bot flags/safe zones.
- One living recent nearby native tag owner per qualified kill. Account-wide credit; no extra party credit (support alone gets no contribution in WE1). Normal mob/other players cannot contribute. Invalid deaths, despawns or movement outside Area are replaced, at most six replacement attempts total; blocked spawn/too many invalid deaths/time expires -> event fails and no rewards. Event actors are cleaned at wave ends, failure and victory.
- Dedicated mobs have zero native EXP/drop, skip ordinary yield reward, native monster death events and relevant monster milestone/party activity hooks; normal combat, skills, death penalties and interactions such as poison/chain/pets remain engine behavior and need regression tests. No Daily Hunts/Weekly/Mastery/World Progress credit through the ordinary kill path.

| Best tier | Minimum personal kills | Gold (only on event victory) |
| --- | ---: | ---: |
| Bronze | 3 | 25,000 |
| Silver | 8 | 50,000 |
| Gold | 15 | 100,000 |

Best tier only, not cumulative. Max 300,000 Gold/account/day with default three events (at all tier 3). Flat currency, no rate multiplier. After completing all waves, 10min to claim remotely in town (safe zone, no trade, >=5s after combat, minimum level, correct account and Gold record). 30s single-use quote bound to slot/map/reward. Account-level `WorldEventLastClaimSlot` long persisted via MirDB; never pay same or older slot twice. This is separate from WP1; events do not increment WP1 or require global WP tiers in WE1.

**Restart behavior:** live event, in-memory contributions and unclaimed offers are deliberately cancelled/lost on restart, not replayed. Last claimed slot is persisted. Cross-object MirDB crash atomicity (Gold + claim slot) not proven. Change schedule/rules only when no active or claim event after backing up DB. Avoid manual clock changes.

## Acceptance checks — not run

1. Build matched client/server/editor .NET 10, `dotnet run --project Tests/MidHighRateChecks`, migrate account field on test DB; OFF and invalid rules must leave existing event/respawn/EXP/drop unchanged. New packet registry requires matching client.
2. On copy, create a permitted reward-free AI0 template and valid Area away from town, portals, blocked tiles; low waves with valid tier goals for quick test; set next UTC minute, restart before it. Test start, rotation, no catchup/restart duplicate, midnight spacing and timeouts. Test map loading/insufficient cells/invalid config and bounded cleanup.
3. Two player accounts, two characters, group of four incl Taoist; normal attack, poison, pet attacks, expired tag, other map, out-of-area, movement/teleport/push/chain, max level gap and safe zones. Verify only one global kill and personal credit; check event monsters cannot produce ordinary rewards, quest, native event, mutation, party activity, or milestone credits. Test existing combat proc/skill/regen and player deaths.
4. Three waves, intermission, exact final kill near deadline, 6 replacement bound, no remaining temporary actors after success/failure. Test native events or GM cleanup on the same map, server load and CPU.
5. On success test 0/2/3/8/15 contributions, tier-only reward, alt, two simultaneous claim requests, expired/replayed quote, claim outside town, combat/trade, currency overflow, expiration, server restart during/after combat or claim and crash durability. Review combined Gold economy and support fairness; tune waves, templates and reward distribution before beta.

Later expansion: additional event types (defense/escort/boss encounter), active-party contribution sharing, WP1 integration, optionally event materials for crafting—not included in WE1.
