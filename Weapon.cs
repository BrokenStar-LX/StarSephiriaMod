using HarmonyLib;
using Mirror;
using SPMod.ModContent;
using SPMod.Tool;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using static HarmonyLib.Code;
using static SPMod.StarSephiriaMod;
using static SPMod.StarSephiriaPatches;
using static SPMod.Tool.ModuleComponents;
using static StarToolBox.WeaponIDs;
using static SPMod.Tool.ModWeaponIDs;
using static UnityEngine.GraphicsBuffer;
using static UnityEngine.UI.GridLayoutGroup;
using Color = UnityEngine.Color;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace SPMod
{
    [HarmonyPatch]
    public static class WeaponPatch
    {
        public static Dictionary<UnitAvatar, bool> UsePlanetShoot = [];
        public static Dictionary<UnitAvatar, bool> IceBowAttack = [];
        public static Dictionary<UnitAvatar, Timer> DraftbladeAttack = [];
        public static Dictionary<UnitAvatar, int> SilenceofEverfrostAttack = [];
        public static Dictionary<UnitAvatar, bool> SilenceofEverfrostCharm = [];
        public static Dictionary<UnitAvatar, float> SilenceofEverfrostCharmDamage = [];
        public static Dictionary<UnitAvatar, int> MinimalismDashAttack = [];
        public static Dictionary<UnitAvatar, int> LightningFlashBuff = [];
        public static Dictionary<UnitAvatar, CharacterBuff> DarkVeilBuff = [];
        public static Dictionary<UnitAvatar, int> HeidiDashAttack = [];
        public static Dictionary<UnitAvatar, int> LightningsWrathEffect = [];
        public static Dictionary<UnitAvatar, Timer> LightningsWrathEffect2 = [];
        public static Dictionary<UnitAvatar, int> RuadhsleaSpearBuff = [];
        public static Dictionary<UnitAvatar, Timer> RuadhsleaSpearTime = [];
        public static Dictionary<UnitAvatar, int> WeightOfTheSeaBuff = [];
        public static Dictionary<UnitAvatar, int> SwiftRegretCombo = [];
        public static Dictionary<UnitAvatar, int> SwiftRegretComboClient = [];
        public static Dictionary<ProjectileBase, UnitAvatar> SwiftRegretComboAttacks = [];
        public static HashSet<ProjectileBase> SwiftRegretComboHit = [];
        public static HashSet<UnitAvatar> SwiftRegretWaitArmed = [];
        public static Dictionary<UnitAvatar, bool> BlazingHelbanusSpeed = [];
        public static Dictionary<UnitAvatar, int> YuisShortDaggerMagic = [];
        public static Dictionary<UnitAvatar, float> YuisShortDaggerTime = [];
        public static Dictionary<UnitAvatar, YuisShortDaggerData> YuisShortDaggerEffect = [];
        public static Dictionary<UnitAvatar, Timer> FiaolasJudgmentStaffBuff = [];
        public static Dictionary<UnitAvatar, int> PristineFormAttackCount = [];
        public static Dictionary<UnitAvatar, float> TomeOfMimicryEffect = [];
        public static Dictionary<UnitAvatar, float> TomeOfMimicryMaxTime = [];
        public static Dictionary<UnitAvatar, LegacyofTheIllusionistAttackData> LegacyofTheIllusionistAttack = [];
        public static Dictionary<UnitAvatar, Timer> InvincibleSpecialAttackCD = [];
        public static Dictionary<UnitAvatar, int> FrozenSmeltEffect = [];
        public static Dictionary<UnitAvatar, bool> CloudGathererEffect = [];
        public static Dictionary<UnitAvatar, int> TheBarnacleEffect = [];
        public static Dictionary<UnitAvatar, SuccessorBoltData> SuccessorEffect = [];
        public static Dictionary<UnitAvatar, Timer> GlacialBladeEffect = [];
        public static Dictionary<UnitAvatar, Timer> GlobalTimer = [];
        public static Dictionary<UnitAvatar, int> AmmoStack = [];
        public static Dictionary<UnitAvatar, float> ThrowSwordTime = [];
        public static Dictionary<UnitAvatar, Timer> GardenofNeedleIceEffect = [];
        public static Dictionary<UnitAvatar, Timer> LightningsWrathTime = [];
        public static Dictionary<UnitAvatar, int> XRA9Effect = [];
        public static Dictionary<UnitAvatar, int> MarkStabilizationEffect = [];
        public static Dictionary<UnitAvatar, float> OverhangingStormCloudEffect = [];
        public static Dictionary<UnitAvatar, bool> AutoSweepSwing = [];
        public static Dictionary<UnitAvatar, Timer> FamedSwordMuramasaTime = [];
        /// <summary>识破的刺剑：强化冲刺在 dashAttacks 里的下标。</summary>
        public const int KeenEyedRapierDashIndex = 2;
        public static HashSet<UnitAvatar> KeenEyedRapierEffect = [];
        public static HashSet<UnitAvatar> KeenEyedRapierEnhancedDash = [];
        public static Dictionary<UnitAvatar, (int Count, bool Enhanced, float Expire)> SolisCinerisDash = [];
        public static Dictionary<UnitAvatar, float> SolisCinerisRegen = [];
        public static Dictionary<UnitAvatar, int> ScaleOfTheAstralSeaExtend = [];

        public static event Action? OnCrossbowUseReLoad = null;
        public static event Action<UnitAvatar>? OnPlanetaryAttack = null;
        private static void InitializeModEffect(WeaponSimple __instance)
        {
            UnitAvatar Player = __instance.Networkowner.unitAvatar;
            if (Player.blockMoveByInput < 0) Player.blockMoveByInput = 0;
            LightningsWrathEffect.SafeRemove(Player);
            LightningsWrathEffect2.SafeRemove(Player);
            DarkVeilBuff.SafeRemove(Player);
            FrozenSmeltEffect.SafeRemove(Player);
            TheBarnacleEffect.SafeRemove(Player);
            SuccessorEffect.SafeRemove(Player);
            GlacialBladeEffect.SafeRemove(Player);
            ThrowSwordTime.SafeRemove(Player);
            SilenceofEverfrostAttack.SafeRemove(Player);
            SilenceofEverfrostCharm.SafeRemove(Player);
            SilenceofEverfrostCharmDamage.SafeRemove(Player);
            AutoSweepSwing.SafeRemove(Player);
            if (MarkStabilizationEffect.ContainsKey(Player))
            {
                MarkStabilizationEffect.SafeRemove(Player);
                Player.DestroyEffectHUD("MarkStabilizationCharge");
            }

            if (!ModConfig.Instance.EnableWeaponModifier) return;
            if (__instance.entityId == GrippingFear)
            {
                if (!GrippingFearBuff.Add(Player))
                    Player.additionalPerfectGuardTime += Player.perfectGuardTime * 0.5f;
            }
            else
            {
                if (GrippingFearBuff.Remove(Player))
                    Player.additionalPerfectGuardTime -= Player.perfectGuardTime * 0.5f;
            }
        }

        public const int SwiftRegretComboMax = 6;
        public static void AddSwiftRegretCombo(UnitAvatar Player, int Amount = 1)
        {
            if (Player == null || !NetworkServer.active) return;
            int Stack = Math.Min(SwiftRegretComboMax, SwiftRegretCombo.GetValueOrDefault(Player) + Amount);
            bool First = !SwiftRegretCombo.ContainsKey(Player);
            SwiftRegretCombo[Player] = Stack;
            if (First) Player.CreateEffectHUD("Combo", "SwiftRegretCombo");
            Player.SetEffectHUDValue("SwiftRegretCombo", Stack.ToString());
        }
        public static void ResetSwiftRegretCombo(UnitAvatar Player)
        {
            if (Player == null || !NetworkServer.active) return;
            SwiftRegretCombo.Remove(Player);
            SwiftRegretWaitArmed.Remove(Player);
            Player.DestroyEffectHUD("SwiftRegretCombo");
        }

        [HarmonyPatch(typeof(WeaponControllerSimple))]
        public static class WeaponControllerSimple_Patches
        {
            [HarmonyPatch("SetAnimationTrigger")]
            [HarmonyPrefix]
            static bool SetAnimationTrigger_ThirdHitToDual_Prefix(WeaponControllerSimple __instance, int hash)
            {
                if (__instance.currentWeapon == null) return true;
                if (__instance.currentWeapon.entityId != ScatteredLonging) return true;
                if (hash != AnimHashContainer.Instance.AttackHash) return true;
                if (!__instance.isServer) return true;

                WeaponSimple Weapon = __instance.currentWeapon;
                WeaponAddonGreatsword_DualSlash? Addon = null;
                foreach (WeaponAddon a in Weapon.addons)
                {
                    if (a is WeaponAddonGreatsword_DualSlash d && d.IsEnabled)
                    {
                        Addon = d;
                        break;
                    }
                }
                if (Addon == null) return true;

                if (Addon.Networkstacks >= Addon.finishRequiredStacks) return true;
                if ((bool)WeaponAddonGreatsword_DualSlash_Patches.PowerActiveField.GetValue(Addon)) return true;
                if (!Addon.OnSubAttackButtonDown()) return true;

                WeaponAddonGreatsword_DualSlash_Patches.SubConsumedField.SetValue(Addon, false);
                return false;
            }

            [HarmonyPatch("SetAnimationTrigger")]
            [HarmonyPrefix]
            static bool SetAnimationTrigger_SwiftRegretFinal_Prefix(WeaponControllerSimple __instance, int hash)
            {
                if (__instance == null || __instance.unitAvatar == null || __instance.currentWeapon == null) return true;
                if (hash != AnimHashContainer.Instance.AttackHash) return true;
                if (!__instance.isServer) return true;
                if (__instance.currentWeapon.entityId != SwiftRegret) return true;
                UnitAvatar Player = __instance.unitAvatar;
                int Stack = SwiftRegretCombo.GetValueOrDefault(Player);
                if (Stack <= 0) Stack = SwiftRegretComboClient.GetValueOrDefault(Player);
                if (Stack <= 0 || !Player.IsModWeapon(SwiftRegret)) return true;
                // 不直接 Play 攻击状态：先进 WaitForAttack3Triple，让正常 Attack trigger
                // 走状态机自己的转移，最终到 Attack3_TripleFinal。
                const string WaitState = "GreatSword_New_WaitForAttack3Triple";
                if (!SwiftRegretWaitArmed.Contains(Player))
                {
                    SwiftRegretWaitArmed.Add(Player);
                    if (__instance.animator != null)
                        __instance.animator.Play(WaitState, __instance.currentWeapon.animatorLayer, 0f);
                    __instance.SendAnimationPlayInfo(WaitState);
                }
                return true;
            }

            [HarmonyPatch("AllowInputBuffer")]
            [HarmonyPrefix]
            static bool AllowInputBuffer_SwiftRegret_Prefix(WeaponControllerSimple __instance, string bufferName)
            {
                if (bufferName != "ATTACK") return true;
                if (__instance == null || __instance.unitAvatar == null || __instance.currentWeapon == null) return true;
                if (__instance.currentWeapon.entityId != SwiftRegret) return true;
                UnitAvatar Player = __instance.unitAvatar;
                int Stack = SwiftRegretCombo.GetValueOrDefault(Player);
                if (Stack <= 0) Stack = SwiftRegretComboClient.GetValueOrDefault(Player);
                return Stack <= 0;
            }

            [HarmonyPatch("UserCode_RpcPlayAnimation__String")]
            [HarmonyPostfix]
            static void RpcPlayAnimation_WaitState_Postfix(WeaponControllerSimple __instance, string clipName)
            {
                if (clipName != "GreatSword_New_WaitForAttack3Triple") return;
                if (__instance == null || __instance.currentWeapon == null || __instance.animator == null) return;
                __instance.animator.Play(clipName, __instance.currentWeapon.animatorLayer, 0f);
            }

            [HarmonyPatch("EquipWeapon")]
            [HarmonyPostfix]
            static void EquipWeapon_Postfix(WeaponControllerSimple __instance, bool fromTownObject, int weaponID, bool showFx = false)
            {
                if (__instance.unitAvatar && ModConfig.Instance.EnableWeaponModifier)
                    WeaponType[__instance.unitAvatar.Name] = weaponID;
                if (NetworkServer.active && __instance.unitAvatar != null)
                    ResetSwiftRegretCombo(__instance.unitAvatar);
            }

            [HarmonyPatch("CreateBasicAttackSwing")]
            [HarmonyPrefix]
            static void CreateBasicAttackSwing_Prefix(WeaponControllerSimple __instance, ref int idx)
            {
                if (__instance == null || __instance.unitAvatar == null || __instance.currentWeapon == null) return;
                if (__instance.currentWeapon.entityId != SwiftRegret) return;
                UnitAvatar Player = __instance.unitAvatar;
                SwiftRegretWaitArmed.Remove(Player);
                int Stack = SwiftRegretCombo.GetValueOrDefault(Player);
                if (Stack <= 0) Stack = SwiftRegretComboClient.GetValueOrDefault(Player);
                if (!Player.IsModWeapon(SwiftRegret)) return;
                if (Stack > 0)
                    idx = __instance.currentWeapon.finalComboIdx;
            }

            [HarmonyPatch("BeginSpecialAttackAnimation")]
            [HarmonyPostfix]
            static void BeginSpecialAttackAnimation_Postfix(WeaponControllerSimple __instance, int fireId)
            {
                if (__instance.unitAvatar)
                {
                    UnitAvatar Player = __instance.unitAvatar;
                    if (Player.IsModWeapon(Negligence))
                    {
                        Player.blockMoveByInput = 0;
                    }
                }
            }

            [HarmonyPatch("EndAttckAnimation")]
            [HarmonyPostfix]
            static void EndAttckAnimation_Postfix(WeaponControllerSimple __instance)
            {
                if (__instance.unitAvatar)
                {
                    UnitAvatar Player = __instance.unitAvatar;
                    if (Player.IsModWeapon(Negligence))
                    {
                        Player.blockMoveByInput = 0;
                    }
                }
            }

            [HarmonyPatch("CreateDashAttackSwing")]
            [HarmonyPrefix]
            static void CreateDashAttackSwing_Prefix(WeaponControllerSimple __instance, ref int idx)
            {
                if (!NetworkServer.active || __instance.unitAvatar == null || __instance.currentWeapon == null) return;
                if (__instance.currentWeapon.entityId != KeenEyedRapier) return;
                if (!WeaponSimple_SwordAndShield_Patches.IsReleasingEnhancedDash(__instance.unitAvatar)) return;
                idx = WeaponPatch.KeenEyedRapierDashIndex;
            }

            [HarmonyPatch("CancelAction")]
            [HarmonyPostfix]
            static void CancelAction_KeenEyedRapier_Postfix(WeaponControllerSimple __instance)
            {
                if (!NetworkServer.active || __instance == null || __instance.unitAvatar == null || __instance.currentWeapon == null) return;
                if (__instance.currentWeapon.entityId != KeenEyedRapier) return;

                // 强化冲刺在动画事件前被受击/眩晕打断时 OnDashAttackCreated 不会执行，
                // 清掉残留标记并恢复 Rapier 形态，否则会一直卡在剑盾动作
                if (!KeenEyedRapierEnhancedDash.Remove(__instance.unitAvatar)) return;
                __instance.SetAnimationBool(AnimHashContainer.Instance.GetHash("Rapier"), true);
            }

            [HarmonyPatch("UserCode_RpcEndAttackAnimation")]
            [HarmonyPostfix]
            static void RpcEndAttackAnimation_Postfix(WeaponControllerSimple __instance)
            {
                if (__instance.unitAvatar != null)
                    __instance.unitAvatar.RequestCustomSpriteAnimation("GreatSwordSwing_Stop");
            }
        }

        [HarmonyPatch(typeof(WeaponSimple_GreatSword))]
        public static class WeaponSimple_GreatSword_SwiftRegret_Patch
        {
            [HarmonyPatch("AttackButtonUp")]
            [HarmonyPostfix]
            static void AttackButtonUp_Postfix(WeaponSimple_GreatSword __instance)
            {
                if (__instance != null && __instance.Networkowner != null && __instance.Networkowner.unitAvatar != null)
                    SwiftRegretWaitArmed.Remove(__instance.Networkowner.unitAvatar);
            }
        }

        [HarmonyPatch(typeof(WeaponSimple))]
        public static class WeaponSimple_Patches
        {
            [HarmonyPatch("OnStartClient")]
            [HarmonyPostfix]
            static void OnStartClient_Postfix(WeaponSimple __instance)
            {
                __instance.StartCoroutine(DelayInit(__instance));
            }

            private static IEnumerator DelayInit(WeaponSimple __instance)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null || __instance.Networkowner.currentWeapon == null)
                {
                    yield break;
                }

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                int Id = __instance.Networkowner.currentWeapon.NetworkentityId;
                if (ModConfig.Instance.EnableWeaponModifier)
                    WeaponType[Player.Name] = Id;
                __instance.Networkowner.animator.speed = 1f;
                InitializeModEffect(__instance);
            }

            [HarmonyPatch("GetBasicAttack")]
            [HarmonyPostfix]
            static void GetBasicAttack_Postfix(WeaponSimple __instance, int idx, ref NewWeaponFireData __result)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (__instance.entityId == Twin && Player.IsModWeapon(Twin))
                {
                    __result.attackDashSpeed = 0f;
                    __result.attackDashTime = 0f;
                }//双子
            }

            [HarmonyPatch("GetDashAttack")]
            [HarmonyPostfix]
            static void GetDashAttack_Postfix(WeaponSimple __instance, int idx, ref NewWeaponFireData __result)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (__instance.entityId == SolisCineris && Player != null)
                {
                    if (SolisCinerisDash.TryGetValue(Player, out var Dash) && Time.time <= Dash.Expire)
                    {
                        NewWeaponFireData Spear = Dash.Enhanced ? LoadModContent.SolisCinerisSpearUpgrade.Data : LoadModContent.SolisCinerisSpear.Data;
                        if (Spear != null) __result = Spear;
                    }
                }
            }

            [HarmonyPatch("OnAttack_Basic")]
            [HarmonyPostfix]
            static void OnAttack_Basic_Postfix(WeaponSimple __instance, CombatBehaviour victim, DamageInstance damage, ProjectileBase projectile)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player == null) return;

                if (__instance.entityId == Compliance && Player.IsModWeapon(Compliance))
                {
                    if (projectile.forceFinalCombo)
                        __instance.owner?.OnSpecialAttack?.Invoke(victim, damage, projectile);
                }
                if (Player.IsModWeapon(FrostboundGreatsword, EternalFrostGreatsword, GreatswordOfExorcism))
                {
                    if (victim is UnitAvatar Target)
                        Target.ApplyDebuff(CombatManager.Instance.frostbiteDebuffPrefab, Player);
                }
            }

            [HarmonyPatch("OnAttack_Dash")]
            [HarmonyPostfix]
            static void OnAttack_Dash_Postfix(WeaponSimple __instance, CombatBehaviour victim, DamageInstance damage, ProjectileBase projectile)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player == null) return;

                if (__instance.entityId == WanderingAshes && Player.IsModWeapon(WanderingAshes))
                {
                    __instance.owner?.OnBasicAttack?.Invoke(victim, damage, projectile);
                }
                if (__instance.entityId == Rapier2 && Player.IsModWeapon(Rapier2))
                {
                    __instance.owner?.OnBasicAttack?.Invoke(victim, damage, projectile);
                }//刺剑
            }

            [HarmonyPatch("OnAttack_Special")]
            [HarmonyPostfix]
            static void OnAttack_Special_Postfix(WeaponSimple __instance, CombatBehaviour victim, DamageInstance damage, ProjectileBase projectile)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player == null) return;

                if (__instance.entityId == FamedSwordMuramasa && Player.IsModWeapon(FamedSwordMuramasa))
                {
                    __instance.owner?.OnBasicAttack?.Invoke(victim, damage, projectile);
                }//妖刀村正
                if (__instance.entityId == StoneSword && Player.IsModWeapon(StoneSword))
                {
                    if (victim is UnitAvatar Target)
                    {
                        ShootStoneSwordPro(Player, Target);
                    }
                }//岩石之剑
                if (__instance.entityId == BlazingHelbanus && Player.IsModWeapon(BlazingHelbanus))
                {
                    if (victim is UnitAvatar Target)
                    {
                        bool falg = true;
                        bool BurnisTrue = false;
                        foreach (CharacterDebuff DeBuff in Target.Debuffs)
                        {
                            if(DeBuff.GetMatchDebuffType(Player, typeof(CharacterDebuff_Burn)))
                            {
                                if (DeBuff.NetworkAttacker == Player)
                                {
                                    BurnisTrue = true;
                                    if (DeBuff.CurrentStack < DeBuff.MaxStackCount)
                                    {
                                        falg = false;
                                        break;
                                    }
                                }
                            }
                        }
                        if (!falg || !BurnisTrue)
                        {
                            Target.ApplyDebuff(CombatManager.Instance.burnDebuffPrefab, Player);
                            BlazingHelbanusSpeed[Player] = true;
                        }
                    }
                }//赫尔巴努斯
                if (__instance.entityId == LightningGreatSwordE3G && Player.IsModWeapon(LightningGreatSwordE3G))
                {
                    if (victim is UnitAvatar Target)
                    {
                        float Mult = Player.GetSpecialAttackMultiplier();
                        Mult *= Player.GetStatMultiplier(TextFile.FinalWeaponDamage);
                        int Count = Math.Max(1, Player.GetCustomStatUnsafe(TextFile.DarkCloudMultishot));
                        ModCloudAttack.Add(new CloudAttackData(Player, Target, 0.8f * Mult, 0.24f / Count, 4 * Count));
                    }
                }//乌云大剑
                if (__instance.entityId == TheBarnacle && Player.IsModWeaponUseNet(TheBarnacle))
                {
                    if (!TheBarnacleEffect.ContainsKey(Player))
                        TheBarnacleEffect[Player] = 1;
                    else
                    {
                        TheBarnacleEffect[Player] += 1;
                    }
                }//藤壶
                if (__instance.entityId == ScaleOfTheAstralSea && Player.IsModWeaponUseNet(ScaleOfTheAstralSea))
                {
                    if(Player.GetCustomStatUnsafe(ModText.ScaleOfTheAstralSeaEffect) < 10)
                        Player.AddCustomStatUnsafe(ModText.ScaleOfTheAstralSeaEffect, 1);
                }//圣海碎片
                if (__instance.entityId == BlindingSilence && Player.IsModWeaponUseNet(BlindingSilence))
                {
                    if (victim is UnitAvatar Target)
                        Target.ApplyDebuff(CombatManager.Instance.electricDebuffPrefab, Player);
                }//耀目的寂静
                if (__instance.entityId == YuisShortDagger && Player.IsModWeapon(YuisShortDagger))
                {
                    if (YuisShortDaggerEffect.TryGetValue(Player, out var YSDEffect))
                    {
                        if (victim is UnitAvatar Target)
                            YSDEffect.GetAttack(Target);
                    }
                }//优衣的短匕首
            }

            [HarmonyPatch("BasicAttackCreated")]
            [HarmonyPrefix]
            static void BasicAttackCreated_Prefix(WeaponSimple __instance, ref int idx, ProjectileBase projectile)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player == null) return;

                if (ToolBoxConfig.Instance.DebugWeapon)
                    LogInfoWeapon($"武器：{__instance.entityId} 普通攻击段数：{idx}");
                if (Player.IsModWeapon(ScatteredLonging))
                {
                    if (idx == 3 || idx == 4)
                    {
                        idx = __instance.finalComboIdx;
                        projectile.forceFinalCombo = true;
                    }
                }//散落眷恋
                if (Player.IsModWeapon(ExplosiveDevice))
                {
                    idx = __instance.finalComboIdx;
                    projectile.forceFinalCombo = true;
                }//爆炸装置
                if (Player.IsModWeapon(SwiftRegret))
                {
                    int Stack = SwiftRegretCombo.GetValueOrDefault(Player);
                    if (Stack > 0)
                    {
                        idx = __instance.finalComboIdx;
                        projectile.forceFinalCombo = true;
                        projectile.defaultDamageRatio *= 1f + 0.05f * Stack;
                        SwiftRegretComboAttacks[projectile] = Player;
                    }
                    if ((idx == __instance.finalComboIdx || projectile.forceFinalCombo) && projectile is MeleeCollision Melee)
                    {
                        Melee.AddAttackEvent((victim, damage, proj) =>
                        {
                            if (proj == null || !SwiftRegretComboHit.Add(proj)) return;
                            UnitAvatar Owner = SwiftRegretComboAttacks.TryGetValue(proj, out var SavedOwner) ? SavedOwner : Player;
                            SwiftRegretComboAttacks.Remove(proj);
                            if (Owner != null && Owner.IsModWeapon(SwiftRegret))
                                AddSwiftRegretCombo(Owner);
                        });
                    }
                }//短暂自责
                if (Player.IsModWeapon(BoneGearblade, CreakingSpine, BloodlettingGearblade))
                {
                    if (idx == 2 || idx == 4)
                    {
                        idx = __instance.finalComboIdx;
                        projectile.forceFinalCombo = true;
                    }
                }//骨剑
                if (__instance.entityId == BreakplateBlade && Player.IsModWeapon(BreakplateBlade))
                {
                    if (idx == 2 && __instance.finalComboIdx == 3)
                    {
                        idx = __instance.finalComboIdx;
                        projectile.forceFinalCombo = true;
                    }
                }//破甲刀
                if (__instance.entityId == Compliance && Player.IsModWeapon(Compliance))
                {
                    if (idx == __instance.finalComboIdx)
                    {
                        SweepInvincinle(__instance, Player);
                    }
                }//顺从的姿态
                if (__instance.entityId == Malaspina && Player.IsModWeapon(Malaspina))
                {
                    __instance.Networkowner.OnSpecialAttackSwing?.Invoke(idx);
                }//马拉斯皮纳
                if (__instance.entityId == AbsoluteEnvy && Player.IsModWeapon(AbsoluteEnvy))
                {
                    if (idx >= 2)
                    {
                        idx = __instance.finalComboIdx;
                        projectile.forceFinalCombo = true;
                    }
                }//绝对向往
            }

            [HarmonyPatch("OnDashAttackCreated")]
            [HarmonyPostfix]
            static void OnDashAttackCreated_Postfix(WeaponSimple __instance, int idx, ProjectileBase projectile)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player == null) return;

                if (__instance.entityId == Rapier2 && Player.IsModWeapon(Rapier2))
                {
                    __instance.owner?.OnBeginAttackAnimation?.Invoke(0);
                }//刺剑
                if (__instance.entityId == KeenEyedRapier && Player.IsModWeapon(KeenEyedRapier))
                {
                    if (KeenEyedRapierEnhancedDash.Remove(Player))
                    {
                        int RapierHash = AnimHashContainer.Instance.GetHash("Rapier");
                        __instance.owner?.SetAnimationBool(RapierHash, true);
                        __instance.Networkowner.StartFuryInvincible(0.225f);
                    }
                }//识破的刺剑
            }

            [HarmonyPatch("CreateSpecialSwingFx")]
            [HarmonyPrefix]
            static bool CreateSpecialSwingFx_Prefix(WeaponSimple __instance, int idx, ref Vector3 position, Vector3 eulerAngles)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return true;
                if (!NetworkClient.active) return true;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player == null) return true;

                if (__instance.entityId == MarkStabilization && Player.IsModWeapon(MarkStabilization))
                {
                    float Mult = Player.GetStatMultiplier(TextFile.WeaponRange);
                    position += __instance.Networkowner.attackDirection.normalized * 3f * Mult;
                }
                return true;
            }

            [HarmonyPatch("CreateDashSwingFx")]
            [HarmonyPrefix]
            static bool CreateDashSwingFx_Prefix(WeaponSimple __instance, int idx, Vector3 position, Vector3 eulerAngles)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return true;
                if (!NetworkClient.active) return true;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player == null) return true;

                if (__instance.entityId == Heidi && Player.IsModWeapon(Heidi))
                {
                    if (HeidiDashAttack.TryGetValue(Player, out int Count) && Count > 6)
                    {
                        float Scale = Player.GetStatMultiplier(TextFile.WeaponRange);
                        NewWeaponFireData dashAttack = __instance.GetDashAttack(idx);
                        position += new Vector3(0f, __instance.Networkowner.shoulder.Position.y, 0f);
                        dashAttack.CreateSwingFx(true, __instance.Networkowner.transform, position, eulerAngles, Scale + 0.5f, __instance.Networkowner.isOwned ? 1 : 0, 0f);
                        return false;
                    }
                }
                return true;
            }
        }

        public static void ShootStoneSwordPro(UnitAvatar Player, UnitAvatar Target, float Mult = 1f)
        {
            if (Tools.GetPro("OinkShamanStoningBullet", out var Pro))
            {
                float Damage = 40 + Player.GetCustomStatUnsafe(TextFile.DamageReduction) * 1.5f;
                Damage *= Player.GetStatMultiplier(TextFile.MPSkillDamage);
                Damage *= Player.GetSpecialAttackMultiplier(IncludeWeaponDamage: true);
                Damage *= Mult;
                Vector3 Pos = Target.transform.position;
                Bullet.Pool.Spawn(Pro, Target.transform.position, true, EDamageFromType.DirectAttack, "[Star's Sephiria Mod]FallingRock", Damage, 0, 0f, Player, Player.GetHostileFactionLayers(EDamageFromType.DirectAttack), 0.3f, Target.transform.position, Pos, null, null, 0f, EDamageElementalType.Physical);
            }
        }

        [HarmonyPatch(typeof(WeaponSimple_Dagger))]
        public static class WeaponSimple_Dagger_Patches
        {
            [HarmonyPatch("Update")]
            [HarmonyPostfix]
            static void Update_Postfix(WeaponSimple_Dagger __instance)
            {
                if (!NetworkServer.active)
                {
                    if (!__instance.Networkowner || !__instance.Networkowner.isOwned) return;
                    if (__instance.entityId == TomeOfMimicry)
                    {
                        DaggerGauge.UpdateDaggerGauge(__instance, TomeOfMimicryEffect,
                            Target => TomeOfMimicryMaxTime.GetValueOrDefault(Target, 3f),
                            Target => Target.GetSpecialAttackMultiplier());
                    }
                    if (__instance.entityId == OverhangingStormCloud)
                    {
                        DaggerGauge.UpdateDaggerGauge(__instance, OverhangingStormCloudEffect,
                            Target => 3.2f,
                            Tools.GetStormCloudSpeed);
                    }
                    return;
                }

                if (__instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player.IsModWeaponUseNet(TomeOfMimicry) && __instance.entityId == TomeOfMimicry)
                {
                    DaggerGauge.UpdateDaggerGauge(__instance, TomeOfMimicryEffect,
                        Target => TomeOfMimicryMaxTime.GetValueOrDefault(Target, 3f),
                        Target => Target.GetSpecialAttackMultiplier(),
                        Target =>
                        {
                            DaggerGauge.ModAddFurey(__instance, 1, MagicColor);
                            Target.HealMp(10);
                        });
                }//模仿之书
                if (__instance.entityId == SolisImber && Player.IsModWeapon(SolisImber))
                {
                    if (__instance.currentFury <= 0)
                    {
                        if (Player.Inventory && !SolisImberEffect.ContainsKey(Player))
                        {
                            if (Player.GetComboEffect<ComboEffect_FlameSword>(TextFile.Combo_FlameSword) is ComboEffect_FlameSword FlameSword)
                            {
                                int Max = FlameSword.maxSword + Player.GetCustomStatUnsafe(TextFile.FlameSwordMax);
                                if (FlameSword.NetworkcurrentSword >= Max)
                                {
                                    __instance.furyDisableTimer.time = 999999f;
                                    DaggerGauge.ModAddFurey(__instance, 1, FireColor);
                                    SolisImberEffect[Player] = new Timer(3.6f);
                                }
                            }
                        }
                    }
                }//索利斯·因贝尔
                if (Player.IsModWeaponUseNet(LightningsWrath) && __instance.entityId == LightningsWrath)
                {
                    if (LightningsWrathEffect.TryGetValue(Player, out int Value))
                    {
                        if (Value >= 40)
                        {
                            if (__instance.currentFury <= 0 && !LightningsWrathTime.ContainsKey(Player))
                            {
                                LightningsWrathTime[Player] = new Timer(5f);
                                DaggerGauge.ModAddFurey(__instance, 1, LightningColor);
                            }
                        }
                    }
                }//雷电之怒
                if (Player.IsModWeaponUseNet(OverhangingStormCloud) && __instance.entityId == OverhangingStormCloud)
                {
                    DaggerGauge.UpdateDaggerGauge(__instance, OverhangingStormCloudEffect,
                        Target => 3.2f,
                        Tools.GetStormCloudSpeed,
                        Target => DaggerGauge.ModAddFurey(__instance, 1, LightningColor));
                }//笼罩的阴云
            }

            [HarmonyPatch("HandleParry")]
            [HarmonyPrefix]
            static bool HandleParry_Prefix(WeaponSimple_Dagger __instance, DamageInstance damage)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return true;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player.IsModWeapon(UnboundImmersion, TomeOfMimicry, HeatedBlade, Drífa, OverhangingStormCloud))
                {
                    return false;
                }
                if (Player.IsModWeapon(PaleSmile))
                {
                    Player.AddShield(10, "PaleSmileShield");
                }//白色微笑
                if (Player.IsModWeapon(LightlessBlade))
                {
                    if (damage.origin is UnitAvatar Target)
                    {
                        if (Target == Player) return false;

                        string Id = "[Star's Sephiria Mod]ShadowThorns";
                        float EffectDamage = Player.GetCustomStatUnsafe(TextFile.DamageReduction) * Player.GetStatPercent(TextFile.Thorns);
                        EffectDamage *= Player.GetStatPercent(TextFile.PhysicalDamage);
                        EffectDamage *= Player.GetSpecialAttackMultiplier(IncludeWeaponDamage: true);
                        EffectDamage *= 1f + Player.GetStatPercent(TextFile.DamageReduction) / 2f;
                        if (EffectDamage > 0)
                        {
                            var Dam = DamageInstance.GetDamage(Player, Id, Target.transform.position, 4294967295L, EffectDamage, EDamageType.Slice, EDamageFromType.DirectAttack, Vector2.zero, 0, 0f);
                            Target.ApplyDamage(Dam);
                            ModFxPool.Spawn("ShadowThornsFx", Target.transform.position, Player.isOwned ? 1 : 0);
                            ModNetwork.SendWeaponFx(Player.netId, Target.transform.position, SpModFxEvents.WeaponFxShadowThorns);
                        }
                    }
                    return false;
                }//希望的影子
                return true;
            }

            [HarmonyPatch("HandleEvade")]
            [HarmonyPostfix]
            static void HandleEvade_Postfix(WeaponSimple_Dagger __instance, DamageInstance damage)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player.IsModWeapon(JadeVestige, UnboundImmersion, FierceHumming))
                {
                    DaggerGauge.ModAddFurey(__instance, 1, new Color(0.176f, 1f, 0.616f, 1f));
                }
            }

            [HarmonyPatch("AddFury")]
            [HarmonyPrefix]
            static bool AddFury_Prefix(WeaponSimple_Dagger __instance, int f)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return true;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                int AddStack = (f + Player.GetCustomStatUnsafe("DAGGERTRANCEBONUS"));
                int MaxStack = (__instance.maxFury + Player.GetCustomStatUnsafe("DAGGERTRANCEBONUS"));
                __instance.NetworkcurrentFury = __instance.currentFury + AddStack;
                if (__instance.entityId == UnboundImmersion)
                {
                    MaxStack += 1;
                }
                if (__instance.critFury)
                {
                    MaxStack += 3;
                }
                if (__instance.currentFury > MaxStack)
                {
                    __instance.NetworkcurrentFury = MaxStack;
                }
                return false;
            }

            [HarmonyPatch("HandleSpecialAttack")]
            [HarmonyPostfix]
            static void HandleSpecialAttack_Postfix(WeaponSimple_Dagger __instance, CombatBehaviour arg1, DamageInstance arg2, ProjectileBase arg3)
            {
                if (!__instance.Networkowner) return;
                if (arg1 is not UnitAvatar Target) return;
                if (__instance.Networkowner.unitAvatar == null) return;

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (arg3.swingId == "FURY")
                {
                    if (Player.IsModWeaponUseNet(LightningsWrath))
                    {
                        if (LightningsWrathEffect.TryGetValue(Player, out int Value) && Value >= 40)
                        {
                            float UseTime = (2f + Player.GetStatPercent(TextFile.DebuffDuration) * 0.4f);
                            LightningsWrathEffect2[Player] = new Timer(UseTime);
                            __instance.Networkowner.StartParryInvincible(UseTime);
                            Player.CreateEffectHUD("ThunderBeast", "LightningsWrath_ThunderBeast");
                            LightningsWrathEffect[Player] = 0;
                        }
                    }
                    if (Player.IsModWeaponUseNet(OverhangingStormCloud))
                    {
                        int Count = 4;
                        float Mult = Player.GetStatMultiplier(TextFile.DarkCloudSpeed);
                        float AtkMult = Player.GetStatPercent(TextFile.DarkCloudAtkSpeedBonus);
                        Mult += Player.GetStatPercent(TextFile.AttackSpeed) * AtkMult;
                        while (Mult >= 20f)
                        {
                            Count += 1;
                            Mult -= 20;
                        }
                        Count *= Mathf.Max(1, Player.GetCustomStatUnsafe(TextFile.DarkCloudMultishot));
                        ModCloudAttack.Add(new CloudAttackData(Player, Target, 1f, 0.2f, Count));
                    }
                }
            }

            [HarmonyPatch("CreateFuryChargedParticle")]
            [HarmonyPrefix]
            static void CreateFuryChargedParticle_Prefix(WeaponSimple_Dagger __instance, ref Color color)
            {
                if (DaggerGauge.DaggerFuryColor.TryGetValue(__instance.entityId, out Color Value))
                {
                    color = Value;
                }
            }

            [HarmonyPatch("get_ParryCost")]
            [HarmonyPostfix]
            static void GetParryCost_Postfix(WeaponSimple_Dagger __instance, ref int __result)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player.IsModWeapon(HeatedBlade))
                {
                    int OrigMana = 3;
                    float Mana = OrigMana * (1f - (Player.GetCustomStatUnsafe(TextFile.SpecialAttackCostReduction) / 100f));
                    if (Mana < 0f) Mana = 0f;
                    __result = (int)Mana;
                }
            }
        }

        public static class KusanagiState
        {
            private static readonly FieldInfo? IsBladeStuckField = AccessTools.Field(typeof(WeaponSimple_Katana), "isBladeStuck");
            private static readonly FieldInfo? StuckAttackCounterField = AccessTools.Field(typeof(WeaponSimple_Katana), "stuckBladeAttackCounter");
            private static readonly FieldInfo? StuckCounterChangedField = AccessTools.Field(typeof(WeaponSimple_Katana), "isStuckBladeAttackCounterChangedCurrentFrame");
            public static readonly AccessTools.FieldRef<WeaponSimple_Katana, bool>? IsBladeStuckRef = IsBladeStuckField == null ? null : AccessTools.FieldRefAccess<WeaponSimple_Katana, bool>(IsBladeStuckField);
            public static readonly AccessTools.FieldRef<WeaponSimple_Katana, int>? StuckAttackCounterRef = StuckAttackCounterField == null ? null : AccessTools.FieldRefAccess<WeaponSimple_Katana, int>(StuckAttackCounterField);
            public static readonly AccessTools.FieldRef<WeaponSimple_Katana, bool>? StuckCounterChangedRef = StuckCounterChangedField == null ? null : AccessTools.FieldRefAccess<WeaponSimple_Katana, bool>(StuckCounterChangedField);

            public static bool TryGetOwner(WeaponSimple_Katana Katana, out UnitAvatar Owner)
            {
                Owner = null!;
                if (Katana.entityId != Kusanagi || Katana.Networkowner == null) return false;
                UnitAvatar? Avatar = Katana.Networkowner.unitAvatar;
                if (Avatar == null) return false;
                Owner = Avatar;
                return true;
            }

            public static bool IsStuck(WeaponSimple_Katana Katana) => IsBladeStuckRef != null && IsBladeStuckRef(Katana);

            public static bool IsStuck(UnitAvatar? Player)
            {
                if (Player == null || !Player.TryGetComponent(out WeaponControllerSimple Controller)) return false;
                return Controller.currentWeapon is WeaponSimple_Katana Katana && Katana.entityId == Kusanagi && IsStuck(Katana);
            }

            public static bool IsDivineStrike(UnitAvatar? Player, int SwordCount)
            {
                if (Player == null || !Player.TryGetComponent(out WeaponControllerSimple Controller)) return false;
                if (Controller.currentWeapon is not WeaponSimple_Katana Katana || Katana.entityId != Kusanagi) return false;
                return Katana.NetworkisBladeSheathed && SwordCount >= 2;
            }

            public static bool IsDivineStrike(UnitAvatar? Player) => IsDivineStrike(Player, GetOriginalSwordCount(Player));

            public static int GetOriginalSwordCount(UnitAvatar? Player)
            {
                if (Player == null) return 0;
                if (Player.GetCustomStatUnsafe(ModText.WindSwordGreatSword) > 0) return 1;
                Charm_WindSword? Sword = Player.FindPlayerCharm<Charm_WindSword>();
                if (Sword == null) return 0;
                return Mathf.Max(1, Sword.AttackCount + Player.GetCustomStatUnsafe(ModText.WindSwordCount));
            }

            public static void SetDivineStrike(WeaponSimple_Katana Katana, bool Active)
            {
                if (IsBladeStuckRef == null || StuckAttackCounterRef == null) return;
                IsBladeStuckRef(Katana) = Active;
                StuckAttackCounterRef(Katana) = 0;
                Katana.useSheathHardening = Active;
                Katana.finalComboIdx = Active ? 1 : 2;
                Katana.Networkowner?.SetAnimationBool(AnimHashContainer.Instance.AlwaysSheathHash, Active);
            }

            public static bool ApplyDamage(UnitAvatar Owner, NewWeaponFireData_MeleeAttack FireData, ref float Damage)
            {
                if (FireData.damageMultiplier != LoadModContent.WindKatana_Kusanagi.Data.damageMultiplier) return false;
                float RemovedCount = GetOriginalSwordCount(Owner) / 2f;
                Charm_WindSword? WindSword = Owner.FindPlayerCharm<Charm_WindSword>();
                if (WindSword == null || RemovedCount < 1) return true;

                int WindDamage = Owner.GetCustomStatUnsafe(ModText.WindDamage);
                float Mult = Damage / WindDamage;
                Damage = WindDamage * 1.32f / FireData.damageMultiplier;
                Damage += Charm_Basic.CalculateDamage(WindSword) * RemovedCount * Mult;
                return true;
            }
        }

        [HarmonyPatch(typeof(WeaponSimple_Katana))]
        public static class WeaponSimple_Katana_Patches
        {
            public static FieldInfo? sheathAttackTimerField = AccessTools.Field(typeof(WeaponSimple_Katana), "sheathAttackTimer");
            public static FieldInfo? currentKatanaGaugeField = AccessTools.Field(typeof(WeaponSimple_Katana), "currentKatanaGauge");
            public static FieldInfo? isAttackButtonDownField = AccessTools.Field(typeof(WeaponSimple_Katana), "isAttackButtonDown");
            public static FieldInfo? isFilledGaugeCurrentFrameField = AccessTools.Field(typeof(WeaponSimple_Katana), "isFilledGaugeCurrentFrame");
            public static FieldInfo? isNanmuActiveField = AccessTools.Field(typeof(WeaponSimple_Katana), "isNanmuActive");
            public static FieldInfo? hardeningTimerField = AccessTools.Field(typeof(WeaponSimple_Katana), "hardeningTimer");
            public static AccessTools.FieldRef<WeaponSimple_Katana, Timer>? sheathAttackTimerRef = sheathAttackTimerField == null ?
                null : AccessTools.FieldRefAccess<WeaponSimple_Katana, Timer>(sheathAttackTimerField);
            public static AccessTools.FieldRef<WeaponSimple_Katana, float>? currentKatanaGaugeRef = currentKatanaGaugeField == null ?
                null : AccessTools.FieldRefAccess<WeaponSimple_Katana, float>(currentKatanaGaugeField);
            public static AccessTools.FieldRef<WeaponSimple_Katana, bool>? isAttackButtonDownRef = isAttackButtonDownField == null ?
                null : AccessTools.FieldRefAccess<WeaponSimple_Katana, bool>(isAttackButtonDownField);
            public static AccessTools.FieldRef<WeaponSimple_Katana, bool>? isFilledGaugeCurrentFrameRef = isFilledGaugeCurrentFrameField == null ?
                null : AccessTools.FieldRefAccess<WeaponSimple_Katana, bool>(isFilledGaugeCurrentFrameField);
            public static AccessTools.FieldRef<WeaponSimple_Katana, bool>? isNanmuActiveRef = isNanmuActiveField == null ?
                null : AccessTools.FieldRefAccess<WeaponSimple_Katana, bool>(isNanmuActiveField);
            public static AccessTools.FieldRef<WeaponSimple_Katana, float>? hardeningTimerRef = hardeningTimerField == null ?
                null : AccessTools.FieldRefAccess<WeaponSimple_Katana, float>(hardeningTimerField);
            public static FieldInfo? hardeningCountField;
            public static MethodInfo? SetSheathHardeningCounterMethod;
            public static MethodInfo? RpcNanmuStartFxMethod = AccessTools.Method(typeof(WeaponSimple_Katana), "RpcNanmuStartFx");
            public static MethodInfo? ActivateNanmuMethod = AccessTools.Method(typeof(WeaponSimple_Katana), "ActivateNanmu");
            public static MethodInfo? RpcCreateQuickDrawAttackFxMethod = AccessTools.Method(typeof(WeaponSimple_Katana), "RpcCreateQuickDrawAttackFx");
            public static MethodInfo? RpcCreateGreatDrawAttackFxMethod = AccessTools.Method(typeof(WeaponSimple_Katana), "RpcCreateGreatDrawAttackFx");
            public static MethodInfo? SetResidualLightningStackMethod = AccessTools.Method(typeof(WeaponSimple_Katana), "SetResidualLightningStack");
            private static readonly Dictionary<WeaponSimple_Katana, int> KusanagiLastPressFrame = [];
            private static readonly Dictionary<WeaponSimple_Katana, bool> KusanagiPrevGuard = [];
            private static readonly Dictionary<WeaponSimple_Katana, int> KusanagiExitFrame = [];

            private static void FinishKusanagiExit(WeaponSimple_Katana __instance)
            {
                if (__instance.Networkowner == null) return;
                KusanagiExitFrame.Remove(__instance);
                __instance.Networkowner.EndAttackAnimationFullyManual();
                __instance.NetworkisBladeSheathed = false;
                __instance.NetworksheathStateEnabled = false;
                __instance.Networkowner.SetAnimationBool(AnimHashContainer.Instance.GuardHash, false);
                __instance.Networkowner.StartFuryInvincible(0.125f);
            }

            [HarmonyPatch("OnDestroy")]
            [HarmonyPostfix]
            static void OnDestroy_Postfix(WeaponSimple_Katana __instance)
            {
                KusanagiLastPressFrame.Remove(__instance);
                KusanagiPrevGuard.Remove(__instance);
                KusanagiExitFrame.Remove(__instance);
            }

            [HarmonyPatch("Update")]
            [HarmonyPostfix]
            static void Update_Postfix(WeaponSimple_Katana __instance)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player != null)
                {
                    if (__instance.entityId == Kusanagi)
                    {
                        float Speed = 1f;
                        if (__instance.NetworkisBladeSheathed)
                        {
                            float Mult = Player.GetCustomStatUnsafe(TextFile.AttackSpeed) + Player.GetCustomStatUnsafe(ModText.WindSwordSpeed);
                            Speed = 1f + Mult * 0.01f;
                        }
                        if (__instance.Networkowner.animator.speed != Speed)
                            __instance.Networkowner.animator.speed = Speed;

                        if (KusanagiExitFrame.TryGetValue(__instance, out int ExitFrame) && __instance.isServer && Time.frameCount > ExitFrame)
                        {
                            FinishKusanagiExit(__instance);
                        }
                    }//天丛云剑
                    if (__instance.entityId == FamedSwordMuramasa && Player.IsModWeapon(FamedSwordMuramasa))
                    {
                        float AttackSpeed = Player.GetStatMultiplier(TextFile.AttackSpeed);
                        float AddSpeed = 1.6f;
                        if (FamedSwordMuramasaTime.ContainsKey(Player))
                            AddSpeed += 0.5f;
                        __instance.sheathAttackTime = 0.75f / AddSpeed / AttackSpeed;
                    }//村正
                    if (__instance.entityId == LightningFlash && Player.IsModWeapon(LightningFlash))
                    {
                        if (LightningFlashBuff.TryGetValue(Player, out int Value) && Value > 0)
                        {
                            LightningFlashBuff[Player] -= 1;
                            if (__instance.NetworkelectricChargeStackCount <= 0)
                            {
                                Player.CreateEffectHUD("KATANAELECTRICCHARGE", "KatanaElectricCharge");
                            }
                            __instance.NetworkelectricChargeStackCount = __instance.electricChargeStackCount + 1;
                            if (__instance.NetworkelectricChargeStackCount > __instance.electricChargeStackCountMax)
                                __instance.NetworkelectricChargeStackCount = __instance.electricChargeStackCountMax;
                            Player.SetEffectHUDValue("KatanaElectricCharge", __instance.electricChargeStackCount.ToString());
                        }
                    }//电光一闪
                    if (__instance.entityId == BlazingHelbanus && Player.IsModWeapon(BlazingHelbanus))
                    {
                        var TimerRef = sheathAttackTimerRef;
                        if (TimerRef == null)
                        {
                            LogError($"[WeaponSimple_Katana][Update]反射获取失败");
                            return;
                        }
                        __instance.specialAttackCost = 2;
                        if (!BlazingHelbanusSpeed.TryGetValue(Player, out bool falg))
                        {
                            return;
                        }

                        Timer Timer = TimerRef(__instance);
                        if (Timer.Ratio < 0.75f && falg)
                        {
                            Timer.Ratio = 0.75f;
                            BlazingHelbanusSpeed[Player] = false;
                        }
                    }//赫尔巴努斯
                    if (__instance.entityId == YuisShortDagger && Player.IsModWeaponUseNet(YuisShortDagger))
                    {
                        if (!YuisShortDaggerMagic.ContainsKey(Player))
                        {
                            YuisShortDaggerMagic.Add(Player, 0);
                            YuisShortDaggerTime.Add(Player, 0);
                        }
                        else if (YuisShortDaggerMagic[Player] < 100)
                        {
                            float Mult = Player.GetStatMultiplier(TextFile.CooldownRecoverySpeed);
                            if (Player.TryGetComponent<SkillController>(out SkillController skillController))
                            {
                                Charm_Magic? lastUsedMagic = skillController.GetLastUsedMagic();
                                if (lastUsedMagic != null) Mult += lastUsedMagic.additionalcooldownRecoverySpeedSynced * 0.01f;
                            }
                            YuisShortDaggerTime[Player] += Time.deltaTime * Mult;
                            float TimeCd = 0.25f;
                            TimeCd *= Player.MagicCooldownMultiplier();
                            if (YuisShortDaggerTime[Player] > TimeCd)
                            {
                                YuisShortDaggerMagic[Player] += 1;
                                YuisShortDaggerTime[Player] -= TimeCd;
                            }
                        }
                    }//优衣的短匕首
                    if (__instance.entityId == BreakplateBlade && Player.IsModWeapon(BreakplateBlade))
                    {
                        var HardeningRef = hardeningTimerRef;
                        if (HardeningRef == null)
                        {
                            LogError($"[WeaponSimple_Katana][Update]反射获取失败");
                            return;
                        }
                        float hardeningTimer = HardeningRef(__instance);
                        if (!__instance.isBladeSheathed)
                        {
                            hardeningTimer += Time.deltaTime * Player.GetStatPercent(TextFile.AttackSpeed);
                            HardeningRef(__instance) = hardeningTimer;
                            __instance.Networkowner.animator.speed = 1f;
                        }
                        else
                        {
                            __instance.Networkowner.animator.speed = Player.GetStatMultiplier(TextFile.AttackSpeed);
                        }
                    }//破甲刀
                }
            }

            [HarmonyPatch("LateUpdate")]
            [HarmonyPostfix]
            static void LateUpdate_Postfix(WeaponSimple_Katana __instance)
            {
                if (!ModConfig.Instance.EnableWeaponModifier || __instance.useNanmu || !__instance.isServer) return;

                var GaugeRef = currentKatanaGaugeRef;
                var AttackRef = isAttackButtonDownRef;
                if (GaugeRef == null || AttackRef == null)
                {
                    LogError($"[WeaponSimple_Katana][LateUpdate]获取反射失败");
                    return;
                }

                float currentKatanaGauge = GaugeRef(__instance);
                bool isAttackButtonDown = AttackRef(__instance);

                if (isAttackButtonDown && !__instance.NetworkisBladeSheathed && __instance.useQuickDraw && currentKatanaGauge >= 1f)
                {
                    ShootGreatAttack(__instance);
                    GaugeRef(__instance) = 0f;
                }
            }

            public static void ShootGreatAttack(WeaponSimple_Katana __instance, bool Damage = true)
            {
                if (RpcCreateQuickDrawAttackFxMethod == null || RpcCreateGreatDrawAttackFxMethod == null)
                {
                    LogError("[WeaponSimple_Katana][ShootGreatAttack]获取反射失败");
                    return;
                }
                Vector3 attackDirection = __instance.Networkowner.attackDirection;
                if (__instance.greatDrawFireData == null)
                {
                    WeaponEntity Weapon = WeaponDatabase.FindWeaponById(RendbladeHeavenrend);
                    WeaponSimple_Katana Katana = Weapon.mainWeaponPrefab.GetComponent<WeaponSimple_Katana>();
                    __instance.greatDrawFireData = Katana.greatDrawFireData;
                }
                int Type = 0;
                if (__instance.greatDrawFireData == null) Type = 1;
                else
                {
                    __instance.greatDrawFireData.attackDashSpeed = 0f;
                    __instance.greatDrawFireData.attackDashTime = 0f;
                }
                if (Type == 1)
                {
                    if (Damage) __instance.Networkowner.CreateBasicAttackSwingFullyManual(__instance.quickDrawFireData, __instance.finalComboIdx, attackDirection, 0);
                    RpcCreateQuickDrawAttackFxMethod.Invoke(__instance, null);
                    return;
                }
                // 大拔刀斬
                if (Damage) __instance.Networkowner.CreateBasicAttackSwingFullyManual(__instance.greatDrawFireData, __instance.finalComboIdx, attackDirection, 0);
                RpcCreateGreatDrawAttackFxMethod.Invoke(__instance, null);
            }

            [HarmonyPatch("OnBasicAttack")]
            [HarmonyPrefix]
            static bool OnBasicAttack_Prefix(WeaponSimple_Katana __instance, CombatBehaviour victim, DamageInstance damage, ProjectileBase projectile)
            {
                if (!ModConfig.Instance.EnableWeaponModifier) return true;
                try
                {
                    var GaugeRef = currentKatanaGaugeRef;
                    var FilledRef = isFilledGaugeCurrentFrameRef;
                    var NanmuRef = isNanmuActiveRef;
                    if (GaugeRef == null || FilledRef == null || NanmuRef == null || ActivateNanmuMethod == null)
                    {
                        LogError("[WeaponSimple_Katana][OnBasicAttack]获取反射失败");
                        return true;
                    }

                    float currentKatanaGauge = GaugeRef(__instance);
                    bool isFilledGaugeCurrentFrame = FilledRef(__instance);
                    bool isNanmuActive = NanmuRef(__instance);
                    if (__instance.hasKatanaGauge && __instance.useAttackToFillGauge && !isFilledGaugeCurrentFrame)
                    {
                        FilledRef(__instance) = true;
                        GaugeRef(__instance) = currentKatanaGauge + __instance.attackToFillGaugeValue;
                        if (currentKatanaGauge > 1f)
                        {
                            GaugeRef(__instance) = 1f;
                            if (__instance.useNanmu)
                            {
                                ActivateNanmuMethod.Invoke(__instance, null);
                            }
                        }
                        __instance.katanaGaugeDisappearDelayTimer.Ratio = 0f;
                    }
                    return false;
                }
                catch (Exception ex)
                {
                    LogError($"OnBasicAttack_Postfix 错误: {ex}");
                    return true;
                }
            }

            [HarmonyPatch("OnSpecialAttackCreated")]
            [HarmonyPrefix]
            static void OnSpecialAttackCreated_Prefix(WeaponSimple_Katana __instance, int idx, ProjectileBase projectile)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player != null)
                {
                    if (__instance.entityId == FamedSwordMuramasa && Player.IsModWeapon(FamedSwordMuramasa))
                    {
                        __instance.owner?.OnBeginAttackAnimation?.Invoke(0);
                    }//村正
                    if (__instance.entityId == CeruleanCloudSwordArges && Player.IsModWeapon(CeruleanCloudSwordArges))
                    {
                        float Mult = 5;
                        float Atk = Player.GetStatPercent(TextFile.DarkCloudAtkSpeedBonus);
                        Mult *= Player.GetStatMultiplier(TextFile.DarkCloudSpeed);
                        Mult *= 1f + Player.GetCustomStatUnsafe(TextFile.AttackSpeed) * Atk * 0.01f;
                        __instance.cloudSlashDamagePercentPerStack = (int)Mult;
                    }//苍云刀
                }
            }

            [HarmonyPatch("StartSpecialAttackAnimation")]
            [HarmonyPrefix]
            static void StartSpecialAttackAnimation_Prefix(WeaponSimple_Katana __instance, int idx)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player != null)
                {
                    if (__instance.entityId == CeruleanCloudSwordArges && Player.IsModWeapon(CeruleanCloudSwordArges))
                    {
                        int Stack = Mathf.Clamp(__instance.residualLightningStack, 0, __instance.residualLightningStackMax);
                        __instance.Networkowner.StartFuryInvincible(0.175f + Stack * 0.0125f);
                    }//苍云刀
                }
            }

            [HarmonyPatch("StartSpecialAttackAnimation")]
            [HarmonyPostfix]
            static void StartSpecialAttackAnimation_Postfix(WeaponSimple_Katana __instance, int idx)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player != null)
                {
                    if (__instance.entityId == CeruleanCloudSwordArges && Player.IsModWeapon(CeruleanCloudSwordArges))
                    {
                        SetResidualLightningStackMethod?.Invoke(__instance, [0]);
                    }//苍云刀
                }
            }

            [HarmonyPatch("ActivateNanmu")]
            [HarmonyPostfix]
            static void ActivateNanmu_Postfix(WeaponSimple_Katana __instance)
            {
                if (!ModConfig.Instance.EnableWeaponModifier) return;
                ShootGreatAttack(__instance);
            }

            [HarmonyPatch("StartQuickDraw")]
            [HarmonyPostfix]
            static void StartQuickDraw_Postfix(WeaponSimple_Katana __instance)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                if (__instance.entityId != Moment) return;

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player == null) return;

                List<UnitAvatar> TargetList = Tools.SearchEnemiesInRange(Player, Player.transform.position, 10f);
                float BaseDamage = CharacterDebuff_WindErosion.GetWindErosionDamage(Player) * 2f;
                foreach (UnitAvatar Target in TargetList)
                {
                    int Cout = 0;
                    foreach(CharacterDebuff Debuff in Target.Debuffs)
                    {
                        if (Debuff.NetworkAttacker != Player) continue;
                        if (Debuff is CharacterDebuff_WindErosion WindErosion)
                        {
                            Cout = Debuff.CurrentStack * WindErosion.MaxDamageCount / 2;
                            Debuff.RequestEnd();
                            break;
                        }
                    }
                    if (Cout <= 0) continue;

                    MomentAttackData Moment = new(Player, Target, BaseDamage, Cout);
                    __instance.StartCoroutine(Moment.UpdateMomentAttack(__instance));
                }
                RpcNanmuStartFxMethod?.Invoke(__instance, null);
            }

            [HarmonyPatch("OnBeginDashServerside")]
            [HarmonyPrefix]
            static bool OnBeginDashServerside_Prefix(WeaponSimple_Katana __instance, Vector2 direction, bool isDashCostPaid, ref int ___dashStackCounter)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return true;
                if (!__instance.isServer || !ModConfig.Instance.EnableWeaponModifier) return true;

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player.GetCustomStatUnsafe("KATANADASHSTACK") > 0 && isDashCostPaid)
                {
                    bool falg = __instance.dashStackCounter == 0;
                    __instance.NetworkdashStackCounter = Math.Min(12, __instance.dashStackCounter + 3);
                    if (falg)
                    {
                        Player.CreateEffectHUD("KATANADASHSTACK", "KatanaDashStack");
                        Player.SetEffectHUDValue("KatanaDashStack", __instance.dashStackCounter.ToString());
                        return false;
                    }
                    Player.SetEffectHUDFlash("KatanaDashStack");
                    Player.SetEffectHUDValue("KatanaDashStack", __instance.dashStackCounter.ToString());
                    return false;
                }
                return true;
            }

            [HarmonyPatch("BasicAttackCreated")]
            [HarmonyPrefix]
            static void BasicAttackCreated_Prefix(WeaponSimple_Katana __instance)
            {
                if (__instance.entityId != Kusanagi || !KusanagiState.IsStuck(__instance)) return;
                var ChangedRef = KusanagiState.StuckCounterChangedRef;
                if (ChangedRef == null) return;
                ChangedRef(__instance) = false;
            }

            [HarmonyPatch("SubAttackButtonDown")]
            [HarmonyPrefix]
            static bool SubAttackButtonDown_Prefix(WeaponSimple_Katana __instance)
            {
                if (!KusanagiState.TryGetOwner(__instance, out UnitAvatar Owner)) return true;
                WeaponControllerSimple Controller = __instance.Networkowner;

                // 攻击/收拔刀动画中不能切换
                if (Controller.currentWeaponSwing != -1 || __instance.NetworkisSheathAnimationRunning) return false;

                // 同帧重复触发（一次按键触发两次事件）直接忽略
                if (KusanagiLastPressFrame.TryGetValue(__instance, out int LastFrame) && LastFrame == Time.frameCount) return false;
                KusanagiLastPressFrame[__instance] = Time.frameCount;

                bool Guard = Controller.GetAnimationBool(AnimHashContainer.Instance.GuardHash);
                KusanagiPrevGuard[__instance] = Guard;

                if (KusanagiState.IsStuck(__instance))
                {
                    // 退出神击：播拔刀动作，下一帧再切回普通攻击
                    KusanagiState.SetDivineStrike(__instance, false);
                    KusanagiExitFrame[__instance] = Time.frameCount;
                    Controller.BeginSpecialAttackAnimationFullyManual(0);
                    KusanagiPrevGuard.Remove(__instance);
                    return false;
                }

                // 不足 2 柄风之刃不能进入神击
                if (!Guard && !__instance.NetworkisBladeSheathed && KusanagiState.GetOriginalSwordCount(Owner) < 2) return false;
                return true;
            }

            [HarmonyPatch("SubAttackButtonDown")]
            [HarmonyPostfix]
            static void SubAttackButtonDown_Postfix(WeaponSimple_Katana __instance)
            {
                if (!KusanagiState.TryGetOwner(__instance, out UnitAvatar Owner)) return;
                if (!KusanagiPrevGuard.Remove(__instance, out bool PrevGuard)) return;

                bool Guard = __instance.Networkowner.GetAnimationBool(AnimHashContainer.Instance.GuardHash);
                if (!PrevGuard && Guard && !KusanagiState.IsStuck(__instance) && KusanagiState.GetOriginalSwordCount(Owner) >= 2)
                    KusanagiState.SetDivineStrike(__instance, true);
            }

            [HarmonyPatch("OnEndCastMagicServerside")]
            [HarmonyPostfix]
            static void OnEndCastMagicServerside_Postfix(WeaponSimple_Katana __instance)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                if (!ModConfig.Instance.EnableWeaponModifier) return;

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (YuisShortDaggerMagic.ContainsKey(Player))
                {
                    int Value = YuisShortDaggerMagic[Player];
                    YuisShortDaggerMagic[Player] = 0;

                    if (!YuisShortDaggerEffect.ContainsKey(Player))
                        Player.CreateEffectHUD("YuisShortDagger", "YuisShortDagger_EnchantedBlade");
                    YuisShortDaggerEffect[Player] = new(Player, Value);
                    Player.SetEffectHUDValue("YuisShortDagger_EnchantedBlade", Value.ToString());
                }
            }

            [HarmonyPatch("OnCreateMagicServerside")]
            [HarmonyPrefix]
            static bool OnCreateMagicServerside_Prefix(WeaponSimple_Katana __instance)
            {
                if (!ModConfig.Instance.EnableWeaponModifier) return true;
                if (__instance.useMagicBlade)
                {
                    ShootMagicBlade(__instance);
                }
                return false;
            }

            private static NewWeaponFireData? HeidiExDashData = null;
            [HarmonyPatch("GetDashAttack")]
            [HarmonyPrefix]
            static bool GetDashAttack_Prefix(WeaponSimple_Katana __instance, int idx, ref NewWeaponFireData __result)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return true;
                if (!ModConfig.Instance.EnableWeaponModifier) return true;

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (__instance.entityId == Heidi && Player.IsModWeapon(Heidi))
                {
                    if (HeidiDashAttack.TryGetValue(Player, out int Count) && Count > 6)
                    {
                        if (HeidiExDashData == null)
                        {
                            WeaponEntity Entity = WeaponDatabase.FindWeaponById(SolisEkli);
                            WeaponSimple_Katana component = Entity.mainWeaponPrefab.GetComponent<WeaponSimple_Katana>();
                            HeidiExDashData = component.eclipseBasicAttackFireDatas[4];
                            __result = HeidiExDashData;
                        }
                        else __result = HeidiExDashData;
                        return false;
                    }
                }
                return true;
            }

            private static GameObject? IceEclipseStateUnlitObject = null;
            [HarmonyPatch("OnEclipseBuffActivatedChanged")]
            [HarmonyPrefix]
            static bool OnEclipseBuffActivatedChanged_Prefix(WeaponSimple_Katana __instance, bool oldValue, bool newValue)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return true;
                if (!ModConfig.Instance.EnableWeaponModifier) return false;
                if (newValue)
                {
                    if (__instance.eclipseStateUnlitObject != null)
                    {
                        UnitAvatar Player = __instance.Networkowner.unitAvatar;
                        if (IceEclipseStateUnlitObject == null)
                        {
                            GameObject Target = __instance.eclipseStateUnlitObject;
                            IceEclipseStateUnlitObject = Object.Instantiate(Target, Target.transform.parent);
                            if (IceEclipseStateUnlitObject.TryGetComponent<SpriteRenderer>(out var Renderer) && Renderer.sprite != null)
                            {
                                Sprite? Value = Tools.LoadModSpriteForPath("Weapon.SolisEkli", "katana_Fire_FlameSword_In");
                                if (Value != null)
                                    Renderer.sprite = Skin.FixPivot(Renderer.sprite, Value);
                            }
                        }
                        if (IceEclipseStateUnlitObject != null)
                        {
                            if (Player.GetCustomStatUnsafe(TextFile.FlameSwordFrost) > 0)
                            {
                                __instance.defaultStateUnlitObject?.SetActive(false);
                                if (__instance.eclipseActivateFxPrefab != null)
                                {
                                    SpriteFx.Pool.Spawn(__instance.eclipseActivateFxPrefab, __instance.mainWeaponRenderer.transform.position, null);
                                }
                                IceEclipseStateUnlitObject.SetActive(true);
                                return false;
                            }
                        }
                    }
                }
                else
                {
                    IceEclipseStateUnlitObject?.SetActive(false);
                }
                return true;
            }

            public static void ShootMagicBlade(WeaponSimple_Katana __instance, float DamageMult = 1f)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                float Damage = GetMagicBladeDamage(Player);
                Vector3 Pos = CalculateBulletSpawnPosition(__instance);

                Vector3 Vec = (Vector3)Player.CurrentLookingPosition - CalculateBulletSpawnPosition(__instance);
                Bullet Pro = Bullet.Pool.Spawn(__instance.magicBladePrefab, Pos, true, EDamageFromType.Magic, __instance.magicBladeDamageId, Damage * DamageMult, 1, 1f, Player,
                    Player.GetHostileFactionLayers(EDamageFromType.None), Player.TopdownActor.CenterYPos, Pos, Pos + Vec.normalized * 10f, null, null, 0f, EDamageElementalType.Chaos, true);
                Pro.additionalCriticalChancePercent += Player.GetStatPercent(TextFile.MagicCritical);
                Pro.additionalCriticalDamageRate += Player.GetCustomStatUnsafe(TextFile.MagicCriticalDamageBonus);
                Pro.useChaosDamageColor = true;
                Pro.chaosDamageColor = MagicColor;
                Pro.SetDamage(Damage);
                UnitAvatar Target = PlayerInputController.SearchTargetNearestPoint(Player, Player.CurrentLookingPosition, 10f);
                if (Target != null) Pro.SetHomingTarget(Target);
            }

            private static float GetMagicBladeDamage(UnitAvatar Player)
            {
                int BaseDamage = Tools.BaseStatToAverage(Player);
                float ManaDamageMult = 1f + Player.MaxMp * 0.01f;
                float MagicMult = Player.GetStatMultiplier(ECustomStat.MagicDamageBonus);
                float MPMult = Player.GetStatMultiplier(TextFile.MPSkillDamage);
                float totalDamage = BaseDamage * ManaDamageMult * MagicMult * MPMult;
                return totalDamage;
            }

            private static Vector3 CalculateBulletSpawnPosition(WeaponSimple_Katana instance)
            {
                Vector3 ownerPosition = instance.Networkowner.transform.position;
                Vector3 attackDirection = instance.Networkowner.attackDirection.normalized;
                Vector3 basePosition = ownerPosition - attackDirection * 1.5f;
                float angle = attackDirection.GetAngle() + 90f * Mathf.Sign(instance.Networkowner.attackDirection.x);
                Vector3 sideOffset = HorayUtility.GetVector3FromAngle(angle) * 0.3f;
                Vector3 randomOffset = (Vector3)UnityEngine.Random.insideUnitCircle * 0.5f;
                return basePosition + (sideOffset + randomOffset);
            }
        }

        [HarmonyPatch(typeof(WeaponSimple_SwordAndShield))]
        public static class WeaponSimple_SwordAndShield_Patches
        {
            private static GameObject? GardenofNeedleIceBullet = null;

            [HarmonyPatch("JudgeAllElementalStateOnServer")]
            [HarmonyPrefix]
            static bool JudgeAllElementalStateOnServer_Prefix(WeaponSimple_SwordAndShield __instance)
            {
                if (!NetworkServer.active || !__instance.isAllElementalEnabled) return true;
                if (__instance.entityId != PrismaticMagic) return true;

                UnitAvatar? Player = __instance.Networkowner?.unitAvatar;
                if (Player == null) return true;

                int Wind = Player.GetCustomStatUnsafe(ModText.WindDamage);
                int Max = Tools.BaseStatToMax(Player);
                if (Wind != Max) return true;

                int Chaos = (int)WeaponSimple_SwordAndShield.EAllElementalState.Chaos;
                if (__instance.NetworkcurrentAllElementalState != Chaos)
                    __instance.NetworkcurrentAllElementalState = Chaos;
                return false;
            }

            [HarmonyPatch("Update")]
            [HarmonyPostfix]
            static void Update_Postfix(WeaponSimple_SwordAndShield __instance)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (__instance.entityId == SolisMissio && Player.IsModWeapon(SolisMissio))
                {
                    __instance.isSolisMissioEnabled = false;
                    if (Player.isGuardEnabled)
                    {
                        if (!ThrowSwordTime.ContainsKey(Player))
                            ThrowSwordTime[Player] = 0f;
                        else
                        {
                            ThrowSwordTime[Player] += Time.deltaTime;
                            if (ThrowSwordTime[Player] >= 0.3f)
                            {
                                if (Player.Inventory)
                                {
                                    if (Player.GetComboEffect<ComboEffect_FlameSword>(TextFile.Combo_FlameSword) is ComboEffect_FlameSword FlameSword)
                                    {
                                        Vector3 TargetPos = Player.CurrentLookingPosition;
                                        int Count = 1 + Player.GetCustomStatUnsafe(TextFile.FlameSwordAdditionalAttack);
                                        for (int i = 0; i < Count; i++)
                                        {
                                            Vector3 ShootPos = TargetPos + (Vector3)UnityEngine.Random.insideUnitCircle.normalized * 2.5f;
                                            FlameSword.FireSword(ShootPos, TargetPos);
                                        }
                                    }
                                }
                                float Value = 0.3f / (Player.GetStatMultiplier(TextFile.AttackSpeed));
                                ThrowSwordTime[Player] -= Value;
                            }
                        }
                    }
                }
                if (Player.IsModWeaponUseNet(GuardiansReturn) && __instance.entityId == GuardiansReturn)
                {
                    __instance.isSweepAvailable = false;
                }
                if (__instance.entityId == GardenofNeedleIce && Player.IsModWeapon(GardenofNeedleIce))
                {
                    if (GardenofNeedleIceBullet == null)
                    {
                        ItemEntity Item = ItemDatabase.FindItemById(1139);
                        Charm_CreateBulletOnSweep Effect = Item.resourcePrefab.GetComponent<Charm_CreateBulletOnSweep>();
                        GardenofNeedleIceBullet = Effect.orbitBulletPrefab;
                    }
                    else
                    {
                        float NewTime = 6f;
                        NewTime /= Player.GetStatMultiplier(TextFile.CooldownRecoverySpeed);
                        NewTime *= Player.MagicCooldownMultiplier();
                        if (GardenofNeedleIceEffect.TryGetValue(Player, out Timer EffectTime))
                        {
                            if (!Player.IsInBattle) EffectTime.AddTimer(Time.deltaTime);
                            else if (EffectTime.Update(Time.deltaTime))
                            {
                                EffectTime.time = NewTime;
                                Vector3 Pos = Player.transform.position;
                                Vector3 Vec = __instance.owner.aimedPositionClientside - Player.transform.position;
                                string DamageId = "[Star's Sephiria Mod]GardenofNeedleIce";
                                float Damage = Player.GetCustomStatUnsafe(TextFile.IceDamage) * 2f;
                                Damage *= Player.GetStatMultiplier(TextFile.MagicDamageBonus);
                                Damage *= Player.GetStatMultiplier(TextFile.MPSkillDamage);
                                int ShootStack = 4;
                                if (Player.TryGetComponent<SkillController>(out SkillController Skill))
                                {
                                    ShootStack *= Skill.GetMultipleCastCount();
                                }
                                for (int i = 0; i < ShootStack; i++)
                                {
                                    Bullet bullet = Bullet.Pool.Spawn(GardenofNeedleIceBullet, Pos, true, EDamageFromType.Magic, DamageId, Damage, 25, 5f, Player, Player.GetHostileFactionLayers(EDamageFromType.Magic), 0f, Pos, Pos + Vec, null, null, 0f, EDamageElementalType.Ice, true);
                                    if (bullet.MoveModule != null && bullet.MoveModule is BulletMoveModule_OrbitOwner MoveModule)
                                        MoveModule.SetSlotOffset(360f / ShootStack * i);
                                }
                            }
                        }
                        else GardenofNeedleIceEffect[Player] = new Timer(NewTime);
                    }
                }
                if (__instance.entityId == GrippingFear && Player.IsModWeapon(GrippingFear))
                {
                    if (!Player.IsInBattle)
                    {
                        if (__instance.NetworkchargedSweep_New_Stack > 10)
                        {
                            __instance.NetworkchargedSweep_New_Stack = 10;
                            string HudName = string.Format("Weapon_{0}", __instance.entityId);
                            __instance.Networkowner.unitAvatar.SetEffectHUDFlash(HudName + "_CHARGEDSWEEP");
                            __instance.Networkowner.unitAvatar.SetEffectHUDValue(HudName + "_CHARGEDSWEEP", __instance.chargedSweep_New_Stack.ToString());
                        }
                    }
                }
            }

            [HarmonyPatch("LateUpdate")]
            [HarmonyPostfix]
            static void LateUpdate_Postfix(WeaponSimple_SwordAndShield __instance)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (__instance.entityId == TheIndomitable && Player.IsModWeapon(TheIndomitable))
                {
                    __instance.Networkowner.animator.speed = 1.25f;
                }
            }

            [HarmonyPatch("OnSpecialAttackCreated")]
            [HarmonyPostfix]
            static void OnSpecialAttackCreated_Postfix(WeaponSimple_SwordAndShield __instance, int idx, ProjectileBase projectile)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.owner.unitAvatar;
                if (Player != null)
                {
                    if (__instance.entityId == GrippingFear && Player.IsModWeapon(GrippingFear))
                    {
                        if (__instance.chargedSweep_New_Stack >= 10)
                            projectile.additionalDamagePercent += 100;
                    }
                }
            }

            [HarmonyPatch("HandleGuard")]
            [HarmonyPostfix]
            static void HandleGuard_Postfix(WeaponSimple_SwordAndShield __instance, DamageInstance obj, bool perfectGuard)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.owner.unitAvatar;
                if (Player != null)
                {
                    if (__instance.entityId == GrippingFear && Player.IsModWeapon(GrippingFear))
                    {
                        if (perfectGuard)
                        {
                            string HudName = string.Format("Weapon_{0}", __instance.entityId);
                            __instance.NetworkchargedSweep_New_Stack = __instance.chargedSweep_New_Stack + 10;
                            if (__instance.NetworkchargedSweep_New_Stack > 30) __instance.NetworkchargedSweep_New_Stack = 30;
                            __instance.Networkowner.unitAvatar.SetEffectHUDFlash(HudName + "_CHARGEDSWEEP");
                            __instance.Networkowner.unitAvatar.SetEffectHUDValue(HudName + "_CHARGEDSWEEP", __instance.chargedSweep_New_Stack.ToString());
                        }
                    }
                    if (__instance.entityId == FlameEaterHaetae && Player.IsModWeapon(FlameEaterHaetae))
                    {
                        if (obj.origin is UnitAvatar Target)
                        {
                            Target.ApplyDebuff(CombatManager.Instance.burnDebuffPrefab, Player);
                            if (perfectGuard)
                                Target.ApplyDebuff(CombatManager.Instance.burnDebuffPrefab, Player);
                        }
                    }
                    if (__instance.entityId == StoneSword && Player.IsModWeapon(StoneSword))
                    {
                        if (obj.origin is UnitAvatar Target)
                        {
                            ShootStoneSwordPro(Player, Target, perfectGuard ? 3f : 1f);
                        }
                    }
                }
            }

            [HarmonyPatch("OnAttackUnit_FlameEater")]
            [HarmonyPostfix]
            static void OnAttackUnit_FlameEater_Postfix(WeaponSimple_SwordAndShield __instance, CombatBehaviour victim, DamageInstance damage, ProjectileBase projectile)
            {
                if (__instance.Networkowner == null || __instance.Networkowner.unitAvatar == null || !ModConfig.Instance.EnableWeaponModifier)
                {
                    return;
                }
                if (__instance.flameEaterStack <= 0)
                {
                    return;
                }
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                Vector3 damagePoint = damage.damagePoint;
                Vector3 vector = damagePoint - Player.transform.position;
                float direction = Player.TopdownRigidbody.Direction;
                float DamageMult = 72f * Player.GetBurnMultiplier(true);
                float Damage = DamageMult * __instance.flameEaterStack * 0.01f;
                float Offset = vector.GetAngle() - (90f + UnityEngine.Random.Range(-10f, 10f)) * direction;
                __instance.RpcCreateHeataeStrikeFx(damagePoint, (short)(Offset * 70f));
                __instance.CreateBasicAttackProjectileFullyManual(__instance.haetaeStrikeAttackExplosionFireData, 0, damagePoint, HorayUtility.GetVector3FromAngle(Offset), null, 1f, 0, Damage);
                __instance.NetworkflameEaterStack = 0;
            }

            [HarmonyPatch("AttackButtonDown")]
            [HarmonyPrefix]
            static bool AttackButtonDown_Prefix(WeaponSimple_SwordAndShield __instance, int dashAttack)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return true;
                if (!ModConfig.Instance.EnableWeaponModifier) return true;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (__instance.entityId == BlindingSilence && Player.IsModWeapon(BlindingSilence))
                {
                    WeaponControllerSimple Controller = __instance.Networkowner;
                    if (Controller.animator.GetBool(AnimHashContainer.Instance.GuardHash))
                    {
                        if((Controller.currentWeaponSwing == -1 ||
                            Controller.allowedInputBufferName.Equals("SWEEP", StringComparison.OrdinalIgnoreCase))
                            && __instance.isSweepAvailable)
                        {
                            Controller.SetAnimationTrigger(AnimHashContainer.Instance.SweepHash);
                            Controller.SetAnimationInt(AnimHashContainer.Instance.SweepNumHash, 11);
                            return false;
                        }
                    }
                }
                return true;
            }

            [HarmonyPatch("AttackButtonDown")]
            [HarmonyPrefix]
            static bool AttackButtonDown_EnhancedDash_Prefix(WeaponSimple_SwordAndShield __instance, int dashAttack)
            {
                if (!ModConfig.Instance.EnableWeaponModifier) return true;
                if (__instance.entityId != KeenEyedRapier) return true;
                WeaponControllerSimple Controller = __instance.Networkowner;
                if (Controller == null || Controller.unitAvatar == null) return true;
                if (Controller.GetAnimationBool(AnimHashContainer.Instance.GuardHash)) return true;
                UnitAvatar Player = Controller.unitAvatar;
                // Remove 同时完成“是否有强化”的检查和消耗
                if (!KeenEyedRapierEffect.Remove(Player)) return true;

                ReleaseDashAttack(Player);
                return false;
            }

            /// <summary>强化冲刺在 dashAttacks 里的下标见 WeaponPatch.KeenEyedRapierDashIndex。</summary>
            public static bool IsReleasingEnhancedDash(UnitAvatar Player) => KeenEyedRapierEnhancedDash.Contains(Player);

            public static void ReleaseDashAttack(UnitAvatar Player)
            {
                if (!NetworkServer.active || Player == null) return;
                WeaponControllerSimple? Controller = Player.GetComponent<WeaponControllerSimple>();
                if (Controller == null || Controller.currentWeapon == null) return;
                if (Controller.currentWeapon.entityId != KeenEyedRapier) return;

                // 不依赖 Add 的返回值：万一残留标记还在，也要重新触发冲刺，否则会白白吞掉节奏连击
                KeenEyedRapierEnhancedDash.Add(Player);
                int RapierHash = AnimHashContainer.Instance.GetHash("Rapier");
                Controller.SetAnimationBool(RapierHash, false);
                Controller.SetAnimationTrigger(AnimHashContainer.Instance.DashAttackHash);
            }
        }

        [HarmonyPatch(typeof(WeaponSimple_Crossbow))]
        public static class WeaponSimple_Crossbow_Patches
        {
            public static FieldInfo? compressedAmmoCountField = AccessTools.Field(typeof(WeaponSimple_Crossbow), "compressedAmmoCount");
            public static MethodInfo? RpcCreateAmmoCompressionShootFxMethod = AccessTools.Method(typeof(WeaponSimple_Crossbow), "RpcCreateAmmoCompressionShootFx");
            public static MethodInfo? ReloadOnServerMethod = AccessTools.Method(typeof(WeaponSimple_Crossbow), "ReloadOnServer");
            public static MethodInfo? RpcCreateIceBuffFxMethod = AccessTools.Method(typeof(WeaponSimple_Crossbow), "RpcCreateIceBuffFx");

            [HarmonyPatch("Update")]
            [HarmonyPostfix]
            static void Update_Postfix(WeaponSimple_Crossbow __instance)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                if (!NetworkServer.active) return;

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player != null)
                {
                    if (__instance.entityId == EquippedwithGuidanceModule && Player.IsModWeapon(EquippedwithGuidanceModule))
                    {
                        __instance.miniDroneAddDamagePercentPerMP = 1f;
                    }//配备制导模块
                    if (__instance.entityId == Twin && Player.IsModWeapon(Twin))
                    {
                        __instance.decreaseSpeed = 0f;
                        if (__instance.isReloading)
                        {
                            float Mult = 1f - 1f / Player.GetMoveSpeedMultiplier();
                            if (__instance.NetworkreloadTimer < __instance.reloadTime * Mult)
                            {
                                __instance.NetworkreloadTimer = __instance.reloadTime * Mult;
                            }
                        }
                    }//双子
                    if (__instance.entityId == RapidFireDevice && Player.IsModWeapon(RapidFireDevice))
                    {
                        __instance.Networkowner.animator.speed = 1.2f;
                    }//连发装置
                    if (__instance.entityId == RapidFreezeCrystal && Player.IsModWeapon(RapidFreezeCrystal))
                    {
                        __instance.infiniteAmmoDuringBuff = true;
                    }//速冻结晶
                    if (__instance.entityId == SolisIubar && Player.IsModWeapon(SolisIubar))
                    {
                        if (SolisIubarEffect.TryGetValue(Player, out int Value) && Value > 0)
                        {
                            __instance.AddAmmo(1);
                            SolisIubarEffect[Player] -= 1;
                        }
                    }//索利斯·尤巴尔
                    if (__instance.entityId == Minigun && Player.IsModWeapon(Minigun))
                    {
                        __instance.Networkowner.animator.speed = 1.1f;
                    }//迷你机枪
                }
            }

            [HarmonyPatch("LateUpdate")]
            [HarmonyPostfix]
            static void LateUpdate_Postfix(WeaponSimple_Crossbow __instance)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                if (!NetworkServer.active) return;

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player != null)
                {
                    if (ModTools.CostumeSkinUse(Player.Name, "Skeleton_3"))
                    {
                        if (__instance.isReloading) __instance.NetworkisReloading = false;
                        __instance.NetworkammoInCurrentMagazine = __instance.currentMagazineCapacity;
                        __instance.NetworkremainingMagazineCount = __instance.defaultMagazineCount + Player.GetCustomStatUnsafe(TextFile.CrossbowAdditionalMagazine);
                        if (Player is PlayerAvatar T)
                            if (T.isInDungeon > 0)
                                __instance.decreaseSpeed = 0.1f;
                    }
                    if (__instance.entityId == CloudGatherer && Player.IsModWeapon(CloudGatherer))
                    {
                        CloudGathererEffect[Player] = false;
                        if (__instance.ammoInCurrentMagazine == 2 || __instance.ammoInCurrentMagazine == 4)
                        {
                            CloudGathererEffect[Player] = true;
                        }
                    }
                    AmmoStack[Player] = __instance.ammoInCurrentMagazine;
                }
            }

            [HarmonyPatch("OnAttack_Basic")]
            [HarmonyPostfix]
            static void OnAttack_Basic_Postfix(WeaponSimple_Crossbow __instance, CombatBehaviour victim, DamageInstance damage, ProjectileBase projectile)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player != null && projectile)
                {
                    Bullet? Bullet = projectile as Bullet;
                    if (Bullet != null)
                    {
                        if (Player.IsModWeapon(CloudGatherer) && Bullet.turnOnChainLightning)
                        {
                            if (Player.Inventory)
                            {
                                if (Player.GetComboEffect<ComboEffect_DarkCloud>(TextFile.Combo_DarkCloud) is ComboEffect_DarkCloud Dark)
                                {
                                    if (victim is UnitAvatar Target)
                                    {
                                        float Mult = Player.GetBasicAttackMultiplier(IncludeWeaponDamage: true);
                                        int Count = Math.Max(1, Player.GetCustomStatUnsafe(TextFile.DarkCloudMultishot));
                                        Dark.AddCloud(Count);
                                        ModCloudAttack.Add(new CloudAttackData(Player, Target, 0.8f * Mult, 0.2f, Count));
                                    }
                                }
                            }
                        }//聚云者
                    }
                }
            }

            [HarmonyPatch("OnAttack_Special")]
            [HarmonyPostfix]
            static void OnAttack_Special_Postfix(WeaponSimple_Crossbow __instance, CombatBehaviour victim, DamageInstance damage, ProjectileBase projectile)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player != null && projectile)
                {
                    if (__instance.entityId == AirValve && __instance.isServer && victim != null)
                    {
                        AirValveZone.Trigger(__instance, Player, projectile.transform.position);
                    }
                }
            }

            [HarmonyPatch("OnSpecialAttackCreated")]
            [HarmonyPostfix]
            static void OnSpecialAttackCreated_Postfix(WeaponSimple_Crossbow __instance, int idx, ProjectileBase projectile)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                if (!ModConfig.Instance.EnableWeaponModifier) return;

                if (ReloadOnServerMethod == null)
                {
                    LogError($"[WeaponSimple_Crossbow][OnSpecialAttackCreated]反射获取失败");
                    return;
                }
                if (__instance.continueBonus && projectile)
                {
                    __instance.continueBonusCount = 0;
                    int MaxAmmoStack = __instance.NetworkcurrentMagazineCapacity + __instance.Networkowner.unitAvatar.GetCustomStatUnsafe("CROSSBOWADDITIONALMAGAZINE");
                    int AmmoStack = __instance.NetworkammoInCurrentMagazine;
                    projectile.additionalDamagePercent += (MaxAmmoStack - AmmoStack) * 15f;

                    if (__instance.NetworkammoInCurrentMagazine <= 0)
                    {
                        if (__instance.remainingMagazineCount > 1)
                        {
                            __instance.NetworkremainingMagazineCount = __instance.remainingMagazineCount - 1;
                            __instance.NetworkammoInCurrentMagazine = __instance.currentMagazineCapacity;
                        }
                        else
                        {
                            ReloadOnServerMethod.Invoke(__instance, null);
                        }
                    }
                    else
                    {
                        __instance.NetworkammoInCurrentMagazine = __instance.ammoInCurrentMagazine - 1;
                    }
                }
            }

            [HarmonyPatch("OnBasicAttackCreated")]
            [HarmonyPostfix]
            static void OnBasicAttackCreated_Postfix(WeaponSimple_Crossbow __instance, int idx, ProjectileBase projectile)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                if (!ModConfig.Instance.EnableWeaponModifier) return;

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player.GetCustomStatUnsafe("GRENADEATTACK") > 0)
                {
                    if (projectile.TryGetComponent<BulletDestroyModule_Explode>(out var component))
                    {
                        float Mult = 100f * Player.GetBurnMultiplier();
                        component.explodeRadiusBonusPercent += Mult * 0.5f;
                    }
                }
            }

            [HarmonyPatch("get_SpecialAttackCost")]
            [HarmonyPostfix]
            static void GetSpecialAttackCost_Postfix(WeaponSimple_Crossbow __instance, ref float __result)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (__instance.entityId == RapidFireDevice && Player.IsModWeapon(RapidFireDevice))
                {
                    if (__instance.NetworkammoInCurrentMagazine > 0) __result = 1;
                }
                if (__instance.entityId == Twin && Player.IsModWeapon(Twin))
                {
                    float Mult = Player.GetMoveSpeedMultiplier() - 1f;
                    __result *= 1f - Math.Clamp(Mult, 0f, 1f);
                }
            }

            [HarmonyPatch("SubAttackButtonDown")]
            [HarmonyPrefix]
            static bool SubAttackButtonDown_Prefix(WeaponSimple_Crossbow __instance)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return true;
                if (!ModConfig.Instance.EnableWeaponModifier) return true;
                if (__instance.Networkowner.currentWeaponSwing != -1) return true;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (__instance.entityId == M9200)
                {
                    if (__instance.specialAttackType == WeaponSimple_Crossbow.ESpecialAttackType.AmmoCompression)
                    {
                        if (__instance.isReloading) return true;
                        if (!__instance.NetworkhasCompressedAmmo || __instance.ammoInCurrentMagazine > 1) return true;
                        if (compressedAmmoCountField == null) return true;
                        int compressedAmmoCount = (int)compressedAmmoCountField.GetValue(__instance);
                        if (__instance.NetworkremainingMagazineCount > 1)
                        {
                            int Count = __instance.NetworkremainingMagazineCount - 1;
                            __instance.Networkowner.unitAvatar.UseMp((int)__instance.SpecialAttackCost);
                            __instance.NetworkhasCompressedAmmo = true;
                            compressedAmmoCount += (__instance.defaultMagazineCapacity + Player.GetCustomStatUnsafe(TextFile.CrossbowAmmo) + 3) * Count;
                            compressedAmmoCountField.SetValue(__instance, compressedAmmoCount);
                            __instance.Networkowner.unitAvatar.CreateEffectHUD("AMMO_COMPRESSED", "AmmoCompressed");
                            __instance.Networkowner.unitAvatar.SetEffectHUDValue("AmmoCompressed", compressedAmmoCount.ToString());
                            __instance.NetworkremainingMagazineCount = 1;
                            Vector3 Pos = Player.transform.position + (Vector3)UnityEngine.Random.insideUnitCircle;
                            UIManager.Pool.Spawn<UI_DamageParticle>(Pos).SetDamage(compressedAmmoCount.ToString() + "!", WeaponColor2);
                            __instance.Networkowner.unitAvatar.CreateEffectHUD("AMMO_COMPRESSED_ENHANCED", "AmmoCompressedEnhanced");
                            return false;
                        }
                    }
                }
                if (__instance.entityId == RadiantDial)
                {
                    int num = (int)__instance.SpecialAttackCost;
                    if (Player.mp >= num)
                    {
                        __instance.Networkowner.unitAvatar.UseMp(num);
                        __instance.Networkowner.SetMpConsumedAttackTriggerFromAnimationValue(num);
                        Vector3 Dir = __instance.Networkowner.attackDirection;
                        Vector3 Pos = __instance.FirePosition_SpecialAttack(0);
                        __instance.CreateSpecialAttackProjectile(0, Pos + Dir * 100f, Dir, null, 1f, 0, 0, num);
                    }
                    return false;
                }
                if (__instance.entityId == MarkStabilization)
                {
                    if (MarkStabilizationEffect.TryGetValue(Player, out int Stack) && Stack >= 5)
                    {
                        return true;
                    }
                    Vector3 Pos = Player.transform.position + (Vector3)UnityEngine.Random.insideUnitCircle;
                    UIManager.Pool.Spawn<UI_DamageParticle>(Pos).SetDamage("No Charge!", LightningColor);
                    return false;
                }
                return true;
            }

            [HarmonyPatch("SubAttackButtonDown")]
            [HarmonyPostfix]
            static void SubAttackButtonDown_Postfix(WeaponSimple_Crossbow __instance)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                if (!ModConfig.Instance.EnableWeaponModifier) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (__instance.entityId == XRA9)
                {
                    if (compressedAmmoCountField == null) return;
                    int compressedAmmoCount = (int)compressedAmmoCountField.GetValue(__instance);
                    XRA9Effect[Player] = compressedAmmoCount;
                }
            }

            [HarmonyPatch("ReloadOnServer")]
            [HarmonyPrefix]
            static void ReloadOnServer_Prefix(WeaponSimple_Crossbow __instance)
            {
                if (!__instance.NetworkisReloading)
                    OnCrossbowUseReLoad?.Invoke();
            }
         }

        private static void SweepInvincinle(WeaponSimple Weapon, UnitAvatar Player)
        {
            if (Player.GetCustomStatUnsafe(ModText.InvincinleSpiceialAttack) > 0)
            {
                if (!InvincibleSpecialAttackCD.ContainsKey(Player))
                {
                    Weapon.Networkowner.StartParryInvincible(0.6f);
                    InvincibleSpecialAttackCD.Add(Player, new Timer(1.2f));
                }
            }
        }

        [HarmonyPatch(typeof(WeaponSimple_GreatSword))]
        public static class WeaponSimple_GreatSword_Patches
        {
            public static FieldInfo? sweepRequestField = AccessTools.Field(typeof(WeaponSimple_GreatSword), "sweepRequest");
            public static FieldInfo? sweepTimerField = AccessTools.Field(typeof(WeaponSimple_GreatSword), "sweepTimer");
            public static AccessTools.FieldRef<WeaponSimple_GreatSword, bool>? sweepRequestRef = sweepRequestField == null ? null : AccessTools.FieldRefAccess<WeaponSimple_GreatSword, bool>(sweepRequestField);
            public static AccessTools.FieldRef<WeaponSimple_GreatSword, Timer>? sweepTimerRef = sweepTimerField == null ? null : AccessTools.FieldRefAccess<WeaponSimple_GreatSword, Timer>(sweepTimerField);
            public static MethodInfo? RpcCreateCompleteChargeFxMethod = AccessTools.Method(typeof(WeaponSimple_GreatSword), "RpcCreateCompleteChargeFx");
            public static MethodInfo? RpcDestroyChargingFxMethod = AccessTools.Method(typeof(WeaponSimple_GreatSword), "RpcDestroyChargingFx");

            [HarmonyPatch("Update")]
            [HarmonyPrefix]
            static bool Update_Prefix(WeaponSimple_GreatSword __instance)
            {
                if (!NetworkServer.active || !__instance.Networkowner)
                {
                    return true;
                }
                if (!ModConfig.Instance.EnableWeaponModifier) return true;
                var RequestRef = sweepRequestRef;
                var TimerRef = sweepTimerRef;
                if (RequestRef == null || TimerRef == null || RpcCreateCompleteChargeFxMethod == null)
                {
                    LogError("[WeaponSimple_GreatSword][Update]反射获取失败");
                    return true;
                }

                if (__instance.Networkowner.unitAvatar == null) return true;
                bool sweepRequest = RequestRef(__instance);
                Timer sweepTimer = TimerRef(__instance);
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (AutoSweepSwing.TryGetValue(Player, out bool falg) && falg)
                {
                    return false;
                }
                if (__instance.sweepSwing && !Player.IsModWeapon(Compliance))
                {
                    float SpAtSpeed = Time.deltaTime;
                    SpAtSpeed *= (Player.GetStatMultiplier(TextFile.SpecialAttackChargeSpeed));
                    if (__instance.longCharge && !ModConfig.Instance.EnableWeaponModifier)
                    {
                        SpAtSpeed *= 0.6f;
                    }
                    if (__instance.quickSweep)
                    {
                        SpAtSpeed *= 1.5f;
                    }
                    if (__instance.superQuickSweep)
                    {
                        SpAtSpeed *= 2.25f;
                    }
                    if (!sweepRequest && __instance.entityId == Negligence)
                    {
                        __instance.Networkowner.animator.speed = Player.GetStatMultiplier(TextFile.AttackSpeed);
                        __instance.Networkowner.animator.speed *= 2.25f;
                        __instance.Networkowner.SetAnimationBool(AnimHashContainer.Instance.IsChargingHash, true);
                    }
                    if (!sweepRequest && sweepTimer.Update(SpAtSpeed) && Player.MP >= __instance.SweepCost)
                    {
                        RpcCreateCompleteChargeFxMethod.Invoke(__instance, null);
                        RequestRef(__instance) = true;
                        if (__instance.entityId == Negligence)
                        {
                            AutoAttackButtonUp(__instance);
                        }
                    }
                    __instance.Networkowner.NetworkchargingRatioForUI = sweepTimer.Ratio;
                    if (__instance.entityId == SolisCineris && Player.IsModWeapon(SolisCineris))
                    {
                        if (!SolisCinerisRegen.TryGetValue(Player, out float RegenTime)) RegenTime = 0f;
                        RegenTime += Time.deltaTime * (1f + 0.01f * Player.GetCustomStatUnsafe(TextFile.FlameSwordMax));
                        if (RegenTime >= 0.25f)
                        {
                            RegenTime -= 0.25f;
                            if (Player.GetComboEffect<ComboEffect_FlameSword>(TextFile.Combo_FlameSword) is ComboEffect_FlameSword FlameSword && !FlameSword.IsMax())
                                FlameSword.AddSword(1);
                        }
                        SolisCinerisRegen[Player] = RegenTime;
                    }
                }
                else
                {
                    if (__instance.entityId == SolisCineris) SolisCinerisRegen[Player] = 0f;
                    if (__instance.entityId == Negligence)
                    {
                        __instance.Networkowner.animator.speed = 1f;
                    }
                    RequestRef(__instance) = false;
                    sweepTimer.SetTimer(0f);
                    __instance.Networkowner.NetworkchargingRatioForUI = 0f;
                }
                if (__instance.isTransformed)
                {
                    Player.SetEffectHUDFillAmount("GreatswordTransformed", __instance.transformResetTimer.Ratio);
                    float deltaTime = Time.deltaTime;
                    float num2 = 1f + Player.GetCustomStat(ECustomStat.BuffDuration) / 100f;
                    if (__instance.transformResetTimer.Update(deltaTime / num2))
                    {
                        __instance.OnTransformChangedServerside?.Invoke(obj: false);
                        __instance.NetworkisTransformed = false;
                        Player.DestroyEffectHUD("GreatswordTransformed");
                    }
                }
                if (Player.IsModWeapon(Minimalism, TheSecond, BlackIronHalberd))
                {
                    __instance.outsideBonus = false;
                    __instance.doubleWhirlwind = false;
                }
                if (__instance.entityId == LegacyofTheIllusionist)
                {
                    if (LegacyofTheIllusionistAttack.TryGetValue(Player, out LegacyofTheIllusionistAttackData Attack))
                        if (Player.IsInBattle)
                            Attack.Update(__instance, Player);
                }
                if (__instance.entityId == BloodlettingGearblade)
                {
                    if (!__instance.NetworkisTransformed) __instance.Networkowner.animator.speed = 1f;
                }
                return false;
            }

            private static void AutoAttackButtonUp(WeaponSimple_GreatSword __instance)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (!AutoSweepSwing.ContainsKey(Player))
                    AutoSweepSwing[Player] = false;
                if (!AutoSweepSwing[Player])
                {
                    if (__instance.Networkowner.unitAvatar.MP >= __instance.SweepCost)
                    {
                        __instance.Networkowner.NetworkattackDirection = __instance.Networkowner.aimedPositionClientside - __instance.Networkowner.transform.position;
                        __instance.Networkowner.SetAnimationBool(AnimHashContainer.Instance.IsChargingHash, false);
                        __instance.Networkowner.SetAnimationTrigger(AnimHashContainer.Instance.SweepHash);
                        __instance.Networkowner.unitAvatar.UseMp(__instance.SweepCost);
                        __instance.Networkowner.SetMpConsumedAttackTriggerFromAnimationValue(__instance.SweepCost);
                        __instance.Networkowner.SetAnimationInt(AnimHashContainer.Instance.SweepNumHash, 200);
                        AutoSweepSwing[Player] = true;
                        SweepInvincinle(__instance, Player);
                    }
                }
            }

            [HarmonyPatch("AttackButtonDown")]
            [HarmonyPrefix]
            static bool AttackButtonDown_Prefix(WeaponSimple_GreatSword __instance, int dashAttack, ref bool ___isAttackButtonDown)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return true;
                if (!NetworkServer.active || dashAttack <= 0) return true;

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player == null || !Player.IsModWeapon(Minimalism, TheSecond, BlackIronHalberd)) return true;
                if (__instance.blockDashAttack || __instance.sweepSwing) return true;
                if (Player.parryInvincibleApplied > 0) return true;

                WeaponControllerSimple Controller = __instance.Networkowner;

                int UseStack = 1;
                if (MinimalismDashAttack.TryGetValue(Player, out int Stack) && Stack > 0)
                    UseStack += Stack;

                // 冲刺状态机没有 AttackN -> DashAttack 的过渡，必须强制切状态；
                // 不走 CancelAction：它会先触发 Stuck/GreatSword_Disable 空动画，导致动画卡住
                if (!ForceDashAttackState(Controller)) return true;

                Controller.EndAttckAnimation();            // 正确结束普攻 C# 状态
                __instance.CancelWeaponAction();
                Controller.ResetMpConsumedAttackTriggerFromAnimation();
                Controller.AllowInputBuffer("DASHATTACK"); // 防止 LateUpdate 在 swing=-1 时补普攻
                // 冲刺 clip 只发 Attack_Start/Stop，不会清普攻留下的 GreatSwordSwing 姿势标志
                Player.RequestCustomSpriteAnimation("GreatSwordSwing_Stop");
                ___isAttackButtonDown = true;
                Controller.StartParryInvincible(0.1f * UseStack);
                return false;
            }

            static bool ForceDashAttackState(WeaponControllerSimple Controller)
            {
                // 类型2：JSON 自定义插值动画
                if (Controller.AnimationDriver is WeaponInterpolatedAnimator Interpolated && Interpolated.Player != null)
                {
                    string[] Names = ["GreatSword_New_DashAttack", "GreatSword_Twin_DashAttack", "DashAttack"];
                    foreach (string Name in Names)
                    {
                        int Hash = Animator.StringToHash(Name);
                        if (!Interpolated.Player.HasState(Hash)) continue;
                        Interpolated.Player.Play(Hash, 0f, true);
                        return true;
                    }
                    return false;
                }

                // 类型0：Unity Animator；类型1：自定义骨架上的 Animator
                Animator? Anim = Controller.AnimationDriver is IWeaponAnimationRuntime Runtime && Runtime.AnimationObject != null
                    ? Runtime.AnimationObject.GetComponent<Animator>()
                    : Controller.animator;
                if (Anim == null) return false;

                string[] DashRels =
                [
                    "DashAttack.GreatSword_New_DashAttack",
                    "DashAttack.DashAttack_Twin_DashAttack",
                    "DashAttack.GreatSword_Twin_DashAttack",
                    "DashAttack",
                    "GreatSword_New_DashAttack",
                    "Greatsword.DashAttack.GreatSword_New_DashAttack",
                    "GreatSword.DashAttack.GreatSword_New_DashAttack",
                    "Twin GreatSword.Twin DashAttack"
                ];

                // 必须定位到真正含冲刺状态的武器层（大剑是 Layer 2 'Greatsword'），不能随便挑一个有 Idle 的层
                int WeaponLayer = -1;
                string WeaponLayerName = "";
                for (int Layer = 0; Layer < Anim.layerCount; Layer++)
                {
                    if (Anim.GetLayerWeight(Layer) <= 0.01f) continue;
                    string LayerName = Anim.GetLayerName(Layer);
                    foreach (string Rel in DashRels)
                    {
                        if (!Anim.HasState(Layer, Animator.StringToHash(LayerName + "." + Rel))) continue;
                        WeaponLayer = Layer;
                        WeaponLayerName = LayerName;
                        break;
                    }
                    if (WeaponLayer >= 0) break;
                }
                if (WeaponLayer < 0) return false;

                // 在武器层上先切回 Idle，再用游戏自己的 DashAttack 触发器进入冲刺状态
                string[] IdleRels = ["Idle.GreatSword_New_Idle", "GreatSword_New_Idle", "Idle"];
                foreach (string Rel in IdleRels)
                {
                    string IdlePath = WeaponLayerName + "." + Rel;
                    if (!Anim.HasState(WeaponLayer, Animator.StringToHash(IdlePath))) continue;
                    Anim.Play(IdlePath, WeaponLayer, 0f);
                    Controller.SetAnimationTrigger(AnimHashContainer.Instance.DashAttackHash);
                    return true;
                }

                // 兜底：直接 Play 冲刺状态
                foreach (string Rel in DashRels)
                {
                    string FullPath = WeaponLayerName + "." + Rel;
                    if (!Anim.HasState(WeaponLayer, Animator.StringToHash(FullPath))) continue;
                    Anim.Play(FullPath, WeaponLayer, 0f);
                    return true;
                }
                return false;
            }

            [HarmonyPatch("SubAttackButtonUp")]
            [HarmonyPrefix]
            static bool SubAttackButtonUp_Prefix(WeaponSimple_GreatSword __instance)
            {
                if (!NetworkServer.active || !__instance.Networkowner) return true;

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player == null || __instance.entityId != SolisCineris || !Player.IsModWeapon(SolisCineris)) return true;

                bool Charged = sweepRequestRef != null && sweepRequestRef(__instance);
                __instance.Networkowner.SetAnimationBool(AnimHashContainer.Instance.IsChargingHash, false);
                __instance.NetworksweepSwing = false;
                if (sweepRequestRef != null) sweepRequestRef(__instance) = false;
                if (sweepTimerRef != null) sweepTimerRef(__instance).SetTimer(0f);
                RpcDestroyChargingFxMethod?.Invoke(__instance, null);
                __instance.Networkowner.NetworkchargingRatioForUI = 0f;
                SolisCinerisRegen[Player] = 0f;

                if (!Charged) return false;

                int Count = 0;
                if (Player.Inventory != null)
                {
                    if (Player.GetComboEffect<ComboEffect_FlameSword>(TextFile.Combo_FlameSword) is ComboEffect_FlameSword FlameSword)
                    {
                        Count = Math.Max(0, FlameSword.NetworkcurrentSword - 5);
                        if (Count > 0) FlameSword.UseSword(Count);
                    }
                }
                bool Enhanced = ComboEffect_FlameSword.CheckLuck(Player);
                SolisCinerisDash[Player] = (Count, Enhanced, Time.time + 3f);

                __instance.Networkowner.CancelAction();
                __instance.Networkowner.NetworkattackDirection = __instance.Networkowner.aimedPositionClientside - __instance.Networkowner.transform.position;
                __instance.Networkowner.SetAnimationTrigger(AnimHashContainer.Instance.DashAttackHash);
                return false;
            }

            [HarmonyPatch("SubAttackButtonUp")]
            [HarmonyPostfix]
            static void SubAttackButtonUp_Postfix(WeaponSimple_GreatSword __instance)
            {
                if (!NetworkServer.active || !__instance.Networkowner)
                {
                    return;
                }

                var RequestRef = sweepRequestRef;
                if (RequestRef == null)
                {
                    LogError("[WeaponSimple_GreatSword][SubAttackButtonUp]反射获取失败");
                    return;
                }
                if (__instance.Networkowner.unitAvatar == null) return;

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (AutoSweepSwing.TryGetValue(Player, out bool falg) && falg)
                {
                    AutoSweepSwing[Player] = false;
                }
                if (RequestRef(__instance))
                {
                    SweepInvincinle(__instance, Player);
                }
            }

            [HarmonyPatch("OnSpecialAttackCreated")]
            [HarmonyPostfix]
            static void OnSpecialAttackCreated_Postfix(WeaponSimple_GreatSword __instance, int idx, ProjectileBase projectile)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                if (!NetworkServer.active)
                {
                    return;
                }

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (__instance.rapidWhirlwind && (bool)projectile)
                {
                    projectile.additionalCriticalChancePercent -= 50f;
                    projectile.additionalCriticalDamageRate += 50 + Player.GetCustomStatUnsafe(TextFile.CriticalDamageBonus);
                }
                if (__instance.entityId == Negligence && Player.IsModWeapon(Negligence))
                {
                    if (AutoSweepSwing.TryGetValue(Player, out bool falg) && falg)
                    {
                        var RequestRef = sweepRequestRef;
                        var TimerRef = sweepTimerRef;
                        if (RequestRef == null || TimerRef == null) return;
                        Timer sweepTimer = TimerRef(__instance);
                        sweepTimer.Ratio = 0f;
                        RequestRef(__instance) = false;
                        AutoSweepSwing[Player] = false;
                    }
                }
            }
        }

        [HarmonyPatch(typeof(WeaponSimple_QuartterStaff))]
        public static class WeaponSimple_QuartterStaff_Patches
        {
            public static FieldInfo? isAttackButtonDownField2 = AccessTools.Field(typeof(WeaponSimple_QuartterStaff), "isAttackButtonDown");
            public static FieldInfo? isRollingProtectionCooldownField = AccessTools.Field(typeof(WeaponSimple_QuartterStaff), "isRollingProtectionCooldown");
            public static FieldInfo? currentRollingProtectionTimeField = AccessTools.Field(typeof(WeaponSimple_QuartterStaff), "currentRollingProtectionTime");
            public static FieldInfo? remainingRollingProtectionShieldValueField = AccessTools.Field(typeof(WeaponSimple_QuartterStaff), "remainingRollingProtectionShieldValue");
            public static FieldInfo? isRollingProtectionActiveField = AccessTools.Field(typeof(WeaponSimple_QuartterStaff), "isRollingProtectionActive");
            public static FieldInfo? normalAttackRollingTimeServersideField = AccessTools.Field(typeof(WeaponSimple_QuartterStaff), "normalAttackRollingTimeServerside");
            public static FieldInfo? currentRollingRotationSpeedEachClientField = AccessTools.Field(typeof(WeaponSimple_QuartterStaff), "currentRollingRotationSpeedEachClient");
            public static AccessTools.FieldRef<WeaponSimple_QuartterStaff, bool>? isAttackButtonDownRef2 = isAttackButtonDownField2 == null ? null : AccessTools.FieldRefAccess<WeaponSimple_QuartterStaff, bool>(isAttackButtonDownField2);
            public static AccessTools.FieldRef<WeaponSimple_QuartterStaff, bool>? isRollingProtectionCooldownRef = isRollingProtectionCooldownField == null ? null : AccessTools.FieldRefAccess<WeaponSimple_QuartterStaff, bool>(isRollingProtectionCooldownField);
            public static AccessTools.FieldRef<WeaponSimple_QuartterStaff, float>? currentRollingProtectionTimeRef = currentRollingProtectionTimeField == null ? null : AccessTools.FieldRefAccess<WeaponSimple_QuartterStaff, float>(currentRollingProtectionTimeField);
            public static AccessTools.FieldRef<WeaponSimple_QuartterStaff, float>? remainingRollingProtectionShieldValueRef = remainingRollingProtectionShieldValueField == null ? null : AccessTools.FieldRefAccess<WeaponSimple_QuartterStaff, float>(remainingRollingProtectionShieldValueField);
            public static AccessTools.FieldRef<WeaponSimple_QuartterStaff, bool>? isRollingProtectionActiveRef = isRollingProtectionActiveField == null ? null : AccessTools.FieldRefAccess<WeaponSimple_QuartterStaff, bool>(isRollingProtectionActiveField);
            public static AccessTools.FieldRef<WeaponSimple_QuartterStaff, float>? normalAttackRollingTimeServersideRef = normalAttackRollingTimeServersideField == null ? null : AccessTools.FieldRefAccess<WeaponSimple_QuartterStaff, float>(normalAttackRollingTimeServersideField);
            public static AccessTools.FieldRef<WeaponSimple_QuartterStaff, float>? currentRollingRotationSpeedEachClientRef = currentRollingRotationSpeedEachClientField == null ? null : AccessTools.FieldRefAccess<WeaponSimple_QuartterStaff, float>(currentRollingRotationSpeedEachClientField);

            [HarmonyPatch("LateUpdate")]
            [HarmonyPrefix]
            static bool LateUpdate_Prefix(WeaponSimple_QuartterStaff __instance)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return true;
                // 初始化反射
                var AttackRef = isAttackButtonDownRef2;
                var CooldownRef = isRollingProtectionCooldownRef;
                var ProtectionTimeRef = currentRollingProtectionTimeRef;
                var ShieldValueRef = remainingRollingProtectionShieldValueRef;
                var ProtectionActiveRef = isRollingProtectionActiveRef;
                var RollingTimeRef = normalAttackRollingTimeServersideRef;
                var RotationSpeedRef = currentRollingRotationSpeedEachClientRef;
                if (AttackRef == null || CooldownRef == null || ProtectionTimeRef == null || ShieldValueRef == null ||
                    ProtectionActiveRef == null || RollingTimeRef == null || RotationSpeedRef == null)
                {
                    LogError("[WeaponSimple_QuartterStaff][LateUpdate]反射获取失败");
                    return true;
                }

                // 通过引用读取字段值
                bool isAttackButtonDown = AttackRef(__instance);
                bool isRollingProtectionCooldown = CooldownRef(__instance);
                float currentRollingProtectionTime = ProtectionTimeRef(__instance);
                float remainingRollingProtectionShieldValue = ShieldValueRef(__instance);
                bool isRollingProtectionActive = ProtectionActiveRef(__instance);
                float normalAttackRollingTimeServerside = RollingTimeRef(__instance);
                float currentRollingRotationSpeedEachClient = RotationSpeedRef(__instance);

                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                WeaponControllerSimple Contorller = __instance.Networkowner;

                if (__instance.entityId == ScaleOfTheAstralSea && Player.IsModWeaponUseNet(ScaleOfTheAstralSea))
                {
                    if (Player.GetCustomStatUnsafe(ModText.ScaleOfTheAstralSeaEffect) > 0)
                        __instance.NetworkcanCrystalExplosion = true;
                    else
                        __instance.NetworkcanCrystalExplosion = false;
                }
                if (__instance.isServer)
                {

                    if (!__instance.isNormalAttackRolling && isAttackButtonDown &&
                        Contorller.currentWeaponSwing == -1 && !Contorller.allowedInputBufferName.Equals("DASHATTACK", StringComparison.OrdinalIgnoreCase) &&
                        Player.CanMove && Player.blockMoveByInput <= 0)
                    {
                        Contorller.NetworkattackDirection = Contorller.aimedPositionClientside - Contorller.transform.position;
                        if (Player.GetCustomStatUnsafe("STAFFGUARDEXTEND") > 0)
                        {
                            int constValue = KeywordDatabase.GetConstValue("staffGuardExtendCombo", true);
                            Contorller.SetAnimationInt(AnimHashContainer.Instance.FuryNumHash, constValue);
                        }
                        else if (__instance.canCrystalExplosion)
                        {
                            int constValue2 = KeywordDatabase.GetConstValue("staffCrystalExplosionFuryNum", true);
                            Contorller.SetAnimationInt(AnimHashContainer.Instance.FuryNumHash, constValue2);
                        }
                        else
                        {
                            Contorller.SetAnimationInt(AnimHashContainer.Instance.FuryNumHash, 0);
                        }
                        Contorller.SetAnimationTrigger(AnimHashContainer.Instance.AttackHash);
                    }
                    Contorller.SetAnimationBool(AnimHashContainer.Instance.RollingAttackHash, __instance.isNormalAttackRollingTurnedOn);

                    if (__instance.entityId == StaffOfGreatMight && Player.IsModWeapon(StaffOfGreatMight))
                    {
                        if (!isRollingProtectionCooldown)
                        {
                            isRollingProtectionCooldown = true;

                            float Time = KeywordDatabase.GetConstValue("staffRollingProtectionTime", true);
                            float ShieldValue = Player.GetCustomStatUnsafe("DAMAGEREDUCTION") * Player.GetCustomStatUnsafe("STAFFROLLINGPROTECTION") / 100f;
                            if (ModConfig.Instance.EnableWeaponModifier)
                            {
                                float TimeMult = 1f / (Player.GetStatMultiplier("DAMAGEREDUCTION"));
                                Time = 8f * TimeMult;
                                ShieldValue = 5f;
                            }
                            currentRollingProtectionTime = Time;
                            // 新版 AddShield 默认会把护盾增益乘进去，这里对齐原版：先算增益，发放时关掉
                            remainingRollingProtectionShieldValue = Player.ApplyShieldGain(ShieldValue);
                            if (isRollingProtectionActive)
                            {
                                Player.RemoveShield("STAFF_ROLLING_PROTECTION");
                                isRollingProtectionActive = false;
                            }
                        }
                        else
                        {
                            currentRollingProtectionTime -= Time.deltaTime;
                            if (currentRollingProtectionTime <= 0f)
                            {
                                isRollingProtectionCooldown = false;
                            }
                        }
                    }

                    if (__instance.isNormalAttackRollingTurnedOn)
                    {
                        if (remainingRollingProtectionShieldValue > 0f)
                        {
                            if (!isRollingProtectionActive)
                            {
                                Player.AddShield(remainingRollingProtectionShieldValue, "STAFF_ROLLING_PROTECTION", applyGainStat: false);
                                isRollingProtectionActive = true;
                            }
                            remainingRollingProtectionShieldValue = Mathf.Min(remainingRollingProtectionShieldValue, Player.Shield);
                        }
                    }
                    else if (isRollingProtectionActive)
                    {
                        Player.RemoveShield("STAFF_ROLLING_PROTECTION");
                        isRollingProtectionActive = false;
                    }

                    // 将修改后的值设置回实例
                    CooldownRef(__instance) = isRollingProtectionCooldown;
                    ProtectionTimeRef(__instance) = currentRollingProtectionTime;
                    ShieldValueRef(__instance) = remainingRollingProtectionShieldValue;
                    ProtectionActiveRef(__instance) = isRollingProtectionActive;
                }
                if (__instance.isNormalAttackRollingTurnedOn)
                {
                    float num = Time.deltaTime / __instance.attackWeightPerSwing;
                    num += num * Player.GetCustomStatUnsafe("ATTACKSPEED") / 100f;
                    normalAttackRollingTimeServerside -= num;
                    if (normalAttackRollingTimeServerside <= 0f)
                    {
                        normalAttackRollingTimeServerside = 1f;
                        if (__instance.isServer)
                        {
                            Vector3 vector;
                            if (__instance.rollingAttackRotationDirection)
                            {
                                Contorller.SetAttackDirection(Contorller.aimedPositionClientside);
                                vector = Contorller.attackDirection;
                            }
                            else
                            {
                                vector = Vector3.up;
                            }
                            Contorller.BeginAttackAnimationFullyManual(0);
                            __instance.CreateBasicAttackProjectileFullyManual(__instance.rollingFireData, 0, Contorller.shoulder.swingPoint.position, vector, null, 0f, 0, 1f);
                            Contorller.EndAttackAnimationFullyManual();
                        }
                        if (__instance.isClient)
                        {
                            __instance.CreateSwingFx(__instance.rollingFireData, true, new Vector3(0f, 0f, UnityEngine.Random.Range(-180f, 180f)));
                        }
                    }
                    // 更新服务器端时间
                    RollingTimeRef(__instance) = normalAttackRollingTimeServerside;
                }
                if (__instance.isClient)
                {
                    if (__instance.isNormalAttackRollingTurnedOn)
                    {
                        currentRollingRotationSpeedEachClient = Mathf.MoveTowards(currentRollingRotationSpeedEachClient, __instance.rollingRotationSpeed, Time.deltaTime * __instance.rollingRotationSpeed * 3f);
                        if (__instance.mainWeaponRenderer)
                        {
                            __instance.mainWeaponRenderer.transform.Rotate(0f, 0f, -currentRollingRotationSpeedEachClient * Time.deltaTime);
                        }
                    }
                    else
                    {
                        currentRollingRotationSpeedEachClient = 0f;
                        float num2 = __instance.mainWeaponRenderer.transform.localEulerAngles.z;
                        num2 = Mathf.MoveTowards(num2, 0f, Time.deltaTime * 720f);
                        __instance.mainWeaponRenderer.transform.localEulerAngles = new Vector3(0f, 0f, num2);
                    }
                    // 更新客户端旋转速度
                    RotationSpeedRef(__instance) = currentRollingRotationSpeedEachClient;

                    if (__instance.mainWeaponBody && __instance.mainWeaponBody.weaponStencilRenderer && __instance.mainWeaponRenderer)
                    {
                        __instance.mainWeaponBody.weaponStencilRenderer.transform.localEulerAngles = __instance.mainWeaponRenderer.transform.localEulerAngles;
                    }
                    if (Contorller && Player && __instance.mainWeaponBody && __instance.mainWeaponBody.bladeArea)
                    {
                        float num3 = Player.GetCustomStatUnsafe("STAFFEXTEND") * __instance.extendPixelPerUnit;
                        __instance.currentStaffExtend = Mathf.MoveTowards(__instance.currentStaffExtend, num3, Time.deltaTime * 10f);
                        Vector2 size = __instance.mainWeaponBody.bladeArea.size;
                        if (__instance.mainWeaponBody.weaponSpriteRenderer)
                        {
                            __instance.mainWeaponBody.weaponSpriteRenderer.size = new Vector3(size.x, size.y + __instance.currentStaffExtend);
                        }
                        if (__instance.mainWeaponBody.weaponStencilRenderer)
                        {
                            __instance.mainWeaponBody.weaponStencilRenderer.size = new Vector3(size.x, size.y + __instance.currentStaffExtend);
                        }
                        if (__instance.mainWeaponBody.bladeAddOnRenderer)
                        {
                            __instance.mainWeaponBody.bladeAddOnRenderer.size = new Vector3(size.x, size.y + __instance.currentStaffExtend);
                        }
                    }
                }
                return false;
            }

            [HarmonyPatch("LateUpdate")]
            [HarmonyPostfix]
            static void LateUpdate_Postfix(WeaponSimple_QuartterStaff __instance)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player != null)
                {
                    if (__instance.entityId == ScaleOfTheAstralSea && Player.IsModWeapon(ScaleOfTheAstralSea))
                    {
                        if (!GlobalTimer.ContainsKey(Player))
                            GlobalTimer[Player] = new Timer(1f);
                        if (GlobalTimer.TryGetValue(Player, out Timer TValue))
                        {
                            if (TValue.Update(Time.deltaTime))
                            {
                                float Base = Player.MaxMp;
                                int Use = 20;
                                int Add = 0;
                                while(Base > 0)
                                {
                                    Add += 1;
                                    Base -= Use;
                                    Use += 20;
                                }
                                __instance.Networkowner.animator.speed = 1f + Add * 0.06f;
                                if (ScaleOfTheAstralSeaExtend.TryGetValue(Player, out int Prev))
                                {
                                    Player.AddCustomStat(TextFile.StaffExtend, -Prev);
                                    Player.AddCustomStat(TextFile.WeaponRange, -Prev * 9);
                                }
                                if (Add > 0)
                                {
                                    Player.AddCustomStat(TextFile.StaffExtend, Add);
                                    Player.AddCustomStat(TextFile.WeaponRange, Add * 9);
                                    ScaleOfTheAstralSeaExtend[Player] = Add;
                                }
                                else
                                {
                                    ScaleOfTheAstralSeaExtend.Remove(Player);
                                }
                            }
                        }
                    }
                    else if (NetworkServer.active && ScaleOfTheAstralSeaExtend.TryGetValue(Player, out int Left))
                    {
                        Player.AddCustomStat(TextFile.StaffExtend, -Left);
                        Player.AddCustomStat(TextFile.WeaponRange, -Left * 9);
                        ScaleOfTheAstralSeaExtend.Remove(Player);
                    }
                }
            }

            [HarmonyPatch("OnAttack_Dash")]
            [HarmonyPostfix]
            static void OnAttack_Dash_Postfix(WeaponSimple_QuartterStaff __instance, CombatBehaviour victim, DamageInstance damage, ProjectileBase projectile)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                if (!ModConfig.Instance.EnableWeaponModifier) return;

                if (__instance.NetworkoverrideDashAttackAddon)
                {
                    UnitAvatar? Target = victim as UnitAvatar;
                    if (Target != null && Target && !Target.IsDead && __instance.changedDashAttackParameter == "CLOUDBOTTLE")
                    {
                        UnitAvatar Player = __instance.Networkowner.unitAvatar;
                        int Count = Player.GetCustomStatUnsafe(TextFile.DarkCloudMultishot);
                        if (Count > 1)
                            ModCloudAttack.Add(new CloudAttackData(Player, Target, 0.7f, 0.2f, 1));
                    }
                }
            }

            [HarmonyPatch("OnBeginDashServerside")]
            [HarmonyPostfix]
            static void OnBeginDashServerside_Postfix(WeaponSimple_QuartterStaff __instance, Vector2 direction, bool isDashCostPaid)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                if (!isDashCostPaid) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (__instance.entityId == RuadhsleaSpear && Player.IsModWeaponUseNet(RuadhsleaSpear))
                {
                    if (RuadhsleaSpearBuff.ContainsKey(Player))
                    {
                        RuadhsleaSpearBuff[Player] += 1;
                        if (RuadhsleaSpearBuff[Player] > Player.CurrentDashModule.MaxDashCount)
                            RuadhsleaSpearBuff[Player] = Player.CurrentDashModule.MaxDashCount;
                    }
                    else RuadhsleaSpearBuff.Add(Player, 1);

                    float OnTime = 4f;
                    OnTime *= Player.GetStatMultiplier(TextFile.BuffDuration);
                    RuadhsleaSpearTime[Player] = new Timer(OnTime, false);
                }
            }

            [HarmonyPatch("OnDashAttackCreated")]
            [HarmonyPrefix]
            static void OnDashAttackCreated_Prefix(WeaponSimple_QuartterStaff __instance, int idx, ProjectileBase projectile)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (__instance.lastDashCount > 0 && __instance.entityId == FuarscaSpear && Player.IsModWeapon(FuarscaSpear))
                {
                    int Add = __instance.lastDashCount * __instance.lastDashCount * Player.GetCustomStatUnsafe(TextFile.SpearDashAttackBonusByLastDash) / 2;
                    float Mult = 1f + Add / 100f;
                    projectile.defaultDamageRatio *= Mult;
                    __instance.NetworklastDashCount = 0;
                }
            }

            [HarmonyPatch("HandleGuard")]
            [HarmonyPostfix]
            static void HandleGuard_Postfix(WeaponSimple_QuartterStaff __instance, DamageInstance damage, bool perfectGuard)
            {
                if (__instance == null || __instance.Networkowner == null || __instance.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.Networkowner.unitAvatar;
                if (Player.IsModWeaponUseNet(ScaleOfTheAstralSea) && __instance.entityId == ScaleOfTheAstralSea)
                {
                    int OldValue = Player.GetCustomStatUnsafe(ModText.ScaleOfTheAstralSeaEffect);
                    if (OldValue < 10)
                    {
                        int Stack = Math.Min(10 - OldValue, perfectGuard ? 3 : 1);
                        Player.AddCustomStatUnsafe(ModText.ScaleOfTheAstralSeaEffect, Stack);
                    }
                }
                if (Player.IsModWeaponUseNet(FiaolasJudgmentStaff) && __instance.entityId == FiaolasJudgmentStaff)
                {
                    float OnTime = 8f;
                    OnTime *= Player.GetStatMultiplier(TextFile.BuffDuration);
                    FiaolasJudgmentStaffBuff[Player] = new Timer(OnTime, false);
                }
            }
        }

        [HarmonyPatch(typeof(WeaponAddon_RapierWeakPoint))]
        public static class WeaponAddon_RapierWeakPoint_Patches
        {
            [HarmonyPatch("OnAttackUnit")]
            [HarmonyPrefix]
            static bool OnAttackUnit_Prefix(WeaponAddon_RapierWeakPoint __instance, UnitAvatar victim, DamageInstance instance)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return true;
                if (ModConfig.Instance.EnableWeaponModifier)
                {
                    if (!victim || victim.IsDead) return false;

                    bool flag = instance.damageType != EDamageType.ElementalEffectDamage && !instance.ignoreDebuff;
                    UnitAvatar Player = __instance.parent.Networkowner.unitAvatar;
                    CharacterDebuff_Exposed? Exposed = null;
                    bool UseBreak = false;
                    if (instance.fromType == EDamageFromType.DirectAttack || flag)
                    {
                        foreach (CharacterDebuff debuff in victim.Debuffs)
                        {
                            if (debuff is CharacterDebuff_Exposed Target && !Target.IsEndBuff && Target.NetworkAttacker == Player)
                            {
                                Exposed = Target;
                                break;
                            }
                        }
                    }
                    if (instance.fromType == EDamageFromType.DirectAttack && Exposed != null)
                    {
                        float Mult = 1f + Player.GetStatPercent(TextFile.AttackSpeed) * 0.2f;
                        if (victim is Unit_ArmadilloGolem || victim is Unit_ArmadilloGolem_Hand)
                            Exposed.breakDamagePercent = 1200f * Mult;
                        else
                            Exposed.breakDamagePercent = 400f * Mult;
                        UseBreak = Exposed.TryBreak(CharacterDebuff_Exposed.GetCenter(Player));
                    }
                    if (flag && !victim.IsDead)
                    {
                        bool ExDash = instance.flag == "ExDashAttack";
                        if (Exposed == null || ExDash)
                        {
                            if (UseBreak && ExDash) KeenEyedRapierEffect.Add(Player);
                            victim.ApplyDebuff(__instance.weakPointDebuffPrefab, Player);
                        }
                    }
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(WeaponAddonCommon_TransformAttackBonus))]
        public static class WeaponAddonCommon_TransformAttackBonus_Patches
        {
            [HarmonyPatch("OnBasicAttackCreated")]
            [HarmonyPrefix]
            static bool OnBasicAttackCreated_Prefix(WeaponAddonCommon_TransformAttackBonus __instance, int arg1, ProjectileBase projectile)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return true;
                if (ModConfig.Instance.EnableWeaponModifier)
                {
                    if (__instance.parent.GetWeaponParameter("IsTransformed") == 1)
                    {
                        MeleeCollision? meleeCollision = projectile as MeleeCollision;
                        if (meleeCollision != null)
                        {
                            if (__instance.parent.Networkowner)
                            {
                                UnitAvatar Player = __instance.parent.Networkowner.unitAvatar;
                                float Damage = Player.GetCustomStatUnsafe(__instance.relatedStatUnsafe) * 1.75f;
                                Damage *= Player.GetBasicAttackMultiplier(IncludeWeaponDamage: true, IncludeDirectWeaponDamage: true, IncludeMeleeDamage: true);
                                Damage *= Player.GetStatMultiplier(TextFile.MPSkillDamage);
                                meleeCollision.additionalDamage += Damage;
                            }
                        }
                    }
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(WeaponAddonGreatsword_BoneBlood))]
        public static class WeaponAddonGreatsword_BoneBlood_Patches
        {
            public static FieldInfo? bloodStackField = AccessTools.Field(typeof(WeaponAddonGreatsword_BoneBlood), "bloodStack");
            public static FieldInfo? isEngagedField = AccessTools.Field(typeof(WeaponAddonGreatsword_BoneBlood), "isEngaged");

            [HarmonyPatch("Engage")]
            [HarmonyPrefix]
            static void Engage_Prefix(WeaponAddonGreatsword_BoneBlood __instance)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return;
                if (!ModConfig.Instance.EnableWeaponModifier) return;

                UnitAvatar Player = __instance.parent.Networkowner.unitAvatar;
                __instance.maxHpPerBonusAmount = 0;
                __instance.damagePerBloodStack = 0;
                __instance.receivedDamageReductionPercent = 40;
                if (__instance.parent is WeaponSimple_GreatSword GreatSword)
                {
                    float Mult = Tools.GetExMP(Player) / 5f;
                    GreatSword.Networkowner.animator.speed = 1f + 0.01f * Mult;
                }
            }

            [HarmonyPatch("Engage")]
            [HarmonyPostfix]
            static void Engage_Postfix(WeaponAddonGreatsword_BoneBlood __instance)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return;
                if (!ModConfig.Instance.EnableWeaponModifier) return;
                if (bloodStackField == null) return;
                int bloodStack = (int)bloodStackField.GetValue(__instance);
                __instance.parent.Networkowner.unitAvatar.SetEffectHUDValue("GreatswordTransformed", bloodStack.ToString());
            }

            [HarmonyPatch("OnBasicAttackCreated")]
            [HarmonyPrefix]
            static void OnBasicAttackCreated_Prefix(WeaponAddonGreatsword_BoneBlood __instance, int idx, ProjectileBase projectile)
            {
                if (!ModConfig.Instance.EnableWeaponModifier) return;
                if (bloodStackField == null) return;
                if (projectile != null)
                {
                    int bloodStack = (int)bloodStackField.GetValue(__instance);
                    if (projectile is MeleeCollision meleeCollision)
                    {
                        meleeCollision.damage *= 2f / 1.75f;
                        meleeCollision.damage *= 1f + bloodStack * 0.01f;
                    }
                }
            }
        }

        [HarmonyPatch(typeof(SpecialProjectile_WoundExplosion))]
        public static class SpecialProjectile_WoundExplosion_Patch
        {
            public static FieldInfo? onAttackField = AccessTools.Field(typeof(SpecialProjectile_WoundExplosion), "onAttack");
            public static MethodInfo? RpcCollisionMethod = AccessTools.Method(typeof(SpecialProjectile_WoundExplosion), "RpcCollision");

            [HarmonyPatch("CheckCollision")]
            [HarmonyPostfix]
            static void CheckCollision_Postfix(SpecialProjectile_WoundExplosion __instance, Collider2D[] hits, ref int __result)
            {
                if (ModConfig.Instance.EnableWeaponModifier)
                {
                    __result = Mathf.Min(__result, 1);
                }
            }

            [HarmonyPatch("Attack")]
            [HarmonyPrefix]
            static bool Attack_Prefix(SpecialProjectile_WoundExplosion __instance, int type, Vector3 hitPoint, Transform hitTransform, ref bool __result)
            {
                if (__instance == null || __instance.owner == null) return true;
                if (ModConfig.Instance.EnableWeaponModifier)
                {
                    if (onAttackField == null || RpcCollisionMethod == null)
                    {
                        LogError("[SpecialProjectile_WoundExplosion][Attack]反射获取失败");
                        return true;
                    }
                    Action<CombatBehaviour, DamageInstance, ProjectileBase> onAttack = (Action<CombatBehaviour, DamageInstance, ProjectileBase>)onAttackField.GetValue(__instance);
                    foreach (UnitAvatar Target in CombatManager.Instance.AllCreatures.ToList())
                    {
                        if (Target == __instance.owner) continue;
                        if (Target.hp <= 0) continue;
                        if (Target.IsDead) continue;
                        if (Target.canBeTarget.IsFalse()) continue;
                        if (!Target.gameObject.activeSelf) continue;
                        if (Vector3.Distance(__instance.owner.transform.position, Target.transform.position) > 8f) continue;
                        if (!CombatManager.ContainsAttackableFaction(Target.GetHostileFactionLayers(EDamageFromType.None), __instance.owner.faction)) continue;

                        int DebuffStack = 0;
                        int WoundStack = 0;
                        foreach (CharacterDebuff Debuff in Target.Debuffs)
                        {
                            if (Debuff.NetworkAttacker == __instance.owner)
                            {
                                if (Debuff.ID != "WOUND")
                                {
                                    DebuffStack += Debuff.CurrentStack;
                                    Debuff.RequestEnd();
                                }
                                else WoundStack += Debuff.CurrentStack;
                            }
                        }
                        {
                            float Damage = __instance.owner.GetCustomStat(ECustomStat.PhysicalDamage) * 3f;
                            Damage *= 1f + 0.33f * WoundStack;

                            float Mult = __instance.owner.GetStatMultiplier(ECustomStat.FinalWeaponDamage);
                            Mult *= __instance.owner.GetStatMultiplier(ECustomStat.SpecialAttackDamageBonus);
                            Mult *= __instance.owner.DirectWeaponDamageMultiplier();

                            Vector3 Vec = hitTransform.position - __instance.transform.position;

                            EDamageType damageType = EDamageType.Slice;
                            for (int i = 0; i < 2; i++)
                            {
                                if (i == 1)
                                {
                                    Damage = 60 + __instance.owner.GetCustomStatUnsafe(TextFile.DebuffDamage) * 0.6f;
                                    Damage *= DebuffStack + WoundStack / 2;
                                    damageType = EDamageType.ElementalEffectDamage;
                                    if (Damage <= 0) break;
                                }

                                Damage *= Mult;
                                DamageInstance damageInstance = DamageInstance.GetDamage(__instance.owner, __instance.damageId, hitPoint, __instance.targetTeam, Damage, damageType, EDamageFromType.DirectAttack, Vec, __instance.staggeringLevel, __instance.externalForcePower);
                                damageInstance.flag = __instance.swingId;
                                damageInstance.ignoreDefense += __instance.ignoreDefense;
                                damageInstance.criticalChancePercent += __instance.additionalCriticalChancePercent;
                                damageInstance.criticalDamageRate += __instance.additionalCriticalDamageRate;
                                damageInstance.damage *= 1f + __instance.additionalDamagePercent * 0.01f;
                                damageInstance.SetCustomColor(true, __instance.woundExplosionColor);
                                damageInstance.ignoreDebuff = true;
                                if (Target.ApplyDamage(damageInstance) == EApplyDamageResult.Success)
                                {
                                    onAttack.Invoke(Target, damageInstance, __instance);
                                    RpcCollisionMethod.Invoke(__instance, [(Vector2)__instance.transform.position, (Vector2)Target.transform.position]);
                                    __result = true;
                                }
                            }
                        }
                    }
                    return false;
                }
                return true; // 跳过原方法
            }
        }

        [HarmonyPatch(typeof(SpecialProjectile_DuplicateMagic))]
        public static class SpecialProjectile_DuplicateMagic_Patch
        {
            [HarmonyPatch("OnUpdateServer")]
            [HarmonyPrefix]
            static bool OnUpdateServer_Prefix(SpecialProjectile_DuplicateMagic __instance)
            {
                if (!__instance.isServer) return true;

                if (__instance.Networkowner && __instance.Networkowner.TryGetComponent<SkillController>(out SkillController skillController))
                {
                    Charm_Magic lastUsedMagic = skillController.GetLastUsedMagic();
                    if (lastUsedMagic)
                    {
                        lastUsedMagic.FireCasting(__instance.motionDataBegin, __instance.motionDataEnd, __instance.height, 0, false, false, null);
                        float UTime = lastUsedMagic.ContainedMagic.cooldownTime;
                        TomeOfMimicryMaxTime[__instance.Networkowner] = UTime;
                        TomeOfMimicryEffect.TryGetValue(__instance.Networkowner, out float Progress);
                        ModNetwork.SendWeaponTime(__instance.Networkowner.netId, UTime, Progress);
                    }
                    if (!ModConfig.Instance.EnableWeaponModifier)
                        skillController.ClearLastUsedMagic();
                }
                __instance.Despawn();
                return false;
            }
        }

        [HarmonyPatch(typeof(SpecialProjectile_BladeZone))]
        public static class SpecialProjectile_BladeZone_Patch
        {
            public static FieldInfo? attackedCountField = AccessTools.Field(typeof(SpecialProjectile_BladeZone), "attackedCount");

            [HarmonyPatch("Initialize")]
            [HarmonyPostfix]
            static void Initialize_Postfix(SpecialProjectile_BladeZone __instance)
            {
                if (__instance == null || __instance.owner == null) return;
                if (__instance.owner.IsModWeapon(ShadowofHope))
                {
                    __instance.bladeZoneAttackCount = 10;
                    __instance.NetworkrangeBonus += 0.2f;
                    __instance.damage *= 1f / 0.66f * 0.27f;
                    __instance.damage *= __instance.owner.GetStatMultiplier(TextFile.AttackSpeed);
                }
                if (__instance.owner.IsModWeapon(Vortex))
                {
                    int Count = 4 + __instance.owner.GetCustomStatUnsafe(ModText.WindErosionCount);
                    __instance.bladeZoneAttackCount = Count / 2;
                    __instance.rangeBonus += __instance.owner.GetStatPercent(TextFile.WeaponRange);
                }
            }

            [HarmonyPatch("OnUpdateServer")]
            [HarmonyPostfix]
            static void OnUpdateServer_Postfix(SpecialProjectile_BladeZone __instance)
            {
                if (__instance == null || __instance.owner == null) return;
                if (!__instance.isServer) return;
                if (__instance.owner.IsModWeapon(ShadowofHope, Vortex))
                {
                    if (attackedCountField == null)
                    {
                        LogError("[SpecialProjectile_BladeZone][OnUpdateServer]获取反射失败");
                        return;
                    }
                    attackedCountField.SetValue(__instance, 0);
                }
            }
        }

        [HarmonyPatch(typeof(SpecialProjectile_FuryMP))]
        public static class SpecialProjectile_FuryMP_Patch
        {
            private static GameObject? WindBulletTemplate;
            public static void CreateWindBulletTemplate()
            {
                if (WindBulletTemplate != null) return;

                WeaponSimple? Simple = WeaponDatabase.FindWeaponById(AcademyMagicSwordLiberation)?.mainWeaponPrefab?.GetComponent<WeaponSimple>();
                if (Simple != null)
                {
                    foreach (WeaponAddon Addon in Simple.addons)
                    {
                        if (Addon is not WeaponAddonCommon_ChangeWeaponAction Change) continue;
                        if (Change.fireData is not NewWeaponFireData_SpecialProjectile Special) continue;
                        if (Special.projectilePrefab == null || !Special.projectilePrefab.TryGetComponent(out SpecialProjectile_FuryMP Fury)) continue;

                        GameObject? Source = Fury.bulletPrefab_Fire ?? Fury.bulletPrefab_Physical;
                        if (Source == null) continue;

                        WindBulletTemplate = new ModBullet("FuryMPWindBullet", Source)
                            .SetBullet(B =>
                            {
                                if (B.bulletChildParticle != null && B.bulletChildParticle.TryGetComponent(out ParticleSystem Particle))
                                {
                                    ParticleSystem.MainModule Main = Particle.main;
                                    Main.startColor = ModElements.WindColor;
                                }
                            })
                            .SetSpriteFrames("Bullet", "Dagger_Mana_Bullet_0png2")
                            .EndCreate();
                        return;
                    }
                }
                LogError("[FuryMPWindBullet] 找不到 FuryMP 子弹模板");
            }

            [HarmonyPatch("Initialize")]
            [HarmonyPostfix]
            static void Initialize_Postfix(SpecialProjectile_FuryMP __instance)
            {
                if (__instance.elementalType == ModElements.Wind && WindBulletTemplate != null)
                    __instance.bulletPrefab_Physical = WindBulletTemplate;
            }

            [HarmonyPatch("SetUsedMP")]
            [HarmonyPrefix]
            static void SetUsedMP_Prefix(SpecialProjectile_FuryMP __instance, ref int usedMP)
            {
                if (__instance == null || __instance.owner == null) return;
                if (ModConfig.Instance.EnableWeaponModifier)
                {
                    UnitAvatar Player = __instance.owner;
                    float Mult = Player.GetStatMultiplier(TextFile.MPRegenMultiple);
                    float MinMP = Player.MaxMp * 0.3f * Mult;
                    MinMP = Math.Max(MinMP, 56f * Mult) + 1;
                    usedMP = Math.Max(usedMP, (int)MinMP);
                }
            }
        }

        [HarmonyPatch(typeof(SpecialProjectile_ThrowCloudBottle))]
        public static class SpecialProjectile_ThrowCloudBottle_Patch
        {
            public static FieldInfo? bulletCountField = AccessTools.Field(typeof(SpecialProjectile_ThrowCloudBottle), "bulletCount");

            [HarmonyPatch("Initialize")]
            [HarmonyPostfix]
            static void Initialize_Postfix(SpecialProjectile_ThrowCloudBottle __instance)
            {
                if (!ModConfig.Instance.EnableWeaponModifier) return;

                __instance.damage *= 2f;
                if (bulletCountField == null)
                {
                    LogError("[SpecialProjectile_ThrowCloudBottle][Initialize]获取反射失败");
                    return;
                }

                int MinStack = 2;
                if (__instance.owner && __instance.owner.Inventory)
                {
                    foreach (KeyValuePair<ItemPosition, Charm_Basic> keyValuePair in __instance.owner.Inventory.charms)
                    {
                        Charm_Basic value = keyValuePair.Value;
                        if (value != null && value.IsEffectEnabled && value.Item != null)
                        {
                            if (value is Charm_LightningPouch)
                                MinStack += 1;
                        }
                    }
                }
                bulletCountField.SetValue(__instance, MinStack);
            }
        }

        /// <summary>工具库太阳剑事件：SolisIubar 记录层数。</summary>
        public static void OnFlameSwordAddSword(UnitAvatar Player, int Amount)
        {
            if (Player == null || !Player.IsModWeaponUseNet(SolisIubar)) return;

            if (!SolisIubarEffect.ContainsKey(Player))
                SolisIubarEffect.Add(Player, Amount);
            else
                SolisIubarEffect[Player] += Amount;
        }

        /// <summary>工具库电 / 等离子减益事件：推进闪电之怒与闪电球的层数。</summary>
        public static void OnElectricDebuffAttack(CharacterDebuff DeBuff, UnitAvatar Target, int Stack, float DamageRatio, bool IsPlasma)
        {
            if (DeBuff == null || DeBuff.NetworkAttacker == null) return;

            UnitAvatar Player = DeBuff.NetworkAttacker;
            if (Player.IsModWeaponUseNet(LightningsWrath))
            {
                if (!LightningsWrathEffect2.ContainsKey(Player))
                {
                    if (!LightningsWrathEffect.ContainsKey(Player))
                        LightningsWrathEffect[Player] = 1;
                    else if (LightningsWrathEffect[Player] < 40)
                    {
                        LightningsWrathEffect[Player] += 1;
                    }
                }
            }
            if (Player.IsModWeaponUseNet(LightningFlash) && Stack > 1)
            {
                int Add = Stack - 1;
                if (LightningFlashBuff.ContainsKey(Player))
                    LightningFlashBuff[Player] += Add;
                else
                    LightningFlashBuff[Player] = Add;
            }
        }

        [HarmonyPatch(typeof(ActiveSkill_Arrow))]
        public static class ActiveSkill_Arrow_Patch
        {
            public static FieldInfo? calculatedDamage_ArrowField = AccessTools.Field(typeof(ActiveSkill_Arrow), "calculatedDamage");

            [HarmonyPatch("OnStartMagic")]
            [HarmonyPostfix]
            static void OnStartMagic_Postfix(ActiveSkill_Arrow __instance)
            {
                if (!ModConfig.Instance.ModifyCharm) return;

                if (calculatedDamage_ArrowField == null)
                {
                    LogError("[ActiveSkill_Arrow][OnStartMagic]获取反射失败");
                    return;
                }

                float Damage = __instance.defaultDamageByLevel.SafeRandomAccess(__instance.Level);
                Damage += __instance.NetworkCaster.GetCustomStat(__instance.relatedDamage) * __instance.damagePercentByLevel.SafeRandomAccess(__instance.Level) * 0.01f;
                Damage *= __instance.NetworkCaster.GetStatMultiplier(ECustomStat.MagicDamageBonus);
                Damage *= 1f + __instance.MpSkillDamage * 0.01f;
                Damage *= __instance.power;
                calculatedDamage_ArrowField.SetValue(__instance, Damage);
            }
        }

        [HarmonyPatch(typeof(ActiveSkill_Bolt))]
        public static class ActiveSkill_Bolt_Patch
        {
            public static FieldInfo? calculatedDamage_BoltField = AccessTools.Field(typeof(ActiveSkill_Bolt), "calculatedDamage");

            [HarmonyPatch("OnStartMagic")]
            [HarmonyPostfix]
            static void OnStartMagic_Postfix(ActiveSkill_Bolt __instance)
            {
                if (!__instance.NetworkCaster.IsModWeapon(IlonicasSpiritStaff)) return;

                if (calculatedDamage_BoltField == null)
                {
                    LogError("[ActiveSkill_Bolt][OnStartMagic]获取反射失败");
                    return;
                }

                float LevelMult = __instance.damagePercentByLevel.SafeRandomAccess(__instance.Level) * 0.01f;
                float BaseDamage = __instance.defaultDamageByLevel.SafeRandomAccess(__instance.Level);
                BaseDamage += __instance.NetworkCaster.GetCustomStatUnsafe(TextFile.PhysicalDamage) * 0.36f;
                float Damage = BaseDamage + __instance.NetworkCaster.GetCustomStat(__instance.relatedDamage) * LevelMult;
                Damage *= __instance.NetworkCaster.GetStatMultiplier(ECustomStat.MagicDamageBonus);
                Damage *= 1f + __instance.MpSkillDamage * 0.01f;
                if (__instance.Cost > 0)
                {
                    float Value = __instance.Cost / 10f;
                    Damage *= 1f + Value * __instance.NetworkCaster.GetStatPercent("MAGICMP");
                }
                Damage *= __instance.NetworkCaster.GetStatMultiplier(ECustomStat.BasicAttackDamageBonus);
                Damage *= __instance.NetworkCaster.GetStatMultiplier(TextFile.FinalWeaponDamage);
                Damage *= __instance.power;
                calculatedDamage_BoltField.SetValue(__instance, Damage);
            }
        }

        [HarmonyPatch(typeof(KatanaGhost))]
        public static class KatanaGhost_Patches
        {
            [HarmonyPatch("Update")]
            [HarmonyPrefix]
            static void Update_Prefix(KatanaGhost __instance)
            {
                if (__instance == null || __instance.weapon == null || __instance.weapon.Networkowner == null || __instance.weapon.Networkowner.unitAvatar == null) return;
                if (!__instance.isServer) return;

                UnitAvatar Player = __instance.weapon.Networkowner.unitAvatar;
                if (Player != null)
                {
                    if (Player.IsModWeapon(LibrarySpectralSealingSociety, LibrarySpectralSealingSociety2))
                    {
                        __instance.dashAttackCount = 2;
                        if (__instance.dashAttackIntervalTimer.Ratio < 0.99f)
                        {
                            __instance.dashAttackIntervalTimer.Ratio = 0.99f;
                        }
                    }
                    if (Player.IsModWeapon(LibrarySpectralSealingSociety2))
                    {
                        __instance.dashAttackCount += Player.GetCustomStatUnsafe(TextFile.AttackSpeed) / 50;
                    }
                }
            }
        }

        [HarmonyPatch(typeof(GreenBat))]
        public static class GreenBat_Patches
        {
            private static readonly List<int> PlantList = [];
            private static readonly Dictionary<UnitAvatar, List<int>> AttackPlant = [];
            private static GameObject? ShootBullet = null;
            private static GameObject? BigShootBullet = null;
            public static FieldInfo? charmField = AccessTools.Field(typeof(GreenBat), "charm");
            public static AccessTools.FieldRef<GreenBat, Charm_SummonGreenBat>? charmRef = charmField == null ? null : AccessTools.FieldRefAccess<GreenBat, Charm_SummonGreenBat>(charmField);

            [HarmonyPatch("Update")]
            [HarmonyPostfix]
            static void Update_Postfix(GreenBat __instance)
            {
                if (!__instance.isServer) return;
                var CharmRef = charmRef;
                if (CharmRef == null)
                {
                    LogError("[GreenBat][Update_Postfix]反射获取失败");
                    return;
                }
                Charm_SummonGreenBat charm = CharmRef(__instance);
                if (charm == null) return;
                UnitAvatar Player = charm.NetworkAvatar;
                if (Player != null)
                {
                    if (ModConfig.Instance.EnableWeaponModifier)
                    {
                        if (Player.IsModWeapon(StarTwinkle))
                        {
                            if (__instance.fireIntervalTimer.Ratio < 0.2f)
                                __instance.fireIntervalTimer.Ratio = 0.2f;
                        }

                        int Id = charm.Item.EntityID;
                        if (!PlantList.Contains(Id)) PlantList.Add(Id);

                        if (UsePlanetShoot.TryGetValue(Player, out bool falg) && falg)
                        {
                            AttackPlant[Player] = PlantList.ToList();
                            UsePlanetShoot[Player] = false;
                        }
                        if (AttackPlant.TryGetValue(Player, out List<int> Value))
                        {
                            if (Value.Contains(Id))
                            {
                                __instance.Fire(1);
                                Value.Remove(Id);
                            }
                        }
                    }
                }
            }

            private static float OrigSequenceFiringTimer = -1f;

            [HarmonyPatch("Fire")]
            [HarmonyPrefix]
            static void Fire_Postfix(GreenBat __instance, ref int amplify)
            {
                if (!__instance.isServer) return;
                var CharmRef = charmRef;
                if (CharmRef == null)
                {
                    LogError("[GreenBat][Update_Postfix]反射获取失败");
                    return;
                }
                Charm_SummonGreenBat charm = CharmRef(__instance);
                if (charm == null) return;
                if (charm.Item.EntityID != 1015) return;
                UnitAvatar Player = charm.NetworkAvatar;
                if (Player != null)
                {
                    __instance.fireCount = 3;
                    if (Player.GetCustomStatUnsafe(ModText.EcologicalSphereEffect) > 0 && Player.mp > 1)
                    {
                        __instance.fireCount += Mathf.FloorToInt(Player.MaxMp / 50f);
                    }
                    if (OrigSequenceFiringTimer == -1f) OrigSequenceFiringTimer = __instance.sequenceFiringTimer.time;
                    else
                    {
                        __instance.sequenceFiringTimer.time = OrigSequenceFiringTimer / ((3f + __instance.fireCount) / 3f);
                    }
                }
            }

            [HarmonyPatch("CreateBullet")]
            [HarmonyPostfix]
            static void CreateBullet_Postfix(GreenBat __instance, Vector3 position, Vector3 targetPosition)
            {
                if (!__instance.isServer) return;
                var CharmRef = charmRef;
                if (CharmRef == null)
                {
                    LogError("[GreenBat][Update_Postfix]反射获取失败");
                    return;
                }

                Charm_SummonGreenBat charm = CharmRef(__instance);
                if (charm == null) return;

                UnitAvatar Player = charm.NetworkAvatar;
                if (!Player || Player == null) return;
                OnPlanetaryAttack?.Invoke(Player);
                if (!Player.IsModWeapon(PristineForm)) return;

                float Damage;
                if (charm)
                {
                    Damage = Tools.BaseStatToMax(Player) * 1.5f;
                    Damage *= charm.GetBatDamage() * 0.01f;
                    switch (charm.Item.Entity.rarity)
                    {
                        case EItemRarity.Common:
                            Damage *= 0.6f;
                            break;
                        case EItemRarity.Uncommon:
                            Damage *= 0.9f;
                            break;
                        case EItemRarity.Rare:
                            Damage *= 1.2f;
                            break;
                        case EItemRarity.Legend:
                            Damage *= 1.5f;
                            break;
                    }
                    Damage *= Player.GetStatMultiplier(TextFile.PlanetDamage);
                    Damage *= Player.GetBasicAttackMultiplier(IncludeWeaponDamage: true);
                }
                else Damage = 0f;
                GameObject? UsePro = null;
                if (ShootBullet == null)
                {
                    Tools.GetPro("GreatswordLaserThin", out GameObject? Pro);
                    ShootBullet = Pro;
                }
                else UsePro = ShootBullet;
                if (BigShootBullet == null)
                {
                    Tools.GetPro("GreatswordLaser", out GameObject? Pro);
                    BigShootBullet = Pro;
                }
                else if (__instance.isEnhanced)
                {
                    Damage *= 1.5f;
                    UsePro = BigShootBullet;
                }
                if (__instance.enableRandomDir)
                {
                    targetPosition = Player.CurrentLookingPosition;
                }
                if (UsePro != null)
                {
                    Vector3 Vec = Vector3.Normalize(targetPosition - position);
                    position += new Vector3(0f, 0.3f, 0f) + Vec * 0.2f;
                    Bullet a = Bullet.Pool.Spawn(UsePro, position, true, EDamageFromType.None, __instance.damageId, Damage, 0, 0f, Player, Player.GetHostileFactionLayers(EDamageFromType.None), 0.3f, position, targetPosition, null, null, 0f, EDamageElementalType.Chaos, true);
                    a.useCustomColorType = Bullet.ECustomColorType.Chaos;
                    a.customColor = ChaosColor;
                }
            }
        }

        [HarmonyPatch(typeof(WeaponAddonKatana_DefaultSheath))]
        public static class WeaponAddonKatana_DefaultSheath_Patches
        {
            [HarmonyPatch("OnEnableAddon")]
            [HarmonyPostfix]
            static void OnEnableAddon_Postfix(WeaponAddonKatana_DefaultSheath __instance)
            {
                if (ModConfig.Instance.EnableWeaponModifier)
                {
                    if (__instance.parent is WeaponSimple_Katana weaponSimple_Katana)
                    {
                        weaponSimple_Katana.attackMoveSet = 0;
                        weaponSimple_Katana.NetworkisBladeSheathed = false;
                    }
                }
            }
        }

        [HarmonyPatch(typeof(WeaponAddonGreatsword_TripleCombo))]
        public static class WeaponAddonGreatsword_TripleCombo_Patches
        {
            [HarmonyPatch("OnEnableAddon")]
            [HarmonyPostfix]
            static void OnEnableAddon_Postfix(WeaponAddonGreatsword_TripleCombo __instance)
            {
                if (ModConfig.Instance.EnableWeaponModifier)
                {
                    if (__instance.parent is WeaponSimple_GreatSword weaponSimple_GreatSword)
                    {
                        weaponSimple_GreatSword.tripleCombo = false;
                    }
                }
            }
        }

        [HarmonyPatch(typeof(WeaponAddonGreatsword_DualSlash))]
        public static class WeaponAddonGreatsword_DualSlash_Patches
        {
            public static readonly FieldInfo PowerActiveField = AccessTools.Field(typeof(WeaponAddonGreatsword_DualSlash), "isPowerAttackActive");
            public static readonly FieldInfo SubConsumedField = AccessTools.Field(typeof(WeaponAddonGreatsword_DualSlash), "subButtonDownConsumed");

            [HarmonyPatch("OnAttackButtonDown")]
            [HarmonyPrefix]
            static bool OnAttackButtonDown_Prefix(WeaponAddonGreatsword_DualSlash __instance, int dashAttack, ref bool __result)
            {
                if (dashAttack > 0) return true;
                if ((bool)PowerActiveField.GetValue(__instance)) return true;
                if (__instance.Networkstacks >= __instance.finishRequiredStacks) return true;

                if (!__instance.OnSubAttackButtonDown()) return true;
                SubConsumedField.SetValue(__instance, false);
                __result = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(WeaponAddonKatana_Nastrond))]
        public static class WeaponAddonKatana_Nastrond_Patches
        {
            [HarmonyPatch("OnBeginAttackAnimation")]
            [HarmonyPostfix]
            static void OnBeginAttackAnimation_Postfix(WeaponAddonKatana_Nastrond __instance)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.parent.Networkowner.unitAvatar;
                if (Player == null) return;

                if (Player.IsModWeapon(FragmentofNastrond))
                {
                    __instance.chargingCharm.ActivateChargingCharm(1f);
                    __instance.defaultDamage = 0;
                    __instance.damagePercent = 400f + Player.GetCustomStatUnsafe(ModText.FrostRelicAddMult);
                    __instance.chargingCharm.AddTimer(0.334f);
                    if (DraftbladeAttack.ContainsKey(Player))
                    {
                        __instance.damagePercent *= 1.5f;
                        __instance.chargingCharm.AddTimer(0.334f);
                    }
                }
            }//纳斯特朗的碎片效果
        }

        [HarmonyPatch(typeof(WeaponAddonCommon_AdditionalElementalDamage))]
        public static class WeaponAddonCommon_AdditionalElementalDamage_Patches
        {
            public static void ModifiersAddElementalDamagValue(WeaponAddonCommon_AdditionalElementalDamage Common)
            {
                if (Common == null || Common.parent == null || Common.parent.Networkowner == null || Common.parent.Networkowner.unitAvatar == null) return;
                if (!ModConfig.Instance.EnableWeaponModifier) return;

                WeaponSimple Weapon = Common.parent;
                UnitAvatar Player = Common.parent.Networkowner.unitAvatar;
                if (Player != null)
                {
                    if (Weapon.entityId == SolisEkli)
                    {
                        if (Player.GetCustomStatUnsafe(TextFile.FlameSwordFrost) > 0)
                        {
                            Common.statId = ECustomStat.IceDamage;
                            Common.elementalType = EDamageElementalType.Ice;
                        }
                        else
                        {
                            Common.statId = ECustomStat.FireDamage;
                            Common.elementalType = EDamageElementalType.Fire;
                        }
                    }
                }
            }

            [HarmonyPatch("OnBasicAttackUnit")]
            [HarmonyPrefix]
            private static void OnBasicAttackUnit_Prefix(WeaponAddonCommon_AdditionalElementalDamage __instance, CombatBehaviour avatar, DamageInstance instance, ProjectileBase projectile)
            {
                ModifiersAddElementalDamagValue(__instance);
            }

            [HarmonyPatch("OnSpecialAttackUnit")]
            [HarmonyPrefix]
            private static void OnSpecialAttackUnit_Prefix(WeaponAddonCommon_AdditionalElementalDamage __instance, CombatBehaviour avatar, DamageInstance instance, ProjectileBase projectile)
            {
                ModifiersAddElementalDamagValue(__instance);
            }

            [HarmonyPatch("OnDashAttackUnit")]
            [HarmonyPrefix]
            private static void OnDashAttackUnit_Prefix(WeaponAddonCommon_AdditionalElementalDamage __instance, CombatBehaviour avatar, DamageInstance instance, ProjectileBase projectile)
            {
                ModifiersAddElementalDamagValue(__instance);
            }
        }

        [HarmonyPatch(typeof(WeaponAddomCommon_BasicAttackWithFollowerDamage))]
        public static class WeaponAddomCommon_BasicAttackWithFollowerDamage_Patches
        {
            [HarmonyPatch("OnCreatedBasicAttackProjectile")]
            [HarmonyPrefix]
            static bool OnCreatedBasicAttackProjectile_Prefix(WeaponAddomCommon_BasicAttackWithFollowerDamage __instance, ProjectileBase projectile)
            {
                if(ModConfig.Instance.EnableWeaponModifier)
                {
                    if (__instance.parent?.Networkowner?.unitAvatar)
                    {
                        UnitAvatar Player = __instance.parent.Networkowner.unitAvatar;
                        if (projectile is Bullet Pro)
                        {
                            float Damage = Pro.Damage;
                            foreach (UnitAvatar FOLLOWER in Player.Followers)
                            {
                                Damage += FOLLOWER.attack * 0.4f;
                            }
                            Damage *= Player.GetStatMultiplier(TextFile.FollowerDamage);
                            Pro.SetDamage(Damage);
                        }
                    }
                    return false;
                }
                return true;
            }//神圣之壶效果
        }

        [HarmonyPatch(typeof(WeaponAddonGreatsword_FireNeedleBullet))]
        public static class WeaponAddonGreatsword_FireNeedleBullet_Patches
        {
            [HarmonyPatch("OnEnableAddon")]
            [HarmonyPostfix]
            static void OnEnableAddon_Postfix(WeaponAddonGreatsword_FireNeedleBullet __instance)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.parent.Networkowner.unitAvatar;
                if (Player == null) return;

                if (ModConfig.Instance.EnableWeaponModifier)
                {
                    __instance.needleBulletDamageRatio = 0.26f * 1.2f;
                }
            }//荆棘棒效果
        }

        [HarmonyPatch(typeof(WeaponAddonCommon_GuardBuff))]
        public static class WeaponAddonCommon_GuardBuff_Patches
        {
            [HarmonyPatch("InflictDebuff")]
            [HarmonyPrefix]
            static bool InflictDebuff_Prefix(WeaponAddonCommon_GuardBuff __instance, DamageInstance instance, bool isPerfectGuard)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return true;
                try
                {
                    UnitAvatar? Player = __instance.parent.Networkowner.unitAvatar;
                    if (Player == null) return true;
                    if (Player.IsModWeapon(WeightOfTheSea))
                    {
                        CharacterBuff Buff = Player.ApplyBuff<CharacterBuff>(__instance.buffPrefab, 1f, null, __instance.hudFlashWhenBuffed);
                        int BaseCount = 2;
                        int Value = Player.GetCustomStatUnsafe(TextFile.AttackSpeed);
                        while(Value >= 40)
                        {
                            BaseCount += 1;
                            Value -= 40;
                        }
                        WeightOfTheSeaBuff[Player] = BaseCount;
                        GuardBuff = Buff;
                        return true;
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    LogError($"[WeaponAddonCommon_GuardBuff][InflictDebuff_Prefix]出错{ex}");
                    return true;
                }
            }//海之锚效果
        }

        [HarmonyPatch(typeof(WeaponAddon_PerfectGuardBuff))]
        public static class WeaponAddon_PerfectGuardBuff_Patches
        {
            [HarmonyPatch("HandleGuard")]
            [HarmonyPrefix]
            static bool HandleGuard_Prefix(WeaponAddon_PerfectGuardBuff __instance, DamageInstance arg1, ref bool isPerfectGuard)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return true;
                try
                {
                    UnitAvatar? Player = __instance.parent.Networkowner.unitAvatar;
                    if (Player == null) return true;
                    if (Player.IsModWeapon(ColdAnger))
                    {
                        return false;
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    LogError($"[WeaponAddon_PerfectGuardBuff][HandleGuard_Prefix]出错{ex}");
                    return true;
                }
            }//冰冷愤怒效果
        }

        [HarmonyPatch(typeof(WeaponAddon_OppositeAttackGuard))]
        public static class WeaponAddon_OppositeAttackGuard_Patches
        {
            public static FieldInfo? guardStartField = AccessTools.Field(typeof(WeaponAddon_OppositeAttackGuard), "guardStart");

            [HarmonyPatch("StartOppositeGuard")]
            [HarmonyPrefix]
            static bool StartOppositeGuard_Prefix(WeaponAddon_OppositeAttackGuard __instance)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return true;
                UnitAvatar unitAvatar = __instance.parent.Networkowner.unitAvatar;
                if (unitAvatar.IsModWeapon(TheIndomitable))
                {
                    if (guardStartField == null)
                    {
                        LogError("[WeaponAddon_OppositeAttackGuard][StartOppositeGuard]获取反射失败");
                        return true;
                    }
                    bool guardStart = (bool)guardStartField.GetValue(__instance);
                    if (guardStart)
                    {
                        return false;
                    }
                    guardStartField.SetValue(__instance, true);
                    __instance.parent.Networkowner.unitAvatar.ActivateGuard(270f, true, 0f);
                    return false;
                }
                return true;
            }//无垠原野效果
        }

        [HarmonyPatch(typeof(WeaponAddonCommon_AddDarkCloudOnAttack))]
        public static class WeaponAddonCommon_AddDarkCloudOnAttack_Patches
        {
            [HarmonyPatch("OnAttackUnit")]
            [HarmonyPrefix]
            static bool OnAttackUnit_Prefix(WeaponAddonCommon_AddDarkCloudOnAttack __instance)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return true;
                UnitAvatar Player = __instance.parent.Networkowner.unitAvatar;
                if (Player.IsModWeapon(LightningGreatSwordE3G))
                {
                    if (Player.Inventory)
                    {
                        if (Player.GetComboEffect<ComboEffect_DarkCloud>(TextFile.Combo_DarkCloud) is ComboEffect_DarkCloud comboEffect_DarkCloud)
                        {
                            comboEffect_DarkCloud.AddCloud(2);
                        }
                    }
                    return false;
                }
                return true;
            }

            [HarmonyPatch("OnSpecialAttackSwing")]
            [HarmonyPrefix]
            static bool OnSpecialAttackSwing_Prefix(WeaponAddonCommon_AddDarkCloudOnAttack __instance)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return true;
                UnitAvatar Player = __instance.parent.Networkowner.unitAvatar;
                if (Player.IsModWeapon(LightningGreatSwordE3G))
                {
                    return false;
                }
                return true;
            }//电击大剑E3G效果
        }

        [HarmonyPatch(typeof(WeaponAddonCommon_ConditionalStat))]
        public static class WeaponAddonCommon_ConditionalStat_Patches
        {
            [HarmonyPatch("CheckDamage")]
            [HarmonyPrefix]
            static bool CheckDamage_Prefix(WeaponAddonCommon_ConditionalStat __instance, DamageInstance instance)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return true;
                if (!__instance.parent.Networkowner || !__instance.parent.Networkowner.unitAvatar || __instance.parent.Networkowner.unitAvatar.IsDead) return true;

                UnitAvatar Player = __instance.parent.Networkowner.unitAvatar;
                if (!Player.IsModWeapon(RinglessStaff)) return true;

                instance.damage *= 1.3f;
                int Critical = Player.GetCustomStatUnsafe(TextFile.Critical);
                if (Critical < 0) instance.ignoreDefense += -Critical / 500;
                if (instance.fromType == EDamageFromType.DirectAttack)
                {
                    int CriticalDamageBonus = Player.GetCustomStatUnsafe(TextFile.CriticalDamageBonus);
                    if (CriticalDamageBonus > 0) instance.damage *= 1f + CriticalDamageBonus * 0.002f;
                }
                instance.ManualCritChance(60f, Player.GetCustomStatUnsafe(TextFile.Execution) > 0);
                return false;
            }//禅杖效果
        }

        [HarmonyPatch(typeof(WeaponAddonCommon_AttackBuff))]
        public static class WeaponAddonCommon_AttackBuff_Patches
        {
            [HarmonyPatch("InflictDebuff")]
            [HarmonyPrefix]
            static bool InflictDebuff_Prefix(WeaponAddonCommon_AttackBuff __instance, UnitAvatar avatar, DamageInstance instance)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return true;
                UnitAvatar Player = __instance.parent.Networkowner.unitAvatar;
                if (Player.IsModWeapon(DarkVeil))
                {
                    if (Player.IsInBattle && instance.fromType == EDamageFromType.DirectAttack)
                    {
                        DarkVeilBuff[Player] = Player.ApplyBuff<CharacterBuff>(__instance.buffPrefab, 1f, null, __instance.hudFlashWhenBuffed);
                        if (Player.followers.Count > 1)
                        {
                            for(int i = 1; i < Player.followers.Count; i++)
                                Player.ApplyBuff<CharacterBuff>(__instance.buffPrefab, 1f, null, __instance.hudFlashWhenBuffed);
                        }
                        if (DarkVeilBuff[Player] is CharacterBuff_StatusInstance Stat)
                        {
                            Stat.maxStackCount = 12;
                        }
                    }
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(WeaponAddonCommon_DebuffAttack))]
        public static class WeaponAddonCommon_DebuffAttack_Patches
        {
            [HarmonyPatch("InflictDebuff")]
            [HarmonyPrefix]
            static bool InflictDebuff_Prefix(WeaponAddonCommon_DebuffAttack __instance, UnitAvatar avatar, DamageInstance instance)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return true;
                UnitAvatar Player = __instance.parent.Networkowner.unitAvatar;
                if (Player.IsModWeapon(Successor))
                {
                    return false;
                }//继承者
                return true;
            }

            [HarmonyPatch("InflictDebuff")]
            [HarmonyPostfix]
            static void InflictDebuff_Postfix(WeaponAddonCommon_DebuffAttack __instance, UnitAvatar avatar, DamageInstance instance)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return;
                UnitAvatar Player = __instance.parent.Networkowner.unitAvatar;
                if (Player.IsModWeapon(CrimsonVortex))
                {
                    if (avatar && instance.fromType == EDamageFromType.DirectAttack && !instance.ignoreDebuff)
                    {
                        CharacterDebuff_Wound? Buff = null;
                        foreach (CharacterDebuff_Wound Debuff in avatar.Debuffs.OfType<CharacterDebuff_Wound>())
                        {
                            if (Debuff.NetworkAttacker == Player && Debuff.ID == __instance.debuffPrefab.ID)
                            {
                                Buff = Debuff;
                            }
                        }
                        if (Buff != null)
                        {
                            float Dam = 10 * Buff.CurrentStack;
                            Dam *= Player.GetStatPercent(TextFile.PhysicalDamage);
                            Dam *= Player.GetStatMultiplier(TextFile.WoundDamage);
                            Dam *= Player.GetStatMultiplier(TextFile.FinalWeaponDamage);
                            DamageInstance damageInstance = DamageInstance.GetDamage(Player, "[Star's Sephiria Mod]Rend", avatar.transform.position, 4294967295L, Dam, EDamageType.ElementalEffectDamage, EDamageFromType.None, Vector2.zero, 0, 0f);
                            damageInstance.SetCustomColor(changeElementalToChaos: true, Buff.color);
                            avatar.ApplyDamage(damageInstance);
                        }
                    }
                }//深红漩涡
            }
        }

        [HarmonyPatch(typeof(WeaponAddonCommon_BurnRing))]
        public static class WeaponAddonCommon_BurnRing_Patches
        {
            public static FieldInfo? remainingDurationField = AccessTools.Field(typeof(WeaponAddonCommon_BurnRing), "remainingDuration");

            [HarmonyPatch("OnAddedDebuffOnTarget")]
            [HarmonyPostfix]
            static void OnAddedDebuffOnTarget_Postfix(WeaponAddonCommon_BurnRing __instance, CharacterDebuff debuff, string id)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return;
                if (remainingDurationField == null) return;
                UnitAvatar Player = __instance.parent.Networkowner.unitAvatar;
                if (Player.IsModWeapon(FiaolasJudgmentStaff))
                {
                    if (Player.GetCustomStatUnsafe(ModText.ElectricIce) > 0)
                    {
                        if(debuff is CharacterDebuff_Frostbite)
                        {
                            remainingDurationField.SetValue(__instance, __instance.burnRingDuration);
                            if (!__instance.isRingEnabled) __instance.NetworkisRingEnabled = true;
                        }
                    }
                }
            }

            [HarmonyPatch("Update")]
            [HarmonyPostfix]
            static void Update_Postfix(WeaponAddonCommon_BurnRing __instance)
            {
                if (__instance == null || __instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return;
                if (!__instance.isServer || !__instance.isRingEnabled)
                {
                    return;
                }
                UnitAvatar Player = __instance.parent.Networkowner.unitAvatar;
                if (Player.IsModWeapon(FiaolasJudgmentStaff))
                {
                    float Mult = (Player.GetCustomStatUnsafe(TextFile.BurnEvo) > 0 ? 28f : 18f) * Player.GetDebuffMultiplier();
                    __instance.damagePercent = (int)Mult;
                }
            }
        }

        [HarmonyPatch(typeof(WeaponAddonCrossbow_LightArrow))]
        public static class WeaponAddonCrossbow_LightArrow_Patches
        {
            private static readonly HashSet<WeaponAddonCrossbow_LightArrow> Active = [];
            private static bool EventHooked = false;
            private static WeaponAddonCrossbow_LightArrow? CurrentAddon = null;

            [HarmonyPatch("Update")]
            [HarmonyPostfix]
            static void Update_Postfix(WeaponAddonCrossbow_LightArrow __instance)
            {
                if (!Active.Add(__instance) || EventHooked) return;
                WeaponPatch.OnPlanetaryAttack += OnPlanetaryAttack;
                EventHooked = true;
            }

            [HarmonyPatch("OnDisableAddon")]
            [HarmonyPostfix]
            static void OnDisableAddon_Postfix(WeaponAddonCrossbow_LightArrow __instance)
            {
                Active.Remove(__instance);
            }

            private static void OnPlanetaryAttack(UnitAvatar Owner)
            {
                if (!ModConfig.Instance.EnableWeaponModifier) return;
                if (!NetworkServer.active) return;
                if (Owner == null) return;
                foreach (WeaponAddonCrossbow_LightArrow Addon in Active)
                {
                    if (Addon == null || !Addon.IsEnabled) continue;
                    if (Addon.NetworkvolleyTotal > 0) continue;
                    if (Addon.parent == null || Addon.parent.Networkowner == null) continue;
                    if (Addon.parent.Networkowner.unitAvatar != Owner) continue;
                    int Count = Addon.ArrowCount;
                    if (Count >= WeaponAddonCrossbow_LightArrow.SlotCount) continue;
                    Addon.NetworkarrowCount = Count + 1;
                }
            }

            [HarmonyPatch("get_Capacity")]
            [HarmonyPostfix]
            static void Capacity_Postfix(WeaponAddonCrossbow_LightArrow __instance, ref int __result)
            {
                if (!ModConfig.Instance.EnableWeaponModifier) return;
                if (__instance.parent == null || __instance.parent.Networkowner == null || __instance.parent.Networkowner.unitAvatar == null) return;
                __result = WeaponAddonCrossbow_LightArrow.SlotCount;
            }

            [HarmonyPatch("OnCreatedBasicAttackProjectile")]
            [HarmonyPrefix]
            static void OnCreatedBasicAttackProjectile_Prefix(WeaponAddonCrossbow_LightArrow __instance)
            {
                if (!ModConfig.Instance.EnableWeaponModifier) return;
                __instance.baseChargePerShot = 1f;
                __instance.mpRegenPerCharge = int.MaxValue;
            }

            [HarmonyPatch("CalculateOverMpDamagePercent")]
            [HarmonyPrefix]
            static bool CalculateOverMpDamagePercent_Prefix(ref int __result)
            {
                if (!ModConfig.Instance.EnableWeaponModifier) return true;
                __result = 0;
                return false;
            }

            [HarmonyPatch("OnCreatedSpecialAttackProjectile")]
            [HarmonyPrefix]
            static void OnCreatedSpecialAttackProjectile_Prefix(WeaponAddonCrossbow_LightArrow __instance)
            {
                if (!ModConfig.Instance.EnableWeaponModifier) return;
                CurrentAddon = __instance;
                __instance.lightArrowFireData.useElementalTypeFromRelatedStatFormula = true;
                __instance.lightArrowFireData.damageElementalType = EDamageElementalType.Chaos;
                __instance.lightArrowFireData.chaosDamageColor = new(1f, 0.9098f, 0.6588f);
                __instance.lightArrowFireData.relatedStatFormula = "CHAOS_HIGHEST";
            }

            [HarmonyPatch("CalculateArrowDamageMultiplier")]
            [HarmonyPrefix]
            static bool CalculateArrowDamageMultiplier_Prefix(ref float __result)
            {
                if (!ModConfig.Instance.EnableWeaponModifier) return true;
                float AllDamage = 0;
                if (CurrentAddon?.parent?.owner?.unitAvatar is PlayerAvatar Player && Player.Inventory != null)
                {
                    float PlanetDam = Player.GetStatMultiplier(TextFile.PlanetDamage);
                    foreach (Charm_Basic Charm in Player.Inventory.charms.Values)
                    {
                        if (Charm is Charm_SummonGreenBat Target && Target.IsEffectEnabled)
                        {
                            float Mult = Target.IsEnhanced ? 1.5f : 1f;
                            AllDamage += Charm_Basic.CalculateDamage(Target) * Mult * PlanetDam;
                        }
                    }
                }
                __result = (60f + AllDamage / 4f) * 1.3f * 0.01f;
                return false;
            }
        }

        [HarmonyPatch(typeof(NewWeaponFireData))]
        public static class NewWeaponFireData_Patches
        {
            [HarmonyPatch("CreateAttack_Before")]
            [HarmonyPrefix]
            static bool CreateAttack_Before_Prefix(NewWeaponFireData __instance, EDamageFromType damageFromType, UnitAvatar owner, string damageId, Vector2 motionFrom, Vector2 motionTo, float height, ref float attackDashScale, bool isIgnoreAttackDash, float rangeBonus)
            {
                if (owner == null) return true;
                if (owner is not PlayerAvatar) return true;
                if (ModConfig.Instance.EnableWeaponModifier)
                {
                    if (ModTools.CostumeSkinUse(owner.Name, "Skeleton_3"))
                    {
                        if (GetUseWeaponType(owner.GetPlayerWeapon()) == WeaponCategory.Crossbow)
                        {
                            attackDashScale *= 0.2f;
                        }
                    }
                }
                return true;
            }
        }

        public sealed class NewWeaponFireData_Bullet_Patches : IBulletFireModifier
        {
            public bool InstantiateProjectile_Prefix(NewWeaponFireData_Bullet __instance, EDamageFromType damageFromType, ref float damage, string damageId, bool canBeTransparentOnMultiplayer, UnitAvatar owner, Vector2 motionFrom, Vector2 motionTo, float height, List<CombatBehaviour> sharedTarget, Action<CombatBehaviour, DamageInstance, ProjectileBase> onAttack, float rangeBonus, ref EDamageElementalType elementalType, ref Action<int, ProjectileBase> onCreateAttack, float swingMultiplier, float finalDamageMultiplier, WeaponAttackInfo AttackInfo)
            {
                if (owner == null) return true;

                string TName = __instance.name.Replace("(Clone)", "");
                if (ToolBoxConfig.Instance.DebugWeapon)
                    LogInfoWeapon($"[NewWeaponFireData_Bullet]被调用 ID:{TName} 攻击倍率:{__instance.damageMultiplier} 攻击伤害:{damage}");
                if (ModConfig.Instance.EnableWeaponModifier)
                {
                    if (owner.Leader != null && owner.Leader.IsModWeapon(KalimsForm))
                    {
                        if (TName.StartsWith("FireBullet_JellyFish"))
                        {
                            Action<int, ProjectileBase> originalCallback = onCreateAttack;
                            onCreateAttack = (index, projectile) =>
                            {
                                if (projectile is Bullet bullet)
                                {
                                    bullet.pierceCreatureCount = 0;
                                    bullet.TurnOnHoming(true, null, 0.05f);
                                    bullet.collosionType = Bullet.ECollisionTiming.Stay;
                                    bullet.homingPower = 0.8f;
                                    bullet.MoveModule.destroyTimer.time = 3.5f;
                                }
                                originalCallback?.Invoke(index, projectile);
                            };
                        }
                    }
                    int Type = AttackInfo.WeaponId;
                    (string AttackType, int Idx) Data = (AttackInfo.AttackType, AttackInfo.AttackIndex);
                    if (Type >= 0)
                    {
                        if (Type == SpiritDraw)
                        {
                            damage *= 1f + 0.1f * owner.GetCustomStatUnsafe(ModText.ScoreCount);
                        }//引灵
                        if (Type == PurpleJacket)
                        {
                            elementalType = EDamageElementalType.Chaos;
                            Action<int, ProjectileBase> originalCallback = onCreateAttack;
                            onCreateAttack = (index, projectile) =>
                            {
                                if (projectile is Bullet bullet)
                                {
                                    bullet.useCustomColorType = Bullet.ECustomColorType.Chaos;
                                    bullet.chaosDamageColor = new Color(0.72f, 0.44f, 0.82f, 1f);
                                    bullet.customColor = new Color(0.72f, 0.44f, 0.82f, 1f);
                                }
                                originalCallback?.Invoke(index, projectile);
                            };
                        }//紫甲毒蜂
                        if (Type == AccelerationCore)
                        {
                            int Stack = owner.GetCustomStatUnsafe(TextFile.CrossbowAdditionalMagazine);
                            float Mult = owner.GetCustomStatUnsafe(TextFile.CrossbowReloadSpeed) / 5f;
                            damage *= 1f + Stack * 0.2f;
                            damage *= 1f + Mult * 0.01f;
                        }//加速核心
                        if (Type == RapidFreezeCrystal)
                        {
                            if (owner.GetCustomStatUnsafe(TextFile.IceCrossbowBuff) > 0)
                            {
                                float AddValue = CharmPatch.FrostRelicAddMult(owner) / __instance.damageMultiplier;
                                AddValue *= owner.GetBasicAttackMultiplier(IncludeWeaponDamage: true);
                                damage += AddValue;
                                damage *= 0.8f;
                                IceBowAttack[owner] = true;
                                if (owner.GetCustomStatUnsafe(TextFile.FrostRelicFlame) > 0)
                                {
                                    if (Tools.GetPro("CrossbowArrow_Fire", out var Pro) && Pro != null)
                                    {
                                        float NewDamage = owner.GetCustomStatUnsafe(TextFile.FireDamage);
                                        float Mult = damage / owner.GetCustomStatUnsafe(TextFile.IceDamage);
                                        NewDamage *= Mult * finalDamageMultiplier * __instance.damageMultiplier;
                                        NewDamage *= owner.DirectWeaponDamageMultiplier();
                                        ModShootBullet(Pro, 1, 0f, damageFromType, NewDamage, damageId, owner, motionFrom, motionTo, height, sharedTarget, onAttack, EDamageElementalType.Fire, onCreateAttack, swingMultiplier, __instance.swingID);
                                        return false;
                                    }
                                }
                            }
                        }//速冻结晶
                        if (Type == EquippedwithGuidanceModule && Data.AttackType != "Basic" && Data.AttackType != "Dash")
                        {
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, 2.4f);
                        }//配装制导装置
                        if (Type == MiniCannon && Data.AttackType == "Basic")
                        {
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, 2f * 0.8f);
                            damage *= owner.GetBurnMultiplier(true);
                        }//迷你加农炮
                        if (Type == ExpansionDevice)
                        {
                            if (owner.GetCustomStatUnsafe(TextFile.IceBuffDecreaseAttackSpeed) > 0)
                            {
                                float Mult = owner.GetStatMultiplier(TextFile.FreezeDamage, true);
                                damage = damage.WeaponDamageMult(__instance.damageMultiplier, 1.1f);
                                damage *= Mult;
                                if (Tools.GetPro("CrossbowArrowIce", out var Pro))
                                {
                                    Vector3 OrigPos = (Vector3)motionFrom + new Vector3(0f, 0f, height);
                                    for (int i = -3; i <= 3; i += 2)
                                    {
                                        if (i == 0) continue;

                                        float Damage = owner.GetCustomStatUnsafe(TextFile.IceDamage) * 0.55f;
                                        Damage *= owner.GetBasicAttackMultiplier(IncludeWeaponDamage: true, IncludeDirectWeaponDamage: true);
                                        Damage *= Mult;
                                        Vector2 Vec = (motionTo - motionFrom).normalized;
                                        Vector2 Dir = RotateVector(Vec, 10f * i);
                                        Bullet a = Bullet.Pool.Spawn(Pro, OrigPos, true, EDamageFromType.DirectAttack, "[Star's Sephiria Mod]IceCrystal", Damage, 0, 0f, owner, owner.GetHostileFactionLayers(EDamageFromType.DirectAttack), 0.3f, OrigPos, OrigPos + (Vector3)Dir * 5f, null, null, 0f, EDamageElementalType.Ice);
                                        a.MoveModule.destroyTimer.time = 2f;
                                    }
                                }
                            }
                        }//扩展装置
                        if (Type == SolisIubar)
                        {
                            if (Data.AttackType == "Basic")
                            {
                                damage *= owner.GetFlameSwordDamageMultiplier(out float FlameCritChance, out int FlameCritDamage, out int FlameIgnoreDefense, IncludeAdditionalAttack: true);
                                Action<int, ProjectileBase> originalCallback = onCreateAttack;
                                onCreateAttack = (index, projectile) =>
                                {
                                    if (projectile is Bullet bullet)
                                    {
                                        bullet.additionalCriticalChancePercent += FlameCritChance;
                                        bullet.additionalCriticalDamageRate += FlameCritDamage;
                                        bullet.ignoreDefense += FlameIgnoreDefense;
                                    }
                                    originalCallback?.Invoke(index, projectile);
                                };
                            }
                        }//索利斯·尤贝尔
                        if (Type == BountyHunter)
                        {
                            if (Data.AttackType == "Basic")
                            {
                                float Add = owner.GetStatPercent(TextFile.DashAttackDamageBonus);
                                float Mult = owner.GetStatPercent(TextFile.CooldownRecoverySpeed);
                                damage *= 1f + Add * (0.75f - Mult * 0.5f);
                                
                                if(AmmoStack.TryGetValue(owner, out int Stack) && Stack > 0)
                                {
                                    if (Stack <= 2 + 2 * owner.GetCustomStatUnsafe(TextFile.CrossbowAdditionalMagazine))
                                    {
                                        float NewDamage = damage * __instance.damageMultiplier * finalDamageMultiplier;
                                        NewDamage *= owner.DirectWeaponDamageMultiplier();
                                        NewDamage *= 0.7f;
                                        ModShootBullet(__instance, 3, 12f, damageFromType, NewDamage, damageId, owner, motionFrom, motionTo, height, sharedTarget, onAttack, elementalType, onCreateAttack, swingMultiplier);
                                        return false;
                                    }
                                }
                            }
                        }//赏金猎人
                        if (Type == Minigun)
                        {
                            if (__instance.damageMultiplier == 1.6f)
                            {
                                damage *= 0.625f;
                                float Add = owner.GetCustomStatUnsafe(TextFile.PhysicalDamage) * 0.5f;
                                Add *= owner.GetSpecialAttackMultiplier(IncludeWeaponDamage: true);
                                Add *= owner.GetStatMultiplier(TextFile.MPSkillDamage);
                                damage += Add / __instance.damageMultiplier;
                                if (owner.GetCustomStatUnsafe(TextFile.LightningCrossbow) - 100 > UnityEngine.Random.Range(0, 100f))
                                {
                                    damage *= 2f;
                                    float NewDamage = damage;
                                    NewDamage *= owner.DirectWeaponDamageMultiplier();
                                    NewDamage *= finalDamageMultiplier * __instance.damageMultiplier;
                                    if (Tools.GetPro("LibraryGuardLaser", out GameObject? Pro) && Pro != null)
                                    {
                                        Vector2 AddVec = (motionTo - motionFrom).normalized * 0.2f;
                                        ModShootBullet(Pro, 1, 0f, damageFromType, NewDamage, damageId, owner, motionFrom + AddVec, motionTo, height, sharedTarget, onAttack, elementalType, onCreateAttack, swingMultiplier, __instance.swingID);
                                        return false;
                                    }
                                }
                            }
                        }//迷你机枪
                        if (Type == Successor)
                        {
                            if (SuccessorEffect.TryGetValue(owner, out var BoltData))
                            {
                                elementalType = BoltData.Elemental;
                                float NewDamage = BoltData.Base;
                                NewDamage += elementalType switch
                                {
                                    EDamageElementalType.Fire => owner.GetCustomStatUnsafe(TextFile.FireDamage) * BoltData.Mult * 0.01f,
                                    EDamageElementalType.Ice => owner.GetCustomStatUnsafe(TextFile.IceDamage) * BoltData.Mult * 0.01f,
                                    EDamageElementalType.Lightning => owner.GetCustomStatUnsafe(TextFile.LightningDamage) * BoltData.Mult * 0.01f,
                                    _ => owner.GetCustomStatUnsafe(TextFile.PhysicalDamage) * BoltData.Mult * 0.01f,
                                };
                                NewDamage *= __instance.damageMultiplier;
                                NewDamage *= BoltData.CharmDamageMult;
                                NewDamage *= finalDamageMultiplier;

                                int DartleStack = 1;
                                int ScatteringStack = BoltData.Count;
                                if (BoltData.isMultiShot)
                                {
                                    DartleStack = BoltData.MultiShotCount;
                                    NewDamage *= BoltData.MultiShotMult;
                                }
                                float Interval = 0.3f / ScatteringStack;
                                NewDamage *= owner.GetBasicAttackMultiplier(IncludeWeaponDamage: true, IncludeDirectWeaponDamage: true);
                                NewDamage *= owner.GetStatMultiplier(TextFile.WeaponDamageBonus);
                                NewDamage *= owner.GetStatMultiplier(TextFile.MagicDamageBonus);

                                Action<int, ProjectileBase> originalCallback = onCreateAttack;
                                onCreateAttack = (index, projectile) =>
                                {
                                    if (projectile is Bullet bullet)
                                    {
                                        bullet.additionalCriticalChancePercent += owner.GetStatPercent(TextFile.MagicCritical);
                                        bullet.additionalCriticalDamageRate += owner.GetCustomStatUnsafe(TextFile.MagicCriticalDamageBonus);
                                        if (owner.GetCustomStatUnsafe(TextFile.BoltMagicHoming) > 0)
                                            bullet.TurnOnHoming(true, null, 0f);
                                    }
                                    originalCallback?.Invoke(index, projectile);
                                };
                                owner.StartCoroutine(Dartle(__instance, DartleStack, ScatteringStack, Interval, 12f, damageFromType, NewDamage, damageId, owner, motionFrom, motionTo, height, sharedTarget, onAttack, elementalType, onCreateAttack, swingMultiplier));
                                return false;
                            }
                        }//继承者
                        if (Type == XRA9 && Data.AttackType != "Dash")
                        {
                            if (owner.TryGetComponent<SkillController>(out SkillController skillController))
                            {
                                List<Charm_Magic> MagicList = [];
                                foreach (Charm_Basic Charm in skillController.GridInventory.charms.Values)
                                {
                                    if (Charm is Charm_Magic Magic)
                                    {
                                        if (Magic == null) continue;
                                        if (Magic.ContainedMagic.magicPrefab.TryGetComponent<ActiveSkill>(out var Target) && Target != null && Magic.currentAmmo > 0)
                                        {
                                            MagicList.Add(Magic);
                                        }
                                    }
                                }
                                if (MagicList.Count > 0 && XRA9Effect.TryGetValue(owner, out int Stack) && Stack > 0)
                                {
                                    for (int i = 0; i < Stack; i++)
                                    {
                                        int idx = UnityEngine.Random.Range(0, MagicList.Count);
                                        MagicList.SafeRandomAccess(idx).FireCasting(motionFrom, motionTo, height, 0, true, false, skillController);
                                    }
                                    XRA9Effect[owner] = 0;
                                }
                            }
                        }//XRA-9
                    }
                }
                return true;
            }

            private static IEnumerator Dartle(NewWeaponFireData_Bullet BulletData, int DartleStack, int ScatteringStack, float Interval, float Angle, EDamageFromType EType, float damage, string damageId, UnitAvatar owner, Vector2 ShootPos, Vector2 ToPos, float height, List<CombatBehaviour> Target, Action<CombatBehaviour, DamageInstance, ProjectileBase> OnAttack, EDamageElementalType ElementalType, Action<int, ProjectileBase> onCreateAttack, float SwingMult, float Speed = 1f)
            {
                for (int i = 0; i < ScatteringStack; i++)
                {
                    ModShootBullet(BulletData, DartleStack, Angle, EType, damage, damageId, owner, ShootPos, ToPos, height, Target, OnAttack, ElementalType, onCreateAttack, SwingMult, Speed);
                    if (Interval > 0) yield return new WaitForSeconds(Interval);
                }
                yield break;
            }

            private static void ModShootBullet(NewWeaponFireData_Bullet BulletData, int DartleStack, float Angle, EDamageFromType EType, float damage, string damageId, UnitAvatar owner, Vector2 ShootPos, Vector2 ToPos, float height, List<CombatBehaviour> Target, Action<CombatBehaviour, DamageInstance, ProjectileBase> OnAttack, EDamageElementalType ElementalType, Action<int, ProjectileBase> onCreateAttack, float SwingMult, float Speed = 1f)
            {
                float BaseAngle = HorayUtility.GetAngle(ToPos, ShootPos) - Angle * (DartleStack - 1) / 2f;
                int Level = BulletData.staggeringLevel;
                float Power = BulletData.externalForcePower;
                long Layers = owner.GetHostileFactionLayers(EType);
                for (int j = 0; j < DartleStack; j++)
                {
                    Vector2 Vec = HorayUtility.GetVector2FromAngle(BaseAngle + j * Angle);
                    Vector2 Pos = (Vector3)ShootPos + new Vector3(0f, 0f, height);
                    Bullet bullet = Bullet.Pool.Spawn(BulletData.bulletPrefab, Pos, true, EType, damageId, damage, Level, Power, owner, Layers, height, ShootPos, ShootPos + Vec * 5f, Target, OnAttack, 1f, ElementalType);
                    bullet.swingMultiplier = SwingMult;
                    bullet.swingId = BulletData.swingID;
                    bullet.forceFinalCombo = BulletData.forceFinalCombo;
                    bullet.speedScale = Speed;
                    if (ElementalType == EDamageElementalType.Chaos)
                    {
                        bullet.useChaosDamageColor = true;
                        bullet.chaosDamageColor = ChaosColor;
                    }
                    onCreateAttack?.Invoke(0, bullet);
                }
            }

            private static void ModShootBullet(GameObject BulletPro, int DartleStack, float Angle, EDamageFromType EType, float damage, string damageId, UnitAvatar owner, Vector2 ShootPos, Vector2 ToPos, float height, List<CombatBehaviour> Target, Action<CombatBehaviour, DamageInstance, ProjectileBase> OnAttack, EDamageElementalType ElementalType, Action<int, ProjectileBase> onCreateAttack, float SwingMult, string SwingId, float Speed = 1f)
            {
                float BaseAngle = HorayUtility.GetAngle(ToPos, ShootPos) - Angle * (DartleStack - 1) / 2f;
                long Layers = owner.GetHostileFactionLayers(EType);
                for (int j = 0; j < DartleStack; j++)
                {
                    Vector2 Vec = HorayUtility.GetVector2FromAngle(BaseAngle + j * Angle);
                    Vector2 Pos = (Vector3)ShootPos + new Vector3(0f, 0f, height);
                    Bullet bullet = Bullet.Pool.Spawn(BulletPro, Pos, true, EType, damageId, damage, 0, 0, owner, Layers, height, ShootPos, ShootPos + Vec * 5f, Target, OnAttack, 1f, ElementalType);
                    bullet.speedScale = Speed;
                    bullet.swingId = SwingId;
                    bullet.swingMultiplier = SwingMult;
                    if (ElementalType == EDamageElementalType.Chaos)
                    {
                        bullet.useChaosDamageColor = true;
                        bullet.chaosDamageColor = ChaosColor;
                    }
                    onCreateAttack?.Invoke(0, bullet);
                }
            }
        }

        public static Vector2 RotateVector(Vector2 vector, float angle)
        {
            float rad = angle * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);

            return new Vector2(
                vector.x * cos - vector.y * sin,
                vector.x * sin + vector.y * cos
            );
        }

        public sealed class NNewWeaponFireData_BulletBurst_Patches : IBulletBurstFireModifier
        {
            public bool AAA_Prefix(NewWeaponFireData_BulletBurst __instance, ref int burstRound, ref int burstIntervalMiliseconds, ref float damage, string damageId, bool canBeTransparentOnMultiplayer, UnitAvatar owner, float height, List<CombatBehaviour> sharedTarget, Action<CombatBehaviour, DamageInstance, ProjectileBase> onAttack, ref EDamageElementalType elementalType, ref Action<int, ProjectileBase> onCreateAttack, float swingMultiplier, string swingID, float finalDamageMultiplier, WeaponAttackInfo AttackInfo)
            {
                if (owner == null) return true;

                string TName = __instance.name.Replace("(Clone)", "");
                if (ToolBoxConfig.Instance.DebugWeapon)
                    LogInfoWeapon($"[NewWeaponFireData_BulletBurst]被调用 ID:{TName} 攻击倍率{__instance.damageMultiplier} 攻击伤害{damage} & {__instance.arcShotIntervalAngle}");
                if (ModConfig.Instance.EnableWeaponModifier)
                {
                    int Type = AttackInfo.WeaponId;
                    (string AttackType, int Idx) Data = (AttackInfo.AttackType, AttackInfo.AttackIndex);
                    if (Type >= 0)
                    {
                        if (Type == Adonis)
                        {
                            __instance.arcShot = true;
                            __instance.arcShotIntervalAngle = 6f;
                            int CritChanceBonus = owner.GetCustomStatUnsafe("CRITICAL");
                            int CritDamageBonus = 50 + owner.GetCustomStatUnsafe("CRITICALDAMAGEBONUS");
                            if (new Random().NextDouble() < CritChanceBonus / 10000f)
                            {
                                int Stack = 1;
                                while (CritDamageBonus >= 70)
                                {
                                    Stack += 1;
                                    CritDamageBonus -= 70;
                                }
                                burstRound = Stack;
                                float DamageMult = (Stack - 0.65f * (Stack - 1)) / Stack;
                                damage *= DamageMult;
                                burstIntervalMiliseconds = 10;
                            }
                            if (Data.AttackType == "Basic")
                            {
                                damage = damage.WeaponDamageMult(__instance.damageMultiplier, __instance.damageMultiplier + 0.2f);
                            }
                        }//福寿草
                        if (Type == HeatedBlade)
                        {
                            damage *= 0.75f;
                        }//炙热之刃
                        if (Type == MagicWand || Type == PrismaticMagic)
                        {
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, 1.4f);
                            burstRound = 1;
                            if (Type == PrismaticMagic)
                            {
                                burstRound = 4;
                                damage *= 0.2f + Tools.BaseStatToAverage(owner) * 0.01f * 0.8f;
                                burstIntervalMiliseconds /= 2;
                                if (elementalType == ModElements.Wind)
                                    elementalType = EDamageElementalType.Chaos;
                            }
                            Action<int, ProjectileBase> originalCallback = onCreateAttack;
                            onCreateAttack = (index, projectile) =>
                            {
                                if (projectile is Bullet bullet)
                                {
                                    bullet.TurnOnHoming(true, null);
                                }
                                originalCallback?.Invoke(index, projectile);
                            };
                        }//法杖系列
                        if (Type == TroublingDelight || Type == LegacyofTheIllusionist || Type == Lazarion || Type == PristineForm)
                        {
                            float Mult = 1.5f;
                            if (Type == PristineForm)
                            {
                                if (PristineFormAttackCount.ContainsKey(owner))
                                {
                                    PristineFormAttackCount[owner] += 1;
                                    if (PristineFormAttackCount[owner] >= 6)
                                    {
                                        UsePlanetShoot[owner] = true;
                                        PristineFormAttackCount[owner] = 0;
                                    }
                                }
                                else PristineFormAttackCount.Add(owner, 1);
                            }
                            if (Data.AttackType == "Basic")
                            {
                                damage /= owner.GetCustomStatUnsafe(TextFile.PhysicalDamage);
                                damage *= Tools.BaseStatToMax(owner);
                                damage = damage.WeaponDamageMult(__instance.damageMultiplier, Mult);
                            }
                            elementalType = EDamageElementalType.Chaos;
                            Action<int, ProjectileBase> originalCallback = onCreateAttack;
                            onCreateAttack = (index, projectile) =>
                            {
                                if (projectile is Bullet bullet)
                                {
                                    bullet.useCustomColorType = Bullet.ECustomColorType.Chaos;
                                    bullet.chaosDamageColor = ChaosColor;
                                    bullet.customColor = ChaosColor;
                                }
                                originalCallback?.Invoke(index, projectile);
                            };
                        }//激光大剑系列
                        if (Type == Superconductor)
                        {
                            if (owner.GetCustomStatUnsafe(TextFile.DarkCloudIce) > 0)
                            {
                                elementalType = EDamageElementalType.IceAndLightning;
                                float Mult = damage / owner.GetCustomStatUnsafe(TextFile.LightningDamage);
                                damage = owner.GetDarkCloudIceDamage() * Mult;
                            }
                            if (Data.AttackType == "Special")
                            {
                                __instance.arcShot = false;
                                if (owner.GetCustomStatUnsafe("DARKCLOUDMULTISHOT") > 0)
                                    burstRound = owner.GetCustomStatUnsafe("DARKCLOUDMULTISHOT");
                                burstIntervalMiliseconds = 750 / burstRound;
                            }
                            else burstRound = 1;
                        }//超导体
                        if (Type == BreakplateBlade)
                        {
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, 3f);
                        }//破甲刀
                        if (Type == MischievousPrank && Data.AttackType == "Special")
                        {
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, 5f);
                            damage /= owner.GetBasicAttackMultiplier();
                            float Mult = owner.currentMoney / 240f;
                            damage *= 1f + Mult * 0.01f;
                            damage *= 1.2f;
                        }//顽皮恶作剧
                        if (Type == FormlessDance)
                        {
                            int AttackCount = 1;
                            float EvasionValue = owner.GetStatPercent(TextFile.Evasion);
                            while (UnityEngine.Random.Range(0f, 100f) < EvasionValue)
                            {
                                EvasionValue *= 0.5f;
                                AttackCount += 1;
                                if (AttackCount >= 10) break;
                            }
                            burstRound = AttackCount;
                            if (AttackCount > 2) burstIntervalMiliseconds /= (AttackCount - 1);
                        }//无形之舞
                    }
                }
                return true;
            }
        }

        public sealed class NewWeaponFireData_MeleeAttack_Patches : IMeleeFireModifier
        {
            public bool InstantiateProjectile_Prefix(NewWeaponFireData_MeleeAttack __instance, ref float damage, ref float swingMultiplier, UnitAvatar owner, Vector2 motionFrom, Vector2 motionTo, ref Action<CombatBehaviour, DamageInstance, ProjectileBase> onAttack, ref float rangeBonus, ref EDamageElementalType elementalType, ref Action<int, ProjectileBase> onCreateAttack, float finalDamageMultiplier, WeaponAttackInfo AttackInfo)
            {
                if (owner == null) return true;

                string TName = __instance.name.Replace("(Clone)", "");
                if (ToolBoxConfig.Instance.DebugWeapon)
                    LogInfoWeapon($"[NewWeaponFireData_MeleeAttack]被调用 ID:{TName} 攻击倍率：{swingMultiplier} 攻击伤害：{damage}");
                if (ModConfig.Instance.EnableWeaponModifier)
                {
                    int Type = AttackInfo.WeaponId;
                    (string AttackType, int Idx) Data = (AttackInfo.AttackType, AttackInfo.AttackIndex);
                    if (Type >= 0)
                    {
                        if (Type == Kusanagi && __instance.damageElementalType == ModElements.Wind && KusanagiState.ApplyDamage(owner, __instance, ref damage))
                        {
                            int Crit = owner.GetCustomStatUnsafe(ModText.WindSwordCritDamage);
                            Action<int, ProjectileBase> OriginalCreate = onCreateAttack;
                            onCreateAttack = (Idx, Projectile) =>
                            {
                                if (Projectile is MeleeCollision Melee)
                                {
                                    Melee.damageId = "[Star's Sephiria Mod]Kusanagi";
                                    if (Crit != 0)
                                        Melee.additionalCriticalDamageRate += Crit;
                                }
                                OriginalCreate?.Invoke(Idx, Projectile);
                            };
                        }//天丛云剑
                        if (Type == CarrotSword2 && Data.AttackType == "Basic")
                        {
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, 1.5f);
                            elementalType = EDamageElementalType.Chaos;
                            if (owner.mp > 0)
                            {
                                int UseEffect = (int)MathF.Max(1, owner.mp * 0.02f);
                                owner.UseMp(UseEffect);
                                damage *= owner.GetStatMultiplier(TextFile.MPSkillDamage);
                                if (Tools.GetPro("ThrowingSpear_Carrot", out var Pro))
                                {
                                    Vector3 OrigPos = (Vector3)motionFrom;
                                    Vector2 Vec = (motionTo - motionFrom).normalized;
                                    float ShootMult = 0.2f + 0.5f * (owner.MaxHp - 50) * 0.01f;
                                    float EffectDamage = damage * __instance.damageMultiplier * finalDamageMultiplier * ShootMult;
                                    EffectDamage *= owner.DirectWeaponDamageMultiplier();
                                    EffectDamage *= 1f + UseEffect * 0.24f;
                                    Bullet a = Bullet.Pool.Spawn(Pro, OrigPos, true, EDamageFromType.DirectAttack, "[Star's Sephiria Mod]CarrotMissile", EffectDamage, 0, 0f, owner, owner.GetHostileFactionLayers(EDamageFromType.DirectAttack), 0.3f, OrigPos, OrigPos + (Vector3)Vec * 5f, null, onAttack, 0f, elementalType);
                                    a.forceFinalCombo = __instance.forceFinalCombo;
                                    a.useChaosDamageColor = true;
                                    a.chaosDamageColor = __instance.chaosDamageColor;
                                    onCreateAttack?.Invoke(0, a);
                                }
                            }
                        }//胡萝卜剑
                        if (Type == TheIndomitable && Data.AttackType == "Basic")
                        {
                            damage *= 1.25f;
                        }//无垠原野
                        if ((Type == Rapier || Type == Rapier2 || Type == KeenEyedRapier) && Data.AttackType == "Dash")
                        {
                            damage *= 1f + owner.GetStatPercent(ECustomStat.AttackSpeed) / 2f;
                        }// 刺剑
                        if (Type == CreepingDespair && Data.AttackType == "Special")
                        {
                            damage *= 2.2f / 1.35f;
                        }//爬行的绝望
                        if (Type == DifficultTrial && Data.AttackType == "Special")
                        {
                            float Mult = owner.GetCustomStatUnsafe("ATTACKSPEED") * 0.5f;
                            damage *= 1f + Mult * 0.01f;
                        }//艰难实验
                        if (Type == ExplosiveDevice && Data.AttackType == "Basic")
                        {
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, 1.8f);
                        }//爆炸装置
                        if (Type == GunpowderSynthesis && Data.AttackType == "Basic")
                        {
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, 2.4f);
                        }//火药合成
                        if (Type == Heidi)
                        {
                            string Key = elementalType == EDamageElementalType.Physical ? TextFile.PhysicalDamage : TextFile.FireDamage;
                            float Mult = damage / owner.GetCustomStatUnsafe(Key);
                            elementalType = EDamageElementalType.Fire;
                            damage = owner.GetCustomStatUnsafe(TextFile.PhysicalDamage);
                            damage *= Mult;
                            float UseDamageMult = 1f;
                            bool UseDash = false;
                            bool HeidiDash = HeidiDashAttack.ContainsKey(owner);
                            if (HeidiDash && (__instance.damageMultiplier == 1.85f || Data.AttackType == "Dash" || TName.Contains("DashAttackEnhanced")))
                            {
                                if (HeidiDashAttack[owner] >= 6)
                                {
                                    rangeBonus += 0.6f;
                                    UseDamageMult = 4f;
                                    damage *= 1f + owner.GetCustomStatUnsafe(TextFile.FireDamage) * 0.03f;
                                    HeidiDashAttack[owner] = 0;
                                    UseDash = true;
                                }
                            }
                            else if (__instance.damageMultiplier == 1.35f)
                            {
                                damage *= 1.3f;
                                Mult *= 1.3f;
                            }
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, UseDamageMult);
                            swingMultiplier = UseDamageMult * Mult;
                            if (!UseDash)
                            {
                                if (HeidiDash)
                                {
                                    HeidiDashAttack[owner] += 1;
                                    if (HeidiDashAttack[owner] > 12) HeidiDashAttack[owner] = 12;
                                }
                                else HeidiDashAttack[owner] = 1;
                            }
                        }//海蒂
                        if (Type == BeastMarksSwordHou && Data.AttackType == "Special")
                        {
                            if (__instance.damageMultiplier == 1.175f)
                            {
                                damage = damage.WeaponDamageMult(__instance.damageMultiplier, 0.8f);
                                damage *= 1f + owner.GetCustomStatUnsafe(TextFile.Evasion) / 200f * 0.01f;

                                int Add = 1;
                                if (owner.GetCustomStatUnsafe(TextFile.Evasion) >= 3300)
                                {
                                    Add += 1;
                                }
                                Action<int, ProjectileBase>? originalCallback = onCreateAttack;
                                onCreateAttack = (index, projectile) =>
                                {
                                    if (projectile is MeleeCollision Melee)
                                    {
                                        Melee.multiHit += Add;
                                        Melee.multiHitIntervalTimer.time = 0.05f;
                                    }
                                    originalCallback?.Invoke(index, projectile);
                                };
                            }
                        }//怪刀
                        if (Type == LightningGreatSwordE3G && Data.AttackType == "Special")
                        {
                            elementalType = EDamageElementalType.Lightning;
                            damage = owner.GetCustomStatUnsafe(TextFile.LightningDamage);
                            if (owner.GetCustomStatUnsafe(TextFile.DarkCloudIce) > 0)
                            {
                                elementalType = EDamageElementalType.IceAndLightning;
                                damage = owner.GetDarkCloudIceDamage();
                            }
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, 1f);
                            float Mult = 4f * owner.GetDarkCloudMultiplier();
                            swingMultiplier = Mult;

                            Mult *= owner.GetSpecialAttackMultiplier(IncludeWeaponDamage: true);
                            damage *= Mult;
                        }//乌云大剑
                        if (Type == UnboundImmersion && Data.AttackType == "Special")
                        {
                            float Value = owner.GetStatPercent(TextFile.Evasion);
                            float Mult = owner.GetSpecialAttackMultiplier();
                            Mult *= owner.GetStatMultiplier(TextFile.FinalWeaponDamage);
                            damage += Value * Mult;
                            damage *= 1f + Value * 0.005f;
                        }//无尽沉浸
                        if (Type == AbsoluteEnvy && Data.AttackType == "Basic")
                        {
                            if (Data.Idx >= 2)
                                damage *= owner.GetDashAttackMultiplier();
                        }//绝对向往
                        if (Type == WinterSmithsDraftblade || Type == SilenceofEverfrost || Type == FragmentofNastrond)
                        {
                            if (DraftbladeAttack.ContainsKey(owner))
                            {
                                elementalType = EDamageElementalType.Ice;
                                damage /= owner.GetCustomStatUnsafe(TextFile.PhysicalDamage);
                                damage *= owner.GetCustomStatUnsafe(TextFile.IceDamage);
                            }
                        }//草图刀
                        if (Type == SilenceofEverfrost)
                        {
                            if (__instance.damageMultiplier == 0.5f)
                            {
                                int Stack = 0;
                                if (SilenceofEverfrostAttack.TryGetValue(owner, out int Value) && Value > 0)
                                {
                                    Stack = Math.Min(Value, 3);
                                    SilenceofEverfrostAttack[owner] -= Math.Min(Value, 3);
                                }
                                damage /= __instance.damageMultiplier;
                                float Mult = 1f + 1f * Stack;
                                Mult *= owner.GetStatMultiplier(TextFile.FreezeDamage, true);
                                if (SilenceofEverfrostCharmDamage.TryGetValue(owner, out float CharmDamage))
                                    Mult *= 1f + CharmDamage;
                                damage *= Mult;
                                swingMultiplier = Mult;
                                if (Stack >= 3) SilenceofEverfrostCharm[owner] = true;
                            }
                            else if (Data.AttackType == "Basic")
                            {
                                if (!SilenceofEverfrostAttack.ContainsKey(owner))
                                    SilenceofEverfrostAttack.Add(owner, 1);
                                else if (SilenceofEverfrostAttack[owner] < 6)
                                    SilenceofEverfrostAttack[owner] += 1;
                            }
                        }//永霜的沉默
                        if (Type == Minimalism || Type == TheSecond || Type == BlackIronHalberd)
                        {
                            int Max = 3;
                            if (Type == BlackIronHalberd)
                                Max = 5;
                            if (Data.AttackType == "Basic")
                            {
                                if (!MinimalismDashAttack.ContainsKey(owner))
                                    MinimalismDashAttack.Add(owner, 1);
                                else if (MinimalismDashAttack[owner] < Max)
                                    MinimalismDashAttack[owner] += 1;
                            }
                            if (Data.AttackType == "Dash")
                            {
                                damage = damage.WeaponDamageMult(__instance.damageMultiplier, 2f);
                                bool HasStack = MinimalismDashAttack.TryGetValue(owner, out int Stack) && Stack > 0;
                                if (HasStack)
                                    damage *= 1f + Math.Min(Stack, Max);
                                if (Type == TheSecond)
                                {
                                    // 第二次：冲刺攻击无条件 +40%，并无条件获得 1 层极意
                                    damage *= 1.4f;
                                    MinimalismDashAttack[owner] = 1;
                                }
                                else if (HasStack)
                                {
                                    MinimalismDashAttack[owner] = 0;
                                }
                                if (HasStack)
                                {
                                    Action<int, ProjectileBase>? originalCallback = onCreateAttack;
                                    onCreateAttack = (index, projectile) =>
                                    {
                                        if (projectile is MeleeCollision Melee)
                                        {
                                            Melee.additionalCriticalChancePercent += Stack * 10f;
                                        }
                                        originalCallback?.Invoke(index, projectile);
                                    };
                                }
                            }
                        }//极简主义
                        if (Type == LightningFlash)
                        {
                            if (Data.AttackType == "Basic")
                            {
                                if (LightningFlashBuff.ContainsKey(owner))
                                    LightningFlashBuff[owner] += 1;
                                else
                                    LightningFlashBuff[owner] = 1;
                            }
                            if (__instance.damageElementalType == EDamageElementalType.Lightning)
                            {
                                float Mult = owner.GetStatMultiplier(TextFile.ElectricDamage, true);
                                damage *= Mult;
                            }
                        }//电光一闪
                        if (Type == StaffOfGreatMight)
                        {
                            if (Data.AttackType != "Special")
                            {
                                float DamageA = owner.GetCustomStatUnsafe(TextFile.DamageReduction) * 0.5f / __instance.damageMultiplier;
                                DamageA *= damage / owner.GetCustomStatUnsafe(TextFile.PhysicalDamage);
                                damage += DamageA;
                                damage *= 1.3f;
                            }
                            damage *= owner.GetStatMultiplier(TextFile.WeaponRange);
                        }//大力棍
                        if (Type == RuadhsleaSpear && Data.AttackType == "Basic")
                        {
                            if (Data.Idx >= 2)
                            {
                                damage *= owner.GetDashAttackMultiplier();
                            }
                        }//红枪
                        if (Type == FamedSwordMuramasa)
                        {
                            damage *= owner.GetBasicAttackMultiplier();
                        }//村正
                        if (Type == RendbladeRuinDance)
                        {
                            if (__instance.damageMultiplier == 0.75f)
                                damage = damage.WeaponDamageMult(__instance.damageMultiplier, 1f);
                        }//乱舞
                        if (Type == ScaleOfTheAstralSea && __instance.damageMultiplier == 3f)
                        {
                            float Mult = 1f;
                            int EffectCount = owner.GetCustomStatUnsafe(ModText.ScaleOfTheAstralSeaEffect);
                            if (EffectCount > 0)
                            {
                                Mult *= 1f + Tools.GetExMP(owner) * 0.08f * EffectCount * 0.01f;
                                owner.AddCustomStatUnsafe(ModText.ScaleOfTheAstralSeaEffect, -EffectCount);
                            }
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, 4.2f);
                            damage *= owner.GetStatMultiplier(TextFile.MPSkillDamage);
                            damage *= Mult;
                        }//圣海碎片
                        if (Type == WeightOfTheSea && Data.AttackType == "Basic")
                        {
                            if (Data.Idx == 5)
                            {
                                if (GuardBuff != null && owner.GetBuffInstanceByPrefab(GuardBuff) != null)
                                {
                                    damage *= 2f;
                                    if (WeightOfTheSeaBuff.TryGetValue(owner, out int Stack) && Stack > 0)
                                    {
                                        WeightOfTheSeaBuff[owner] -= 1;
                                    }
                                    else GuardBuff.RequestEnd();
                                }
                            }
                        }//海之锚
                        if (Type == WanderingAshes && Data.AttackType == "Dash")
                        {
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, 1f);
                            damage *= owner.GetBasicAttackMultiplier();
                            if (owner.NetworkisGuardEnabled)
                            {
                                damage *= 2;
                            }
                        }//灰烬飘扬
                        if (Type == GuardiansReturn && Data.AttackType == "Basic")
                        {
                            if (Tools.GetPro("ThrowShield", out var Pro))
                            {
                                float Damage = owner.GetCustomStatUnsafe(TextFile.PhysicalDamage) * 0.5f * 1.4f;
                                Damage *= owner.GetSpecialAttackMultiplier(IncludeWeaponDamage: true, IncludeDirectWeaponDamage: true);
                                int BaseCount = 2;
                                float BasicValue = owner.GetCustomStatUnsafe(TextFile.BasicAttackDamageBonus);
                                while (BasicValue >= 20)
                                {
                                    BaseCount += 1;
                                    BasicValue -= 20;
                                }
                                Bullet a = Bullet.Pool.Spawn(Pro, owner.transform.position, true, EDamageFromType.DirectAttack, "[Star's Sephiria Mod]FlyingShield", Damage, 0, 0f, owner, owner.GetHostileFactionLayers(EDamageFromType.DirectAttack), 0.3f, motionFrom, motionTo, null, null, 0f, EDamageElementalType.Physical);
                                a.pierceCreatureCount = BaseCount;
                                a.TurnOnHoming(true, null, 0.5f);
                                a.homingPower = 0.85f;
                                a.MoveModule.destroyTimer.time = 3f + BaseCount * 1f;
                            }
                        }//归来守护
                        if ((Type == CreakingSpine || Type == BoneGearblade))
                        {
                            if (Data.Idx == 4)
                            {
                                Action<int, ProjectileBase>? originalCallback = onCreateAttack;
                                onCreateAttack = (index, projectile) =>
                                {
                                    if (projectile is MeleeCollision Melee)
                                    {
                                        Melee.forceFinalCombo = true;
                                    }
                                    originalCallback?.Invoke(index, projectile);
                                };
                            }
                        }//骨剑
                        if (Type == BlazingHelbanus && Data.AttackType == "Special")
                        {
                            elementalType = EDamageElementalType.Fire;
                            damage = owner.GetCustomStatUnsafe(TextFile.FireDamage) / __instance.damageMultiplier;
                            float Mult = 2f * owner.GetBurnMultiplier(true);
                            swingMultiplier = Mult;
                            Mult *= owner.GetSpecialAttackMultiplier(IncludeWeaponDamage: true);
                            damage *= Mult;
                        }//赫尔巴努斯
                        if (Type == FlameEaterHaetae && elementalType == EDamageElementalType.Fire && __instance.damageMultiplier == 1.7f)
                        {
                            damage *= owner.GetBurnMultiplier(true);
                        }//食火獬豸
                        if (Type == SafeStart || Type == LightlessBlade || Type == PaleSmile)
                        {
                            if (Data.AttackType == "Special")
                            {
                                if (__instance.damageMultiplier == 2.6f || __instance.damageMultiplier == 4.68f)
                                {
                                    damage = damage.WeaponDamageMult(__instance.damageMultiplier, 1.3f);
                                }
                                if (Type == PaleSmile && __instance.damageMultiplier == 4.8f)
                                {
                                    float DamageA = owner.GetCustomStatUnsafe(TextFile.DamageReduction) / __instance.damageMultiplier * 2.4f;
                                    DamageA *= owner.GetSpecialAttackMultiplier(IncludeWeaponDamage: true);
                                    damage += DamageA;
                                }
                                damage *= 1f + owner.GetStatPercent(TextFile.DamageReduction) / 2f;
                            }
                        }//安全的开始
                        if (Type == Compliance && Data.AttackType == "Basic")
                        {
                            if (__instance.forceFinalCombo)
                            {
                                damage /= owner.GetBasicAttackMultiplier();
                                damage *= owner.GetSpecialAttackMultiplier();
                            }
                        }//顺从的姿态
                        if ((Type == WoodenClub || Type == SpikeClub || Type == MischievousPrank) && Data.AttackType != "Basic")
                        {
                            damage *= 1.2f;
                        }//木制棍棒
                        if (Type == FrozenSmelt && Data.AttackType == "Basic")
                        {
                            if (FrozenSmeltEffect.TryGetValue(owner, out int Stack) && Stack > 0)
                            {
                                float Mult = owner.GetStatMultiplier(TextFile.FreezeDamage, true);
                                damage *= Mult;

                                Mult *= owner.GetBasicAttackMultiplier(IncludeWeaponDamage: true, IncludeDirectWeaponDamage: true);
                                float Damage = owner.GetCustomStatUnsafe(TextFile.IceDamage) * Mult;
                                if (Data.Idx == 0 || Data.Idx == 2 || Data.Idx == 4)
                                {
                                    if (Tools.GetPro("AirSlashMini", out var Pro))
                                    {
                                        Vector3 OrigPos = (Vector3)motionFrom;
                                        Vector2 Vec = (motionTo - motionFrom).normalized;
                                        Bullet a = Bullet.Pool.Spawn(Pro, OrigPos, true, EDamageFromType.DirectAttack, "[Star's Sephiria Mod]IceBlade", Damage * 1.8f, 0, 0f, owner, owner.GetHostileFactionLayers(EDamageFromType.DirectAttack), 0.3f, OrigPos, OrigPos + (Vector3)Vec * 5f, null, onAttack, 0f, EDamageElementalType.Ice);
                                        a.forceFinalCombo = __instance.forceFinalCombo;
                                        a.speedScale = 1.25f;
                                        onCreateAttack?.Invoke(0, a);
                                    }
                                }
                                if (Data.Idx == 1 || Data.Idx == 3 || Data.Idx == 4)
                                {
                                    if (Tools.GetPro("CrossbowArrowIce", out var Pro))
                                    {
                                        Vector3 OrigPos = (Vector3)motionFrom;
                                        for (int i = -3; i <= 3; i += 2)
                                        {
                                            Vector2 Vec = (motionTo - motionFrom).normalized;
                                            Vector2 Dir = RotateVector(Vec, 10f * i);
                                            Bullet a = Bullet.Pool.Spawn(Pro, OrigPos, true, EDamageFromType.DirectAttack, "[Star's Sephiria Mod]IceCrystal", Damage * 0.6f, 0, 0f, owner, owner.GetHostileFactionLayers(EDamageFromType.DirectAttack), 0.3f, OrigPos, OrigPos + (Vector3)Dir * 5f, null, onAttack, 0f, EDamageElementalType.Ice);
                                            a.forceFinalCombo = __instance.forceFinalCombo;
                                            a.speedScale = 0.75f;
                                            onCreateAttack?.Invoke(0, a);
                                        }
                                    }
                                }
                                FrozenSmeltEffect[owner] -= 1;
                            }
                        }//冻鱼
                        if (Type == GlacialBlade && Data.AttackType == "Basic")
                        {
                            if (Tools.GetPro("AirSlashMini", out var Pro))
                            {
                                float Mult = owner.GetStatMultiplier(TextFile.FreezeDamage, true);
                                Mult *= owner.GetBasicAttackMultiplier(IncludeWeaponDamage: true, IncludeDirectWeaponDamage: true);
                                float DValue = owner.GetCustomStatUnsafe(TextFile.IceDamage) * 1.6f * Mult;

                                Vector3 OrigPos = (Vector3)motionFrom;
                                int Stack = 0;
                                if (GlacialBladeEffect.TryGetValue(owner, out Timer TValue) && TValue.Ratio < 1f) Stack = 1;
                                for (int i = -Stack; i <= Stack; i += 1)
                                {
                                    float DMult = 1f;
                                    if (i != 0) DMult = 0.5f;

                                    Vector2 Vec = (motionTo - motionFrom).normalized;
                                    Vector2 Dir = RotateVector(Vec, 24f * i);
                                    Bullet a = Bullet.Pool.Spawn(Pro, OrigPos, true, EDamageFromType.DirectAttack, "[Star's Sephiria Mod]GlacierSwordQi", DValue * DMult, 0, 0f, owner, owner.GetHostileFactionLayers(EDamageFromType.DirectAttack), 0.3f, OrigPos, OrigPos + (Vector3)Dir * 5f, null, onAttack, 0f, EDamageElementalType.Ice);
                                    a.forceFinalCombo = __instance.forceFinalCombo;
                                    a.speedScale = 1.5f;
                                    onCreateAttack?.Invoke(0, a);
                                }
                            }
                        }//冰川之刃
                        if (Type == SolisEkli)
                        {
                            float AddMult = owner.GetFlameSwordDamageMultiplier(out _, out _, out _, IncludeDamage: false, IncludeAdditionalAttack: true);
                            damage *= AddMult;
                            swingMultiplier *= AddMult;
                        }//索利斯·叶克里
                        if (Type == BlindingSilence && Data.AttackType == "Special")
                        {
                            if (Tools.GetPro("Tornado", out var Pro))
                            {
                                float Damage = owner.GetCustomStatUnsafe(TextFile.LightningDamage) * 1.2f;
                                Damage *= owner.GetStatMultiplier(TextFile.ElectricDamage, true);
                                float Luck = owner.GetStatPercent(TextFile.ElectricLuck);
                                Damage *= 1f + owner.GetStatPercent(TextFile.DebuffDuration) * Luck;
                                Damage *= owner.GetSpecialAttackMultiplier(IncludeWeaponDamage: true, IncludeDirectWeaponDamage: true);
                                Vector2 Vec = (motionTo - motionFrom).normalized;
                                Bullet a = Bullet.Pool.Spawn(Pro, motionFrom + Vec, true, EDamageFromType.DirectAttack, "[Star's Sephiria Mod]Thunderhead", Damage, 0, 0f, owner, owner.GetHostileFactionLayers(EDamageFromType.DirectAttack), 0.3f, motionFrom + Vec, motionTo + Vec, null, onAttack, 0f, EDamageElementalType.Lightning);
                                a.speedScale *= 0.5f;
                                a.TurnOnHoming(true, null, 0.1f);
                                a.pierceCreatureCount = 99;
                                a.collisionStayDamageIntervalTimer.time = 0.2f;
                                onCreateAttack?.Invoke(0, a);
                                return false;
                            }
                        }//耀目的寂静
                        if (Type == CeruleanCloudSwordArges && __instance.damageMultiplier >= 2f)
                        {
                            if (owner.GetCustomStatUnsafe(TextFile.DarkCloudIce) > 0)
                            {
                                elementalType = EDamageElementalType.IceAndLightning;
                                float Mult = damage / owner.GetCustomStatUnsafe(TextFile.LightningDamage);
                                damage = owner.GetDarkCloudIceDamage() * Mult;
                            }
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, 1.6f);
                            damage *= 1f + Mathf.Min(100, owner.GetCustomStatUnsafe(TextFile.DarkCloudLuck)) * 0.01f;
                            damage *= Mathf.Max(1, owner.GetCustomStatUnsafe(TextFile.DarkCloudMultishot));
                        }//苍云刀
                        if (Type == SolisImber && __instance.damageMultiplier == 4.8f)
                        {
                            float Mult = damage / owner.GetCustomStatUnsafe(TextFile.PhysicalDamage);
                            elementalType = EDamageElementalType.Fire;
                            damage = owner.GetCustomStatUnsafe(TextFile.FireDamage);
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, 5.75f);
                            damage *= Mult;
                            swingMultiplier = 5.75f;
                        }//索利斯·因贝尔
                        if (Type == MarkStabilization && Data.AttackType == "Special")
                        {
                            Vector3 OrigPos = (Vector3)motionFrom;
                            Vector2 Vec = (motionTo - motionFrom).normalized;
                            damage *= owner.GetStatMultiplier(TextFile.ElectricDamage, true);
                            damage *= 1f + owner.GetCustomStatUnsafe(TextFile.ElectricStack) * 0.33f;
                            damage *= owner.GetStatMultiplier(TextFile.ElectricLuck);
                            damage *= owner.DirectWeaponDamageMultiplier();

                            bool NoAmmo = false;
                            if (MarkStabilizationEffect.TryGetValue(owner, out int Value) && Value >= 5)
                            {
                                MarkStabilizationEffect[owner] -= 5;
                                owner.SetEffectHUDValue("MarkStabilizationCharge", MarkStabilizationEffect[owner].ToString());
                                if (MarkStabilizationEffect[owner] < 5) NoAmmo = true;
                            }
                            else NoAmmo = true;
                            if (NoAmmo)
                            {
                                if (MarkStabilizationEffect[owner] < 0)
                                    MarkStabilizationEffect[owner] = 0;
                                owner.SetEffectHUDValue("MarkStabilizationCharge", MarkStabilizationEffect[owner].ToString());
                            }
                        }//标记稳定化
                        if (Type == Tornado && Data.AttackType == "Special")
                        {
                            float Mult = owner.GetWindErosionMultiplier();
                            Mult *= owner.GetDebuffMultiplier();
                            damage *= Mult;
                            swingMultiplier *= Mult;
                        }//扶摇
                        if (Type == SolisCineris && Data.AttackType == "Dash" && SolisCinerisDash.TryGetValue(owner, out var DashData) && Time.time <= DashData.Expire)
                        {
                            SolisCinerisDash.Remove(owner);
                            damage *= 1f + 0.25f * DashData.Count;
                            damage *= owner.GetFlameSwordDamageMultiplier(out float FlameCritChance, out int FlameCritDamage, out int FlameIgnoreDefense, IncludeLuck: false, IncludeAdditionalAttack: true);
                            Action<int, ProjectileBase>? originalCallback = onCreateAttack;
                            onCreateAttack = (index, projectile) =>
                            {
                                if (projectile != null)
                                {
                                    projectile.additionalCriticalChancePercent += FlameCritChance;
                                    projectile.additionalCriticalDamageRate += FlameCritDamage;
                                    projectile.ignoreDefense += FlameIgnoreDefense;
                                }
                                originalCallback?.Invoke(index, projectile!);
                            };
                        }//炎枪
                    }
                }
                return true;
            }
        }

        public sealed class NewWeaponFireData_SpecialProjectile_Patches : ISpecialProjectileFireModifier
        {
            public bool InstantiateProjectile(NewWeaponFireData_SpecialProjectile __instance, ref float damage, ref float swingMultiplier, string damageId, ref UnitAvatar owner, ref Vector2 motionFrom, ref Vector2 motionTo, ref Action<int, ProjectileBase> onCreateAttack, WeaponAttackInfo AttackInfo)
            {
                if (owner == null) return true;

                string TName = __instance.name.Replace("(Clone)", "");
                if (ToolBoxConfig.Instance.DebugWeapon)
                    LogInfoWeapon($"[NewWeaponFireData_SpecialProjectile]被调用 ID:{TName} 攻击倍率{__instance.damageMultiplier} 攻击伤害{damage}");
                if(ModConfig.Instance.EnableWeaponModifier)
                {
                    int Type = AttackInfo.WeaponId;
                    if (Type >= 0)
                    {
                        if (Type == SolisBraca)
                        {
                            float Dis = (motionTo - (Vector2)owner.transform.position).magnitude / 9f;
                            float Mult = 6f - 3f * Mathf.Min(1f, Dis);
                            float AdditionalDamage = owner.GetFlameSwordDamageMultiplier(out _, out _, out _, IncludeDamage: false, IncludeLuck: false, IncludeAdditionalAttack: true);
                            damage = damage.WeaponDamageMult(__instance.damageMultiplier, Mult);
                            damage *= AdditionalDamage;
                            swingMultiplier = Mult * AdditionalDamage;
                        }//阳棍
                    }
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(NewWeaponFireData_Summon))]
        public static class NewWeaponFireData_Summon_Patch
        {
            [HarmonyPatch("InstantiateProjectile")]
            [HarmonyPrefix]
            static bool InstantiateProjectile_Prefix(NewWeaponFireData_Summon __instance, ref float damage, UnitAvatar owner)
            {
                if (owner == null) return true;
                if (owner.IsModWeapon(Lazarion))
                {
                    int AddCount = 0;
                    foreach (string Base in EffectConstant.BaseStatsName)
                    {
                        if (owner.GetCustomStatUnsafe(Base) > 60)
                        {
                            AddCount += 1;
                        }
                    }
                    __instance.summonLimit = 3 + Mathf.Min(3, AddCount);
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(NewWeaponFireData_BulletSpread_ElementalScaled))]
        public static class NewWeaponFireData_BulletSpread_ElementalScaled_Patch
        {
            [HarmonyPatch("GetExtraBulletCount")]
            [HarmonyPrefix]
            static bool GetExtraBulletCount_Prefix(NewWeaponFireData_BulletSpread_ElementalScaled __instance, UnitAvatar owner, ref int __result)
            {
                if (!ModConfig.Instance.EnableWeaponModifier) return true;
                if (!owner || __instance.statPerExtraBullet <= 0) return true;

                int Value = (Tools.BaseStatToAverage(owner) - __instance.baseStatThreshold) / 5;
                Value = Mathf.Max(0, Value);
                if (__instance.maxExtraBullets > 0)
                    Value = Mathf.Min(Value, __instance.maxExtraBullets);
                __result = Value;
                return false;
            }
        }
    }
}
