using System;

namespace Library
{
    public enum FountainAction { Open, Prepare, BeginPower, Throw, Cancel, Shop, Buy, Ranking }
    public enum FountainPhase { Closed, Ready, Aim, Power, Result, Shop, Ranking }
    public enum FountainGrade { Miss, Normal, Good, Great, Perfect }

    // Shared presentation/scoring math; only the server chooses targets and computes results.
    public static class FortuneFountainMath
    {
        public const int MinimumAngle = 20;
        public const int MaximumAngle = 70;
        public const int RoundTimeoutMs = 10000;
        public static bool ValidAngle(int angle) => angle >= MinimumAngle && angle <= MaximumAngle && angle % 5 == 0;
        public static int SweepPeriod(int value) => Math.Clamp(value, 1600, 5000);

        public static int PowerAt(double elapsedMs, int periodMs)
        {
            var phase = Math.Max(0, elapsedMs) % SweepPeriod(periodMs) / SweepPeriod(periodMs);
            return (int)Math.Round((phase <= 0.5 ? phase * 2 : (1 - phase) * 2) * 100);
        }

        public static int TargetPower(int distanceDecimetres, int angle, int idealAngle)
        {
            double basePower = Math.Sqrt(Math.Clamp(distanceDecimetres, 15, 48) / 60.0) * 100;
            double penalty = Math.Abs(angle - idealAngle) * 0.45;
            return Math.Clamp((int)Math.Round(basePower + penalty), 20, 98);
        }

        public static FountainGrade Grade(int power, int targetPower, int angle, int idealAngle, int tolerancePercent)
        {
            int error = Math.Abs(power - targetPower) + Math.Abs(angle - idealAngle) / 2;
            int tolerance = Math.Clamp(tolerancePercent, 50, 150);
            if (error <= 3 * tolerance / 100) return FountainGrade.Perfect;
            if (error <= 7 * tolerance / 100) return FountainGrade.Great;
            if (error <= 13 * tolerance / 100) return FountainGrade.Good;
            if (error <= 22 * tolerance / 100) return FountainGrade.Normal;
            return FountainGrade.Miss;
        }

        public static DateTime WeekStart(DateTime utc)
        {
            int offset = ((int)utc.DayOfWeek + 6) % 7;
            return utc.Date.AddDays(-offset);
        }
    }
}
