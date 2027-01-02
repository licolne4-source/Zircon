using System;

namespace Library
{
    // Stable values stored on individual items. Append, never renumber.
    public enum ForgeRuneType
    {
        None = 0, Blood = 1, Fury = 2, Precision = 3, Agility = 4,
        Evasion = 5, Vitality = 6, Spirit = 7, Guard = 8
    }

    public enum ForgeWindowAction
    {
        Inspect = 0, Upgrade = 1, InsertRune = 2, Close = 3
    }

    public static class ForgeRuneRules
    {
        public static int Slot(ForgeRuneType type) => type switch
        {
            ForgeRuneType.Blood or ForgeRuneType.Fury => 1,
            ForgeRuneType.Precision or ForgeRuneType.Agility => 2,
            ForgeRuneType.Evasion or ForgeRuneType.Vitality or ForgeRuneType.Spirit or ForgeRuneType.Guard => 3,
            _ => 0
        };

        public static int RequiredRank(int slot) => slot >= 1 && slot <= 3 ? slot * 3 : int.MaxValue;
        public static bool CanInsert(ForgeRuneType type, int slot, int rank) =>
            Slot(type) != 0 && Slot(type) == slot && rank >= RequiredRank(slot) && rank <= 10;

        public static int Amount(ForgeRuneType type) => type switch
        {
            ForgeRuneType.Blood or ForgeRuneType.Fury or ForgeRuneType.Evasion or ForgeRuneType.Guard => 1,
            ForgeRuneType.Precision or ForgeRuneType.Agility => 3,
            ForgeRuneType.Vitality or ForgeRuneType.Spirit => 50,
            _ => 0
        };

        // Caps apply only to the Forge rune contribution, not to legacy equipment or buffs.
        public static int Cap(ForgeRuneType type) => type switch
        {
            ForgeRuneType.Blood or ForgeRuneType.Fury or ForgeRuneType.Evasion or ForgeRuneType.Guard => 3,
            ForgeRuneType.Precision or ForgeRuneType.Agility => 12,
            ForgeRuneType.Vitality or ForgeRuneType.Spirit => 150,
            _ => 0
        };
        public static int Total(ForgeRuneType type, int count) =>
            (int)Math.Min(Cap(type), (long)Math.Max(0, count) * Amount(type));

        public static string Material(ForgeRuneType type) => type switch
        {
            ForgeRuneType.Blood => "Forge Bloodstone",
            ForgeRuneType.Fury => "Forge Furystone",
            ForgeRuneType.Precision => "Forge Precision Stone",
            ForgeRuneType.Agility => "Forge Agility Stone",
            ForgeRuneType.Evasion => "Forge Evasion Stone",
            ForgeRuneType.Vitality => "Forge Vitality Stone",
            ForgeRuneType.Spirit => "Forge Spirit Stone",
            ForgeRuneType.Guard => "Forge Guard Stone",
            _ => ""
        };

        public static string Label(ForgeRuneType type) => type switch
        {
            ForgeRuneType.Blood => "LifeSteal +1%",
            ForgeRuneType.Fury => "Critical +1%",
            ForgeRuneType.Precision => "Accuracy +3",
            ForgeRuneType.Agility => "Agility +3",
            ForgeRuneType.Evasion => "Evasion +1%",
            ForgeRuneType.Vitality => "HP +50",
            ForgeRuneType.Spirit => "MP +50",
            ForgeRuneType.Guard => "Block +1%",
            _ => "Empty"
        };
    }

    // Shared view model; only the server decides availability and performs mutations.
    public sealed class ForgeRuneOptionInfo
    {
        public ForgeRuneType Type { get; set; }
        public bool Available { get; set; }
        public string Reason { get; set; } = "";
    }
}
