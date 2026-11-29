using FMOD.Studio;
using HarmonyLib;
using HeathenEngineering.SteamworksIntegration.API;
using Mirror;
using SPMod.ModContent;
using SPMod.MonsterAI;
using SPMod.Tool;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using TMPro;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static AvatarStatsHooker;
using static ComboEffect_Debuff;
using static SPMod.ModContent.LoadModContent;
using static SPMod.MonsterAI.ArmadilloGolem;
using static SPMod.Tool.ModuleComponents;
using static UnitAvatar;
using Object = UnityEngine.Object;
using Random = System.Random;


namespace SPMod
{
    public static partial class StarSephiriaPatches
    {
        [HarmonyPatch(typeof(KeywordDatabase))]
        public static class KeywordDatabase_Patch
        {
            private static readonly FieldInfo constField = AccessTools.Field(typeof(KeywordDatabase), "constValueDictionary");
            private static readonly FieldInfo floatField = AccessTools.Field(typeof(KeywordDatabase), "constFloatValueDictionary");

            [HarmonyPatch("Convert")]
            [HarmonyPrefix]
            static void Convert_Prefix(ref bool useColor)
            {
                useColor = true;
            }

            [HarmonyPatch("Initialize")]
            [HarmonyPostfix]
            static void Initialize_Postfix()
            {

                if (constField == null || floatField == null)
                {
                    StarSephiriaMod.LogError($"[KeywordDatabase][Initialize]反射常量数据失败");
                    return;
                }

                Dictionary<string, int> ConstValueDictionary = (Dictionary<string, int>)constField.GetValue(null);
                Dictionary<string, float> ConstFloatValueDictionary = (Dictionary<string, float>)floatField.GetValue(null);

                foreach (var kvp in ConstValueDictionary)
                {
                    StarSephiriaMod.LogInfoStatus($"[整型常量] {kvp.Key} = {kvp.Value}");
                }
                foreach (var kvp in ConstFloatValueDictionary)
                {
                    StarSephiriaMod.LogInfoStatus($"[浮点常量] {kvp.Key} = {kvp.Value}");
                }
                if (ModConfig.Instance.EnableWeaponModifier)
                {
                    ConstValueDictionary["DIMENSIONPOCKETLIMIT"] = 24;//许愿池硬上限
                    ConstValueDictionary["CHARGEDSWEEPTIME"] = 1;//恐惧高涨冷却
                    ConstValueDictionary["KATANAECLIPSEDAMAGEBONUSBYCONSUMESWORDCOUNT"] = 8;//日食武器伤害加成
                    ConstValueDictionary["KATANACONSUMESWORDCOUNTLIMIT"] = 99;//日食最多消耗剑数量
                    ConstValueDictionary["SOLISMISSIODECREASEMOVESPEEDONGUARD"] = 0;//索利斯使命举盾减速
                    ConstValueDictionary["GREATSWORDMONEYWHIRLWINDCOST"] = 10;//叶爆消耗叶子
                    ConstValueDictionary["CROSSBOWC4BOMBEXPLOSIONDEFAULTDAMAGE"] = 40;//藤壶基础伤害
                    ConstValueDictionary["CROSSBOWC4BOMBEXPLOSIONDEFENSEPERCENT"] = 200;//藤壶伤害倍率
                    ConstValueDictionary["KATANASHEATHHARDENINGMAXCOUNT"] = 20;//破甲最大层数
                    ConstValueDictionary["KATANASHEATHHARDENINGTIMER_DIV10"] = 6;//破甲最大层数
                }
                if (ModConfig.Instance.ModifyCharm)
                {
                    ConstValueDictionary["GOLDHANDMAX"] = 40;//谈判4加成上限
                }
                if (ModConfig.Instance.ModifyMerchant)
                {
                    ConstValueDictionary["MAXWITCHHATITEMS"] = 8;//女巫出售物品数量
                }
                constField.SetValue(null, ConstValueDictionary);
                floatField.SetValue(null, ConstFloatValueDictionary);
            }
        }

        [HarmonyPatch(typeof(ItemDatabase))]
        public static class ItemDatabase_Patch
        {
            private static readonly FieldInfo? itemIDListField = AccessTools.Field(typeof(ItemDatabase), "itemIDList");
            private static readonly FieldInfo? itemDictionaryField = AccessTools.Field(typeof(ItemDatabase), "itemDictionary");
            private static readonly FieldInfo? itemCategoriesField = AccessTools.Field(typeof(ItemDatabase), "itemCategories");
            private static readonly FieldInfo? allWitchHatItemsField = AccessTools.Field(typeof(ItemDatabase), "allWitchHatItems");

