using FMOD.Studio;
using HarmonyLib;
using HeathenEngineering.SteamworksIntegration.API;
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
        [HarmonyPatch(typeof(UI_DimensionPocketPanel))]
        public static class UI_DimensionPocketPanel_Patch
        {
            [HarmonyPatch("Open")]
            [HarmonyPrefix]
            static void Open_Postfix(UI_DimensionPocketPanel __instance, PlayerAvatar playerAvatar, ref int cachedDimensionPocketStorage, List<ItemMetadata> cachedDimensionPocketItem)
            {
                List<ItemMetadata> cachedItems = cachedDimensionPocketItem;
                foreach (int itemId in BondingItems)
                {
                    var Item = ItemDatabase.FindItemById(itemId);
                    if (Item == null) continue;
                    if (Item.cannotBeReward) Item.cannotBeReward = false;
                    if (Item.activeType == EItemActiveType.Hidden) Item.activeType = EItemActiveType.Default;

                    bool exists = false;
                    foreach (ItemMetadata item in cachedItems)
                    {
                        if (item.entityID == itemId)
                        {
                            exists = true;
                            StarSephiriaMod.LogError($"许愿池中已有：{Item.Name}");
                            break;
                        }
                    }
                    if (!exists)
                    {
                        int Stack = 3;
                        if (Item.rarity == EItemRarity.Uncommon) Stack = 4;
                        else if (Item.rarity == EItemRarity.Rare) Stack = 5;
                        else if (Item.rarity == EItemRarity.Legend) Stack = 6;
                        if (cachedDimensionPocketStorage >= Stack)
                            cachedDimensionPocketItem.Add(new ItemMetadata(-1, itemId, 1));
                    }
                }
            }
        }

        [HarmonyPatch(typeof(UI_ShopPanel))]
        public static class UI_ShopPanel_Patch
        {
            private static readonly MethodInfo UpdateReplenishmentIconMethod = AccessTools.Method(typeof(UI_ShopPanel), "UpdateReplenishmentIcon");

            [HarmonyPatch("DoReplenishment")]
            [HarmonyPrefix]
            static bool DoReplenishment_Prefix(UI_ShopPanel __instance)
            {
                if (!ModConfig.Instance.ModifyMerchant || UpdateReplenishmentIconMethod == null)
                {
                    return true;
                }

                if (GameCamera.Instance.Observer != __instance.BuyerCharacter ||
                    UIManager.Instance.GetElement<UI_NewItemPicker>().CurrentAny ||
                    UIManager.Instance.GetElement<UI_NewItemPicker_Controller>().CurrentAny)
                {
                    return false;
                }

                UnitAI_NewBasic component = __instance.ShopCharacter.GetComponent<UnitAI_NewBasic>();
                if (!component)
                {
                    return false;
                }

                if (component.replenishments.Count > 0)
                {
                    bool flag = true;
                    foreach (UnitAI_NewBasic.ReplenishmentItem replenishment in component.replenishments)
                    {
                        if (!replenishment.purchased)
                        {
                            flag = false;
                            break;
                        }
                    }

                    if (flag)
                    {
                        UIManager.Instance.GetElement<UI_SystemMessage>().Open(__instance.allReplenishmentPurchasedText.ToString(), 3f);
                        __instance.notEnoughSapphireSoundEvent.Play();
                        return false;
                    }
                }

                int Use = 0;
                if (component.replenishmentTryCount >= 5) Use = int.MaxValue;
                if (ModConfig.ExtremeSimulation) Use = 0;
                if (GameCamera.Instance.Observer.TryGetComponent<PlayerLocalDataStorage>(out var component2) && GameCamera.Instance.Observer.TryGetComponent<PlayerSpawner>(out var _))
                {
                    if (component2.GetSapphire() >= Use)
                    {
                        __instance.replenishmentFlash.transform.SetAsLastSibling();
                        __instance.replenishmentFlash.gameObject.SetActive(value: true);
                        __instance.replenishmentFlash.ResetAnimation();
                        __instance.rerollSoundEvent.Play();
                        UIManager.Instance.GetElement<UI_FlashScreen>().Flash(new Color(0f, 0.765f, 1f, 0.12f), 0.1f, EFlashScreenTImeType.UNSCALED);
                        component.AddReplenishmentItemsClientside(2, 1);
                        UpdateReplenishmentIconMethod.Invoke(__instance, null);
                    }
                    else
                    {
                        UIManager.Instance.GetElement<UI_SystemMessage>().Open(__instance.notEnoughSapphireText.ToString(), 3f);
                        __instance.notEnoughSapphireSoundEvent.Play();
                    }
                }
                return false;
            }

            [HarmonyPatch("UpdateReplenishmentCost")]
            [HarmonyPrefix]
            static bool UpdateReplenishmentCost_Prefix(UI_ShopPanel __instance)
            {
                if (!ModConfig.Instance.ModifyMerchant)
                {
                    return true;
                }
                UnitAI_NewBasic component = __instance.ShopCharacter.GetComponent<UnitAI_NewBasic>();
                if (!component)
                {
                    return false;
                }
                string Use = (5 - component.replenishmentTryCount).ToString();
                if (ModConfig.ExtremeSimulation) Use = "免费";
                __instance.replenishmentCostText.text = Use;
                return false;
            }

            private static readonly FieldInfo? TradeMoneyFxField = AccessTools.Field(typeof(UI_ShopPanel), "tradeMoneyFx");
            [HarmonyPatch("HandleCustomMessageReceived")]
            [HarmonyPostfix]
            static void HandleCustomMessageReceived_Postfix(UI_ShopPanel __instance, string obj)
            {
                if (!obj.StartsWith("TradeMoneyAdded/") || !obj.EndsWith("/ReturnGold", StringComparison.Ordinal)) return;
                if (TradeMoneyFxField?.GetValue(__instance) is not UI_ShopPanelTradeMoneyFx Fx || Fx == null) return;

                Image? Icon = Fx.transform.Find("Image")?.GetComponent<Image>();
                if (Icon == null)
                {
                    Icon = Fx.GetComponentsInChildren<Image>(true).FirstOrDefault(I => I.enabled && I.sprite != null && I.sprite.name == "QuestGoldIcon");
                }
                Sprite? ModIcon = Tools.LoadModSprite("Item_TaxTreaty");
                if (Icon == null || ModIcon == null) return;
                Icon.sprite = ModIcon;
                Icon.preserveAspect = true;
            }
        }

        [HarmonyPatch(typeof(UI_CostumePanel))]
        public static class UI_CostumePanel_Patch
        {
            private static readonly FieldInfo PlayerField = AccessTools.Field(typeof(UI_CostumePanel), "playerAvatar");
            private static readonly FieldInfo startingItemIconsField = AccessTools.Field(typeof(UI_CostumePanel), "startingItemIcons");

            [HarmonyPatch("UpdateData")]
            [HarmonyPostfix]
            static void UpdateData_Postfix(UI_CostumePanel __instance, CostumeEntity costume)
            {
                if (!ModConfig.Instance.EnableCostumeModifier) return;
                try
                {
                    if (PlayerField == null || startingItemIconsField == null)
                    {
                        StarSephiriaMod.LogError("[UI_CostumePanel][UpdateData]反射获取失败");
                        return;
                    }
                    PlayerAvatar Player = (PlayerAvatar)PlayerField.GetValue(__instance);
                    List<UI_ItemIcon> startingItemIcons = (List<UI_ItemIcon>)startingItemIconsField.GetValue(__instance);

                    bool Unlocked = costume && (costume.costumeType == ECostumeUnlockType.Default
                        || costume.costumeType == ECostumeUnlockType.Dungreed
                        || CostumeDatabase.IsUnlocked(costume.id)
                        || (ScreenFader.Instance && ScreenFader.Instance.IsTestMode));
                    StringBuilder stringBuilder = new();
                    if (Unlocked && costume != null)
                    {
                        string FlavorText = costume.aFlavorText.ToString();
                        bool UseModText = false;
                        ModText.LoadText();
                        if (StarSephiriaMod.CostumeType.TryGetValue(Player.Name, out string useCostume) && useCostume == costume.id)
                        {
                            StarSephiriaMod.CostumeSkinType.TryGetValue(Player.Name, out string skin);
                            string Name = "";
                            if (!string.IsNullOrEmpty(skin) && CostumeSkins.TryGetName(skin, out string FoundName))
                                Name = FoundName;
                            if (ModText.CostumeTextMap.TryGetValue(Name, out string Effect))
                            {
                                FlavorText = Effect;
                                UseModText = true;
                            }
                        }
                        if (UseModText)
                        {
                            string[] stats = costume.stats;
                            ItemEntity[] item = costume.startingItems;
                            bool UseEffect = true;
                            StarSephiriaMod.ModifiedCostume(Player.Name, ref stats, ref item, ref UseEffect);
                            foreach (UI_ItemIcon ui_ItemIcon in startingItemIcons)
                            {
                                if (ui_ItemIcon)
                                {
                                    Object.Destroy(ui_ItemIcon.gameObject);
                                }
                            }
                            startingItemIcons.Clear();

                            bool flag2 = false;
                            foreach (ItemEntity itemEntity in item)
                            {
                                UI_ItemIcon ui_ItemIcon2 = Object.Instantiate<UI_ItemIcon>(__instance.startingItemIcon, __instance.startingItemContentsZone);
                                ui_ItemIcon2.SetItem(new ItemMetadata(-1, itemEntity.id, 1), null);
                                startingItemIcons.Add(ui_ItemIcon2);
                                flag2 = true;
                            }
                            __instance.startingItem.gameObject.SetActive(flag2);
                            __instance.tooltipEffectText.text = FlavorText;
                        }
                    }
                    else
                    {
                        __instance.startingItem.gameObject.SetActive(false);
                    }
                    if (Unlocked && costume != null && ModConfig.Instance.EnableCostumeTransmog)
                    {
                        string Hint = Tools.GetLocalization("Instruction_TransmogHint");
                        if (!string.IsNullOrEmpty(Hint))
                        {
                            __instance.tooltipEffectText.text = __instance.tooltipEffectText.text.TrimEnd()
                                + "\n- <indent=10>" + Hint + "</indent>";
                        }
                    }
                }
                catch (Exception ex)
                {
                    StarSephiriaMod.LogError($"[UI_CostumePanel][UpdateData]错误{ex}");
                }
            }
        }

        [HarmonyPatch(typeof(UI_PresetPanel))]
        public static class UI_PresetPanel_Patch
        {
            private static readonly FieldInfo costumeStartingItemIconsField = AccessTools.Field(typeof(UI_PresetPanel), "costumeStartingItemIcons");

            [HarmonyPatch("UpdateCostumeInfo")]
            [HarmonyPostfix]
            static void UpdateCostumeInfo_Postfix(UI_PresetPanel __instance, string forwardKey)
            {
                if (!ModConfig.Instance.EnableCostumeModifier) return;

                if (costumeStartingItemIconsField == null)
                {
                    StarSephiriaMod.LogError("[UpdateCostumeInfo][UI_PresetPanel]反射获取失败");
                    return;
                }

                List<UI_ItemIcon> StartingItemIcons = (List<UI_ItemIcon>)costumeStartingItemIconsField.GetValue(__instance);

                string @string = SaveManager.Current.GetString(forwardKey + "PlayerCostume", "PinkRabbit");
                CostumeEntity CostumeEntity = CostumeDatabase.FindCostumeByID(@string);
                string string2 = SaveManager.Current.GetString(forwardKey + "PlayerCostume_CurrentSkin_" + @string, "");
                CostumeSkinEntity CostumeSkin = CostumeDatabase.GetCostumeSkinByID(string2);
                if (string.IsNullOrWhiteSpace(string2))
                {
                    CostumeSkinEntity FindCostume = CostumeDatabase.FindDefaultCostumeSkin(@string);
                    if (FindCostume) CostumeSkin = FindCostume;
                }

                bool Unlocked = CostumeEntity && (CostumeEntity.costumeType == ECostumeUnlockType.Default
                || CostumeEntity.costumeType == ECostumeUnlockType.Dungreed
                || CostumeDatabase.IsUnlocked(CostumeEntity.id)
                || (ScreenFader.Instance && ScreenFader.Instance.IsTestMode));
                StringBuilder stringBuilder = new();
                if (Unlocked && CostumeEntity != null)
                {
                    string FlavorText = CostumeEntity.aFlavorText.ToString();
                    bool UseModText = false;
                    ModText.LoadText();
                    string Name = "";
                    if (CostumeSkin != null)
                    {
                        string SkinKey = CostumeSkin.skinID.ToSafeString();
                        if (!string.IsNullOrEmpty(SkinKey) && CostumeSkins.TryGetName(SkinKey, out string FoundName))
                            Name = FoundName;
                    }
                    if (ModText.CostumeTextMap.TryGetValue(Name, out string Effect))
                    {
                        FlavorText = Effect;
                        UseModText = true;
                    }
                    if (UseModText)
                    {
                        string[] stats = CostumeEntity.stats;
                        ItemEntity[] item = CostumeEntity.startingItems;
                        bool UseEffect = true;
                        StarSephiriaMod.LoadModCostumeEffect(Name, ref stats, ref item, ref UseEffect);
                        foreach (UI_ItemIcon ui_ItemIcon in StartingItemIcons)
                        {
                            if (ui_ItemIcon)
                            {
                                Object.Destroy(ui_ItemIcon.gameObject);
                            }
                        }
                        StartingItemIcons.Clear();

                        bool flag2 = false;
                        foreach (ItemEntity itemEntity in item)
                        {
                            UI_ItemIcon ui_ItemIcon2 = Object.Instantiate<UI_ItemIcon>(__instance.costumeStartingItemIcon, __instance.costumeStartingItemContentsZone);
                            ui_ItemIcon2.SetItem(new ItemMetadata(-1, itemEntity.id, 1), null);
                            StartingItemIcons.Add(ui_ItemIcon2);
                            flag2 = true;
                        }
                        __instance.costumeStartingItem.gameObject.SetActive(flag2);
                        __instance.costumeEffectText.text = FlavorText;
                    }
                }
            }
        }

        [HarmonyPatch(typeof(UI_WeaponEnhancementButton))]
        public static class UI_WeaponEnhancementButton_Patch
        {
            [HarmonyPatch("SetWeaponMethod")]
            [HarmonyPostfix]
            static void SetWeaponMethod_Postfix(UI_WeaponEnhancementButton __instance, UI_WeaponEnhancementPanel panel, WeaponSimple currentWeapon, EnhancementMetadata enhancementMetadata)
            {
                try
                {
                    ModText.LoadText();
                    if (ModText.WeaponTextMap.TryGetValue(enhancementMetadata.enhanced.id, out var value) && ModConfig.Instance.EnableWeaponModifier && value.Item1 != "")
                    {
                        __instance.effectText.text = value.Item1;
                    }
                }
                catch (Exception ex)
                {
                    StarSephiriaMod.LogError($"[UI_WeaponEnhancementButton][SetWeaponMethod]错误{ex}");
                }
            }
        }

        [HarmonyPatch(typeof(UI_WeaponTooltip))]
        public static class UI_WeaponTooltip_Patch
        {
            private static readonly FieldInfo openKeywordsCoroutineField = AccessTools.Field(typeof(UI_WeaponTooltip), "openKeywordsCoroutine");
            private static readonly MethodInfo openKeywordsCoroutineMethod = AccessTools.Method(typeof(UI_WeaponTooltip), "OpenKeywordsCoroutine");
            private static GameObject? HardLevel = null;
            private static TextMeshProUGUI? HardLevelText = null;

            [HarmonyPatch("Open")]
            [HarmonyPostfix]
            static void Open_Postfix(UI_WeaponTooltip __instance, IUITooltipOpener target, RectTransform attached, Vector2 offset, ITooltip data)
            {
                if (!ModConfig.Instance.EnableWeaponModifier) return;
                if (openKeywordsCoroutineField == null || openKeywordsCoroutineMethod == null)
                {
                    StarSephiriaMod.LogError("[UI_WeaponTooltip][Open]反射获取失败");
                    return;
                }
                Coroutine coroutine = (Coroutine)openKeywordsCoroutineField.GetValue(__instance);
                IEnumerator result = (IEnumerator)openKeywordsCoroutineMethod.Invoke(__instance, null);

                WeaponEntity? weaponEntity = null;
                WeaponAddon[]? array2 = null;
                WeaponSimple? weaponSimple = data as WeaponSimple;
                if (weaponSimple != null)
                {
                    weaponEntity = WeaponDatabase.FindWeaponById(weaponSimple.entityId);
                    array2 = weaponSimple.addons;
                }
                else
                {
                    WeaponEntity? weaponEntity2 = data as WeaponEntity;
                    if (weaponEntity2 != null)
                    {
                        weaponEntity = weaponEntity2;
                        if (weaponEntity.mainWeaponPrefab != null)
                        {
                            WeaponSimple component = weaponEntity.mainWeaponPrefab.GetComponent<WeaponSimple>();
                            if (component != null) array2 = component.addons;
                        }
                    }
                }
                if (weaponEntity != null && array2 != null)
                {
                    bool falg = false;
                    int Stack = 1;
                    string[] ModifyWeaponToopTip = ["", ""];
                    ModText.LoadText();
                    WeaponEntity Orig = weaponEntity;
                    while (ModText.WeaponTextMap.TryGetValue(weaponEntity.id, out var value))
                    {
                        falg = true;
                        ModifyWeaponToopTip[Stack] = value.Item1;
                        weaponEntity = WeaponDatabase.FindWeaponById(value.Item2);
                        Stack -= 1;
                        if (Stack < 0) break;
                        continue;
                    }
                    if (!ModText.WeaponTextMap.TryGetValue(weaponEntity.id, out _) && array2.Length <= 1 && ModifyWeaponToopTip[0] == "" && ModifyWeaponToopTip[1] != "")
                    {
                        ModifyWeaponToopTip[0] = ModifyWeaponToopTip[1];
                    }
                    if (falg)
                    {
                        Stack = 0;
                        int NoTooptip = 0;
                        foreach (WeaponAddon weaponAddon in array2)
                        {
                            if (NoTooptip > 1)
                            {
                                continue;
                            }
                            if (ModifyWeaponToopTip[Stack] != "")
                            {
                                __instance.upgradeTextBoxes[Stack].SetText(ModifyWeaponToopTip[Stack]);
                                Stack = 1;
                                NoTooptip += 1;
                                continue;
                            }
                            __instance.upgradeTextBoxes[Stack].SetText(weaponAddon.GetEffectText());
                            Stack = 1;
                            NoTooptip += 1;
                        }
                    }
                    if (coroutine != null)
                    {
                        __instance.StopCoroutine(coroutine);
                        openKeywordsCoroutineField.SetValue(__instance, null);
                    }
                    if (!__instance.attachedWorldTarget)
                    {
                        openKeywordsCoroutineField.SetValue(__instance, __instance.StartCoroutine(result));
                    }

                    if (HardLevel == null)
                    {
                        Sprite? Icon = Tools.LoadModSprite("HardIcon");
                        if(Icon != null)
                        {
                            int Value = SaveManager.Current.GetInt("[Star's Sephiria Mod]HardModePoint_Weapon_" + Orig.id, 0);
                            if (Value > 0)
                            {
                                HardLevel = CreateIconTextGroup(__instance.weaponNameText, Value.ToString(), Icon);
                            }
                        }
                    }
                    else
                    {
                        int Value = SaveManager.Current.GetInt("[Star's Sephiria Mod]HardModePoint_Weapon_" + Orig.id, 0);
                        if (Value > 0 && HardLevelText != null)
                        {
                            HardLevelText.text = Value.ToString();
                            Color TextColor = Color.Lerp(Color.white, Color.gold, Mathf.Clamp(Value, 0, 99) * 0.01f);
                            if (Value >= 100) TextColor = Color.red;
                            HardLevelText.color = TextColor;
                            HardLevel.SetActive(true);
                        }
                        else HardLevel.SetActive(false);
                    }
                }
            }

            public static GameObject CreateIconTextGroup(TextMeshProUGUI originalText, string leftContent, Sprite iconSprite, float iconSize = 24, float gapIconText = 4, float gapTextOrigin = 5)
            {
                RectTransform originRt = originalText.rectTransform;
                GameObject container = new("IconTextGroup");
                container.transform.SetParent(originRt.parent, false);
                RectTransform containerRt = container.AddComponent<RectTransform>();
                containerRt.anchorMin = originRt.anchorMin;
                containerRt.anchorMax = originRt.anchorMax;
                containerRt.pivot = originRt.pivot;
                containerRt.anchoredPosition = originRt.anchoredPosition;

                HorizontalLayoutGroup hlg = container.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = gapIconText;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;

                GameObject iconObj = new("Icon");
                iconObj.transform.SetParent(container.transform, false);
                Image icon = iconObj.AddComponent<Image>();
                icon.sprite = iconSprite;
                icon.preserveAspect = true;
                RectTransform iconRt = icon.rectTransform;
                iconRt.sizeDelta = new Vector2(iconSize, iconSize);

                GameObject textObj = new("LeftText");
                textObj.transform.SetParent(container.transform, false);
                TextMeshProUGUI leftTMP = textObj.AddComponent<TextMeshProUGUI>();
                leftTMP.font = originalText.font;
                leftTMP.fontSize = originalText.fontSize;
                leftTMP.color = originalText.color;
                leftTMP.text = leftContent;
                leftTMP.alignment = TextAlignmentOptions.Midline;
                HardLevelText = leftTMP;

                originalText.ForceMeshUpdate();
                leftTMP.ForceMeshUpdate();
                containerRt.anchoredPosition = new Vector2(originRt.anchoredPosition.x - gapTextOrigin, originRt.anchoredPosition.y);
                return container;
            }
        }

        [HarmonyPatch(typeof(UI_PlayerHP))]
        public static class UI_PlayerHP_Patch
        {
            [HarmonyPatch("Connect")]
            [HarmonyPostfix]
            static void Connect_Postfix(UI_PlayerHP __instance, GameObject playerObject)
            {
                PlayerAvatar Player = playerObject.GetComponent<PlayerAvatar>();

                GameObject textObj = new("CustomText");
                GameObject textObj3 = new("CustomText3");
                textObj.transform.SetParent(__instance.transform);
                textObj3.transform.SetParent(__instance.transform);
                // 查找或创建新的文本组件
                TextMeshProUGUI? customText = textObj.AddComponent<TextMeshProUGUI>();
                TextMeshProUGUI? customText3 = textObj3.AddComponent<TextMeshProUGUI>();

                // 设置样式
                customText.font = customText3.font = __instance.pingText.font;
                customText.fontSize = 16;
                customText.color = Color.cyan;
                customText.alignment = TextAlignmentOptions.TopLeft;
                // 设置位置
                RectTransform rect = textObj.GetComponent<RectTransform>();
                RectTransform rect3 = textObj3.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(200, 50);
                rect.anchorMin = rect3.anchorMin = new Vector2(1, 1);
                rect.anchorMax = rect3.anchorMax = new Vector2(1, 1);
                rect.pivot = rect3.pivot = new Vector2(1, 1);

                rect3.sizeDelta = new Vector2(400, 100);
                customText3.color = Color.white;
                customText3.fontSize = 18;
                customText3.alignment = TextAlignmentOptions.TopLeft;

                // 存储引用供后续使用
                CustomTextController ModText = __instance.gameObject.AddComponent<CustomTextController>();
                ModText.CustomText = customText;
                ModText.CustomText3 = customText3;
                ModText.Player = Player;
            }
        }

        [HarmonyPatch(typeof(UI_ScrollToSelectionForInventory))]
        public static class UI_ScrollToSelectionForInventory_Patch
        {
            [HarmonyPatch("UpdateVerticalScrollPosition")]
            [HarmonyPrefix]
            static bool UpdateVerticalScrollPosition_Prefix(UI_ScrollToSelectionForInventory __instance, RectTransform selection)
            {
                return false;
            }
        }

        [HarmonyPatch(typeof(UI_HardModePanel))]
        public static class UI_HardModePanel_Patch
        {
            [HarmonyPatch("Awake")]
            [HarmonyPostfix]
            static void Awake_Postfix(UI_HardModePanel __instance)
            {
                GameObject template = __instance.shardLevelIcons[0];
                Transform parent = template.transform.parent;
                GameObject[] newIcons = new GameObject[10];
                __instance.shardLevelIcons.CopyTo(newIcons, 0);
                for (int i = __instance.shardLevelIcons.Length; i < 10; i++)
                {
                    GameObject newIcon = Object.Instantiate(template, parent);
                    newIcon.name = "ShardLevelIcon_" + i;
                    RectTransform rt = newIcon.GetComponent<RectTransform>();
                    rt.anchoredPosition = new Vector2(i * 20f, 0f);
                    newIcon.SetActive(false);
                    newIcons[i] = newIcon;
                }
                __instance.shardLevelIcons = newIcons;
            }
        }

        [HarmonyPatch(typeof(UI_BossHPBar))]
        public static class UI_BossHPBar_Patch
        {
            private static readonly FieldInfo bossAvatarField = AccessTools.Field(typeof(UI_BossHPBar), "bossAvatar");
            public static TextMeshProUGUI? LifeText;
            public static GameObject? HPValueText;
            public static float OldLife = -1;
            public static float ExMaxLife = 0;

            private static UI_BossHPBar? CachedBar;
            private static UnitAvatar? CachedBossAvatar;
            private static float NextFieldRefresh;

            [HarmonyPatch("OnOpened")]
            [HarmonyPostfix]
            private static void OnOpened_Postfix(UI_BossHPBar __instance)
            {
                if (__instance == null || __instance.barImage == null) return;
                CachedBar = null; // 重新打开时强制刷新 boss 引用

                if (LifeText == null)
                {
                    HPValueText = new GameObject("HPValueText", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Canvas));
                    HPValueText.transform.SetParent(__instance.barImage.transform, false);
                    HPValueText.transform.SetAsLastSibling();
                    Canvas canvas = HPValueText.GetComponent<Canvas>();
                    canvas.overrideSorting = true;
                    canvas.sortingOrder = 9999;
                    LifeText = HPValueText.GetComponent<TextMeshProUGUI>();
                    if (__instance.nameText != null)
                    {
                        LifeText.font = __instance.nameText.font;
                        LifeText.fontSharedMaterial = __instance.nameText.fontSharedMaterial;
                    }

                    LifeText.fontSize = 10;
                    LifeText.color = Color.white;
                    LifeText.outlineColor = Color.black;
                    LifeText.outlineWidth = 0.15f;
                    LifeText.alignment = TextAlignmentOptions.Center;

                    RectTransform rect = LifeText.rectTransform;
                    rect.anchorMin = new Vector2(0.5f, 0.5f);
                    rect.anchorMax = new Vector2(0.5f, 0.5f);
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.anchoredPosition = Vector2.zero;
                    rect.sizeDelta = new Vector2(200, 24);
                }
            }

            [HarmonyPatch("Update")]
            [HarmonyPostfix]
            static void Update_Postfix(UI_BossHPBar __instance)
            {
                if (bossAvatarField == null)
                {
                    StarSephiriaMod.LogError("[UI_BossHPBar][UpdateHP]报错");
                    return;
                }

                if (CachedBar != __instance || Time.unscaledTime >= NextFieldRefresh)
                {
                    CachedBar = __instance;
                    CachedBossAvatar = (UnitAvatar)bossAvatarField.GetValue(__instance);
                    NextFieldRefresh = Time.unscaledTime + 0.25f;
                }

                UnitAvatar? bossAvatar = CachedBossAvatar;
                if (bossAvatar != null)
                {
                    bool falg = false;
                    if (bossAvatar.name.Replace("(Clone)", "") == "MadArmadillo")
                    {
                        if (Unit_ArmadilloGolem_Patch.Golem != null)
                        {
                            bossAvatar = Unit_ArmadilloGolem_Patch.Golem;
                            falg = true;
                        }
                    }
                    if (LifeText != null)
                    {
                        if (ExMaxLife <= 0)
                        {
                            ExMaxLife = bossAvatar.MaxHp;
                        }
                        else if (bossAvatar.hp > OldLife && OldLife > 0)
                        {
                            ExMaxLife += bossAvatar.hp - OldLife;
                        }
                        OldLife = bossAvatar.hp;
                        string NewLine = falg ? "\n" : "";
                        LifeText.text = NewLine + $"{GetHpToString(bossAvatar.hp)} / {GetHpToString(bossAvatar.MaxHp)}";
                        if (ExMaxLife > bossAvatar.MaxHp)
                        {
                            LifeText.text += $" ({GetHpToString(ExMaxLife)})";
                        }
                    }
                }
            }

            private static string GetHpToString(float Value)
            {
                if (Value < 100000000)
                    return Value.ToString("#0");
                return Value.ToString("E2");
            }

            [HarmonyPatch("OnClosed")]
            [HarmonyPostfix]
            private static void OnClosed_Postfix(UI_BossHPBar __instance)
            {
                LifeText = null;
                HPValueText = null;
                ExMaxLife = 0;
                OldLife = -1;
            }
        }

        [HarmonyPatch(typeof(UI_GameOver_DealLabel))]
        public static class UI_GameOver_DealLabel_Patch
        {
            [HarmonyPatch("Initialize")]
            [HarmonyPostfix]
            static void Initialize_Postfix(UI_GameOver_DealLabel __instance, EDamageElementalType elementalType, float value)
            {
                if (elementalType != ModElements.Wind) return;
                __instance.damageValueText.text = $"<voffset=-1.01><size=10><sprite=\"keyword\" name=KeywordIcon_Wind></size></voffset>{value:0}";
                __instance.dealRatioImage.color = ModElements.WindColor;
            }
        }

        [HarmonyPatch(typeof(UI_GameOverLabel))]
        public static class UI_GameOverLabel_Patch
        {
            [HarmonyPatch("CaptureRunHistoryDetails")]
            [HarmonyPostfix]
            static void CaptureRunHistoryDetails_Postfix(PlayerSpawner spawner, RunHistoryPlayerData data)
            {
                if (spawner == null || data == null) return;
                AvatarStatsHooker? Hooker = spawner.GetComponent<AvatarStatsHooker>();
                if (Hooker == null) return;
                if (data.stats.Any(Stat => Stat != null && Stat.id == ModText.WindDamage)) return;
                string Value = Hooker.HookStat(ModText.WindDamage, out AvatarStatsHooker.EStatValueSign Sign, out _);
                data.stats.Add(new RunHistoryStatData { id = ModText.WindDamage, value = Value ?? "", sign = (int)Sign });
            }
        }

        [HarmonyPatch(typeof(UI_RunResultPanel))]
        public static class UI_RunResultPanel_Patch
        {
            [HarmonyPatch("BindStats")]
            [HarmonyPrefix]
            static void BindStats_Prefix(UI_RunResultPanel __instance)
            {
                EnsureWindColor(__instance);
                EnsureWindStat(__instance);
            }

            [HarmonyPatch("BindDamageView")]
            [HarmonyPrefix]
            static void BindDamageView_Prefix(UI_RunResultPanel __instance)
            {
                EnsureWindColor(__instance);
            }

            private static void EnsureWindColor(UI_RunResultPanel Instance)
            {
                int WindIndex = (int)ModElements.Wind;
                Color[]? Colors = Instance.dealColorsByElemental;
                if (Colors != null && Colors.Length > WindIndex) return;
                Color[] NewColors = new Color[WindIndex + 1];
                for (int i = 0; i < NewColors.Length; i++) NewColors[i] = Color.white;
                if (Colors != null) Array.Copy(Colors, NewColors, Colors.Length);
                NewColors[WindIndex] = ModElements.WindColor;
                Instance.dealColorsByElemental = NewColors;
            }

            private static void EnsureWindStat(UI_RunResultPanel Instance)
            {
                string[]? Hooks = Instance.elementalHookIds;
                TextMeshProUGUI[]? Values = Instance.elementalValueTexts;
                if (Hooks == null || Values == null || Hooks.Length <= 0 || Values.Length <= 0) return;
                if (Array.IndexOf(Hooks, ModText.WindDamage) >= 0) return;
                int OriginalCount = Math.Min(Hooks.Length, Values.Length);

                int TemplateIndex = Array.IndexOf(Hooks, "LIGHTNING_DAMAGE");
                if (TemplateIndex < 0 || TemplateIndex >= OriginalCount) TemplateIndex = OriginalCount - 1;
                TextMeshProUGUI? Template = Values[TemplateIndex];
                if (Template == null) return;

                Transform? Block = FindElementBlock(Template.transform);
                if (Block == null || Block.parent == null || Block == Template.transform) return;

                GameObject Clone = Object.Instantiate(Block.gameObject, Block.parent);
                Clone.name = "Elemental_WindDamage";
                Clone.transform.SetSiblingIndex(Block.GetSiblingIndex() + 1);

                UI_LocalizationStringText? Label = Clone.GetComponentsInChildren<UI_LocalizationStringText>(true)
                    .FirstOrDefault(Text => Text != null && IsElementKey(Text.valueString?.key));
                if (Label != null) Label.UpdateKey("Elemental_Wind");
                else
                {
                    LocalizedText? LegacyLabel = Clone.GetComponentsInChildren<LocalizedText>(true)
                        .FirstOrDefault(Text => Text != null && IsElementKey(Text.str?.key));
                    if (LegacyLabel != null) LegacyLabel.ChangeKey("Elemental_Wind");
                }

                Sprite? WindIcon = KeywordDatabase.GetEntity("WindDamage")?.keywordImage;
                Sprite? LightningIcon = KeywordDatabase.GetEntity("LightningDamage")?.keywordImage;
                Image[] BlockImages = Block.GetComponentsInChildren<Image>(true);
                Image? TemplateIcon = LightningIcon != null
                    ? BlockImages.FirstOrDefault(Icon => Icon.sprite == LightningIcon)
                    : null;
                if (TemplateIcon == null)
                {
                    List<Image> IconCandidates = BlockImages.Where(Icon => Icon.sprite != null).ToList();
                    if (IconCandidates.Count == 1) TemplateIcon = IconCandidates[0];
                }
                if (WindIcon != null && TemplateIcon != null && TemplateIcon.sprite != null)
                {
                    Sprite TemplateSprite = TemplateIcon.sprite;
                    Image? CloneIcon = Clone.GetComponentsInChildren<Image>(true)
                        .FirstOrDefault(Icon => Icon.sprite == TemplateSprite);
                    if (CloneIcon != null) CloneIcon.sprite = WindIcon;
                }

                Transform? CloneValueTransform = FindRelative(Clone.transform, Block, Template.transform);
                TextMeshProUGUI? CloneValue = CloneValueTransform != null ? CloneValueTransform.GetComponent<TextMeshProUGUI>() : null;
                if (CloneValue == null)
                {
                    Object.Destroy(Clone);
                    return;
                }
                CloneValue.color = ModElements.WindColor;

                Instance.elementalValueTexts = Values.Append(CloneValue).ToArray();
                Instance.elementalHookIds = Hooks.Append(ModText.WindDamage).ToArray();

                RelayoutElementBlocks(Instance, Block, Clone.transform, Values, OriginalCount);
            }

            private static bool IsElementKey(string? Key)
            {
                return !string.IsNullOrEmpty(Key) && Key.StartsWith("Elemental_");
            }

            private static int CountElementLabels(Transform Root)
            {
                int Count = Root.GetComponentsInChildren<UI_LocalizationStringText>(true)
                    .Count(Text => Text != null && IsElementKey(Text.valueString?.key));
                Count += Root.GetComponentsInChildren<LocalizedText>(true)
                    .Count(Text => Text != null && IsElementKey(Text.str?.key));
                return Count;
            }

            private static Transform? FindElementBlock(Transform Value)
            {
                Sprite? LightningIcon = KeywordDatabase.GetEntity("LightningDamage")?.keywordImage;
                Transform Current = Value;
                Transform Last = Value;
                for (int Depth = 0; Depth < 6 && Current != null; Depth++)
                {
                    if (Current != Value)
                    {
                        if (CountElementLabels(Current) == 1) return Current;
                        Image[] Images = Current.GetComponentsInChildren<Image>(true);
                        if (LightningIcon != null && Images.Any(Icon => Icon.sprite == LightningIcon)) return Current;
                        int TextCount = Current.GetComponentsInChildren<TextMeshProUGUI>(true).Length;
                        int IconCount = Images.Count(Icon => Icon.sprite != null);
                        if (TextCount <= 2 && IconCount >= 1 && IconCount <= 2) return Current;
                    }
                    Last = Current;
                    Current = Current.parent;
                }
                return Value.parent;
            }

            private static Transform? FindRelative(Transform Root, Transform OriginalRoot, Transform Target)
            {
                List<int> Path = [];
                Transform? Current = Target;
                while (Current != null && Current != OriginalRoot)
                {
                    Path.Add(Current.GetSiblingIndex());
                    Current = Current.parent;
                }
                if (Current == null) return null;
                Transform Result = Root;
                for (int i = Path.Count - 1; i >= 0; i--)
                    Result = Result.GetChild(Path[i]);
                return Result;
            }

            private static void RelayoutElementBlocks(UI_RunResultPanel Instance, Transform TemplateBlock, Transform Clone, TextMeshProUGUI[] OriginalValues, int OriginalCount)
            {
                Transform? Parent = TemplateBlock.parent;
                if (Parent == null) return;
                if (Parent.GetComponent<LayoutGroup>() != null) return;

                List<RectTransform> Group = [];
                List<RectTransform> Originals = [];
                foreach (Transform Child in Parent)
                {
                    if (Child is not RectTransform Rect) continue;
                    bool IsClone = Child == Clone;
                    bool HasOriginal = false;
                    for (int i = 0; i < OriginalCount && i < OriginalValues.Length; i++)
                    {
                        TextMeshProUGUI? Value = OriginalValues[i];
                        if (Value != null && Value.transform.IsChildOf(Child))
                        {
                            HasOriginal = true;
                            break;
                        }
                    }
                    if (IsClone || HasOriginal)
                    {
                        if (!Group.Contains(Rect)) Group.Add(Rect);
                        if (HasOriginal && !Originals.Contains(Rect)) Originals.Add(Rect);
                    }
                }
                if (Group.Count <= 1 || Originals.Count < 2) return;
                Group.Sort((A, B) => A.GetSiblingIndex().CompareTo(B.GetSiblingIndex()));
                Originals.Sort((A, B) => A.GetSiblingIndex().CompareTo(B.GetSiblingIndex()));

                // 沿用原 4 个元素的间距，只把整组居中扩展到 5 个，不按容器宽度拉满
                Vector2 First = Originals[0].anchoredPosition;
                Vector2 Last = Originals[^1].anchoredPosition;
                Vector2 Dir = (Last - First).normalized;
                float Step = (Last - First).magnitude / (Originals.Count - 1);
                Vector2 Center = (First + Last) * 0.5f;
                float HalfSpan = Step * (Group.Count - 1) * 0.5f;
                for (int i = 0; i < Group.Count; i++)
                    Group[i].anchoredPosition = Center + Dir * (-HalfSpan + Step * i);
            }
        }

        [HarmonyPatch(typeof(UI_HardModeIndicator))]
        public static class UI_HardModeIndicator_Patch
        {
            private const float ModeRowGap = 2f;
            private const float ModeFontScale = 0.7f;
            private static GameObject? BossRushRow;
            private static GameObject? InfiniteRow;
            private static GameObject? SimulationRow;
            // 以后要替换右侧图标：给这里赋 Sprite；null 表示隐藏。
            private static Sprite? ModeRowIconSprite = null;

            [HarmonyPatch("CheckHUDMapVisible")]
            [HarmonyPostfix]
            static void CheckHUDMapVisible_Postfix(UI_HardModeIndicator __instance)
            {
                if (__instance == null || __instance.indicator == null) return;

                float FontSize = __instance.stageText != null && __instance.stageText.fontSize > 1f ? __instance.stageText.fontSize : 20f;
                float FirstStep = Mathf.Max(FontSize * 1.1f, 16f) + ModeRowGap;
                float RowStep = Mathf.Max(FontSize * ModeFontScale * 1.05f, 10f) + ModeRowGap;
                float Y = __instance.indicator.gameObject.activeSelf ? -FirstStep : 0f;
                RefreshModeRow(__instance, ref BossRushRow, "ModeRow_BossRush", ModConfig.BossRushMode, "ModModeRow_BossRush", ref Y, RowStep);
                RefreshModeRow(__instance, ref InfiniteRow, "ModeRow_Infinite", ModConfig.InfiniteMode, "ModModeRow_Infinite", ref Y, RowStep);
                RefreshModeRow(__instance, ref SimulationRow, "ModeRow_Simulation", ModConfig.ExtremeSimulation, "ModModeRow_Simulation", ref Y, RowStep);
            }

            private static void RefreshModeRow(UI_HardModeIndicator Owner, ref GameObject? Row, string Name, bool Show, string LabelKey, ref float Y, float RowStep)
            {
                Transform? Parent = Owner.indicator.parent;
                if (Parent == null) return;

                if (Row == null)
                {
                    Row = Object.Instantiate(Owner.indicator.gameObject, Parent);
                    Row.name = Name;
                }
                else if (Row.transform.parent != Parent)
                {
                    Row.transform.SetParent(Parent, false);
                }

                Row.SetActive(Show);
                if (!Show) return;

                RectTransform Original = Owner.indicator;
                RectTransform RowRect = Row.GetComponent<RectTransform>();
                if (RowRect != null)
                {
                    RowRect.anchorMin = Original.anchorMin;
                    RowRect.anchorMax = Original.anchorMax;
                    RowRect.pivot = Original.pivot;
                    RowRect.localScale = Original.localScale;
                    RowRect.localRotation = Original.localRotation;
                    RowRect.anchoredPosition = new Vector2(
                        Original.anchoredPosition.x,
                        Original.anchoredPosition.y + Y);
                }
                Y -= RowStep;

                TextMeshProUGUI? Text = Row.GetComponentInChildren<TextMeshProUGUI>(true);
                if (Text != null)
                {
                    Text.text = Tools.GetLocalization(LabelKey);
                    Text.enableAutoSizing = false;
                    if (Owner.stageText != null) Text.fontSize = Owner.stageText.fontSize * ModeFontScale;
                    Text.alignment = TextAlignmentOptions.MidlineLeft;
                    Text.overflowMode = TextOverflowModes.Overflow;
                }

                foreach (Image Icon in Row.GetComponentsInChildren<Image>(true))
                {
                    if (Icon.sprite == null) continue;
                    if (ModeRowIconSprite != null) Icon.sprite = ModeRowIconSprite;
                    Icon.enabled = ModeRowIconSprite != null;
                }
            }
        }

        [HarmonyPatch(typeof(UI_MiraclePanel))]
        public static class UI_MiraclePanel_Patch
        {
            [HarmonyPatch("SetController")]
            [HarmonyPostfix]
            static void SetController_Postfix(UI_MiraclePanel __instance)
            {
                if (ModConfig.ExtremeSimulation && __instance.rerollButton != null)
                    __instance.rerollButton.SetActive(true);
            }

            [HarmonyPatch("UpdateRerollText")]
            [HarmonyPostfix]
            static void UpdateRerollText_Postfix(UI_MiraclePanel __instance)
            {
                if (!ModConfig.ExtremeSimulation || __instance.rerollButton == null) return;
                if (__instance.rerollButton.TryGetComponent<UI_HorayButton>(out UI_HorayButton Button))
                    Button.interactable = true;
            }
        }

        [HarmonyPatch(typeof(UI_SephiriteRewardPanel))]
        public static class UI_SephiriteRewardPanel_Patch
        {
            private const int CommonColumn = 0;
            private const int UncommonColumn = 1;
            private const int RareColumn = 2;
            private const int LegendColumn = 3;
            private const int TabletColumn = 4;
            private const int ExtraColumn = 5;
            private const int TotalColumns = ExtraColumn + 1;
            private const int RowsPerColumn = ExtremeRewardColumnCount; // 每列 6 个
            // 网格尺寸调参：整体缩放、横/纵额外间距。
            // 位置锚点固定：稀有列（第 3 列）中线对齐原环中心 X，第 3/4 行中点对齐原环中心 Y。
            private const float GridScale = 0.8f;
            private const float GridGapX = 22f;
            private const float GridGapY = 12f;

            private static readonly FieldInfo RewardElementsField = AccessTools.Field(typeof(UI_SephiriteRewardPanel), "rewardElements");
            private static readonly FieldInfo OpenedAvatarField = AccessTools.Field(typeof(UI_SephiriteRewardPanel), "openedAvatar");

            /// <summary>
            /// 极限模拟战布局：
            /// - 普通类型：品质 4 列 + 石板 1 列 + 角色追加列；
            /// - 固定神器（CHARM）：品质 4 列 + 角色追加列，无石板列；
            /// - 固定石板（TABLET/TABLET_BOSS）：石板品质 4 列 + 角色追加列，无单独石板列；
            ///   被根之退（WEAKBOSSTABLET）限制时只显示对应品质一列。
            /// </summary>
            [HarmonyPatch("AlignIcon")]
            [HarmonyPostfix]
            static void AlignIcon_Postfix(UI_SephiriteRewardPanel __instance)
            {
                if (!ModConfig.ExtremeSimulation) return;
                if (__instance == null || __instance.sephirite == null) return;
                if (__instance.rewardCenterPosition == null || __instance.rewardZone == null) return;
                if (RewardElementsField == null) return;
                if (RewardElementsField.GetValue(__instance) is not List<UI_SephiriteRewardElement> Elements || Elements.Count == 0) return;

                PlayerAvatar? Avatar = OpenedAvatarField?.GetValue(__instance) as PlayerAvatar;
                Sephirite.Type SephType = __instance.sephirite.type;
                ExtremeRewardPlan Plan = new(SephType);

                bool CostumeExtra = false;
                if (Avatar != null)
                {
                    if (!Plan.FixedTablet)
                        CostumeExtra = ModTools.CostumeSkinUse(Avatar.Name, "Squirrel_3", false);
                    if (!CostumeExtra && SephType == Sephirite.Type.NORMAL)
                        CostumeExtra = ModTools.CostumeSkinUse(Avatar.Name, "Crocodile_2", false);
                }

                // 角色追加项固定由生成后置追加在最后，最多 1 个。
                int ExtraCount = CostumeExtra ? 1 : 0;
                ExtraCount = Mathf.Min(ExtraCount, Elements.Count);
                int BaseCount = Elements.Count - ExtraCount;

                Vector2 IconSize = new(64f, 64f);
                if (__instance.rewardPrefab != null && __instance.rewardPrefab.rectTransform != null)
                {
                    Vector2 PrefabSize = __instance.rewardPrefab.rectTransform.sizeDelta;
                    if (PrefabSize.x > 0f && PrefabSize.y > 0f) IconSize = PrefabSize;
                }

                float StepX = IconSize.x * GridScale + GridGapX;
                float StepY = IconSize.y * GridScale + GridGapY;

                // 不再按 rewardZone 宽/高压缩间距，否则调大 GridGapX/Y 也会被 clamp 吃掉。
                // 只保留底部“别压到重抽按钮”的限制。
                RectTransform? RerollRect = __instance.rerollButtonGroup != null
                    ? __instance.rerollButtonGroup.transform as RectTransform
                    : null;
                if (RerollRect != null)
                {
                    float CenterY = __instance.rewardCenterPosition.position.y;
                    float RerollTopY = RerollRect.TransformPoint(new Vector3(0f, RerollRect.rect.yMax, 0f)).y;
                    float IconHalf = IconSize.y * GridScale * 0.5f;
                    float Available = CenterY - RerollTopY - IconHalf - 16f;
                    if (Available > 0f)
                        StepY = Mathf.Min(StepY, Available * 2f / (RowsPerColumn - 1));
                }

                StepX = Mathf.Max(StepX, IconSize.x * GridScale * 0.5f);
                StepY = Mathf.Max(StepY, IconSize.y * GridScale * 0.5f);

                Vector3 ElementScale = new(GridScale, GridScale, 1f);
                foreach (UI_SephiriteRewardElement Element in Elements)
                    Element.rectTransform.localScale = ElementScale;

                // 稀有列是第 3 列（下标 2），把它放在环中心 X；6 行以环中心 Y 对称，
                // 即第 3/4 行的中点正好落在环中心 Y。
                Vector2 Center = __instance.rewardCenterPosition.anchoredPosition;
                int[] ColumnOffsets = new int[TotalColumns];
                for (int Column = 0; Column < TotalColumns; Column++)
                    ColumnOffsets[Column] = GetColumnOffset(Column, Plan);

                int[] ColumnRows = new int[TotalColumns];
                for (int i = 0; i < Elements.Count; i++)
                {
                    int Column = i >= BaseCount
                        ? ExtraColumn
                        : GetRewardColumn(ItemDatabase.FindItemById(Elements[i].reward.entityID), Plan);
                    Column = Mathf.Clamp(Column, 0, ExtraColumn);

                    int Row = ColumnRows[Column]++;
                    if (Row >= RowsPerColumn) Row = RowsPerColumn - 1;

                    float X = ColumnOffsets[Column] * StepX;
                    float Y = ((RowsPerColumn - 1) * 0.5f - Row) * StepY;
                    Elements[i].rectTransform.anchoredPosition = Center + new Vector2(X, Y);
                }
            }

            /// <summary>
            /// 决定物品列：品质 0-3；固定石板类型把石板按品质放 0-3；
            /// 普通类型石板放第 4 列；角色追加项放第 5 列。
            /// </summary>
            private static int GetRewardColumn(ItemEntity? Item, ExtremeRewardPlan Plan)
            {
                if (Item == null) return RareColumn;
                int RarityColumn = Item.rarity switch
                {
                    EItemRarity.Common => CommonColumn,
                    EItemRarity.Uncommon => UncommonColumn,
                    EItemRarity.Rare => RareColumn,
                    EItemRarity.Legend => LegendColumn,
                    EItemRarity.Eternal => LegendColumn,
                    _ => CommonColumn
                };

                if (Item.type == EItemType.StoneTablet)
                    return Plan.FixedTablet ? RarityColumn : TabletColumn;
                if (Item.type == EItemType.Charm)
                    return RarityColumn;
                return Plan.ShowTabletColumn ? TabletColumn : RareColumn;
            }

            /// <summary>
            /// 列的水平偏移（单位 = 列间距）：稀有列固定 0；
            /// 石板列 +2；追加列在普通类型 +3，其余 +2；根之退限制单列时居中。
            /// </summary>
            private static int GetColumnOffset(int Column, ExtremeRewardPlan Plan)
            {
                if (Column == ExtraColumn)
                    return Plan.ShowTabletColumn ? 3 : (Plan.RestrictedTablet != null ? 1 : 2);
                if (Plan.RestrictedTablet != null && Column <= LegendColumn)
                    return 0;
                return Column switch
                {
                    CommonColumn => -2,
                    UncommonColumn => -1,
                    RareColumn => 0,
                    LegendColumn => 1,
                    TabletColumn => 2,
                    _ => 0
                };
            }
        }

        [HarmonyPatch(typeof(UI_PlayerEffectHUD))]
        public static class UI_PlayerEffectHUD_SwiftRegret_Patch
        {
            private static UnitAvatar? GetPlayer(UI_PlayerEffectHUD Instance)
                => Traverse.Create(Instance).Field("playerAvatar").GetValue<UnitAvatar>();

            [HarmonyPatch("OnEffectHUDSetValue")]
            [HarmonyPostfix]
            static void OnEffectHUDSetValue_Postfix(UI_PlayerEffectHUD __instance, string name, string value)
            {
                if (name != "SwiftRegretCombo") return;
                UnitAvatar? Player = GetPlayer(__instance);
                if (Player != null && int.TryParse(value, out int Stack))
                    WeaponPatch.SwiftRegretComboClient[Player] = Stack;
            }

            [HarmonyPatch("OnEffectHUDDestroyed")]
            [HarmonyPostfix]
            static void OnEffectHUDDestroyed_Postfix(UI_PlayerEffectHUD __instance, string name)
            {
                if (name != "SwiftRegretCombo") return;
                UnitAvatar? Player = GetPlayer(__instance);
                if (Player != null) WeaponPatch.SwiftRegretComboClient.Remove(Player);
            }
        }
    }
}
