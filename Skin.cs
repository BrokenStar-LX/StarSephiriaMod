using SPMod.Tool;
using static SPMod.Tool.ModuleComponents;

namespace SPMod
{
    /// <summary>
    /// SPMod 自己的皮肤规则。通用换皮框架（FixPivot/Add/Harmony 补丁）已迁到
    /// <see cref="StarToolBox.Skin"/>；这里只注册具体内容规则。
    /// </summary>
    public static class ModSkins
    {
        /// <summary>
        /// 注册 SPMod 的全部皮肤规则。每次数据库重载都会重新登记，Skin.Add 会覆盖同名旧规则。
        /// </summary>
        public static void GetAddAllModSkin()
        {
            Skin.Add(new SpriteReplaceData(owner =>
            {
                if (!owner) return false;
                if (!ModConfig.Instance.EnableWeaponModifier) return false;
                WeaponSimple? weapon = owner.GetComponent<WeaponControllerSimple>()?.currentWeapon;
                if (weapon == null) return false;
                if (weapon.entityId != WeaponIDs.FamedSwordMuramasa) return false;
                if (weapon is WeaponSimple_Katana Katana)
                {
                    return !Katana.isBladeSheathed;
                }
                return false;
            },["katana_Sheath_Speed_1"], "Weapon.FamedSwordMuramasa"));

            Skin.Add(new SpriteReplaceData(owner =>
            {
                if (!owner) return false;
                if (!ModConfig.Instance.EnableWeaponModifier) return false;
                return owner.GetCustomStatUnsafe(TextFile.FlameSwordFrost) > 0;
            },
            [
                "katana_Fire_FlameSword_1",
                "katana_Fire_FlameSword_2",
                "katana_Fire_FlameSword_UpgradeFX00",
                "katana_Fire_FlameSword_UpgradeFX01",
                "katana_Fire_FlameSword_UpgradeFX02",
                "katana_Fire_FlameSword_UpgradeFX03",
                "katana_Fire_FlameSword_UpgradeFX04",
                "katana_Fire_FlameSword_UpgradeFX05",
                "katana_Fire_FlameSword_UpgradeFX06",
                "Katana_FireShura1_Swing0",
                "Katana_FireShura1_Swing1",
                "Katana_FireShura1_Swing2",
                "Katana_FireShura1_Swing3",
                "Katana_FireShura1_Swing4",
                "Katana_FireShura1_Swing5",
                "Katana_FireShura1_Swing6",
                "Katana_FireShura2_Swing0",
                "Katana_FireShura2_Swing1",
                "Katana_FireShura2_Swing2",
                "Katana_FireShura2_Swing3",
                "Katana_FireShura2_Swing4",
                "Katana_FireShura2_Swing5",
                "Katana_FireShura2_Swing6",
                "Katana_FireShura3_Swing0",
                "Katana_FireShura3_Swing1",
                "Katana_FireShura3_Swing2",
                "Katana_FireShura3_Swing3",
                "Katana_FireShura3_Swing4",
                "Katana_FireShura3_Swing5",
                "Katana_FireShura3_Swing6",
                "Katana_FireShura4_Swing0",
                "Katana_FireShura4_Swing1",
                "Katana_FireShura4_Swing2",
                "Katana_FireShura4_Swing3",
                "Katana_FireShura4_Swing4",
                "Katana_FireShura4_Swing5",
                "Katana_FireShura4_Swing6",
                "Katana_FireShura5_Swing0",
                "Katana_FireShura5_Swing1",
                "Katana_FireShura5_Swing2",
                "Katana_FireShura5_Swing3",
                "Katana_FireShura5_Swing4",
                "Katana_FireShura5_Swing5",
                "Katana_FireShura5_Swing6",
                "Katana_FireShura5_Swing7",
            ], "Weapon.SolisEkli"));
        }
    }
}
