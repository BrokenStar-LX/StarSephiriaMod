using Mirror;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SPMod.Tool
{
    /// <summary>
    /// SPMod 专属的工具方法：依赖模组自定义属性、武器追踪或内容补丁，无法放进通用工具库。
    /// 通用扩展方法（伤害倍率、元素判定、贴图加载等）已迁到 <see cref="StarToolBox.Tools"/>。
    /// </summary>
    public static class SpModTools
    {
        /// <summary>侵蚀层数：困难模式 4 级后 ×3；多人模式上限 90。</summary>
        public static int GetRosionStack(this UnitAvatar Player)
        {
            int i = Player.GetCustomStatUnsafe(ModText.CurrentRosion);
            if (ModConfig.HardMode >= 4) i *= 2;
            if (PlayerSpawner.MultiplayerList.Count > 1) return Mathf.Min(90, i);
            return i;
        }

        /// <summary>
        /// 去掉服装文本里的 [绿]/[红] 标记；空文本返回“无效果”。
        /// 这是 SPMod 服装文本专用处理，其他模组用不上，所以留在 SPMod。
        /// </summary>
        public static string CostumeText(this string costumeText)
        {
            try
            {
                if (string.IsNullOrEmpty(costumeText))
                {
                    return "无效果";
                }
                string processedText = costumeText.Replace("[绿]", "").Replace("[红]", "").Trim();
                return processedText;
            }
            catch (Exception ex)
            {
                StarSephiriaMod.LogError($"处理服装文本失败：{ex.Message}");
                return "效果加载中";
            }
        }

        /// <summary>风蚀伤害倍率：风蚀伤害 × 风蚀基础倍率（0.24 为基准）。</summary>
        public static float GetWindErosionMultiplier(this UnitAvatar? Avatar)
        {
            if (Avatar == null) return 1f;
            return (Avatar.GetStatMultiplier(ModText.WindErosionDamage))
                 * (1f + Avatar.GetCustomStatUnsafe(ModText.WindErosionMult) / 0.24f * 0.01f);
        }

        /// <summary>轮回模式的数值成长：按轮回层数做指数增长，是 SPMod 无限模式独有的公式。</summary>
        public static float CalculateValue(float Base, float Mult)
        {
            int Stack = DungeonPatchs.NumberofReincarnations;
            if (Stack <= 0) return Base;

            Stack -= 1;
            float BaseMult = Mult + Stack * 0.1f * Tools.GetLoadedModCount();
            while (Stack > 0)
            {
                Mult *= BaseMult;
                Stack -= 1;
            }
            Mult += 5f;
            return Base * Mult;
        }
    }
}
