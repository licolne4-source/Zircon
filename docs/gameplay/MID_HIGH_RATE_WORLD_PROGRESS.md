# WP1 — World Progress System

Optional, account-wide, weekly community progress. The server and client must be built from the same commit (new packet types modify the packet registry). The existing base items, pets, crafting and dungeons are untouched.

## Settings — MidHighRate.ini

```ini
[WorldProgress]
WorldProgressEnabled=False
WorldProgressMinimumLevel=40
WorldProgressDailyCap=150
WorldProgressWeeklyCap=750
WorldProgressBossPoints=10
WorldProgressGoals=2500,7500,15000,25000
WorldProgressPersonalGoals=25,75,150,250
WorldProgressGold=50000,100000,150000,250000
```

All settings are validated at startup; invalid configuration leaves WP1 OFF. Change goals/rewards only at Monday reset, with a test restart; no live rule locking/snapshot of configuration. The numbers are pilot values, not verified live economy. Guardian assumes about 34 accounts at the 750 cap; lower world goals for a smaller population, preferably after reviewing weekly participation.

| Stage | Global points | Account points | Gold |
| --- | ---: | ---: | ---: |
| Vanguard | 2,500 | 25 | 50,000 |
| Defender | 7,500 | 75 | 100,000 |
| Champion | 15,000 | 150 | 150,000 |
| Guardian | 25,000 | 250 | 250,000 |

Maximum 550,000 Gold/account/week by default. Rewards are flat Gold (no Gold rate multiplier), each once per account/week. Stages unlock independently for claims; global success alone never pays inactive accounts. No join or NPC required. The server announces each newly crossed threshold; the window shows the latest snapshot on open, Refresh or claim. No automatic world event, global stat buff, or item reward in WP1; those can be designed separately.

## Ownership and persistence

- One eligible death gives 1 point, or 10 for a natural boss, credited only to the living, nearby, timely EXPOwner; active party filter respected when configured. Party size does not multiply the world counter; support-only party members do not yet earn a share. Native owner attribution can include pet-assisted kills without changing any pet behavior.
- Positive reward pool, natural spawn, player >=40 and absolute monster-level difference <=15, no safe zones, dungeon/instance, event/holiday mobs, summons, tamables under ownership, helpers, harvest/no-reward targets or flagged/GM/observer/Superman accounts. Account limits shared across characters; partially credit a boss when near a cap. No points for PvP.
- UTC daily cap resets at midnight; whole world and account progress reset Monday 00:00 UTC. Unclaimed rewards expire. No delayed payout.
- New MirDB field `AccountInfo.WorldProgressState` (versioned week/day/total/today/claim mask); old weeks are lazily replaced on next credit. Global total is derived from all account snapshots, cached on the game thread, rebuilt on server initialization and week rollover. Ordinary claims do not alter total. Mid-week account deletion/manual DB changes are an admin operation: restart to rebuild the cache; back up database, never edit live state. Malformed/future snapshots fail closed; restore valid DB state for affected accounts.
- Shift+P (plain P untouched), rebindable; if already taken, no binding is stolen. Claims require safe zone, no trade, >=5s since combat, valid quote (30 seconds, current week/map/account state, one use), unclaimed stage, correct server-currency record and balance. Inspect/claim limited to five requests/sec per player. Existing MirDB setters are used for both account snapshot and currency; crash/save atomicity across objects is not proven.

## Acceptance checklist (not yet run)

1. Matched server/client/editor build with .NET 10; run `dotnet run --project Tests/MidHighRateChecks`, test packet compatibility and new DB field migration on a copy. Old client must not connect to new registry.
2. OFF: no points, no payouts, no announcements; legacy EXP/drop/party/pets/items/dungeon unchanged. ON with invalid settings: disabled and logged.
3. Testing only: use e.g. 10,20,30,40 goals and 1,2,3,4 personal goals, then restore defaults at new reset; verify thresholds, announcement once, two clients see identical total on Refresh.
4. Mob/boss, out-of-range tag, expired tag, duplicate death, high/low level gap, natural vs forced/event/helper/pet/dungeon spawn, flags, safe zone, party of four -> at most one global credit; validate party owner and support tradeoff.
5. Multiple chars on same account share totals and claim mask; second account needs own contribution; boss truncation at daily/weekly cap, midnight/UTC week boundaries, no backdated claim.
6. Restart before/after threshold, before/after claims, DB copy save/crash scenarios, corrupted/future state, admin deletion followed by restart, simultaneous claim requests, duplicate token, stale quote after earning points, trade/combat/map changes, wrong/overflow Gold; no duplicated reward.
7. Test rebind collision, login/logout, window close, malformed reward bits, claim display (including insufficient contribution), latency, scale on realistic account DB and concurrent players. Review Gold inflation, tag competition and time to final stage before enabling outside testing.

No deployment or production DB changes. WP2 can separately add rotating cooperative events, contribution sharing with anti-AFK, or a cosmetic/crafting reward path, after WP1 playtests.
