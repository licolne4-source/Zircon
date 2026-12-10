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
Console.WriteLine("Fortune Fountain math checks passed.");
