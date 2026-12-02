using Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Server.Envir
{
    public sealed record SpellDamageSettings(int PvEDamage = 100, int PvPDamage = 100,
        int PvPvsWarrior = 100, int PvPvsWizard = 100, int PvPvsTaoist = 100, int PvPvsAssassin = 100);

    public static class SpellDamageBalance
    {
        private sealed record Snapshot(bool Enabled, Dictionary<MagicType, SpellDamageSettings> Rows);
        private static Snapshot current = new(false, new());
        public static bool Enabled => Volatile.Read(ref current).Enabled;
        public static MagicType[] Spells => Enum.GetValues<MagicType>().Distinct().ToArray();
        public static SpellDamageSettings Get(MagicType spell) =>
            Volatile.Read(ref current).Rows.TryGetValue(spell, out var row) ? row : new();

        public static void Load()
        {
            var rows = new Dictionary<MagicType, SpellDamageSettings>();
            foreach (var spell in Spells)
            {
                string section = "SpellBalance." + spell;
                int Read(string key) => Math.Clamp(ConfigReader.Read(typeof(Config), section, key, 100), 0, 1000);
                rows[spell] = new(Read("PvEDamage"), Read("PvPDamage"), Read("PvPvsWarrior"),
                    Read("PvPvsWizard"), Read("PvPvsTaoist"), Read("PvPvsAssassin"));
            }
            Volatile.Write(ref current, new Snapshot(ConfigReader.Read(typeof(Config), "SpellBalance", "Enabled", false), rows));
        }

        public static void Save(bool enabled, IDictionary<MagicType, SpellDamageSettings> settings)
        {
            var rows = new Dictionary<MagicType, SpellDamageSettings>();
            foreach (var spell in Spells)
            {
                var row = settings.TryGetValue(spell, out var value) ? value : new();
                int[] values = { row.PvEDamage, row.PvPDamage, row.PvPvsWarrior, row.PvPvsWizard, row.PvPvsTaoist, row.PvPvsAssassin };
                if (values.Any(v => v < 0 || v > 1000)) throw new ArgumentOutOfRangeException(nameof(settings));
                rows[spell] = row;
            }
            ConfigReader.Write(typeof(Config), "SpellBalance", "Enabled", enabled);
            foreach (var pair in rows)
            {
                string section = "SpellBalance." + pair.Key;
                var row = pair.Value;
                ConfigReader.Write(typeof(Config), section, "PvEDamage", row.PvEDamage);
                ConfigReader.Write(typeof(Config), section, "PvPDamage", row.PvPDamage);
                ConfigReader.Write(typeof(Config), section, "PvPvsWarrior", row.PvPvsWarrior);
                ConfigReader.Write(typeof(Config), section, "PvPvsWizard", row.PvPvsWizard);
                ConfigReader.Write(typeof(Config), section, "PvPvsTaoist", row.PvPvsTaoist);
                ConfigReader.Write(typeof(Config), section, "PvPvsAssassin", row.PvPvsAssassin);
            }
            ConfigReader.Save(typeof(Config).Assembly);
            Volatile.Write(ref current, new Snapshot(enabled, rows));
        }

        public static int Apply(int power, MagicType spell, MirClass? targetClass)
        {
            var snapshot = Volatile.Read(ref current);
            if (power <= 0 || !snapshot.Enabled || !snapshot.Rows.TryGetValue(spell, out var row)) return power;
            int general = targetClass.HasValue ? row.PvPDamage : row.PvEDamage;
            int matchup = targetClass switch
            {
                MirClass.Warrior => row.PvPvsWarrior,
                MirClass.Wizard => row.PvPvsWizard,
                MirClass.Taoist => row.PvPvsTaoist,
                MirClass.Assassin => row.PvPvsAssassin,
                _ => 100
            };
            return (int)Math.Min(int.MaxValue, (long)power * general * matchup / 10000);
        }
    }
}
