# Equipment Forge window + runes (stage 4C)

## Activation (test server only)
In the generated server configuration under `[EquipmentForge]`:
```ini
ForgeEnabled=True
ForgeWindowEnabled=True
ForgeRunesEnabled=True
```
Defaults: ForgeEnabled=False, ForgeWindowEnabled=True (inactive while master Forge is off), ForgeRunesEnabled=False. Earned bonuses persist when insertion is disabled. Never run unmatched client/server binaries: new shared packet types change the reflection-sorted packet registry. Rebuild and deploy Client, ServerLibrary, LibraryCore and the server executable together. Back up the DB and test migration on a copy: new UserItem fields ForgeRune1/2/3 are persistent enums defaulting to None. Stable enum values must not be renumbered.

## Player flow
Shift+U (Windows > Equipment Forge Window in key bindings; if Shift+U is already customized, bind a free combination). Select one of ten equipped slots; the window does not require an NPC. Only living players in a safe zone, not trading, at least five seconds out of combat may inspect/confirm. Rank upgrade uses exactly the existing Forge policy. Explicit Yes/No confirms upgrade or rune insertion; Refresh renews the 30-second single-use quote. The server verifies exact current item, slot, rank, pity, runes, map, ownership, context, config and supplies. A quick request within 200ms can be ignored; Refresh after the interval. No client-supplied gold, chance, bonus, rank or item count. The old NPC path stays available.

The three typed Forge rune slots supplement, **not replace**, the existing socket system. Equip a qualifying item and reach the required Forge rank. Insert consumes exactly one stone, success is guaranteed, no additional gold. A different stone replaces the current rune permanently; neither extraction nor refund is available. The same stone cannot be inserted twice into the same slot. A +10 item can still exchange stones.

| Unlock | Specialty | Exact DB ItemName | Contribution per item | Forge-only character cap |
|---|---|---|---|---|
| +3 | Offense | Forge Bloodstone | LifeSteal +1% | +3% |
| +3 | Offense | Forge Furystone | CriticalChance +1 | +3 |
| +6 | Precision | Forge Precision Stone | Accuracy +3 | +12 |
| +6 | Precision | Forge Agility Stone | Agility +3 | +12 |
| +9 | Defense | Forge Evasion Stone | EvasionChance +1 | +3 |
| +9 | Defense | Forge Vitality Stone | Health +50 | +150 |
| +9 | Defense | Forge Spirit Stone | Mana +50 | +150 |
| +9 | Defense | Forge Guard Stone | BlockChance +1 | +3 |

Evasion/Block use existing combat formulas (PvP rolls use 200 instead of 100); +1 displayed stat is approximately +0.5 percentage point in PvP before other conditions. Accuracy/Agility are flat. Caps apply only to new rune contributions from equipped eligible unbroken items; existing skills, legacy sockets, item stats, pets and bonuses are unchanged. Rune rank and current slot contents are shown in the Forge window, not in general item tooltips. Catalog is in LibraryCore/ForgeRuneRules.cs; append enum values and extend slot/amount/cap/material/label, server mapping and UI together for additional stone types. The current catalog is fixed in code, not editable from config.

## DB setup (not created by this code)
Add each exact unique ItemName above to the test ItemInfo DB as Ore or Consumable, ItemEffect=None, StackSize > 1, noncurrency, with no innate stat bonuses; pick an existing authorized generic material icon. Make them nonexpiring nonquest normal inventory materials. No stone is auto-granted, and no existing item template is changed. Suggested initial acquisition to tune on test: Blood/Fury: elite and normal bosses 3–5% each; Precision/Agility: mid-tier bosses 2–3% each; Evasion/Vitality/Spirit/Guard: endgame boss chest 1–2% each. Do not deploy these drop rates until a representative progression/loot test; no loot table changes are included here.

## Test checklist
- Build both client and server, run Tests/MidHighRateChecks on .NET 10; use a test DB with the eight named templates.
- Rebind hotkey; inspect an empty slot, disabled Forge, outside safe zone, dead, trading and recently hit. No mutation.
- Preview +0..+10; test success/failure/pity, exact quote cost and materials, rank 10 rune changes, as well as unchanged NPC behavior.
- Test each +3/+6/+9 gate, compatible/incompatible rune, absent or duplicate template, protected or insufficient stack, same rune, cancel and replacement.
- Verify old/stale token, different slot/item/map, disconnect, double confirm, replay, and rapid requests. Each valid action consumes at most one quote. Never trust client cost/bonus.
- Equip/unequip, broken/repair, relog, restart, trade and item-copy paths; verify rank/runes persisted, total stats recomputed, legacy sockets unaffected and caps never exceeded.
- Compare all four classes at equal gear in PvE and PvP; measure LifeSteal actual heal, Accuracy vs Agility hit rate, Evasion/Block actual chance. Rebalance only after measured test results.
- Verify 536x398 client content at supported resolutions, font scales and window close behavior. Verify current client packet handshake/version from matched deployment.
- Keep acquisition disabled in production until end-to-end testing succeeds. Do not downgrade DB/schema without a verified backup.
