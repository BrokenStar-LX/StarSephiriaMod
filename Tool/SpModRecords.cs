namespace SPMod
{
    /// <summary>污血类效果的血量快照：记录当前血量、待恢复量和是否禁止回血。</summary>
    public class PollutedBloodData
    {
        /// <summary>记录时的当前血量。</summary>
        public float CurrentHP;
        /// <summary>已经累计、待恢复的血量。</summary>
        public float RecoveryHP = 0;
        /// <summary>本次记录期间是否禁止自然回血。</summary>
        public bool NoHPUp = false;
        public PollutedBloodData(float Current)
        {
            CurrentHP = Current;
        }
    }

    /// <summary>无伤挑战记录：保存战斗状态和当前命中数。</summary>
    public class NoHitRecord
    {
        /// <summary>是否处于战斗中。</summary>
        public bool InBattle = false;
        /// <summary>当前已受击次数。</summary>
        public int CurrenHit;
        public NoHitRecord(int Curren)
        {
            CurrenHit = Curren;
        }
    }

    /// <summary>单场 DPS 统计记录：累计伤害、有效时长并计算每秒伤害。</summary>
    public class DPSRecord
    {
        /// <summary>是否正在统计。</summary>
        public bool UseDPS = false;
        /// <summary>是否处于战斗。</summary>
        public bool InBattle = false;
        /// <summary>战斗是否已结束。</summary>
        public bool EndBattle = false;
        /// <summary>有效统计时长（扣除停战时间）。</summary>
        public float TrueDuration = 0f;
        /// <summary>总统计时长。</summary>
        public float Duration = 0f;
        /// <summary>累计伤害。</summary>
        public float TotalDamage = 0f;
        /// <summary>每秒伤害；有效时长不足 1 秒时直接返回累计伤害。</summary>
        public float DPS => TrueDuration > 1f ? TotalDamage / TrueDuration : TotalDamage;
    }
}
