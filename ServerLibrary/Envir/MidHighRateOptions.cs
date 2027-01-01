using Library;
using System;

namespace Server.Envir
{
    // A separate ConfigReader path avoids overwriting the existing Server.ini.
    [ConfigPath(@".\MidHighRate.ini")]
    public static class MidHighRateOptions
    {
        [ConfigSection("MonsterExperience")]
        public static bool Enabled { get; set; } = false;
        public static bool TraceRewards { get; set; } = false;
        public static int Exp1To20Percent { get; set; } = 2000;
        public static int Exp21To40Percent { get; set; } = 1200;
        public static int Exp41To55Percent { get; set; } = 800;
        public static int Exp56To65Percent { get; set; } = 500;
        public static int Exp66To75Percent { get; set; } = 300;
        public static int Exp76To85Percent { get; set; } = 200;
        public static int Exp86PlusPercent { get; set; } = 150;
        public static int PersonalBonusCapPercent { get; set; } = 50;
        public static int WeaponExperiencePercent { get; set; } = 300;
    }

    public static class MidHighRateRuntime
    {
        public static MidHighRatePolicy Active { get; private set; }

        // Snapshot once per environment start; no live mutable rates during a reward.
        public static void Initialize()
        {
            Active = null;
            if (!MidHighRateOptions.Enabled) return;

            try
            {
                if (Config.MaxLevel < 1 || Config.MaxLevel > 100 ||
                    Config.MaxLevel >= Globals.ExperienceList.Count)
                    throw new InvalidOperationException("Set Players/MaxLevel to 1..100 and provide a valid EXP table.");

                for (int level = 1; level < Config.MaxLevel; level++)
                    if (Globals.ExperienceList[level] <= 0)
                        throw new InvalidOperationException("Non-positive EXP requirement at level " + level);

                Active = new MidHighRatePolicy(new[]
                {
                    MidHighRateOptions.Exp1To20Percent, MidHighRateOptions.Exp21To40Percent,
                    MidHighRateOptions.Exp41To55Percent, MidHighRateOptions.Exp56To65Percent,
                    MidHighRateOptions.Exp66To75Percent, MidHighRateOptions.Exp76To85Percent,
                    MidHighRateOptions.Exp86PlusPercent
                }, MidHighRateOptions.PersonalBonusCapPercent, MidHighRateOptions.WeaponExperiencePercent);

                SEnvir.Log("[MidHighRate] Monster EXP profile ON. Legacy base EXP rate is replaced for monster rewards only.");
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                // Invalid config fails closed to the legacy reward path; never partially activate.
                Active = null;
                SEnvir.Log("[MidHighRate] INVALID CONFIG; profile OFF. " + ex.Message);
            }
        }
    }
}
