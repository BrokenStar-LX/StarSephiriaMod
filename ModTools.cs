namespace SPMod
{
    /// <summary>
    /// SPMod 自己的判定包装：自动套用本模组的“武器修改”“服装修改”开关。
    /// 工具库里的纯工具版本不感知这些配置，内容代码统一走这里。
    /// </summary>
    public static class ModTools
    {
        public static bool IsModWeapon(this UnitAvatar Player, int Weapon)
            => Player.IsWeapon(ModConfig.Instance.EnableWeaponModifier, Weapon);

        public static bool IsModWeapon(this UnitAvatar Player, params int[] Weapon)
            => Player.IsWeapon(ModConfig.Instance.EnableWeaponModifier, Weapon);

        public static bool IsModWeaponUseNet(this UnitAvatar Player, int Weapon)
            => Player.IsWeaponUseNet(ModConfig.Instance.EnableWeaponModifier, Weapon);

        public static bool IsModWeaponUseNet(this UnitAvatar Player, params int[] Weapon)
            => Player.IsWeaponUseNet(ModConfig.Instance.EnableWeaponModifier, Weapon);

        public static bool CostumeSkinUse(string playerName, string skinKey, bool Net = true)
            => Tools.CostumeSkinUse(playerName, skinKey, Net, ModConfig.Instance.EnableCostumeModifier);

        public static bool CostumeSkinUseIgnoreVariant(string playerName, string skinKey, bool Net = true)
            => Tools.CostumeSkinUseIgnoreVariant(playerName, skinKey, Net, ModConfig.Instance.EnableCostumeModifier);
    }
}
