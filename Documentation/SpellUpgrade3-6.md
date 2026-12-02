# Spell Upgrade 3–6 — implementation notes

Target repository: `licolne4-source/Zircon`
Working branch: `feature/spell-upgrade-3-6`

## Confirmed source findings

- `ServerLibrary/DBModels/UserMagic.cs` persists the existing spell rank in `Level` and its training progress in `Experience`. Its `Cost`, `GetPower()`, and `ToClientInfo()` are built around the native rank system.
- `ServerLibrary/Models/PlayerObject.cs::LevelMagic(UserMagic)` explicitly supports native levels 0, 1, and 2, then returns for all higher values. Raising that existing `Level` to 4–6 would therefore collide with the native skill-learning system.
- `ServerLibrary/Models/MagicObject.cs` exposes `ModifyPowerAdditionner` and `ModifyPowerMultiplier`, which are potential integration points for a separate upgrade bonus.
- `ServerLibrary/Models/PlayerObject.cs::MagicAttack(...)` performs the central magic damage calculation. The target race is available there, allowing PvE and PvP scaling to be distinguished.
- `LibraryCore/Network/ClientPackets.cs` and `ServerPackets.cs` define typed network packets. Existing NPC interaction is driven through `NPCCall` / `NPCButton` and configured NPC pages.
- `Client/Scenes/Views/NPCDialog.cs` and `Client/Scenes/Views/MagicDialog.cs` are existing client UI entry points. The NPC dialog already hosts several specialised panels.

## Important design decision

Do **not** extend or repurpose `UserMagic.Level`. It is the native 0–3 training rank and is used by existing spell formulas, requirements, experience and UI. The 3–6 upgrade system must be stored separately (for example `UpgradeLevel` and `UpgradeProtection` on `UserMagic`, or a dedicated associated user object if the database layer requires it). This keeps the original spell system compatible.

## Agreed gameplay rules (initial values; keep configurable)

| Upgrade | Base chance | Gold | Arcane Crystal | Mystic Essence | Ancient Spell Scroll |
|---|---:|---:|---:|---:|---:|
| 3 → 4 | 80% | 2,000,000 | 10 | 0 | 0 |
| 4 → 5 | 60% | 5,000,000 | 20 | 5 | 0 |
| 5 → 6 | 40% | 10,000,000 | 30 | 10 | 2 |

- Failure never reduces the upgrade level.
- A failed attempt consumes its configured cost/materials and grants one protection point.
- Every 5 protection points add 5 percentage points to the next attempt, capped at 100%.
- Success increases the separate upgrade level and resets protection to zero.
- NPC and dedicated GUI entry points must call the same server-side upgrade service.
- The server validates ownership, current spell, upgrade range, inventory materials, gold, attempt rate and duplicate requests. Client-supplied chance, price or success values are never trusted.
- PvE and PvP bonuses must be separately configurable. The preliminary balance proposal is 0/5/10/15% PvE and 0/3/6/9% PvP for upgrade levels 3–6; these are configuration defaults to validate, not hard-coded damage constants.

## Implementation sequence

1. Add configurable upgrade definitions and separate persistent upgrade state.
2. Implement one server-authoritative upgrade service, with atomic resource deduction and protection handling.
3. Add request/result packets and register server/client packet handlers.
4. Add NPC interaction as one front end to the service.
5. Add a dedicated client upgrade window as a second front end to the same service.
6. Integrate the PvE/PvP modifier into the central damage calculation without changing native spell rank formulas.
7. Add tests for all three transitions, failure protection, max level, missing materials/gold, relog persistence, PvE/PvP separation, and repeated/forged requests.

## Current status

The working branch has been created from `master`. This file records source-verified constraints and the implementation plan. No gameplay source files have been modified yet. The codebase must be built and tested locally before treating the feature as production-ready.
