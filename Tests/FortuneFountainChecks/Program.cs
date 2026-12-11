using System;
using Library;

static void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
}

Check(FortuneFountainMath.ValidAngle(45), "Valid angle");
Check(!FortuneFountainMath.ValidAngle(0) && !FortuneFountainMath.ValidAngle(43), "Disallow forged angles");
Check(FortuneFountainMath.SweepPeriod(0) == 1600, "Clamp minimum sweep");
Check(FortuneFountainMath.PowerAt(0, 2400) == 0, "Start power");
Check(FortuneFountainMath.PowerAt(600, 2400) == 50, "Rising marker");
Check(FortuneFountainMath.PowerAt(1200, 2400) == 100, "Peak");
Check(FortuneFountainMath.PowerAt(1800, 2400) == 50, "Falling marker");
Check(FortuneFountainMath.PowerAt(2400, 2400) == 0, "Cycle");
Check(FortuneFountainMath.PowerAt(-100, 2400) == 0, "Negative time");
Check(FortuneFountainMath.TargetPower(15, 45, 45) < FortuneFountainMath.TargetPower(48, 45, 45), "Distance");
Check(FortuneFountainMath.Grade(70, 70, 45, 45, 100) == FountainGrade.Perfect, "Perfect");
Check(FortuneFountainMath.Grade(76, 70, 45, 45, 100) == FountainGrade.Great, "Great");
Check(FortuneFountainMath.Grade(80, 70, 45, 45, 100) == FountainGrade.Good, "Good");
Check(FortuneFountainMath.Grade(90, 70, 45, 45, 100) == FountainGrade.Normal, "Normal");
Check(FortuneFountainMath.Grade(100, 70, 45, 45, 100) == FountainGrade.Miss, "Miss");
Check(FortuneFountainMath.Grade(70, 70, 65, 45, 100) != FountainGrade.Perfect, "Angle matters");
Check(FortuneFountainMath.WeekStart(new DateTime(2026, 12, 13)) == new DateTime(2026, 12, 7), "Sunday");
Check(FortuneFountainMath.WeekStart(new DateTime(2026, 12, 14)) == new DateTime(2026, 12, 14), "Monday");
Check(FortuneFountainMath.PerfectPowerRadius(45, 45, 100) == 3, "Perfect band matches grade");
Check(FortuneFountainMath.PerfectPowerRadius(55, 45, 100) < 0, "Bad angle has no perfect band");
Check(FortuneFountainMath.IsGood(FountainGrade.Good) && !FortuneFountainMath.IsGood(FountainGrade.Normal), "Combo grade");
Check(FortuneFountainMath.ComboReward(3, 3, 5) == 5, "First combo");
Check(FortuneFountainMath.ComboReward(6, 3, 5) == 5, "Second combo");
Check(FortuneFountainMath.ComboReward(4, 3, 5) == 0, "No bonus between thresholds");
Check(FortuneFountainMath.ComboReward(3, 0, 5) == 0, "Disabled combo");
Check(!FortuneFountainMath.MissionCompleted(2, 3, false), "Mission incomplete");
Check(FortuneFountainMath.MissionCompleted(3, 3, false), "Mission earned");
Check(!FortuneFountainMath.MissionCompleted(3, 3, true), "Cannot repeat claimed mission");
Check(!FortuneFountainMath.MissionCompleted(100, 0, false), "Mission disabled");
Check(FortuneFountainMath.LevelThreshold(1) == 0, "Level one starts at zero");
Check(FortuneFountainMath.LevelThreshold(2) == 10, "Level two requires ten XP");
Check(FortuneFountainMath.LevelThreshold(10) == 450, "Level ten threshold");
Check(FortuneFountainMath.MaximumXP == 12250, "Level cap");
for (int level = 1; level <= FortuneFountainMath.MaximumFortuneLevel; level++)
{
    long threshold = FortuneFountainMath.LevelThreshold(level);
    Check(FortuneFountainMath.LevelForXP(threshold) == level, "Exact level threshold");
    if (level > 1)
        Check(FortuneFountainMath.LevelForXP(threshold - 1) == level - 1, "One below level threshold");
}
Check(FortuneFountainMath.LevelForXP(long.MaxValue) == 50, "Clamp above cap");
Check(FortuneFountainMath.LevelForXP(-1) == 1, "Clamp negative XP");
Check(!FortuneFountainMath.LevelUnlocked(99, 5), "Level gate locked");
Check(FortuneFountainMath.LevelUnlocked(100, 5), "Level gate unlocked");
Check(FortuneFountainMath.SeedXP(10, 2) == 40, "V2 migration");
Check(FortuneFountainMath.SeedXP(long.MaxValue, long.MaxValue) == 12250, "Migration safely capped");
Check(FortuneFountainMath.SeasonScoreForXP(12, 150) == 18, "Season multiplier");
Check(FortuneFountainMath.SeasonScoreForXP(0, 100) == 0, "Miss no season score");
var start = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
var end = start.AddDays(30);
var grace = end.AddDays(7);
Check(FortuneFountainMath.ValidSeasonWindow(start, end, grace), "Valid season");
Check(!FortuneFountainMath.ValidSeasonWindow(end, start, grace), "Invalid dates");
Check(FortuneFountainMath.SeasonEarnable(start, start, end), "Earn from start inclusive");
Check(!FortuneFountainMath.SeasonEarnable(end, start, end), "Earn ends exclusive");
Check(FortuneFountainMath.SeasonClaimable(end, start, grace), "Grace permits claim");
Check(!FortuneFountainMath.SeasonClaimable(grace, start, grace), "Grace ends exclusive");
Check(FortuneFountainMath.SeasonWindowsOverlap(start, grace, end, grace.AddDays(1)), "Reject overlap during claim grace");
Check(!FortuneFountainMath.SeasonWindowsOverlap(start, grace, grace, grace.AddDays(1)), "Adjacent windows permitted");
Check(FortuneFountainMath.SeasonRewardEligible(100, 100, 100, 5, false), "Claim eligible");
Check(!FortuneFountainMath.SeasonRewardEligible(99, 100, 100, 5, false), "Insufficient score");
Check(!FortuneFountainMath.SeasonRewardEligible(100, 99, 100, 5, false), "Insufficient level");
Check(!FortuneFountainMath.SeasonRewardEligible(100, 100, 100, 5, true), "Cannot claim twice");
Check(FortuneFountainMath.TalentPointsForLevel(1) == 0, "No TP on level 1");
Check(FortuneFountainMath.TalentPointsForLevel(2) == 1, "First TP");
Check(FortuneFountainMath.TalentPointsForLevel(999) == 25, "TP cap");
Check(FortuneFountainMath.TalentAvailable(20, 7) == 3, "Spent TP");
Check(FortuneFountainMath.TalentAvailable(10, long.MaxValue) == 0, "Never negative TP");
Check(FortuneFountainMath.TalentEffectCap(FountainTalentEffect.AngleForgiveness) == 50, "Angle cap");
Check(FortuneFountainMath.ApplyTalentPercent(12, 50, 1000) == 18, "XP bonus");
Check(FortuneFountainMath.ApplyTalentPercent(100, 100, 150) == 150, "Reward cap");
Check(FortuneFountainMath.PerfectPowerRadius(55, 45, 100, 50) > FortuneFountainMath.PerfectPowerRadius(55, 45, 100), "Angle forgiveness");
Check(FortuneFountainMath.TalentFreeResetReady(start, DateTime.MinValue), "First free reset");
Check(!FortuneFountainMath.TalentFreeResetReady(start.AddHours(72).AddTicks(-1), start), "Cooldown before boundary");
Check(FortuneFountainMath.TalentFreeResetReady(start.AddHours(72), start), "Cooldown at boundary");
Console.WriteLine("Fortune Fountain math checks passed.");
