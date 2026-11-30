using UnityEngine;

namespace SPMod.Tool
{
    /// <summary>
    /// SPMod 的元素扩展定义。工具库只内置原版四元素（物理/火/冰/雷），
    /// 风元素由 SPMod 在 OnModLoaded 时通过 <see cref="Initialize"/> 注册进
    /// <see cref="StarToolBox.ElementRegistry"/>，元素栏、最高元素判定、药水/方尖碑注入会自动带上。
    /// </summary>
    public static class ModElements
    {
        /// <summary>风元素伪类型。原版 EDamageElementalType 没有风，取一个不会冲突的枚举值。</summary>
        public static readonly EDamageElementalType Wind = (EDamageElementalType)100;

        /// <summary>风属性 UI/飘字颜色。</summary>
        public static Color WindColor = new(0.6039f, 0.9176f, 0.6078f);

        private static bool Registered;

        /// <summary>
        /// 把风属性注册进工具库元素表。重复调用无副作用；必须在读取
        /// EffectConstant.BaseStatsName / 元素栏 UI 之前调用（OnModLoaded 起始处）。
        /// </summary>
        public static void Initialize()
        {
            if (Registered) return;
            Registered = true;
            // 参数：属性 id、元素类型、颜色、属性面板模板行、属性面板 statHookID、关键词 id、是否显示在属性面板、是否接管 stat hook、玩家出生默认值。
            ElementRegistry.Register(ModText.WindDamage, Wind, WindColor, "LIGHTNING_DAMAGE", ModText.WindDamage, "WindDamage", true, true,
                DefaultPlayerValue: () => KeywordDatabase.GetConstValue("playerDefaultElementalDamage", true));
        }
    }

    /// <summary>
    /// SPMod 专属的武器 FX 事件 id（通过 <see cref="StarToolBox.ModNetwork.SendWeaponFx"/> 发送）。
    /// 工具库只提供 id → ModFxPool key 的映射接口，具体 id 由内容模组定义。
    /// </summary>
    public static class SpModFxEvents
    {
        public const byte WeaponFxShadowThorns = 2;
        public const byte WeaponFxWindForge = 3;
        public const byte WeaponFxPurpleJacket = 4;
    }

    /// <summary>
    /// SPMod 专属的战斗受击事件类型（通过 <see cref="StarToolBox.CombatEvents"/> 广播）。
    /// 工具库负责基础类型 0-6，内容模组的自定义类型从 <see cref="CombatHitType.CustomStart"/> 开始。
    /// </summary>
    public static class SpModHitTypes
    {
        /// <summary>特殊闪避：damage.flag == "UseSpecialEvade" 的闪避。</summary>
        public const int SpecialEvade = CombatHitType.CustomStart;
    }
}
