# Spell Upgrade and Spell Balance test checklist

Development branch only. Build matching client, server and shared LibraryCore together: packet IDs are assigned by sorted packet type names, and the ClientUserMagic payload changed.

## Setup
- Back up database and Server.ini. Use a disposable test server.
- Create three material ItemInfo records and configure their actual indices and counts.
- Create a dedicated NPC page and configure SpellUpgradeNPCPageIndex.
- Enable SpellUpgradeEnabled only after configuration is complete.
- Open the NPC, open the magic book and right-click an eligible native level 3 spell.
- Spell Balance starts disabled; enable from Server.exe only for controlled tests.

## Upgrade checks
- Native levels 0–2 and enhanced level 6 must be rejected.
- Verify each tier's gold and material costs, including split stacks.
- Verify locked and marriage items are excluded.
- Insufficient gold/materials, trading, death, wrong NPC and out-of-range attempts must not mutate inventory.
- Confirm success increases enhancement by one and resets protection; failure consumes costs, preserves tier and increases protection.
- Reuse the same confirmation, alter the magic index, wait 30 seconds, change costs, close NPC or move away: reject without deductions.
- Verify reconnect and restart retain enhancement and protection.
- Test crash/save failure during deductions and outcome persistence; atomic durability is not established yet.
- Verify observers cannot receive confirmation tokens.
- Verify packet round trips and client refresh.

## Balance checks
- Disabled and all-100 profiles preserve original damage.
- Test zero, 50, 100, 200 and 1000 percent; test all four target classes.
- Verify PvP general and matchup multipliers combine once.
- Verify enhancement bonus is applied once.
- Test composite hits, poison, periodic damage, pets, reflection and delayed attacks separately; coverage is not yet complete.
- Save, restart, export/import, reject invalid profiles, and verify ordinary configuration saves preserve balance sections.
- Verify preview excludes defense and upgrade bonuses as labelled.

No build or runtime test results are claimed by this checklist.
