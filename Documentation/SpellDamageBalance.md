# Spell damage balance

Proposed extension to Spell Upgrade 3–6. Server.ini is authoritative. Generate one section per supported MagicType, using stable enum names (not localized display names). All multipliers default to 100; global Enabled defaults to false. Example:

```ini
[SpellBalance]
Enabled=True

[FlamingSword]
PvEDamage=100
PvPDamage=80
PvPvsWarrior=100
PvPvsWizard=90
PvPvsTaoist=85
PvPvsAssassin=100
```

Section names above are illustrative; verify actual enum names and avoid collisions with existing config sections. Validate values in range 0–1000; reject invalid reloads and preserve last valid snapshot. Apply PvE or PvP multiplier, then optional target-class multiplier for PvP, then existing spell upgrade bonus, once per attributable damage event, with wide arithmetic and explicit rounding. Neutral values must preserve original behavior. Zero disables damage, not necessarily status effects. Do not apply to healing, shields or buffs. Audit direct damage, periodic damage, poison, delayed attacks, summons and reflected damage; define ownership and attribution explicitly. For multi-spell attacks do not multiply all participating spell modifiers together; attribute each damage component or define a documented primary spell. Preserve existing defense and immunity rules. Reload on restart initially; safe live reload is a separate enhancement. Add tests for all classes, neutral config, zero, invalid config, upgrade interaction and double application. Implementation and coverage audit pending.