            [HarmonyPatch("Initialize")]
            [HarmonyPostfix]
            public static void Initialize_Postfix()
            {
                if (itemIDListField == null || itemDictionaryField == null || itemCategoriesField == null || allWitchHatItemsField == null) return;
                {
                    List<ItemEntity> allWitchHatItems = (List<ItemEntity>)allWitchHatItemsField.GetValue(null);
                    List<int> itemIDList = (List<int>)itemIDListField.GetValue(null);
                    Dictionary<int, ItemEntity> itemDictionary = (Dictionary<int, ItemEntity>)itemDictionaryField.GetValue(null);
                    Dictionary<string, ItemCategoryEntity> itemCategories = (Dictionary<string, ItemCategoryEntity>)itemCategoriesField.GetValue(null);
                    if (ModConfig.Instance.ModifyCharm)
                    {
                        // 原版物品隐藏由工具库 ToolBoxContent.HiddenItems 统一处理。
                        // 模组物品分类由工具库 ContentPatches.ItemDatabase_Patch 统一注册。
                        foreach (ItemCategoryEntity itemCategoryEntity in itemCategories.Values)
                        {
                            if (itemCategoryEntity.id == TextFile.Combo_DarkCloud)
                            {
                                if (itemCategoryEntity.comboEffectPrefab.GetComponent<ComboEffect_DarkCloud>() is ComboEffect_DarkCloud DarkCloud)
                                {
                                    DarkCloud.defaultRestorePercent = 10;
                                    DarkCloud.addStatByCombo =
                                    [
                                        new(){ comboCount = 4, status = ["MIN_DARK_CLOUD/25"] },
                                        new(){ comboCount = 6, status = ["MIN_DARK_CLOUD/25"] },
                                        new(){ comboCount = 8, status = ["MIN_DARK_CLOUD/25"] },
                                        new(){ comboCount = 10, status = ["DARK_CLOUD_MULTISHOT/2"] },
                                    ];
                                }
                            }//乌云
                            else if (itemCategoryEntity.id == TextFile.Combo_Lake)
                            {
                                if (itemCategoryEntity.comboEffectPrefab.GetComponent<ComboEffectBase>() is ComboEffectBase Lake)
                                {
                                    Lake.addStatByCombo =
                                    [
                                        new(){ comboCount = 2, status = ["MAX_MP/10", "MP_REGEN/10"] },
                                        new(){ comboCount = 4, status = ["MAX_MP/15", "MP_REGEN/20"] },
                                        new(){ comboCount = 6, status = ["MAX_MP/20", "MP_SKILL_DAMAGE/5"] },
                                        new(){ comboCount = 8, status = ["MAX_MP/25", "MP_SKILL_DAMAGE/10"] },
                                        new(){ comboCount = 10, status = ["MAX_MP/30", "MP_SKILL_DAMAGE/20"] },
                                    ];
                                }
                            }//湖泊
                            else if (itemCategoryEntity.id == TextFile.Combo_Party)
                            {
                                if (itemCategoryEntity.comboEffectPrefab.GetComponent<ComboEffectBase>() is ComboEffectBase PARTY)
                                {
                                    PARTY.addStatByCombo =
                                    [
                                        new(){ comboCount = 2, status = ["ALL_PLAYER_DEFENSE/8"] },
                                        new(){ comboCount = 4, status = ["ALL_PLAYER_ALL_DAMAGE/8"] },
                                        new(){ comboCount = 6, status = ["ALL_PLAYER_ELEMENTAL_DAMAGE/8"] }
                                    ];
                                }
                            }//派对
                            else if (itemCategoryEntity.id == TextFile.Combo_Shadow)
                            {
                                if (itemCategoryEntity.comboEffectPrefab.GetComponent<ComboEffectBase>() is ComboEffectBase SHADOW)
                                {
                                    SHADOW.addStatByCombo =
                                    [
                                        new(){ comboCount = 2, status = ["EVASION/600"] },
                                        new(){ comboCount = 4, status = ["EVASION/700"] },
                                        new(){ comboCount = 6, status = ["EVASION/800"] },
                                        new(){ comboCount = 8, status = ["EVASION/1000"] },
                                        new(){ comboCount = 10, status = ["EVASION/1200", "IGNORE_DEFENSE/5"] },
                                    ];
                                }
                            }//影子
                            else if (itemCategoryEntity.id == TextFile.Combo_Elemental)
                            {
                                if (itemCategoryEntity.comboEffectPrefab.GetComponent<ComboEffectBase>() is ComboEffectBase ELEMENTAL)
                                {
                                    foreach (ComboEffectBase.ComboStat stat in ELEMENTAL.addStatByCombo)
                                    {
                                        if (stat.replaceEffectText)
                                        {
                                            stat.status =
                                            [
                                                "PHYSICAL_DAMAGE_AMP/10",
                                                "FIRE_DAMAGE_AMP/10",
                                                "ICE_DAMAGE_AMP/10",
                                                "LIGHTNING_DAMAGE_AMP/10",
                                                "WIND_DAMAGE_AMP/10",
                                            ];
                                            break;
                                        }
                                    }
                                }
                            }//元素
                            else if (itemCategoryEntity.id == TextFile.Combo_Academy)
                            {
                                if (itemCategoryEntity.comboEffectPrefab.GetComponent<ComboEffectBase>() is ComboEffectBase ACADEMY)
                                {
                                    ACADEMY.addStatByCombo =
                                    [
                                        new(){ comboCount = 2, status = ["MP_REGEN/10", "MP_STEAL/5"] },
                                        new(){ comboCount = 4, status = ["COOLDOWN_RECOVERY_SPEED/15"] },
                                        new(){ comboCount = 6, status = ["MAGIC_DAMAGE_BONUS/10"] },
                                        new(){ comboCount = 8, status = ["COOLDOWN_RECOVERY_SPEED/30"] },
                                        new(){ comboCount = 10, status = ["MAGIC_DAMAGE_BONUS/20"] },
                                    ];
                                }
                            }//学院
                        }
                    }

                    List<int> DisplayItems = [ 1305 ];
                    foreach (ItemEntity itemEntity in Resources.LoadAll<ItemEntity>("Item"))
                    {
                        if (itemIDList.Contains(itemEntity.id))
                        {
                            if (itemEntity.isDual && itemEntity.activeType != EItemActiveType.Hidden) BondingItems.Add(itemEntity.id);
                            else if (DisplayItems.Contains(itemEntity.id) && !BondingItems.Contains(itemEntity.id))
                            {
                                if (itemEntity.cannotBeReward) itemEntity.cannotBeReward = false;
                                if (itemEntity.activeType == EItemActiveType.Hidden) itemEntity.activeType = EItemActiveType.Default;
                                BondingItems.Add(itemEntity.id);
                            }
                        }
                        if (itemIDList.Contains(itemEntity.id) || ToolBoxContent.IsHiddenItem(itemEntity.id))
                        {
                            continue;
                        }
                        if (ModConfig.Instance.DisplayDisabledItems || DisplayItems.Contains(itemEntity.id))
                        {
                            if (!itemIDList.Contains(itemEntity.id)) itemIDList.Add(itemEntity.id);
                            if (!itemDictionary.ContainsKey(itemEntity.id)) itemDictionary.Add(itemEntity.id, itemEntity);
                        }
                    }
                    // 模组物品 ID 分配与注册由工具库 ContentPatches.ItemDatabase_Patch 统一处理；
                    // 双持物品通过 ToolBoxContent.ItemRegistered 回调补进 BondingItems。
                    if (ModConfig.Instance.DisableUniqueEffects)
                    {
                        foreach (ItemEntity item in itemDictionary.Values.Where(i => i.type == EItemType.Charm && i.resourcePrefab != null))
                        {
                            Charm_Basic charmBasic = item.resourcePrefab.GetComponent<Charm_Basic>();
                            if (charmBasic != null)
                            {
                                charmBasic.isUniqueEffect = false;
                            }
                        }
                    }
                    itemCategoriesField.SetValue(null, itemCategories);
                    itemIDListField.SetValue(null, itemIDList);
                    itemDictionaryField.SetValue(null, itemDictionary);
                    allWitchHatItemsField.SetValue(null, allWitchHatItems);
                }
            }

