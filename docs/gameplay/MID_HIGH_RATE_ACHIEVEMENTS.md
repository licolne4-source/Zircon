# A1 — extend native Milestones (not a second achievement system)

## Confirmed original functionality

The stock client already has **J → Milestones** (QuestDialog.MilestoneTab), category selection, title/description search, hide-completed, grade, date earned, activate/reset title above the character and bound/worthless one-time item reward claim. The title shown over the character is based on ActiveMilestone. Server uses MilestoneInfo / MilestoneInfoTask, UserMilestone and UserMilestoneLog with per-character progress. The server editor already exposes MilestoneInfo and tasks. No reason to duplicate this.

A1 adds **Shift+A** directly opening/toggling that tab, rebind Settings > Windows; bare A retains AutoPotion, Ctrl+A retains pet-mode and existing custom binds are preserved. Completion total for the character's class, display-only achievement score (Low 1 / Medium 3 / High 5), ready reward count and Rewards ready filter. Filter overrides Hide completed while checked, works with selected category and search. Native single-item claim/title selection retained; no added claim-all path or currency. Native claim/title requests reject incomplete or missing-info records; stale inactive title deselection does not clear a different title. The UI cannot create rewards.

## Optional new task types — use existing DB editor

```ini
[Achievements]
AchievementExpansionEnabled=False
```

With expansion enabled, five explicit enum values append without renumbering native ones. The built-in DB editor lists them as MilestoneType. Character-level counters (no new DB columns/tables, packets, currency, item templates or title stats). Existing logs/rewards unaffected when OFF; new hook recording OFF by default, UI remains available. No automatic creation of rows, and no global item/pet changes.

| Type | Meaning |
| --- | --- |
| MidHighHuntContractsClaimed (200) | +1 after a successful paid-out daily contract, shared window/NPC path; no count on accept, incomplete/duplicate/failed claim |
| MidHighForgeHighestRank (201) | Highest successful Forge rank achieved by this character; does not add ranks or count failures, equips or purchased items |
| MidHighMasteryPointsEarned (202) | Highest number of points actually earned through qualified credits; not spent/redistributed points |
| MidHighDeLevelRecoveries (203) | Peak completed recovery counter, only after natural return to the former level, not on reduction or EXP lock toggle |
| MidHighNaturalBossDefeats (204) | +1 for a real natural world boss death with positive reward pool, active nearby live tag owner or active eligible party when PartyEnabled; no duplicate death, overlevel gap >15, event, helper, pet, GM, instance, passive/harvest or safe-zone credit |

Counters use the existing server-authoritative LogMilestone flow and existing UserMilestoneLog. Peak counters never decrease; ordinary increments saturate; duplicate/corrupt counters fail closed. Boss count independent of Mastery/Boss mechanics options but reuses natural spawn and active party qualification. Hunt reward/account rules unchanged. Logs are character-based, not an account-wide achievement claim system. No rewards on player kills added.

## Starter catalog (suggestions, not inserted into database)

An optional [14-row JSON preset](presets/ZIRCONA_MILESTONES.json) follows the repository's DBObjectArrayConverter format: enum names as strings, nested Tasks, null references and unique title identities prefixed `Zircona: `. On a BACKUP/test DB with the newly compiled editor, export existing MilestoneInfo, verify none of these exact title identities already exist, then choose MilestoneInfo → Import and select the JSON. Import matches existing objects by Title and may replace child tasks, so do not import over existing titles unless deliberately updating them. Review all rows and save/restart the test server; the actual import has not been run. Alternatively create rows manually.

In Server editor → MilestoneInfo, create one row per title (prefix `Zircona: `), Category **Zircona Progression**, RequiredClass=All, ShowCount=true. Add one task: Type as above, Class=None, Amount as below; leave Item/Monster/Currency/Region/Instance/Quest/Magic unset. Unique titles. Task field can be the short text below; Description should explain how to qualify. For these custom types no secondary reference is used. **Reward=null** initially (title and cosmetic score only), RewardAmount default 1. Later explicitly select an existing safe bound reward once economy is tested. Never automatically grant stat bonuses, premium currencies or repeatable loot.

| Title | Type suffix (prefix MidHigh) | Amount | Grade | Task |
| --- | --- | ---: | --- | --- |
| Contract Initiate | HuntContractsClaimed | 1 | Low | Claim daily contracts |
| Veteran Hunter | HuntContractsClaimed | 7 | Medium | Claim daily contracts |
| Contract Legend | HuntContractsClaimed | 30 | High | Claim daily contracts |
| Apprentice Smith | ForgeHighestRank | 3 | Low | Reach Forge +3 |
| Rune Artisan | ForgeHighestRank | 6 | Medium | Reach Forge +6 |
| Grand Forger | ForgeHighestRank | 10 | High | Reach Forge +10 |
| Specialist | MasteryPointsEarned | 1 | Low | Earn Mastery points |
| Adept Master | MasteryPointsEarned | 5 | Medium | Earn Mastery points |
| Master of the Path | MasteryPointsEarned | 10 | High | Earn Mastery points |
| The Return | DeLevelRecoveries | 1 | Low | Complete recovery |
| Unbroken | DeLevelRecoveries | 3 | High | Complete recovery |
| First Hunt | NaturalBossDefeats | 1 | Low | Defeat qualified bosses |
| Boss Hunter | NaturalBossDefeats | 25 | Medium | Defeat qualified bosses |
| Boss Conqueror | NaturalBossDefeats | 100 | High | Defeat qualified bosses |

Use title-only for DeLevel/Forge to avoid economic incentives to repeat paid operations. No automated backfill: recording begins when expansion is enabled; Mastery/Recovery high-water values can incorporate already persisted earned counts on the next qualifying event, but no synthetic historic kills/claims/forges are awarded. Load definitions before testing; existing milestone type index is cached by info count, so rebuild/restart after changing task definitions and use fresh client DB.

## Acceptance gate

1. Build matching client/server/editor (.NET 10), launch copy of DB, verify J and native milestones unchanged OFF; Shift+A opens correct background/tab, toggles, honors custom binding; A and Ctrl+A unchanged. Class-filtered score and completed denominator; null descriptions; category/search + Rewards ready; hide-complete override; no duplicate UI or reward path; tab subscription stops when closed.
2. With expansion ON and catalog definitions on test DB, check Hunt claim success vs offer, unclaimed progress, repeated/cross-channel claim, relog and next UTC day. Forge success +3/+6/+10, failure/low rank/purchase/equip no increase; peak under lower or duplicate action. Mastery point 1/5/10, reset/allocate/rebirth/delevel cannot increase earned-point peak. DeLevel natural recovery vs attempted/stale/admin/level reduction; no claim twice. Test corrupt or duplicate logs and saturation.
3. Boss death: natural world boss vs ordinary mob, helper, events, player/pet/GM spawn, instance, high gap, safe zone, stale tag, duplicate reward, active 1B party/tank/support and legacy inactive recipients. Verify reward EXP/drop unchanged.
4. Native title selection/deactivation, class visibility, reward configured vs no reward, invalid/claimed request, full inventory, reconnect/restart; do not assume normal serialization proves crash atomicity of native inventory/claim. Test older saved data and client editor enum handling. No production enable until approved.
