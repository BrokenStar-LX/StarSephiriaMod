namespace SPMod.Tool
{
    /// <summary>
    /// SPMod 自己的武器 ID。原版武器 ID 已迁到 <see cref="StarToolBox.WeaponIDs"/>。
    /// 模组武器统一从 ModWeaponId(1000000) 起按武器类别偏移，避免与原版 ID 冲突。
    /// </summary>
    public static class ModWeaponIDs
    {
        public const int ModWeaponId = 1000000;
        public const int WindSword = ModWeaponId;                   // 风语者
        public const int SpiralCloudBand = ModWeaponId + 1;         // 螺旋云带
        public const int WindForge = ModWeaponId + 2;               // 铸风者
        public const int WindGreatSword = ModWeaponId + 1100;       // 罡风
        public const int Tornado = ModWeaponId + 1101;              // 扶摇
        public const int GaleQuell = ModWeaponId + 1102;            // 镇风
        public const int WindDagger = ModWeaponId + 1200;           // 层流
        public const int Vortex = ModWeaponId + 1201;               // 漩涡
        public const int VacuumBlade = ModWeaponId + 1202;          // 真空刃
        public const int Turbulence = ModWeaponId + 1203;           // 湍流
        public const int WindCrossbow = ModWeaponId + 100;          // 重型弩：穿风刺
        public const int AirValve = ModWeaponId + 101;              // 重型弩：气阀
        public const int SpiritDraw = ModWeaponId + 102;            // 重型弩：引灵
        public const int WindKatana = ModWeaponId + 400;            // 岚切
        public const int Moment = ModWeaponId + 401;                // 刹那
        public const int Kusanagi = ModWeaponId + 503;              // 天丛云剑
        public const int WindStaff = ModWeaponId + 500;             // 拨云棍
        public const int Oars = ModWeaponId + 501;                  // 空舟船桨
        public const int WindPivot = ModWeaponId + 502;             // 风枢
    }
}