            [HarmonyPatch("GetRandomRarity")]
            [HarmonyPostfix]
            static void GetRandomRarity_Postfix(Random seed, float uncommon, float rare, float legend, ref EItemRarity __result)
            {
                if (!ModConfig.Instance.MonochromeMode_TABLET && (CurrentSephiriteType == Sephirite.Type.TABLET_BOSS || CurrentSephiriteType == Sephirite.Type.TABLET)) return;

                int Value = ModConfig.Instance.MonochromeMode;
                if (Value > 0)
                {
                    switch (Value)
                    {
                        case 1:
                            __result = EItemRarity.Common;
                            break;
                        case 2:
                            __result = EItemRarity.Uncommon;
                            break;
                        case 3:
                            __result = EItemRarity.Rare;
                            break;
                        case 4:
                            __result = EItemRarity.Legend;
                            break;
                    }
                }
            }
        }

        [HarmonyPatch(typeof(SocialIDDatabase))]
        public static class SocialIDDatabase_Patch
        {
            [HarmonyPatch("Initialize")]
            [HarmonyPostfix]
            public static void Initialize_Postfix()
            {
                SocialIDEntity social = SocialIDDatabase.FindByName("Traveler_Mercenary_WeaselKnight");
                if (social)
                {
                    foreach (ModItem Data in ModItemEntityData)
                    {
                        ItemEntity? ModItem = Data.Item;
                        if (ModItem == null) continue;
                        switch (ModItem.name)
                        {
                            case "ModItemEntity_RedDogSymbolA":
                            case "ModItemEntity_RedDogSymbolB":
                            case "ModItemEntity_RedDogSymbolC":
                                Charm_LeadNPC Effect = ModItem.resourcePrefab.GetComponent<Charm_LeadNPC>();
                                Effect.npcSocialID = SocialIDDatabase.FindByName("Traveler_Mercenary_WeaselKnight");
                                break;
                        }
                    }
                }
            }
        }

