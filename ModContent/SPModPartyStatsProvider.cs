using System.Collections.Generic;
using SPMod.Tool;
using StarToolBox;

namespace SPMod.ModContent
{
    /// <summary>SPMod 队伍共享属性的快照 key；工具库不硬编码这些具体属性名。</summary>
    public static class SPModPartyStatKeys
    {
        public const string Defense = "Defense";
        public const string AllDamage = "AllDamage";
        public const string ElementalDamage = "ElementalDamage";
        public const string Crit = "Crit";
    }

    /// <summary>SPMod 侧对工具库通用快照的具名读取器。</summary>
    public sealed class SPModPartyStats
    {
        private readonly AllPlayerStatus Snapshot;

        public SPModPartyStats(AllPlayerStatus Snapshot)
        {
            this.Snapshot = Snapshot;
        }

        public static SPModPartyStats Current => new(PartyStatsRegistry.Current);

        public int Defense => Snapshot[SPModPartyStatKeys.Defense];
        public int AllDamage => Snapshot[SPModPartyStatKeys.AllDamage];
        public int ElementalDamage => Snapshot[SPModPartyStatKeys.ElementalDamage];
        public int Crit => Snapshot[SPModPartyStatKeys.Crit];
    }

    /// <summary>
    /// SPMod 的队伍共享属性定义。工具库只负责“取全队最大值 + 人数缩放”，
    /// 具体读哪些属性、加到哪个目标属性由这里通过接口注册。
    /// </summary>
    public sealed class SPModPartyStatsProvider : IPartyStatProvider
    {
        public IEnumerable<PartyStatDefinition> GetPartyStats()
        {
            // Defense → 加到防御力（DAMAGE_REDUCTION）
            yield return new PartyStatDefinition(SPModPartyStatKeys.Defense, ModText.AllPlayerDefense, TextFile.DamageReduction);

            // AllDamage → 加到所有伤害加成（ALL_DAMAGE_BONUS）
            yield return new PartyStatDefinition(SPModPartyStatKeys.AllDamage, ModText.AllPlayerAllDamage, TextFile.AllDamageBonus);

            // ElementalDamage → 加到通用最高元素属性，工具库的属性管线会自动读取
            yield return new PartyStatDefinition(SPModPartyStatKeys.ElementalDamage, ModText.AllPlayerElementalDamage, TextFile.HighestElemental);

            // Crit → 加到暴击率；共享属性 1 点 = 100 点 CRITICAL（100 = 1%）
            yield return new PartyStatDefinition(SPModPartyStatKeys.Crit, ModText.AllPlayerCrit, TextFile.Critical, 100);
        }
    }
}
