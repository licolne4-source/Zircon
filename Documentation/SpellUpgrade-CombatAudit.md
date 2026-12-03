# Spell upgrade combat audit

Static review, not runtime verification.

## Confirmed central path
PlayerObject.MagicAttack selects the maximum upgrade bonus among participating MagicTypes, applies SpellDamageBalance once for the first type, then applies the upgrade bonus once before Attacked. Native rank remains unchanged. Player targets use PvP; other races use PvE. This is a target-race policy, not an owner-aware pet policy.

## Scope and open decisions
- Composite hits inherit the strongest participating enhancement, rather than stacking bonuses. Do not change this policy without gameplay approval.
- Burn derived from final damage can inherit the enhancement indirectly. Other periodic effects, healing, summons and attacks bypassing MagicAttack require individual tracing; coverage is not established.
- No changes to original pet AI, healing, or native rank formulas in this audit.
- PvP against player-owned summons requires an explicit design decision.

## Regression matrix
For each Warrior, Wizard, Taoist and Assassin, select actual spells from the database and trace their damage path before testing.
- Native rank 3, upgrade 0: baseline unchanged with feature enabled versus disabled.
- Upgrade 1/2/3: compare deterministic central power against baseline with PvE 5/10/15 and PvP 3/6/9 percent.
- Composite attack: one strongest modifier, not summed or multiplied.
- AoE: each target receives its own race-appropriate modifier once.
- Zero or negative power: no enhancement creates a positive hit.
- Critical, resistance, burn, poison, Infection, healing, pet attacks: record actual path and verify intended policy separately.
- Maximum configured bonus and high power: no integer overflow.
- Feature disabled: no enhancement damage.
- Relog: same persisted upgrade rank and damage.

All runtime cases pending. Do not claim class-wide coverage until traced and tested.