        [HarmonyPatch(typeof(HardModeDatebase))]
        public static class HardModeDatebase_Patch
        {
            [HarmonyPatch("Initialize")]
            [HarmonyPostfix]
            public static void Initialize_Postfix()
            {
                foreach (HardModeShardEntity shard in HardModeDatebase.GetAll())
                {
                    StarSephiriaMod.LogInfoDungeon($"困难模式条目：{shard.Name} ID：{shard.shardKey}");
                }
                // 模组困难模式碎片由工具库 ContentPatches.HardModeDatebase_Patch 统一注册。
                if (HardModeDatebase.data.TryGetValue("DIZZINESS", out HardModeShardEntity Dizziness))
                {
                    Dizziness.shardMaxLevel = 3;
                    Dizziness.effectPerLevel = [1, 2, 3];
                    Dizziness.stepIncreasePerLevel = [2, 2, 2];
                }
            }
        }

        [HarmonyPatch(typeof(MiracleDatabase))]
        public static class MiracleDatabase_Patch
        {
            [HarmonyPatch("Initialize")]
            [HarmonyPostfix]
            public static void Initialize_Postfix(MiracleDatabase __instance)
            {
                try
                {
                    if (ModConfig.Instance.DisplayDisabledItems)
                    {
                        GameObject[] array = Resources.LoadAll<GameObject>("Miracle");
                        for (int i = 0; i < array.Length; i++)
                        {
                            Miracle component = array[i].GetComponent<Miracle>();
                            if (component && !component.isEnabled)
                            {
                                RegisterInternalMethod.Invoke(null, [component]);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    StarSephiriaMod.LogError($"[MiracleDatabase]添加隐藏奇迹失败: {ex.Message}\n{ex.StackTrace}");
                }
            }
        }

        [HarmonyPatch(typeof(WeaponDatabase))]
        public static class WeaponDatabase_Patch
        {
            private static FieldInfo? weaponDictionaryField = null;

            [HarmonyPatch("Initialize")]
            [HarmonyPostfix]
            public static void Initialize_Postfix()
            {
                if (!ModConfig.Instance.DisplayDisabledItems) return;
                try
                {
                    if (weaponDictionaryField == null)
                    {
                        weaponDictionaryField = AccessTools.Field(typeof(WeaponDatabase), "weaponDictionary");
                    }

                    Dictionary<int, WeaponEntity> weaponDictionary = (Dictionary<int, WeaponEntity>)weaponDictionaryField.GetValue(null);
                    foreach (WeaponEntity weaponEntity in Resources.LoadAll<WeaponEntity>("Weapon"))
                    {
                        if (!weaponEntity.enabled)
                        {
                            weaponDictionary.Add(weaponEntity.id, weaponEntity);
                        }
                    }
                    weaponDictionaryField.SetValue(null, weaponDictionary);
                }
                catch (Exception ex)
                {
                    StarSephiriaMod.LogError($"[WeaponDatabase]添加隐藏武器失败: {ex.Message}\n{ex.StackTrace}");
                }
            }

            [HarmonyPatch("GetDefaultWeapons")]
            [HarmonyPostfix]
            public static void GetDefaultWeapons_Postfix(ref List<WeaponEntity> __result)
            {
                if (ModConfig.Instance.ModifyRandomWeaponOnStart)
                {
                    List<WeaponEntity> UseRandmon = [];
                    foreach (WeaponEntity Weapon in WeaponDatabase.GetAll())
                    {
                        if (Weapon.isDefaultWeapon) continue;
                        var EnhancementsList = WeaponDatabase.GetWeaponEnhancements(Weapon.id);
                        if (EnhancementsList?.Count > 0)
                        {
                            foreach (EnhancementMetadata metadata in EnhancementsList)
                            {
                                UseRandmon.Add(metadata.enhanced);
                            }
                        }
                    }
                    __result = UseRandmon;
                }
            }
        }


    }
}
