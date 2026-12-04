using System;
using Library;

static void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    Console.WriteLine("PASS: " + name);
}
Check(RelicProgression.Advance(1, 0, 999) == (1, 999L), "Below threshold");
Check(RelicProgression.Advance(1, 999, 1) == (2, 0L), "Exact threshold");
Check(RelicProgression.Advance(1, 0, 5001) == (3, 1L), "Multiple levels");
Check(RelicProgression.Advance(49, 0, long.MaxValue) == (50, 0L), "Overflow-safe cap");
Check(RelicProgression.Advance(50, 0, 1000) == (50, 0L), "Maximum level");
Check(RelicProgression.Stage(9) == RelicStage.Dormant && RelicProgression.Stage(10) == RelicStage.Awakened, "Evolution boundary");
Check(RelicProgression.Stage(50) == RelicStage.Divine, "Divine stage");
Check(RelicProgression.TalentPoints(50) == 10, "Talent budget");
bool rejected = false;
try { RelicProgression.Advance(1, 0, -1); } catch (ArgumentOutOfRangeException) { rejected = true; }
Check(rejected, "Negative reward rejected");
