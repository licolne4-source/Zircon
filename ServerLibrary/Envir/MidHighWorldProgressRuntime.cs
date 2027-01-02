using Library;
using Server.DBModels;
using System;

namespace Server.Envir
{
    // Called on the game thread. Rebuild from account snapshots after restart or week rollover.
    public sealed class MidHighWorldProgressRuntime
    {
        public MidHighWorldProgressPolicy Policy { get; }
        private int _week;
        private long _total;
        public MidHighWorldProgressRuntime(MidHighWorldProgressPolicy policy) { Policy = policy; }

        public long Total(DateTime utc)
        {
            int week = MidHighWorldProgressPolicy.WeekKey(utc);
            if (_week == week) return _total;
            long total = 0;
            foreach (var account in SEnvir.AccountInfoList.Binding)
                if (MidHighWorldProgressPolicy.TryCurrent(account.WorldProgressState, utc, out var saved))
                    total += saved.Points;
            _total = total;
            _week = week;
            return _total;
        }

        public bool Credit(AccountInfo account, DateTime utc, bool boss)
        {
            long before = Total(utc);
            if (!Policy.Credit(account.WorldProgressState, utc, boss, out var saved, out int gained)) return false;
            account.WorldProgressState = saved.Encode();
            _total += gained;
            int unlocked = Policy.Unlocked(_total) & ~Policy.Unlocked(before);
            for (int i = 0; i < MidHighWorldProgressPolicy.StageCount; i++)
            {
                if ((unlocked & (1 << i)) == 0) continue;
                string message = "World Progress: stage " + (i + 1) + " unlocked! Open World Progress to check your reward.";
                SEnvir.Log(message);
                foreach (var connection in SEnvir.Connections)
                    if (connection.Stage == GameStage.Game && connection.Player != null)
                        connection.ReceiveChat(message, MessageType.System);
            }
            return true;
        }
    }
}
