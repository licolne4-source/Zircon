using System;
using System.IO;
using System.Text.Json;

namespace Server.Envir
{
    public sealed record SpellUpgradeAuditEntry(DateTime Utc, int CharacterIndex, string CharacterName, string Spell, bool Success, int PreviousLevel, int Level, int Chance, long Gold, string Materials, int PreviousProtection, int Protection);

    public static class SpellUpgradeAudit
    {
        private static readonly object Sync = new();
        public static string FilePath => Path.Combine(AppContext.BaseDirectory, "Logs", "SpellUpgradeHistory.jsonl");

        public static void Record(SpellUpgradeAuditEntry entry)
        {
            try
            {
                lock (Sync)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                    File.AppendAllText(FilePath, JsonSerializer.Serialize(entry) + Environment.NewLine);
                }
            }
            catch (Exception ex)
            {
                SEnvir.Log("[SPELL UPGRADE AUDIT ERROR] " + ex.Message);
            }
        }
    }
}
