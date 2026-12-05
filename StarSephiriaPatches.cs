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
using System.Runtime.CompilerServices;
using System.Text;
using TMPro;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static AvatarStatsHooker;
using static ComboEffect_Debuff;
using static Miracle;
using static SPMod.ModContent.LoadModContent;
using static SPMod.MonsterAI.ArmadilloGolem;
using static SPMod.Tool.ModuleComponents;
using static UnitAvatar;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace SPMod
{
    [HarmonyPatch]
    public static partial class StarSephiriaPatches
    {
        /// <summary>外部模组修改最大被动点数的回调。</summary>
        public delegate void MaxPassivePointModifier(PlayerAvatar Player, ref int AddPassivePoint);

        /// <summary>
        /// 计算最大被动点数时触发；外部模组可以对 <paramref name="AddPassivePoint"/> 追加/减少点数。
        /// </summary>
        public static event MaxPassivePointModifier? OnUpdateMaxPassivePoint;

        public static readonly FieldInfo OnEvadeField = AccessTools.Field(typeof(UnitAvatar), "OnEvade");
        public static readonly FieldInfo OnCounterField = AccessTools.Field(typeof(UnitAvatar), "OnCounter");
        public static readonly FieldInfo OnParryField = AccessTools.Field(typeof(UnitAvatar), "OnParry");
        public static readonly FieldInfo OnGuardSucceededField = AccessTools.Field(typeof(UnitAvatar), "OnGuardSucceeded");
        public static readonly FieldInfo OnHpChangedServersideField = AccessTools.Field(typeof(UnitAvatar), "OnHpChangedServerside");
        public static readonly FieldInfo curShieldDatasField = AccessTools.Field(typeof(UnitAvatar), "curShieldDatas");
        public static readonly FieldInfo OnCostumeChangedClientsideField = AccessTools.Field(typeof(PlayerAvatar), "OnCostumeChangedClientside");
        public static readonly MethodInfo RegisterInternalMethod = AccessTools.Method(typeof(MiracleDatabase), "RegisterInternal");

        public static Dictionary<string, string> DisplayCustomStatsValue = [];
        private static readonly Dictionary<UnitAvatar, float> AttackTimers = [];
        public static List<string> DefeatBoss = [];
        public static List<(string Name, float Life, int Damage, int Defense)> Monster = [];
        public static Dictionary<string, GameObject> Projectile => ToolBoxRuntime.Projectiles;
        public static Dictionary<string, bool> UseCostomEffect = [];
        public static Dictionary<string, int> HeatedBladeStack = [];
        public static Dictionary<UnitAvatar, Timer> SolisImberEffect = [];
        public static Dictionary<UnitAvatar, int> SolisIubarEffect = [];
        public static Dictionary<UnitAvatar, int> SolisIubarAttackSpeed = [];
        public static Dictionary<UnitAvatar, Timer> Br2RecoveryLife = [];
        public static Dictionary<UnitAvatar, float> RosionTime = [];
        public static List<PlayerAvatar> HolyRabbit2List = [];
        public static HashSet<UnitAvatar> GrippingFearBuff = [];
        public static List<string> DefenseToAllDamage = [];
        public static int UpCharmStack = 0;
        public static Dictionary<UnitAvatar, PollutedBloodData> PollutedBloodRecovery = [];
        public static Dictionary<UnitAvatar, CountingTimer> EvilGuardianEffect = [];
        public static Dictionary<UnitAvatar, Counter> GuardDeBuff = [];
        public static Dictionary<UnitAvatar, NoHitRecord> NoHitCount = [];
        public static Dictionary<UnitAvatar, Timer> StrikeBackTime = [];
        public static Dictionary<UnitAvatar, int> PurpleJacketStack = [];
        public static HashSet<UnitAvatar> RosionList = [];

        public static List<CloudAttackData> ModCloudAttack = [];
        public static List<HeatedBladeAttackData> ModHeatedBladeAttack = [];

        public static bool UseDPS = false;
        public static Dictionary<PlayerAvatar, DPSRecord> DPSData = [];

        /// <summary>重新武装无伤记录：先解除旧记录的事件订阅，再替换，避免重复键异常。</summary>
        public static void ArmNoHit(PlayerAvatar Player)
        {
            if (Player == null) return;
            if (NoHitCount.TryGetValue(Player, out NoHitRecord? Old)) Old.Unsubscribe();
            NoHitCount[Player] = new NoHitRecord();
        }

        /// <summary>清空全部无伤记录并解除事件订阅。</summary>
        public static void ClearNoHit()
        {
            foreach (NoHitRecord Record in NoHitCount.Values) Record.Unsubscribe();
            NoHitCount.Clear();
        }

        [HarmonyPatch(typeof(UnitAvatar))]
        public static class UnitAvatar_Patches
        {
            public static FieldInfo invulnerableCountField = AccessTools.Field(typeof(UnitAvatar), "invulnerableCount");
            public static FieldInfo isPerfectGuardAvailableField = AccessTools.Field(typeof(UnitAvatar), "isPerfectGuardAvailable");
            public static FieldInfo guardStartTimerField = AccessTools.Field(typeof(UnitAvatar), "guardStartTimer");
            public static FieldInfo perfectGuardLatencyBonusField = AccessTools.Field(typeof(UnitAvatar), "perfectGuardLatencyBonus");
            private static UnitAvatar? HandledQQQBoss = null;

            private static readonly List<string> NoNpcER =
            [
                "SlimeOrange",
                "SlimeBlue"
            ];

            [HarmonyPatch("get_MaxHp")]
            [HarmonyPostfix]
            static void GetMaxHp_Postfix(UnitAvatar __instance, ref float __result)
            {
                if (ModConfig.HardMode < 3) return;
                if (__result >= 50)
                {
                    if (__instance.IsModWeapon(WeaponIDs.BloodlettingGearblade) && __instance.GetCustomStatUnsafe(TextFile.ReceivedDamageReduction) > 0) return;
                }

                int Value = __instance.GetRosionStack();
                if (Value > 0)
                {
                    float Mult = 1f - Value * 0.01f;
                    __result *= Mult;
                    if (__instance.hp > __result) __instance.hp = __result;
                    if (Value >= 100) __instance.Die(1, null);
                }
            }

            [HarmonyPatch("OnStartServer")]
            [HarmonyPostfix]
            public static void OnStartServer_Postfix(UnitAvatar __instance)
            {
                __instance.OnAddedDebuff += OnAddNewDebuff;
                __instance.OnAddedDebuffOnTarget += OnAddBuff;
                __instance.OnAttackUnitBeforeOperation += OnModifyAttack;
                __instance.OnAttackUnitBeforeOperation_AsLeader += OnModifyAttack_AsLeader;
            }

            private static void OnAddNewDebuff(CharacterDebuff DeBuff)
            {

            }

            private static void OnAddBuff(CharacterDebuff DeBuff, string DeBuffName)
            {
                if (DeBuff.NetworkAttacker is PlayerAvatar Player)
                {
                    if (DeBuff.GetMatchDebuffType(Player, typeof(CharacterDebuff_Burn)))
                    {
                        if (Player.IsModWeapon(WeaponIDs.HeatedBlade) && DeBuff.Target != null)
                        {
                            float Now = Time.time;
                            ModHeatedBladeAttack.RemoveAll(A => Now - A.Time > 3f);
                            if (ModHeatedBladeAttack.Count >= 128) ModHeatedBladeAttack.RemoveAt(0);
                            ModHeatedBladeAttack.Add(new HeatedBladeAttackData(Player, DeBuff.Target, Now));
                        }
                    }
                    if (DeBuff.GetMatchDebuffType(Player, typeof(CharacterDebuff_Electric)))
                    {
                        if (Player.IsModWeaponUseNet(WeaponIDs.LightningsWrath))
                        {
                            if (!WeaponPatch.LightningsWrathEffect2.ContainsKey(Player))
                            {
                                if (!WeaponPatch.LightningsWrathEffect.ContainsKey(Player))
                                    WeaponPatch.LightningsWrathEffect[Player] = 1;
                                else if (WeaponPatch.LightningsWrathEffect[Player] < 40)
                                {
                                    WeaponPatch.LightningsWrathEffect[Player] += 1;
                                }
                            }
                        }
                        if (Player.IsModWeaponUseNet(WeaponIDs.LightningGreatSwordS3G))
                        {
                            if (UnityEngine.Random.Range(0, 100) < Player.GetCustomStatUnsafe(TextFile.ElectricLuck) * 0.5f)
                            {
                                float BaseDamage = Player.GetCustomStatUnsafe(TextFile.LightningDamage) * 2.4f;
                                BaseDamage *= Player.GetDebuffMultiplier();
                                BaseDamage *= Player.GetStatMultiplier(TextFile.DebuffDuration);
                                BaseDamage *= Player.GetStatMultiplier(TextFile.ElectricDamage);
                                if (Tools.GetPro("LightningTouch", out var Pro))
                                {
                                    EDamageElementalType Elemental = EDamageElementalType.Lightning;
                                    Vector3 Pos = DeBuff.NetworkTarget.transform.position;
                                    string DamageID = "[Star's Sephiria Mod]LightningStrike";
                                    Bullet.Pool.Spawn(Pro, Pos, true, EDamageFromType.None, DamageID, BaseDamage, 25, 2f, Player, Player.GetHostileFactionLayers(EDamageFromType.None), 0.3f, Pos, Pos, null, null, 0f, Elemental, false);
                                }
                            }
                        }
                        if (Player.IsModWeaponUseNet(WeaponIDs.MarkStabilization))
                        {
                            if (WeaponPatch.MarkStabilizationEffect.ContainsKey(Player))
                            {
                                WeaponPatch.MarkStabilizationEffect[Player] += 1;
                                if (WeaponPatch.MarkStabilizationEffect[Player] >= 15)
                                    WeaponPatch.MarkStabilizationEffect[Player] = 15;
                                Player.SetEffectHUDValue("MarkStabilizationCharge", WeaponPatch.MarkStabilizationEffect[Player].ToString());
                            }
                            else
                            {
                                WeaponPatch.MarkStabilizationEffect[Player] = 1;
                                Player.CreateEffectHUD("Charge", "MarkStabilizationCharge");
                            }
                        }
                    }
                    if (DeBuff.GetMatchDebuffType(Player, typeof(CharacterDebuff_Freeze)))
                    {
                        if (Player.IsModWeapon(WeaponIDs.IcicleSword))
                            ShootIceBullet(DeBuff.NetworkTarget, Player, 5);
                    }
                    if (DeBuff is CharacterDebuff_Exposed)
                    {
                        if (Player.IsModWeapon(WeaponIDs.KeenEyedRapier))
                            WeaponPatch.KeenEyedRapierEffect.Add(Player);
                    }
                    if (Player.IsModWeapon(WeaponIDs.PurpleJacket))
                    {
                        if (PurpleJacketStack.TryGetValue(Player, out int Value))
                        {
                            PurpleJacketStack[Player] += 1;
                            if (PurpleJacketStack[Player] >= 5)
                            {
                                PurpleJacketEffect(Player, DeBuff.NetworkTarget);
                                PurpleJacketStack[Player] -= 5;
                            }
                        }
                        else PurpleJacketStack[Player] = 1;
                    }//紫甲毒蜂
                }
            }

            private static void PurpleJacketEffect(UnitAvatar Player, UnitAvatar Target)
            {
                int Stack = 0;
                foreach (CharacterDebuff Debuff in Target.Debuffs)
                {
                    if (Debuff.NetworkAttacker == Player)
                    {
                        Stack += Math.Min((int)Debuff.CurrentStack, 10);
                    }
                }
                float Damage = 40 + Tools.BaseStatToMax(Player) * 2f;
                Damage *= 1f + Stack * 0.1f;
                Damage *= Player.GetStatMultiplier(TextFile.FinalWeaponDamage);
                DamageInstance damage = DamageInstance.GetDamage(Player, "[Star's Sephiria Mod]PoisonDetonation", Target.transform.position, Player.GetHostileFactionLayers(EDamageFromType.None), Damage, EDamageType.ElementalEffectDamage, EDamageFromType.None, Vector2.zero, 0, 0f);
                damage.elementalType = EDamageElementalType.Chaos;
                damage.SetCustomColor(true, new Color(0.72f, 0.44f, 0.82f, 1f));
                Target.ApplyDamage(damage);
                ModFxPool.Spawn("PurpleJacketFx", Target.TopdownActor.Position_Center, Player.isOwned ? 1 : 0);
                ModNetwork.SendWeaponFx(Player.netId, Target.TopdownActor.Position_Center, SpModFxEvents.WeaponFxPurpleJacket);
            }

            /// <summary>
            /// 受击者为玩家的专用处理：实际受伤、防御/完美防御、格挡后的通用效果。
            /// </summary>
            internal static void OnPlayerHit(DamageInstance Damage, int Type, UnitAvatar? Attacker, PlayerAvatar Player)
            {
                if (Type != CombatHitType.Hit &&
                    Type != SpModHitTypes.SpecialEvade &&
                    (Type < CombatHitType.Guard || Type > CombatHitType.DashEvade))
                {
                    return; // 其他模组的自定义类型不参与 SPMod 逻辑
                }

                // 实际受伤：原 OnHit
                if (Type == CombatHitType.Hit)
                {
                    if (Attacker != null && Attacker.monsterType == EMonsterType.Boss && Damage.damage > 0)
                        AddBossRosion(Player);
                    return;
                }

                // 防御/完美防御：原 OnGuard 的格挡计数
                if (Type == CombatHitType.Guard || Type == CombatHitType.PerfectGuard)
                {
                    bool Perfect = Type == CombatHitType.PerfectGuard;
                    if (!GuardDeBuff.ContainsKey(Player) && ModConfig.HardMode > 0)
                    {
                        GuardDeBuff.Add(Player, new Counter(20, 3f));
                        Player.CreateEffectHUD("Shield", "GuardDeBuff");
                    }
                    if (GuardDeBuff.TryGetValue(Player, out Counter? Guard))
                    {
                        Guard.Count += Perfect ? 1 : 2;
                        Player.SetEffectHUDValue("GuardDeBuff", Guard.Count.ToString());
                    }
                }

                if (Type == CombatHitType.Counter && Player.IsModWeapon(WeaponIDs.FamedSwordMuramasa))
                {
                    float Time = 3f * Player.GetStatMultiplier(TextFile.BuffDuration);
                    WeaponPatch.FamedSwordMuramasaTime[Player] = new Timer(Time);
                    Player.CreateEffectHUD("FamedSwordMuramasa", "FamedSwordMuramasa");
                }//村正

                // 原 OnBlockDamage 的通用效果：所有格挡/招架/闪避事件（仅玩家）
                if (Attacker != null)
                {
                    bool falg = Type == CombatHitType.Guard || Type == CombatHitType.Evade;
                    if (falg && Attacker.monsterType == EMonsterType.Boss && Damage.damage > 0)
                        AddBossRosion(Player);
                }
                if (Player.IsModWeaponUseNet(WeaponIDs.WinterSmithsDraftblade, WeaponIDs.SilenceofEverfrost, WeaponIDs.FragmentofNastrond))
                {
                    float Time = 6f * Player.GetStatMultiplier(TextFile.BuffDuration);
                    WeaponPatch.DraftbladeAttack[Player] = new Timer(Time, false);
                }
                if (ModTools.CostumeSkinUse(Player.Name, "Otter_3", false))
                {
                    float Time = 6f * Player.GetStatMultiplier(TextFile.BuffDuration);
                    StarSephiriaMod.Otter3_AddCrit[Player] = new Timer(Time);
                }
            }

            /// <summary>
            /// 任意 UnitAvatar 受击者的通用处理：只保留闪避反击（含同伴等非玩家单位）。
            /// </summary>
            internal static void OnCombatHit(DamageInstance Damage, int Type, UnitAvatar? Attacker, UnitAvatar? Victim)
            {
                if (Type != CombatHitType.Evade && Type != CombatHitType.DashEvade && Type != SpModHitTypes.SpecialEvade)
                    return;
                if (Victim is PlayerAvatar Player)
                {
                    if (Hard >= 4) Damage.damage *= 1.2f;
                }
                if (Victim is UnitAvatar EvadePlayer && Attacker is UnitAvatar NPC)
                {
                    float Value = EvadePlayer.GetStatMultiplier(ModText.StrikeBack);
                    float Value2 = EvadePlayer.GetStatMultiplier(TextFile.Evasion);
                    if (EvadePlayer.Leader != null)
                    {
                        float AddValue = EvadePlayer.Leader.GetStatMultiplier(ModText.CompanionStrikeBack);
                        Value += EvadePlayer.Leader.GetStatMultiplier(ModText.StrikeBack) * AddValue;
                        Value2 += EvadePlayer.Leader.GetStatMultiplier(TextFile.Evasion) * AddValue;
                    }
                    if (Value > 0 && !StrikeBackTime.ContainsKey(EvadePlayer))
                    {
                        float CounterDamage = Value * Value2;
                        string Id = "[Star's Sephiria Mod]Counterattack";
                        if (CounterDamage > 0)
                        {
                            var Dam = DamageInstance.GetDamage(EvadePlayer, Id, NPC.transform.position, 4294967295L, CounterDamage, EDamageType.Slice, EDamageFromType.DirectAttack, Vector2.zero, 0, 0f);
                            NPC.ApplyDamage(Dam);
                        }
                        StrikeBackTime[EvadePlayer] = new Timer(0.5f);
                    }
                }
            }

            private static void AddBossRosion(PlayerAvatar Player)
            {
                if (!RosionTime.ContainsKey(Player) || RosionTime.TryGetValue(Player, out float Time) && Time <= 0f)
                {
                    Player.AddOrphanedStatusInstance(StatusDatabase.CreateStatusEntity("CURRENT_ROSION/1"));
                    if (RosionList.Contains(Player)) Player.SetEffectHUDValue("CurrentRosion", Player.GetRosionStack().ToString());
                    RosionTime[Player] = 0.75f;
                }
            }

            private static void OnModifyAttack(UnitAvatar Target, DamageInstance Damage)
            {
                if (ModConfig.Instance.EnableWeaponModifier && Damage.id == "Laser" && Damage.elementalType == EDamageElementalType.Normal)
                {
                    Damage.elementalType = EDamageElementalType.Chaos;
                }
                if (Damage.origin is PlayerAvatar Player)
                {
                    if (Hard >= 4 && Target.monsterType != EMonsterType.Dummy) Damage.damage *= 0.8f;
                    if (Player.IsModWeapon(WeaponIDs.SolisImber))
                    {
                        if (Damage.id == "Ability_FlameSword")
                        {
                            Damage.damage *= Player.GetSpecialAttackMultiplier();
                            Damage.damage *= Player.GetStatMultiplier(TextFile.FinalWeaponDamage);
                        }
                    }
                    if (ModTools.CostumeSkinUse(Player.Name, "ForestCat_3"))
                    {
                        float Mult = Player.currentMoney / 400f;
                        Damage.damage *= 1f + Mult * 0.01f;
                    }
                    if (ModTools.CostumeSkinUse(Player.Name, "Bat_3"))
                    {
                        float Mult = Player.GetCustomStatUnsafe(TextFile.HpSteal) * 5f;
                        Damage.damage *= 1f + Mult * 0.01f;
                    }
                    if (ModTools.CostumeSkinUse(Player.Name, "RedHolyRabbit_3"))
                    {
                        float Mult = (Tools.GetMaxLife(Player) - Player.hp) / 5f;
                        Damage.damage *= 1f + Mult * 0.01f;
                    }
                    if (ModTools.CostumeSkinUse(Player.Name, "MandarinRabbit_3"))
                    {
                        Damage.damage *= 0.85f;
                    }
                    if (ModTools.CostumeSkinUse(Player.Name, "RedHolyRabbit_2"))
                    {
                        float Mult = (Player.MaxMp - Player.MP) / 20f;
                        Damage.damage *= 1f + Mult * 0.01f;
                    }
                    if (ModConfig.Instance.ModifyCharm)
                    {
                        if (Damage.id == "Debuff_Burn")
                        {
                            if (Player.GetCustomStatUnsafe(TextFile.BlueBurnChange) > 0)
                            {
                                if (UnityEngine.Random.Range(0, 100) <= 20)
                                    Target.ApplyDebuff(CombatManager.Instance.frostbiteDebuffPrefab, Player);
                            }
                        }
                    }
                }
                else if (Damage.origin is UnitAvatar Orig)
                {
                    if (Orig.Leader is PlayerAvatar Leader)
                    {
                        if (Hard >= 4 && Target.monsterType != EMonsterType.Dummy) Damage.damage *= 0.8f;
                        if (Leader.IsModWeapon(WeaponIDs.DarkVeil))
                        {
                            if (WeaponPatch.DarkVeilBuff.TryGetValue(Leader, out var Buff) && !Buff.IsEndBuff)
                            {
                                int Count = Buff.CurrentStack;
                                float AddDamage = Leader.GetCustomStatUnsafe(TextFile.PhysicalDamage) * 0.8f;
                                AddDamage *= Leader.GetBasicAttackMultiplier(IncludeWeaponDamage: true);

                                Damage.damage += AddDamage * Count;
                                WeaponPatch.DarkVeilBuff.Remove(Leader);
                                Buff.RequestEnd();
                            }
                        }
                    }
                }
            }

            private static void OnModifyAttack_AsLeader(UnitAvatar Follower, UnitAvatar Target, DamageInstance Damage)
            {
                if (Follower.Leader is PlayerAvatar Player)
                {
                    string TName = Follower.name.Replace("(Clone)", "");
                    if (TName == "SamuraiDemon")
                    {
                        if (Player.FollowersCount > 1)
                            Damage.damage *= 0.5f;
                    }
                    if (ModTools.CostumeSkinUse(Player.Name, "Mole_3", false))
                    {
                        string DamageId = "[Star's Sephiria Mod]KingsPower";
                        if (Damage.flag != DamageId && Damage.damage > 0)
                        {
                            float AddDamage = Player.GetCustomStatUnsafe(TextFile.TrueDamage) * 0.5f;
                            var Dam = DamageInstance.GetDamage(Follower, DamageId, Target.transform.position, 4294967295L, AddDamage, EDamageType.Slice, EDamageFromType.None, Vector2.zero, 0, 0f);
                            Dam.ignoreDefense = 100;
                            Dam.flag = DamageId;
                            Target.ApplyDamage(Dam);
                        }
                    }//鼹鼠3
                    if (ModTools.CostumeSkinUse(Player.Name, "Mole_2", false))
                    {
                        if (Player.FollowersCount <= 1)
                        {
                            Damage.damage *= 3f;
                        }
                    }//鼹鼠2 同伴攻击伤害乘算增加（仅当同伴数小于等于1时）
                }
            }

            [HarmonyPatch("OnStopServer")]
            [HarmonyPostfix]
            public static void OnStopServer_Postfix(UnitAvatar __instance)
            {
                __instance.OnAddedDebuffOnTarget -= OnAddBuff;
                __instance.OnAddedDebuff -= OnAddNewDebuff;
                __instance.OnAttackUnitBeforeOperation -= OnModifyAttack;
                if (__instance is PlayerAvatar HudPlayer)
                    PlayerAvatar_Patches.RemoveHudState(HudPlayer);
                SpModNetwork.RemoveHudCache(__instance);
            }

            [HarmonyPatch("Update")]
            [HarmonyPostfix]
            public static void Update_Postfix(UnitAvatar __instance)
            {
                if (!__instance.isServer)
                    return;

                __instance.UpdateModEffectTime(ref StrikeBackTime);
                PlayerAvatar? player = __instance as PlayerAvatar;
                if (player != null) return;

                if (EvilGuardianEffect.TryGetValue(__instance, out var Value))
                {
                    if (__instance.hp < __instance.MaxHp)
                    {
                        if (Value.Update(Time.deltaTime))
                        {
                            __instance.AddCustomStatUnsafe(TextFile.ReceivedDamageReduction, -2);
                        }
                        if (!Value.Active())
                            EvilGuardianEffect.Remove(__instance);
                    }
                }

                if (__instance.Leader is PlayerAvatar Leader)
                {
                    if (Leader.IsModWeapon(WeaponIDs.ColdAnger))
                    {
                        __instance.StartTempInvulnerable(0.5f);
                    }
                }

                int Hard = ModConfig.HardMode;
                if (Hard >= 2)
                {
                    if (!Br2RecoveryLife.ContainsKey(__instance))
                        Br2RecoveryLife.Add(__instance, new Timer(0.4f));
                    else if (Br2RecoveryLife[__instance].Update(Time.deltaTime))
                    {
                        if ((int)invulnerableCountField.GetValue(__instance) <= 0)
                        {
                            float Mult = 0.25f;
                            if (Hard >= 4) Mult *= 1.6f;
                            float AddMult = DungeonPatchs.HardModAddLife;
                            if (!ModConfig.BossRushMode) AddMult *= 1.5f;
                            __instance.HealPercent(Mult * AddMult);
                        }
                    }
                }
                if (__instance.GetCustomStatUnsafe(TextFile.ModAddCustomerIntensity) <= 0)
                {
                    string TName = __instance.name.Replace("(Clone)", "");
                    if (__instance.monsterType != EMonsterType.Dummy)
                    {
                        if (Hard > 0)
                        {
                            float AddMult = DungeonPatchs.HardModAddLife;
                            if (!ModConfig.BossRushMode) AddMult *= 1.5f;
                            if (TName != "QQBoss" && TName != "QQQBoss")
                            {
                                AddMult *= 1.6f;
                            }
                            __instance.AddMaxHp(__instance.MaxHp * AddMult);
                        }
                        if (__instance.monsterType == EMonsterType.Boss)
                        {
                            if (ModConfig.EvilGuardian)
                            {
                                __instance.AddCustomStatUnsafe(TextFile.ReceivedDamageReduction, 40);
                                EvilGuardianEffect[__instance] = new CountingTimer(20, 1f);
                            }
                        }
                        if (TName == "WeaselKnight")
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
                                        __instance.Inventory.AddItem(new ItemMetadata(ItemDatabase.GenerateInstanceID(new Random(__instance.randomID)),
                                            ItemDatabase.FindItemById(ModItem.id), 1));
                                        break;
                                }
                            }
                        }
                        if (Hard >= 1)
                        {
                            int Cout = 0;
                            while (__instance.protectionPoint > 0)
                            {
                                __instance.NetworkprotectionPoint -= 1;
                                Cout += 1;
                            }
                            if (Cout > 0)
                            {
                                float AddMult = DungeonPatchs.HardModAddLife;
                                if (!ModConfig.BossRushMode) AddMult *= 1.5f;
                                float Mult = 1f + AddMult;
                                __instance.AddMaxHp(250 * Cout * Mult * Hard);
                                __instance.HealPercent(100f);
                            }
                        }
                    }
                    else __instance.AddMaxHp(float.MaxValue * 0.1f);
                    __instance.AddCustomStatUnsafe(TextFile.ModAddCustomerIntensity, 1);
                }//通用怪物属性加成
                else if (__instance.GetCustomStatUnsafe(TextFile.ModAddCustomerIntensity) <= 1)
                {
                    if (ModConfig.ExtremeSimulation)
                    {
                        float Add = __instance.GetCustomStatUnsafe(TextFile.DamageReduction) * 0.02f;
                        if (Add > 0f)
                        {
                            __instance.AddMaxHp(__instance.MaxHp * Mathf.Pow(Add, 2));
                            if (__instance.isServer) __instance.HealPercent(100f);
                        }
                    }
                    __instance.AddCustomStatUnsafe(TextFile.ModAddCustomerIntensity, 1);
                }// 极限模拟战属性
                else if (__instance.GetCustomStatUnsafe(TextFile.ModAddCustomerIntensity) <= 2)
                {
                    if (__instance.monsterType != EMonsterType.Dummy)
                    {
                        string TName = __instance.name.Replace("(Clone)", "");
                        int EternalReincarnation = DungeonPatchs.NumberofReincarnations;
                        if (EternalReincarnation > 0 && !NoNpcER.Contains(TName))
                        {
                            __instance.NetworkmaxHp = SpModTools.CalculateValue(__instance.MaxHp, 5f);
                            __instance.HealPercent(100f);
                            __instance.AddCustomStatUnsafe(TextFile.AllDamageBonus, 10.IntMult(Mathf.Pow(EternalReincarnation, 4)));
                            __instance.AddCustomStat(ECustomStat.DamageReduction, 78 * EternalReincarnation);
                        }
                    }
                    __instance.AddCustomStatUnsafe(TextFile.ModAddCustomerIntensity, 1);
                }// 轮回属性加成
                else if (__instance.GetCustomStatUnsafe(TextFile.ModAddCustomerIntensity) <= 3)
                {
                    string TName = __instance.name.Replace("(Clone)", "");
                    if (__instance.monsterType != EMonsterType.Dummy)
                    {
                        if (TName == "Askard_Chapter2")
                        {
                            float Mult = 0.2f;
                            if (Hard >= 4) Mult = 0.4f;
                            __instance.AddMaxHp(__instance.MaxHp * Mult);
                            if (__instance.isServer) __instance.HealPercent(100f);
                        }
                        if (TName == "MoleElite_Boss")
                        {
                            __instance.AddMaxHp(__instance.MaxHp);
                            if (__instance.isServer) __instance.HealPercent(100f);
                        }
                        if (TName == "ArmadilloGolem" && Hard > 0)
                        {
                            float LifeMult = 1.5f;
                            if (Hard >= 4) LifeMult = 2f;
                            __instance.AddMaxHp(__instance.MaxHp * LifeMult);
                            if (__instance.isServer) __instance.HealPercent(100f);
                        }
                        if (TName == "StoneOink" && Hard > 0)
                        {
                            __instance.AddMaxHp(__instance.MaxHp * Hard);
                            if (__instance.isServer) __instance.HealPercent(100f);

                            __instance.AddCustomStatUnsafe(TextFile.DamageReduction, Hard * 20);
                        }
                        if (TName == "QQBossPowerCrystal2" && Hard >= 2)
                        {
                            float Add = 0.1f * QQBoss.CrystalStack;
                            __instance.AddMaxHp(__instance.MaxHp * Add);
                            __instance.HealPercent(100f);
                        }
                    }
                    __instance.AddCustomStatUnsafe(TextFile.ModAddCustomerIntensity, 1);

                    if (DungeonPatchs.NumberofReincarnations > 0) TName += $"(轮回{DungeonPatchs.NumberofReincarnations})";
                    DungeonManager.Instance.hardModeEnvironment.TryGetValue("FEROCIOUSCLAWS", out int V);
                    (string, float, int, int) Date = (TName, __instance.NetworkmaxHp, __instance.Networkattack.IntMult(1f + V * 0.01f), __instance.GetCustomStat(ECustomStat.DamageReduction));
                    if (!Monster.Contains(Date))
                    {
                        Monster.Add(Date);
                    }
                }//独立怪物属性加成
            }

            [HarmonyPatch("GetEvasionChancePercent")]
            [HarmonyPrefix]
            public static bool GetEvasionChancePercent_Prefix(UnitAvatar __instance, ref float __result)
            {
                if (!ModConfig.Instance.ModifyEvasionFormula)
                {
                    return true;
                }
                float Value = __instance.GetStatPercent(TextFile.Evasion);
                if (__instance.Leader != null)
                {
                    Value += __instance.GetStatPercent(TextFile.Evasion) * __instance.GetStatPercent(ModText.CompanionStrikeBack);
                }
                if (Value <= 0)
                {
                    __result = 0;
                    return false;
                }

                Value = 1f - 65f / (Value + 65f);
                Value *= __instance.GetStatMultiplier(TextFile.EvasionRateReduction);
                __result = Value * 100f;
                return false;
            }

            [HarmonyPatch("GetDamageReduction")]
            [HarmonyPrefix]
            public static bool GetDamageReduction_Prefix(float damage, int defense, ref float __result)
            {
                if (!ModConfig.Instance.ModifyDefenseFormula) return true;
                if (defense < 0) return true;
                __result = damage * (1 - 65f / (defense + 65f));
                return false;
            }

            [HarmonyPatch("ApplyDebuff")]
            [HarmonyPrefix]
            public static bool ApplyDebuff_Prefix(UnitAvatar __instance)
            {
                if ((int)invulnerableCountField.GetValue(__instance) > 0) return false;
                return true;
            }

            [HarmonyPatch("CreateHPBar")]
            [HarmonyPrefix]
            public static bool CreateHPBar_Prefix(UnitAvatar __instance)
            {
                if (__instance.Leader is PlayerAvatar)
                {
                    return false;
                }
                return true;
            }

            [HarmonyPatch("HookLeaderValue")]
            [HarmonyPostfix]
            public static void HookLeaderValue_Postfix(UnitAvatar __instance, UnitAvatar newValue)
            {
                if (newValue is PlayerAvatar && __instance.HPBar != null)
                {
                    Object.Destroy(__instance.HPBar.gameObject);
                }
            }

            [HarmonyPatch("Heal", [typeof(float), typeof(bool), typeof(bool)])]
            [HarmonyPrefix]
            public static bool Heal_Prefix(UnitAvatar __instance, float amount, bool allowOverHeal, bool ignorePenalty)
            {
                if (PollutedBloodRecovery.TryGetValue(__instance, out var Data))
                {
                    if (Data.NoHPUp) return false;
                }
                return true;
            }

            [HarmonyPatch("HealPercent", [typeof(float), typeof(bool), typeof(bool)])]
            [HarmonyPrefix]
            public static bool HealPercent_Prefix(UnitAvatar __instance, float percent, bool preventOverHeal, bool ignorePenalty)
            {
                if (PollutedBloodRecovery.TryGetValue(__instance, out var Data))
                {
                    if (Data.NoHPUp) return false;
                }
                return true;
            }

            [HarmonyPatch("LocalSetHP")]
            [HarmonyPostfix]
            static void LocalSetHP_Postfix(UnitAvatar __instance, float amount)
            {
                if (!ModConfig.PollutedBlood) return;

                if (PollutedBloodRecovery.TryGetValue(__instance, out var Data))
                {
                    PollutedBloodData PBD = Data;
                    PBD.CurrentHP = amount;
                }
            }

            [HarmonyPatch("LocalStartBattle")]
            [HarmonyPostfix]
            static void LocalStartBattle_Postfix(UnitAvatar __instance)
            {
                if (__instance.IsInBattle)
                {
                    if (RosionList.Contains(__instance))
                        __instance.SetEffectHUDValue("CurrentRosion", __instance.GetRosionStack().ToString());
                }
            }

            [HarmonyPatch("Die")]
            [HarmonyPostfix]
            static void Die_Postfix(UnitAvatar __instance)
            {
                if (!__instance.isServer) return;
                Br2RecoveryLife.SafeRemove(__instance);
            }

            private static bool DpsRearmPending = false;

            /// <summary>工具库 BOSS 战开始事件：为无伤挑战武装记录，并开启 DPS 统计。</summary>
            public static void OnBossBattleStart(BossSpawner Spawner, UnitAvatar? Boss, string BossName)
            {
                if (PlayerSpawner.MultiplayerList.Count <= 1)
                {
                    PlayerAvatar? Player = PlayerSpawner.MultiplayerList.Count > 0 ? PlayerSpawner.MultiplayerList[0].PlayerAvatar : null;
                    if (Player != null) ArmNoHit(Player);
                }

                if (!ModConfig.Instance.EnableDamageStatistics) return;
                if (UseDPS)
                {
                    if (!DpsRearmPending && DungeonManager.Instance != null)
                    {
                        DpsRearmPending = true;
                        DungeonManager.Instance.StartCoroutine(RearmDps());
                    }
                }
                else
                {
                    UseDPS = true;
                }
            }

            private static IEnumerator RearmDps()
            {
                while (UseDPS)
                {
                    if (!ModConfig.Instance.EnableDamageStatistics)
                    {
                        DPSData.Clear();
                        UseDPS = false;
                        break;
                    }
                    yield return null;
                }
                if (ModConfig.Instance.EnableDamageStatistics) UseDPS = true;
                DpsRearmPending = false;
            }

            public static void OnBossDefeated(BossSpawner Spawner, UnitAvatar Boss, string TargetName)
            {
                if (ModConfig.BossRushMode)
                    DungeonPatchs.NotifySpawnerBossDefeated(Spawner);

                if (!DefeatBoss.Contains(TargetName))
                {
                    if (TargetName == "RootDemonPart_Point" || TargetName == "RootDemonPart_Laser" || TargetName == "RootDemonPart_Line")
                    {
                        DefeatBoss.Add(TargetName);
                        return;
                    }

                    DungeonPatchs.HardModAddLife += 0.06f + 0.02f * ModConfig.HardMode;
                    StarSephiriaMod.LogInfoDungeon($"怪物血量加成{DungeonPatchs.HardModAddLife}");

                    DefeatBoss.Add(TargetName);
                }

                if (TargetName == "QQQBoss")
                {
                    if (ModConfig.InfiniteMode)
                    {
                        if (HandledQQQBoss == Boss) return;
                        HandledQQQBoss = Boss;

                        int ReincarnationsCount = 0;
                        bool ReincarnationAdvanced = false;
                        foreach (PlayerSpawner PlayerList in PlayerSpawner.MultiplayerList)
                        {
                            PlayerAvatar TargetPlayer = PlayerList.PlayerAvatar;
                            foreach (string Falg in TargetPlayer.savableParameters.ToList())
                            {
                                if (Falg.StartsWith("HaveTraded/"))
                                    TargetPlayer.savableParameters.Remove(Falg);
                            }
                            if (TargetPlayer.isServer) TargetPlayer.HealPercent(60f);
                            if (ModConfig.BossRushMode)
                            {
                                StatusInstance statusInstance = StatusDatabase.CreateStatusEntity("INVENTORY_SLOT/10");
                                TargetPlayer.AddOrphanedStatusInstance(statusInstance);
                            }
                            if (ReincarnationsCount <= 0)
                            {
                                ReincarnationsCount += 1;
                                ReincarnationAdvanced = true;
                                DungeonPatchs.NumberofReincarnations += 1;
                                DungeonManager.Instance.Chat(TargetPlayer, "[Star's Sephiria Mod]", $"{Tools.GetLocalization("Instruction_InfiniteMode")}{DungeonPatchs.NumberofReincarnations}");
                                DungeonPatchs.InitializationModGameData("New");
                            }
                        }
                        if (ReincarnationAdvanced)
                        {
                            if (UIManager.Instance != null)
                                UIManager.Instance.SetAllowGiveUp(true);

                            DungeonManager CurrenDungeon = DungeonManager.Instance;
                            if (CurrenDungeon != null)
                            {
                                DungeonPatchs.ResetStageData(CurrenDungeon);
                                CurrenDungeon.LoadStageAndMove("Moleland");
                            }
                        }
                    }
                }
            }

            /// <summary>工具库金钱花费事件：处理 SPMod 的“消耗叶子返还”。</summary>
            public static void HandleMoneySpent(UnitAvatar __instance, int Down)
            {
                if (__instance.GetCustomStatUnsafe(ModText.ReturnCoin) <= 0) return;
                float DownValue = Down * 0.4f;
                DownValue *= __instance.GetStatMultiplier(TextFile.MoneyDrop);
                __instance.StartCoroutine(AddReturnCoin(__instance, (int)DownValue));
            }

            /// <summary>工具库金钱获得事件：GoldObtained 已由工具库累计，这里只处理 CoinToExp。</summary>
            public static void HandleMoneyGained(UnitAvatar __instance, int Add)
            {
                UseCoinToExp(__instance, Add);
            }

            static IEnumerator AddReturnCoin(UnitAvatar Player, int AddValue)
            {
                yield return null; // 等一帧
                Player.AddMoney(AddValue);
                CommonStats.AddGoldObtained(Player, AddValue);
                UseCoinToExp(Player, AddValue);
                Player.TargetSendCustomMessage(Player.connectionToClient, "TradeMoneyAdded/" + AddValue.ToString() + "/ReturnGold");
                Player.AddCustomStatUnsafe(ModText.ReturnCoin, -1);
            }

            private static void UseCoinToExp(UnitAvatar Player, int Value)
            {
                if (Player.GetCustomStatUnsafe(ModText.CoinToExp) > 0)
                {
                    if (Player.TryGetComponent<LevelController>(out var Level))
                    {
                        float AddValue = Value * 0.5f * Player.GetStatMultiplier(TextFile.EXPDrop);
                        Level.AddExp((int)AddValue);
                    }
                }
            }

            [HarmonyPatch("ServerSellToShop")]
            [HarmonyPrefix]
            static bool ServerSellToShop_Prefix(UnitAvatar __instance, UnitAvatar shop, GridInventory safe, sbyte x, sbyte y)
            {
                if (!NetworkServer.active) return true;
                if (!ModConfig.Instance.ModifyMerchant) return true;
                NewItemOwnInstance TargetItem = __instance.Inventory.FindItem(x, y);
                if (TargetItem != null)
                {
                    int Price = ItemDatabase.GetItemSellPrice(TargetItem.Entity, shop.GetCustomStat(ECustomStat.Negotiation), __instance.GetCustomStat(ECustomStat.Negotiation));
                    shop.SubMoney(Price);
                    __instance.AddMoney(Price);
                    int instanceID = TargetItem.InstanceID;
                    __instance.Inventory.DecreaseItemQuantity(x, y, 1);
                    if (DungeonManager.Instance) DungeonManager.Instance.UnboundOnServer(instanceID);
                }
                return false;
            }

            [HarmonyPatch("ServerSellSubBagItemToShop")]
            [HarmonyPrefix]
            static bool ServerSellSubBagItemToShop_Prefix(UnitAvatar __instance, UnitAvatar shop, GridInventory safe, sbyte subBagX)
            {
                if (!NetworkServer.active) return true;
                if (!ModConfig.Instance.ModifyMerchant) return true;
                if (!__instance.Inventory.subBagMatrix.TryGetValue(subBagX, out var value)) return true;
                ItemEntity itemEntity = ItemDatabase.FindItemById(value.entityID);
                if (itemEntity != null)
                {
                    int itemSellPrice = ItemDatabase.GetItemSellPrice(itemEntity, shop.GetCustomStat(ECustomStat.Negotiation), __instance.GetCustomStat(ECustomStat.Negotiation));
                    shop.SubMoney(itemSellPrice);
                    __instance.AddMoney(itemSellPrice);
                    __instance.Inventory.ServerDecreaseSubBagItemQuantity(subBagX, 1);
                    if (DungeonManager.Instance) DungeonManager.Instance.UnboundOnServer(value.instanceID);
                }
                return false;
            }

        }

        public static IEnumerator DeleteUnintentionalItems(PlayerAvatar Player)
        {
            yield return new WaitForSeconds(0.5f);
            if (ModConfig.Instance.ModifyCharm)
            {
                ToolBoxContent.RemoveHiddenUnlocks(Player);
            }
            if (ModConfig.Instance.EnableCostumeModifier)
            {
                using (new GridInventory.Permission(Player.Inventory))
                {
                    int Count = 0;
                    int MaxCount = 0;
                    if (ModTools.CostumeSkinUse(Player.Name, "Fox_2", false) || ModTools.CostumeSkinUse(Player.Name, "Skeleton_2", false))
                        MaxCount += 1;
                    foreach (StoneTablet Tablet in Player.Inventory.stoneTablets.Values.ToList())
                    {
                        var Item = Player.Inventory.FindItem(Tablet.xIdx, Tablet.yIdx);
                        if (Item == null || Item.Entity == null) continue;
                        if (Item.Entity.id == 12000 || Item.Entity.id == 2099)
                        {
                            if (Count < MaxCount)
                                Count += 1;
                            else
                                Player.Inventory.ForceRemoveItem(Tablet.xIdx, Tablet.yIdx);
                        }
                    }
                }
            }
        }

        [HarmonyPatch(typeof(DamageDummy))]
        public static class DamageDummy_Patches
        {
            [HarmonyPatch("Update")]
            [HarmonyPostfix]
            static void Update_Postfix(DamageDummy __instance)
            {
                if (__instance.isServer && __instance.hp < __instance.MaxHp) __instance.HealPercent(100f);
                __instance.stunImmunity = 1;

                if (!ModConfig.Instance.ModifyDummyDamage) return;
                if (!AttackTimers.TryGetValue(__instance, out float Remaining))
                {
                    AttackTimers[__instance] = 0f;
                }
                else if (Remaining <= 0f)
                {
                    CheckCollision(__instance);
                    AttackTimers[__instance] = 1f;
                }
                else
                {
                    AttackTimers[__instance] = Remaining - Time.deltaTime;
                }
            }

            private static void CheckCollision(DamageDummy Dummy)
            {
                Collider2D[] hits = Physics2D.OverlapCircleAll((Vector2)Dummy.transform.position, 2f);

                foreach (Collider2D col in hits)
                {
                    if (col.transform == Dummy.transform || col.transform.IsChildOf(Dummy.transform))
                        continue;

                    Hitbox hitbox = col.GetComponent<Hitbox>();
                    if (hitbox == null) continue;

                    CombatBehaviour combat = hitbox.GetCombatBehaviour(0);
                    if (combat == null) continue;
                    if (combat is PlayerAvatar Player)
                    {
                        DamageInstance damage = DamageInstance.GetDamage(Dummy, "[Star's Sephiria Mod]傀儡触发", Player.transform.position, Player.GetHostileFactionLayers(EDamageFromType.None), 0, EDamageType.Slice, EDamageFromType.None, Vector2.zero, 0, 0f);
                        var Field = OnEvadeField;
                        if (Field != null)
                        {
                            var Action = (Action<DamageInstance>)Field.GetValue(Player);
                            Action?.Invoke(damage);
                        }
                        Field = OnCounterField;
                        if (Field != null)
                        {
                            var Action = (Action<DamageInstance>)Field.GetValue(Player);
                            Action?.Invoke(damage);
                        }
                        Field = OnParryField;
                        if (Field != null)
                        {
                            var Action = (Action<DamageInstance>)Field.GetValue(Player);
                            Action?.Invoke(damage);
                        }
                        Field = OnGuardSucceededField;
                        if (Field != null)
                        {
                            var Action = (Action<DamageInstance, bool>)Field.GetValue(Player);
                            Action?.Invoke(damage, true);
                        }
                    }
                }
            }
        }

        [HarmonyPatch(typeof(PlayerAvatar))]
        public static class PlayerAvatar_Patches
        {
            private static readonly Dictionary<PlayerAvatar, float> NextHudSend = [];

            public static void RemoveHudState(PlayerAvatar Player)
            {
                if (Player != null) NextHudSend.Remove(Player);
            }

            public static void ResetHudState()
            {
                NextHudSend.Clear();
            }

            [HarmonyPatch("Update")]
            [HarmonyPostfix]
            static void Update_Postfix(PlayerAvatar __instance)
            {
                if (UseHolyRabbitEffect.Count > 0)
                {
                    DungeonManager.Instance.StartCoroutine(HolyRabbitEffect(UseHolyRabbitEffect[0]));
                    UseHolyRabbitEffect.RemoveAt(0);
                }

                if (!__instance.isServer) return;

                if (ModConfig.HardMode >= 3 && __instance.isInDungeon > 0)
                {
                    if (RosionList.Add(__instance))
                    {
                        __instance.CreateEffectHUD("Rosion", "CurrentRosion");
                    }
                }
                else if (RosionList.Remove(__instance))
                {
                    __instance.DestroyEffectHUD("CurrentRosion");
                }

                foreach (CloudAttackData Cloud in ModCloudAttack)
                {
                    if (Cloud.Player != __instance) continue;
                    if (!Cloud.StartAttack)
                    {
                        if (__instance.GetComboEffect<ComboEffect_DarkCloud>(TextFile.Combo_DarkCloud) is ComboEffect_DarkCloud DarkCloud)
                        {
                            __instance.StartCoroutine(Cloud.UpdateCloudAttack(DarkCloud));
                            Cloud.StartAttack = true;
                        }
                    }
                }

                UpdateMaxDimensionPocket(__instance);

                UpdateMaxPassivePoint(__instance);

                UpdateDPS(__instance);

                UpdateNoHit(__instance);

                UpdatePollutedBlood(__instance);

                if (StarSephiriaMod.BrownRabbit2Hit.TryGetValue(__instance.Name, out Timer time))
                {
                    if (__instance.IsInBattle)
                    {
                        if (time.Update(Time.deltaTime))
                        {
                            DamageInstance damage = DamageInstance.GetDamage(null, "[Star's Sephiria Mod]被动受伤", __instance.transform.position, __instance.GetHostileFactionLayers(EDamageFromType.None), 1, EDamageType.Slice, EDamageFromType.None, Vector2.zero, 0, 0f);
                            var Field = OnEvadeField;
                            if (Field != null)
                            {
                                var Action = (Action<DamageInstance>)Field.GetValue(__instance);
                                Action?.Invoke(damage);
                            }
                            Field = OnCounterField;
                            if (Field != null)
                            {
                                var Action = (Action<DamageInstance>)Field.GetValue(__instance);
                                Action?.Invoke(damage);
                            }
                            Field = OnParryField;
                            if (Field != null)
                            {
                                var Action = (Action<DamageInstance>)Field.GetValue(__instance);
                                Action?.Invoke(damage);
                            }
                            Field = OnGuardSucceededField;
                            if (Field != null)
                            {
                                var Action = (Action<DamageInstance, bool>)Field.GetValue(__instance);
                                Action?.Invoke(damage, true);
                            }
                            StarSephiriaMod.BrownRabbit2Hit[__instance.Name] = new Timer(6f);
                        }
                    }
                }
                else if (ModTools.CostumeSkinUse(__instance.Name, "BrownRabbit_2"))
                {
                    StarSephiriaMod.BrownRabbit2Hit.Add(__instance.Name, new Timer(6f));
                }

                if (WeaponPatch.RuadhsleaSpearTime.TryGetValue(__instance, out Timer tim3))
                {
                    if (tim3.Update(Time.deltaTime))
                    {
                        WeaponPatch.RuadhsleaSpearBuff[__instance] = 0;
                    }
                }

                __instance.UpdateModEffectTime(ref WeaponPatch.InvincibleSpecialAttackCD);
                __instance.UpdateModEffectTime(ref WeaponPatch.DraftbladeAttack);
                __instance.UpdateModEffectTime(ref StarSephiriaMod.Otter3_AddCrit);
                __instance.UpdateModEffectTime(ref SolisImberEffect);
                __instance.UpdateModEffectTime(ref WeaponPatch.LightningsWrathTime);
                __instance.UpdateModEffectTime(ref WeaponPatch.FiaolasJudgmentStaffBuff);
                __instance.UpdateModEffectTime(ref WeaponPatch.GlacialBladeEffect);
                __instance.UpdateModEffectTime(ref WeaponPatch.FamedSwordMuramasaTime, Effect =>
                {
                    float Ratio = WeaponPatch.FamedSwordMuramasaTime[Effect].Ratio;
                    Effect.SetEffectHUDFillAmount("FamedSwordMuramasa", 1f - Ratio);
                }, End =>
                {
                    End.DestroyEffectHUD("FamedSwordMuramasa");
                });
                __instance.UpdateModEffectTime(ref WeaponPatch.LightningsWrathEffect2, Effect =>
                {
                    float Ratio = WeaponPatch.LightningsWrathEffect2[Effect].Ratio;
                    Effect.SetEffectHUDFillAmount("LightningsWrath_ThunderBeast", 1f - Ratio);
                }, End =>
                {
                    End.DestroyEffectHUD("LightningsWrath_ThunderBeast");
                });

                if (WeaponPatch.YuisShortDaggerEffect.TryGetValue(__instance, out var YSDEffect))
                {
                    __instance.UpdateModEffectTime(ref YSDEffect.EffectTimer, Effect =>
                    {
                        float Ratio = YSDEffect.EffectTimer.Ratio;
                        Effect.SetEffectHUDFillAmount("YuisShortDagger_EnchantedBlade", 1f - Ratio);
                    }, End =>
                    {
                        WeaponPatch.YuisShortDaggerEffect.SafeRemove(__instance);
                        End.DestroyEffectHUD("YuisShortDagger_EnchantedBlade");
                    });
                }

                if (GuardDeBuff.TryGetValue(__instance, out Counter GuardCount))
                {
                    bool Expired = GuardCount.Update(Time.deltaTime, out bool Take);
                    if (Expired || Take)
                    {
                        if (Take) UpdateGuardBroken(__instance);
                        GuardDeBuff.Remove(__instance);
                        __instance.DestroyEffectHUD("GuardDeBuff");
                    }
                    else
                    {
                        __instance.SetEffectHUDFillAmount("GuardDeBuff", 1f - GuardCount.UseTimer.Ratio);
                    }
                }

                if (RosionTime.ContainsKey(__instance))
                {
                    RosionTime[__instance] -= Time.deltaTime;
                }

                if (NetworkServer.active)
                {
                    float Now = Time.time;
                    if (!NextHudSend.TryGetValue(__instance, out float Next) || Now >= Next)
                    {
                        NextHudSend[__instance] = Now + 0.1f;
                        SpModNetwork.SendWeaponHud(__instance);
                    }
                }
            }

            public static FieldInfo isAvailableGuardField = AccessTools.Field(typeof(UnitAvatar), "isAvailableGuard");
            public static FieldInfo guardAvailabilityRestoreTimerField = AccessTools.Field(typeof(UnitAvatar), "guardAvailabilityRestoreTimer");
            public static void UpdateGuardBroken(UnitAvatar __instance)
            {
                if (isAvailableGuardField == null || guardAvailabilityRestoreTimerField == null) return;

                isAvailableGuardField.SetValue(__instance, false);
                Timer RestoreTime = (Timer)guardAvailabilityRestoreTimerField.GetValue(__instance);
                RestoreTime.SetTimer(0f);
                guardAvailabilityRestoreTimerField.SetValue(__instance, RestoreTime);
                __instance.CreateEffectHUD("GUARDBREAK", "GuardBreak");
                if (__instance.guardBreakFxPrefab != null)
                {
                    SpriteFx spriteFx = SpriteFx.Pool.Spawn(__instance.guardBreakFxPrefab, __instance.transform.position, null);
                    if (spriteFx)
                    {
                        spriteFx.SetBodyYPos(__instance.TopdownActor ? __instance.TopdownActor.CenterYPos : 0f);
                    }
                }
                __instance.guardBreakSoundEvent?.Play();
                __instance.StartTempInvulnerable(0.5f);
                __instance.InactivateGuard();
            }

            private static readonly List<PlayerAvatar> UseHolyRabbitEffect = [];

            private static void QueueHolyRabbitEffect(PlayerAvatar Owner, PlayerAvatar Patient)
            {
                if (!ModTools.CostumeSkinUse(Owner.Name, "HolyRabbit_2", false)) return;
                if (!UseHolyRabbitEffect.Contains(Owner))
                    UseHolyRabbitEffect.Add(Owner);
                if (!UseHolyRabbitEffect.Contains(Patient))
                    UseHolyRabbitEffect.Add(Patient);
            }

            [HarmonyPatch("ReviveAnotherPlayer")]
            [HarmonyPostfix]
            static void ReviveAnotherPlayer_Postfix(PlayerAvatar __instance, PlayerAvatar patient)
            {
                QueueHolyRabbitEffect(__instance, patient);
            }

            [HarmonyPatch("UserCode_CmdReviveAnotherPlayer__PlayerAvatar")]
            [HarmonyPostfix]
            static void UserCode_CmdReviveAnotherPlayer__PlayerAvatar_Postfix(PlayerAvatar __instance, PlayerAvatar patient)
            {
                QueueHolyRabbitEffect(__instance, patient);
            }

            private static IEnumerator HolyRabbitEffect(PlayerAvatar Player)
            {
                if (!Player.isServer) yield break;
                for (int i = 0; i < 25; i++)
                {
                    yield return new WaitForSeconds(0.4f);
                    Player.Heal(1);
                }
                yield break;
            }

            private static readonly FieldInfo costumeStatsField = AccessTools.Field(typeof(PlayerAvatar), "costumeStats");
            private static readonly FieldInfo costumeStartingItemInstanceIDsField = AccessTools.Field(typeof(PlayerAvatar), "costumeStartingItemInstanceIDs");
            private static readonly FieldInfo weaponControllerField = AccessTools.Field(typeof(PlayerAvatar), "weaponController");

            [HarmonyPatch("UpdateCostumeData")]
            [HarmonyPrefix]
            static bool UpdateCostumeData_Prefix(PlayerAvatar __instance, string costumeID, bool fromRuntime)
            {
                if (!ModConfig.Instance.EnableCostumeModifier) return true;
                try
                {
                    if (!UseCostomEffect.TryGetValue(__instance.Name, out bool useEffect) || !useEffect)
                    {
                        return false;
                    }

                    if (costumeStatsField == null || costumeStartingItemInstanceIDsField == null || weaponControllerField == null)
                    {
                        StarSephiriaMod.LogError("[PlayerAvatar][UpdateCostumeData]字段反射失败");
                        return true; // 执行原方法
                    }
                    // 获取字段值
                    WeaponControllerSimple? weaponController = (WeaponControllerSimple)weaponControllerField.GetValue(__instance);
                    List<StatusInstance> costumeStats = (List<StatusInstance>)costumeStatsField.GetValue(__instance);
                    List<int> costumeStartingItemInstanceIDs = (List<int>)costumeStartingItemInstanceIDsField.GetValue(__instance);

                    if (__instance.isServer)
                    {
                        foreach (StatusInstance statusInstance in costumeStats)
                        {
                            if (statusInstance != null)
                            {
                                statusInstance.RemoveStatus();
                                statusInstance.ClearTarget();
                            }
                        }
                        costumeStats.Clear();
                        costumeStatsField.SetValue(__instance, costumeStats);

                        using (new GridInventory.Permission(__instance.Inventory))
                        {
                            foreach (int Item in costumeStartingItemInstanceIDs)
                            {
                                __instance.Inventory.RemoveStartingItem(Item);
                            }
                            costumeStartingItemInstanceIDs.Clear();
                            if (__instance.NetworkcurrentCostumeEquipEffect)
                            {
                                __instance.NetworkcurrentCostumeEquipEffect.Remove();
                                __instance.NetworkcurrentCostumeEquipEffect.UnequipServer();
                                Object.Destroy(__instance.NetworkcurrentCostumeEquipEffect.gameObject);
                                __instance.NetworkcurrentCostumeEquipEffect = null;
                            }
                        }
                    }

                    // 2. 查找服装
                    CostumeEntity costumeEntity = CostumeDatabase.FindCostumeByID(costumeID);
                    if (costumeEntity == null)
                    {
                        StarSephiriaMod.LogError($"找不到服装: {costumeID}");
                        return true;
                    }
                    weaponController.onlyCanUseDefaultWeapon = costumeEntity.onlyCanUseDefaultWeapon;

                    StarSephiriaMod.LogInfoCostume($"玩家：{__instance.Name}");
                    StarSephiriaMod.LogInfoCostume($"—穿戴服装：{costumeEntity.aName} ID:{costumeID} ");
                    if (__instance.isServer)
                    {
                        string[] stats = costumeEntity.stats;
                        ItemEntity[] item = costumeEntity.startingItems;
                        bool UseEffect = true;
                        StarSephiriaMod.ModifiedCostume(__instance.Name, ref stats, ref item, ref UseEffect);
                        foreach (string UseStats in stats)
                        {
                            StarSephiriaMod.LogInfoCostume($"—服装属性：{UseStats}");
                            StatusInstance statusInstance = StatusDatabase.CreateStatusEntity(UseStats);
                            if (statusInstance != null)
                            {
                                statusInstance.SetTarget(__instance);
                                statusInstance.ApplyStatus(fromRuntime);
                                costumeStats.Add(statusInstance);
                            }
                        }

                        List<int> NewStartingItem = [];
                        foreach (ItemEntity itemEntity in item)
                        {
                            if (itemEntity && NewStartingItem.Count <= 0)
                            {
                                ItemMetadata itemMetadata = new(-1, itemEntity.id, 1);
                                int itemInstanceId = __instance.Inventory.AddStartingItem(itemMetadata, __instance.spawner.currentPlayerIdx);
                                StarSephiriaMod.LogInfoCostume($"—服装初始物品：{itemEntity.Name} ID:{itemEntity.id} 序列号:{itemInstanceId} ");
                                NewStartingItem.Add(itemInstanceId);
                            }
                        }
                        costumeStatsField.SetValue(__instance, costumeStats);
                        costumeStartingItemInstanceIDsField.SetValue(__instance, NewStartingItem);
                        if (costumeEntity.networkEffectPrefab && UseEffect)
                        {
                            GameObject obj = Object.Instantiate(costumeEntity.networkEffectPrefab, __instance.transform);
                            NetworkServer.Spawn(obj, __instance.gameObject);
                            if (obj.TryGetComponent<CostumeEquipEffect>(out var component))
                            {
                                __instance.NetworkcurrentCostumeEquipEffect = component;
                                __instance.NetworkcurrentCostumeEquipEffect.EquipServer(__instance);
                                __instance.NetworkcurrentCostumeEquipEffect.Apply();
                            }
                            else
                            {
                                Debug.LogError($"[CostumeEquipEffect]找不到组件: {costumeEntity.networkEffectPrefab}");
                            }
                        }
                        __instance.StartCoroutine(DeleteUnintentionalItems(__instance));
                    }
                    UseCostomEffect[__instance.Name] = false;
                    var Field = OnCostumeChangedClientsideField;
                    if (Field != null)
                    {
                        var Action = (Action<string>)Field.GetValue(__instance);
                        Action?.Invoke(costumeID);
                    }
                    return false;
                }
                catch (Exception ex)
                {
                    StarSephiriaMod.LogError($"[PlayerAvatar][UpdateCostumeData]重写失败: {ex.Message}\n{ex.StackTrace}");
                    return true;
                }
            }

            [HarmonyPatch("EquipCostume")]
            [HarmonyPostfix]
            static void EquipCostume_Postfix(PlayerAvatar __instance, string costumeID, string skinID)
            {
                if (!__instance.isServer)
                {
                    CostumeSkinEntity costumeSkinByID = CostumeDatabase.GetCostumeSkinByID(skinID);
                    StarSephiriaMod.CostumeType[__instance.Name] = costumeID;
                    string SkinGuid = costumeSkinByID.skinID.ToSafeString();
                    StarSephiriaMod.CostumeSkinType[__instance.Name] = SkinGuid;
                    if (ModConfig.Instance.EnableCostumeModifier)
                        StarSephiriaMod.CostumeSkinKey[__instance.Name] =
                            CostumeSkins.TryGetName(SkinGuid, out string SkinKey) ? SkinKey : "";
                    else
                        StarSephiriaMod.CostumeSkinKey.SafeRemove(__instance.Name);
                }
                ModText.LoadText();
            }

            [HarmonyPatch("LocalEquipCostume")]
            [HarmonyPostfix]
            static void LocalEquipCostume_Postfix(PlayerAvatar __instance, string costumeID, string skinID)
            {
                CostumeSkinEntity costumeSkinByID = CostumeDatabase.GetCostumeSkinByID(skinID);
                StarSephiriaMod.CostumeType[__instance.Name] = costumeID;
                string SkinGuid = costumeSkinByID.skinID.ToSafeString();
                StarSephiriaMod.CostumeSkinType[__instance.Name] = SkinGuid;
                if (ModConfig.Instance.EnableCostumeModifier)
                    StarSephiriaMod.CostumeSkinKey[__instance.Name] =
                        CostumeSkins.TryGetName(SkinGuid, out string SkinKey) ? SkinKey : "";
                else
                    StarSephiriaMod.CostumeSkinKey.SafeRemove(__instance.Name);
                StarSephiriaMod.InitializeModStat(__instance.Name);
                StarSephiriaMod.LogInfoCostume($"—服装皮肤：{costumeSkinByID.skinID.ToSafeString()}");
                UseCostomEffect[__instance.Name] = true;

                UpdateCostumeData_Prefix(__instance, costumeID, true);
            }

            [HarmonyPatch("AddDealStat")]
            [HarmonyPostfix]
            static void AddDealStat_Postfix(PlayerAvatar __instance, UnitAvatar victim, DamageInstance damage)
            {
                if (victim.monsterType != EMonsterType.Dummy && !string.IsNullOrWhiteSpace(damage.id))
                {
                    if (DPSData.TryGetValue(__instance, out DPSRecord? Record))
                    {
                        AddDPS(Record, victim, damage);
                    }
                }
            }

            [HarmonyPatch("AddDealStatAsLeader")]
            [HarmonyPostfix]
            static void AddDealStatAsLeader_Postfix(PlayerAvatar __instance, UnitAvatar victim, UnitAvatar follower, DamageInstance damage)
            {
                if (victim.monsterType != EMonsterType.Dummy && (bool)follower)
                {
                    if (DPSData.TryGetValue(__instance, out DPSRecord? Record))
                    {
                        AddDPS(Record, victim, damage);
                    }
                }
            }

            private static void AddDPS(DPSRecord Record, UnitAvatar victim, DamageInstance damage)
            {
                if (!Record.InBattle) return;
                if (victim == null || victim.monsterType != EMonsterType.Boss) return;
                if (damage.damageResult <= 0) return;

                Record.TotalDamage += damage.damageResult;
                Record.TrueDuration = Record.Duration;
                Record.EndBattle = false;
            }

            private static void UpdateDPS(PlayerAvatar __instance)
            {
                if (!ModConfig.Instance.EnableDamageStatistics) return;

                if (UseDPS && !DPSData.ContainsKey(__instance))
                    DPSData.Add(__instance, new DPSRecord());
                if (DPSData.TryGetValue(__instance, out DPSRecord Record))
                {
                    if (__instance.IsInBattle)
                    {
                        Record.InBattle = true;
                    }
                    if (Record.TotalDamage > 0)
                    {
                        Record.Duration += Time.deltaTime;
                        if (!__instance.IsInBattle && Record.InBattle && !Record.EndBattle)
                        {
                            Record.EndBattle = true;
                        }
                        if (__instance.IsInBattle && Record.EndBattle)
                        {
                            Record.EndBattle = false;
                        }
                    }
                    if (__instance.isServer && PlayerSpawner.MultiplayerList.Count > 0 && __instance == PlayerSpawner.MultiplayerList[0].PlayerAvatar && Record.EndBattle)
                    {
                        if (DPSData.Count > 1)
                        {
                            bool falg = true;
                            float Duration = 0f;
                            foreach (var MultiRecord in DPSData)
                            {
                                DPSRecord R = MultiRecord.Value;
                                if (!R.EndBattle && R.TotalDamage > 0)
                                {
                                    falg = false;
                                }
                                else if (R.TotalDamage > 0)
                                {
                                    if (R.TrueDuration > Duration) Duration = R.TrueDuration;
                                }
                            }
                            if (falg)
                            {
                                float TotalDamage = 0f;
                                int Minutes = (int)(Duration / 60);
                                int Seconds = (int)(Duration % 60);
                                foreach (var MultiRecord in DPSData)
                                {
                                    DPSRecord R = MultiRecord.Value;
                                    TotalDamage += R.TotalDamage;
                                    float DPS = Duration > 1f ? R.TotalDamage / Duration : R.TotalDamage;
                                    string MultText = string.Format(Tools.GetLocalization("Instruction_DPSRecord_MultiPlayer"), MultiRecord.Key.Name, R.TotalDamage.ToString("#0"), DPS.ToString("#0"));
                                    DungeonManager.Instance.Chat(MultiRecord.Key, "[Star's Sephiria Mod]", MultText);
                                }
                                string Text = string.Format(Tools.GetLocalization("Instruction_DPSRecord_Multi"), Minutes, Seconds, TotalDamage.ToString("#0")) + "\n";
                                DungeonManager.Instance.Chat(__instance, "[Star's Sephiria Mod]", Text);
                                DPSData.Clear();
                                UseDPS = false;
                            }
                        }
                        else
                        {

                            int Minutes = (int)(Record.TrueDuration / 60);
                            int Seconds = (int)(Record.TrueDuration % 60);
                            DungeonManager.Instance.Chat(__instance, "[Star's Sephiria Mod]", string.Format(Tools.GetLocalization("Instruction_DPSRecord_Single"),
                                __instance.Name, Minutes, Seconds, Record.TotalDamage.ToString("#0"), Record.DPS.ToString("#0")));
                            DPSData.Clear();
                            UseDPS = false;
                        }
                    }
                }
            }

            private static void UpdateNoHit(PlayerAvatar __instance)
            {
                if (NoHitCount.Count <= 0) return;
                if (!NoHitCount.TryGetValue(__instance, out var Target)) return;

                if (__instance.IsInBattle)
                {
                    if (!Target.InBattle)
                    {
                        Target.InBattle = true;
                        Target.Hits = 0;
                        Target.Subscribe(__instance);
                        StarSephiriaMod.LogInfo("[UpdateNoHit]进入战斗");
                    }
                }
                else if (Target.InBattle)
                {
                    Target.InBattle = false;
                    Target.Unsubscribe();

                    string Text = $"Hit Count：{Target.Hits}!";
                    if (Target.Hits == 0 && ModConfig.Instance.ModifyCharm && ModConfig.Instance.EnableWeaponModifier && ModConfig.Instance.EnableCostumeModifier)
                    {
                        __instance.AddDice(1);
                        __instance.AddMoney(300);
                        Text = $"No Hit!\n" +
                            $"+1{KeywordDatabase.GetEntity("Dice").GetIcon()}!\n" +
                            $"+300{KeywordDatabase.GetEntity("Leaf").GetIcon()}!";
                    }
                    if (UIManager.Instance)
                    {
                        Vector2 Pos = __instance.transform.position - new Vector3(0f, 1f, 0f) + (Vector3)UnityEngine.Random.insideUnitCircle;
                        UIManager.Pool.Spawn<UI_DamageParticle>(Pos).SetDamage(Text, CritColor);
                    }
                    NoHitCount.SafeRemove(__instance);
                }
            }

            private static void UpdateMaxPassivePoint(PlayerAvatar __instance)
            {
                int AddPassivePoint = 0;
                if (ModTools.CostumeSkinUse(__instance.Name, "PinkRabbit_3"))
                {
                    AddPassivePoint += 5;
                }
                if (ModTools.CostumeSkinUse(__instance.Name, "Deer_2"))
                {
                    AddPassivePoint += 30;
                }
                int Hard = ModConfig.HardMode;
                if (Hard > 0)
                {
                    AddPassivePoint += Hard * 5;
                }

                // 给外部模组追加/减少被动点数的入口。
                OnUpdateMaxPassivePoint?.Invoke(__instance, ref AddPassivePoint);
                if (StarSephiriaMod.AddPassivePoint.TryGetValue(__instance.Name, out int OldAddPoint))
                {
                    if (OldAddPoint != AddPassivePoint)
                    {
                        StarSephiriaMod.AddPassivePoint[__instance.Name] = AddPassivePoint;
                        __instance.ResetPassiveStat();
                        if (NetworkServer.connections.Count <= 1)
                        {
                            SaveManager.Current.SetInt("ModAddPassivePoint", AddPassivePoint);
                        }
                    }
                }
                else
                {
                    StarSephiriaMod.AddPassivePoint.Add(__instance.Name, SaveManager.Current.GetInt("ModAddPassivePoint", 0));
                }
                __instance.NetworkmaxPassivePoint = 50 + AddPassivePoint;

                int CurrenPoint = 0;
                foreach (KeyValuePair<ulong, int> keyValuePair in __instance.passiveStats)
                {
                    CurrenPoint += keyValuePair.Value;
                }
                if (CurrenPoint > __instance.NetworkmaxPassivePoint) __instance.ResetPassiveStat();
            }

            private static void UpdatePollutedBlood(PlayerAvatar __instance)
            {
                if (!ModConfig.PollutedBlood) return;

                if (!PollutedBloodRecovery.ContainsKey(__instance))
                    PollutedBloodRecovery.Add(__instance, new PollutedBloodData(100));

                PollutedBloodData PBD = PollutedBloodRecovery[__instance];
                if (__instance.isInDungeon <= 0 || !__instance.IsInBattle)
                {
                    PBD.CurrentHP = __instance.hp;
                    if (PBD.CurrentHP < 1) PBD.CurrentHP = 1;
                    PBD.RecoveryHP = 0;
                    PBD.NoHPUp = false;
                }
                else
                {
                    if (__instance.hp > PBD.CurrentHP)
                    {
                        float Max = __instance.MaxHp * 0.5f;
                        if (PBD.RecoveryHP < Max)
                        {
                            PBD.RecoveryHP += __instance.hp - PBD.CurrentHP;
                            if (PBD.RecoveryHP > Max)
                            {
                                float Down = PBD.RecoveryHP - Max;
                                PBD.CurrentHP = __instance.hp - Down;
                                if (PBD.CurrentHP < 1) PBD.CurrentHP = 1;
                                PBD.RecoveryHP = Max;
                                PBD.NoHPUp = true;
                                __instance.SetHp(PBD.CurrentHP);
                            }
                            else
                            {
                                PBD.CurrentHP = __instance.hp;
                                if (PBD.CurrentHP < 1) PBD.CurrentHP = 1;
                            }
                        }
                        else PBD.NoHPUp = true;
                    }
                    else if (__instance.hp < PBD.CurrentHP)
                    {
                        PBD.CurrentHP = __instance.hp;
                        if (PBD.CurrentHP < 1) PBD.CurrentHP = 1;
                    }
                }
            }

            private static readonly (string ID, string Status)[] DeerAddStats =
            [
                ("DIMENSION_POCKET", "DIMENSION_POCKET/3"),
                ("MAX_DIMENSION_POCKET", "MAX_DIMENSION_POCKET/3")
            ];
            private static readonly List<StatusInstance> DeerStatsList = [];
            private static void UpdateMaxDimensionPocket(PlayerAvatar __instance)
            {
                if (__instance.isInDungeon > 0)
                {
                    return;
                }
                if (costumeStatsField == null)
                {
                    StarSephiriaMod.LogError("[PlayerAvatar][UpdateMaxDimensionPocket]字段反射失败");
                    return;
                }

                if (ModTools.CostumeSkinUse(__instance.Name, "Deer_1", false))
                {
                    if (!StarSephiriaMod.Deer_Buff.Contains(__instance.Name))
                        StarSephiriaMod.Deer_Buff.Add(__instance.Name);
                }
                else if (StarSephiriaMod.Deer_Buff.Count > 0)
                {
                    if (__instance.GetCustomStatUnsafe(ModText.MaxDimensionPocket) < 3)
                    {
                        List<StatusInstance> costumeStats = (List<StatusInstance>)costumeStatsField.GetValue(__instance);
                        foreach ((string ID, string Status) in DeerAddStats)
                        {
                            // 已有对应鹿1状态就不再创建，避免每帧 new StatusInstance
                            if (costumeStats.Exists(S => S != null && S.ID == ID && DeerStatsList.Contains(S))) continue;
                            StatusInstance UseStat = StatusDatabase.CreateStatusEntity(Status);
                            if (UseStat == null) continue;
                            UseStat.SetTarget(__instance);
                            UseStat.ApplyStatus(true);
                            costumeStats.Add(UseStat);
                            DeerStatsList.Add(UseStat);
                        }
                        costumeStatsField.SetValue(__instance, costumeStats);
                    }
                }//鹿1 所有玩家许愿池数量增加
                else if (__instance.GetCustomStatUnsafe(ModText.MaxDimensionPocket) > 0)
                {
                    List<StatusInstance> costumeStats = (List<StatusInstance>)costumeStatsField.GetValue(__instance);
                    foreach (StatusInstance Stats in costumeStats.ToArray())
                    {
                        if (DeerStatsList.Contains(Stats))
                        {
                            Stats.RemoveStatus();
                            Stats.ClearTarget();
                            costumeStats.Remove(Stats);
                            DeerStatsList.Remove(Stats);
                        }
                    }
                    costumeStatsField.SetValue(__instance, costumeStats);
                }
            }

        }

        [HarmonyPatch(typeof(UnitAI_NewBasic))]
        public static class UnitAI_NewBasic_Patches
        {
            [HarmonyPatch("SetSocialID")]
            [HarmonyPrefix]
            static void SetSocialID_Prefix(UnitAI_NewBasic __instance, string socialID, ref EProceduralMerchantType merchant, ref ItemMetadata[] startingItems)
            {
                StarSephiriaMod.LogInfo("生成单位: " + socialID);
            }

            [HarmonyPatch("AddTradingItemsToList")]
            [HarmonyPrefix]
            static void AddTradingItemsToList_Prefix(UnitAI_NewBasic __instance, Random itemSeed, ref List<ItemMetadata> targetList, ref int charms, ref int stoneTablets, double extraDamageCharmRatio)
            {
                if (ModConfig.Instance.ModifyMerchant)
                {
                    targetList.Add(new ItemMetadata(ItemDatabase.GenerateInstanceID(itemSeed), ItemDatabase.FindItemById(51), 1));
                }
            }
        }

        [HarmonyPatch(typeof(ComboEffect_Debuff))]
        public static class ComboEffect_Debuff_Patch
        {
            [HarmonyPatch("OnAttackUnit")]
            [HarmonyPrefix]
            static void OnAttackUnit_Prefix(ComboEffect_Debuff __instance, out int __state)
            {
                __state = __instance.cooldownInfos.Count;
            }

            [HarmonyPatch("OnAttackUnit")]
            [HarmonyPostfix]
            static void OnAttackUnit_Postfix(ComboEffect_Debuff __instance, UnitAvatar avatar, int __state)
            {
                if (!__instance.isServer) return;
                if (__instance.cooldownInfos.Count <= __state) return;
                if (__instance.debuffPrefab is not CharacterDebuff_WindErosion) return;

                UnitAvatar Player = __instance.Networkavatar;
                if (!Player.IsModWeapon(ModWeaponIDs.Vortex)) return;
                if (!Player.IsInBattle) return;

                VortexEffect(Player, avatar.transform.position);
            }

            public static void VortexEffect(UnitAvatar Player, Vector3 Pos)
            {
                Vector2 vector = (Vector2)(Pos - Player.transform.position);
                if (Player.isServer)
                {
                    float Damage = CharacterDebuff_WindErosion.GetWindErosionDamage(Player) / 24f * 50f;
                    Damage *= Player.GetStatMultiplier(TextFile.FinalWeaponDamage);
                    Damage *= Player.GetDebuffMultiplier();
                    WindDagger_Vortex.Data.CreateAttack(EDamageFromType.DirectAttack, Damage, "[Star's Sephiria Mod]Vortex", true, Player, Pos, Pos, 0.5f, null);
                }
            }
        }

        [HarmonyPatch(typeof(ComboEffect_DarkCloud))]
        public static class ComboEffect_DarkCloud_Patch
        {
            [HarmonyPatch("UseCloudCoroutine")]
            [HarmonyPrefix]
            static void UseCloudCoroutine_Postfix(ComboEffect_DarkCloud __instance, bool needCloudValue, ref int multishot, bool isAutoDischarge)
            {
                if (!isAutoDischarge) return;
                if (__instance.avatar != null)
                {
                    if (__instance.avatar is PlayerAvatar Player)
                    {
                        if (Player.IsModWeapon(WeaponIDs.CeruleanCloudSwordArges))
                        {
                            int AddStack = Mathf.Min(3, Mathf.FloorToInt(Player.GetCustomStatUnsafe(TextFile.DarkCloudKeep) / 30f));
                            multishot += AddStack;
                        }//苍云刀
                    }
                }
            }
        }

        [HarmonyPatch(typeof(SkillController))]
        public static class SkillController_Patch
        {
            [HarmonyPatch("GetMultipleCastCount")]
            [HarmonyPostfix]
            static void GetMultipleCastCount_Postfix(SkillController __instance, ref int __result)
            {
                if (ModTools.CostumeSkinUse(__instance.UnitAvatar.Name, "Ghost_2"))
                    __result += 1;
            }
        }

        public static void OnSkillCreatedServerside(SkillController __instance, ActiveSkill skill)
        {
            if (__instance.UnitAvatar is PlayerAvatar Player)
            {
                if (Player.IsModWeapon(WeaponIDs.LegacyofTheIllusionist))
                {
                    int CastCount = __instance.GetMultipleCastCount();
                    float Speed = Player.GetStatMultiplier(TextFile.CooldownRecoverySpeed);
                    Speed += skill.Charm.additionalcooldownRecoverySpeedSynced * 0.01f;
                    Speed *= 1f / Player.MagicCooldownMultiplier();
                    float CharmDamage = skill.Charm.RequestCharmDamageBonusOnRoot() * 0.01f;
                    if (WeaponPatch.LegacyofTheIllusionistAttack.TryGetValue(Player, out var Attack))
                    {
                        if (Attack.Count <= 0)
                        {
                            Attack.Count = 10;
                            Attack.AttackStack = CastCount;
                            Attack.AttackSpeed = Speed;
                            Attack.CharmDamageMult = CharmDamage;
                        }
                    }
                    else
                    {
                        LegacyofTheIllusionistAttackData NewAttack = new(10, 0.8f)
                        {
                            AttackStack = CastCount,
                            AttackSpeed = Speed,
                            CharmDamageMult = CharmDamage
                        };
                        WeaponPatch.LegacyofTheIllusionistAttack.Add(Player, NewAttack);
                    }
                }//幻术师的遗产
                if (Player.IsModWeapon(WeaponIDs.Successor))
                {
                    if (skill is ActiveSkill_Bolt Bolt)
                    {
                        float CharmDamage = 1f + skill.Charm.RequestCharmDamageBonusOnRoot() * 0.01f;
                        WeaponPatch.SuccessorEffect[Player] = new SuccessorBoltData(Bolt, CharmDamage, __instance.GetMultipleCastCount());
                    }
                }//继承者
                if (ModTools.CostumeSkinUse(Player.Name, "Seren_2", false))
                {
                    bool Add = true;
                    float Mana = skill.Charm.GetCost(Player, skill.Charm.CurrentLevelToIdx());
                    List<ShieldData> curShieldDatas = ((SyncList<ShieldData>)curShieldDatasField.GetValue(Player)).ToList();
                    foreach (ShieldData ShieldDatas in curShieldDatas)
                    {
                        if (ShieldDatas.key == "Seren2Shield")
                        {
                            float Value = 5 + Player.MaxMp * 0.05f;
                            if (ShieldDatas.shield < Value)
                            {
                                Mana += ShieldDatas.shield;
                                Mana = Math.Min(Mana, Value);
                            }
                            else Add = false;
                            break;
                        }
                    }
                    if (Add && Mana > 0) Player.AddShield(Mana, "Seren2Shield", false);
                }
            }
        }

        [HarmonyPatch(typeof(LevelController))]
        public static class LevelController_Patch
        {
            [HarmonyPatch("LevelUpOnServer")]
            [HarmonyPostfix]
            static void LevelUpOnServer_Postfix(LevelController __instance)
            {
                if (!__instance.isServer) return;

                if (ModTools.CostumeSkinUse(__instance.Avatar.Name, "PinkRabbit_3"))
                {
                    if (__instance.currentLevel % 5 == 0)
                        __instance.GenerateItem(__instance.Avatar.RandomID + __instance.currentLevel + 500);
                }

                if (!ModConfig.InfiniteMode) return;

                int Stack = 3;
                if (__instance.currentLevel % Stack == 0)
                {
                    StatusInstance statusInstance = StatusDatabase.CreateStatusEntity("INVENTORY_SLOT/1");
                    __instance.Avatar.AddOrphanedStatusInstance(statusInstance);
                }
            }
        }

        [HarmonyPatch(typeof(MiracleSelector2))]
        public static class MiracleSelector2_Patch
        {
            [HarmonyPatch("RequestReroll")]
            [HarmonyPrefix]
            static void Prefix(MiracleSelector2 __instance, MiracleController miracleController, out int __state)
            {
                __state = -1;
                if (__instance == null || miracleController == null) return;
                if (!miracleController.TryGetComponent<PlayerAvatar>(out PlayerAvatar Player)) return;
                __state = Player.rerollDice;
                if (__instance.isServer && ModConfig.ExtremeSimulation && __state <= 0)
                    Player.AddDice(1);
            }

            [HarmonyPatch("RequestReroll")]
            [HarmonyPostfix]
            static void Postfix(MiracleSelector2 __instance, MiracleController miracleController, int __state)
            {
                Refund(__instance, miracleController, __state);
            }

            internal static void Refund(MiracleSelector2 Instance, MiracleController Controller, int State)
            {
                if (!Instance.isServer || State < 0 || !ModConfig.ExtremeSimulation) return;
                if (Controller == null) return;
                if (!Controller.TryGetComponent<PlayerAvatar>(out PlayerAvatar Player)) return;
                if (State <= 0)
                {
                    if (Player.rerollDice == 1) Player.AddDice(-1);
                    return;
                }
                if (Player.rerollDice == State - 1) Player.AddDice(1);
            }

            [HarmonyPatch("UserCode_CmdRequestReroll__MiracleController")]
            [HarmonyPrefix]
            static void UserCode_CmdRequestReroll__MiracleController_Prefix(MiracleSelector2 __instance, MiracleController miracleController, out int __state)
            {
                __state = -1;
                if (__instance == null || miracleController == null) return;
                if (!miracleController.TryGetComponent<PlayerAvatar>(out PlayerAvatar Player)) return;
                __state = Player.rerollDice;
                if (__instance.isServer && ModConfig.ExtremeSimulation && __state <= 0)
                    Player.AddDice(1);
            }

            [HarmonyPatch("UserCode_CmdRequestReroll__MiracleController")]
            [HarmonyPostfix]
            static void UserCode_CmdRequestReroll__MiracleController_Postfix(MiracleSelector2 __instance, MiracleController miracleController, int __state)
            {
                Refund(__instance, miracleController, __state);
            }
        }

        public static Sephirite.Type CurrentSephiriteType { get; set; } = Sephirite.Type.NORMAL;

        /// <summary>极限模拟战选道具界面每列（每个品质/石板）固定提供的数量。</summary>
        public const int ExtremeRewardColumnCount = 6;

        private static readonly EItemRarity[] ExtremeRarities =
            [EItemRarity.Common, EItemRarity.Uncommon, EItemRarity.Rare, EItemRarity.Legend];

        /// <summary>极限模式的奖励列计划：固定神器 / 固定石板 / 根之退品质限制。</summary>
        public readonly struct ExtremeRewardPlan
        {
            public readonly bool FixedTablet;
            public readonly bool FixedCharm;
            public readonly EItemRarity? RestrictedTablet;

            public ExtremeRewardPlan(Sephirite.Type Type)
            {
                FixedTablet = Type == Sephirite.Type.TABLET || Type == Sephirite.Type.TABLET_BOSS;
                FixedCharm = Type == Sephirite.Type.CHARM;
                RestrictedTablet = null;

                if (Type == Sephirite.Type.TABLET_BOSS && DungeonManager.Instance != null
                    && DungeonManager.Instance.hardModeEnvironment.TryGetValue("WEAKBOSSTABLET", out int Weak))
                {
                    RestrictedTablet = Weak == 2 ? EItemRarity.Common : EItemRarity.Uncommon;
                }
            }

            public bool ShowTabletColumn => !FixedTablet && !FixedCharm;
            public bool UsesCharms => !FixedTablet;
            public bool UsesTablets => FixedTablet || !FixedCharm;
        }

        [HarmonyPatch(typeof(Sephirite))]
        public static class Sephirite_Patch
        {
            [HarmonyPatch("GenerateItems")]
            [HarmonyPrefix]
            static bool GenerateItems_Prefix(Sephirite __instance, GameObject actor)
            {
                if (!__instance.isServer) return true;

                Sephirite.Type OriginalType = __instance.type;
                __instance.appearLimit = 10;
                if (ModConfig.BossRushMode)
                {
                    if (__instance.type == Sephirite.Type.TABLET_BOSS)
                        __instance.type = Sephirite.Type.TABLET;
                }
                CurrentSephiriteType = __instance.type;

                if (!ModConfig.ExtremeSimulation) return true;

                try
                {
                    return !GenerateExtremeRewards(__instance, actor, OriginalType);
                }
                catch (Exception Ex)
                {
                    StarSephiriaMod.LogError($"[Sephirite] 极限奖励生成失败，回退原版: {Ex}");
                    return true;
                }
            }

            [HarmonyPatch("GenerateItems")]
            [HarmonyPostfix]
            static void GenerateItems_Postfix(Sephirite __instance, GameObject actor)
            {
                if (!__instance.isServer) return;

                if (actor.TryGetComponent<UnitAvatar>(out UnitAvatar Player))
                {
                    if (__instance.rewards.Count > 0)
                    {
                        if (__instance.type != Sephirite.Type.TABLET && __instance.type != Sephirite.Type.TABLET_BOSS)
                        {
                            if (ModTools.CostumeSkinUse(Player.Name, "Squirrel_3", false))
                            {
                                if (MysteryBox_Random.Item is ItemEntity ModItem)
                                {
                                    Random random = new(__instance.CurrentSeed + 1000);
                                    __instance.rewards.Add(new SephiriteRewardMetadata(ItemDatabase.GenerateInstanceID(random), ModItem.id));
                                }
                            }
                        }

                        if (actor.TryGetComponent<PlayerSpawner>(out PlayerSpawner Spawner))
                        {
                            if (__instance.type == Sephirite.Type.NORMAL)
                            {
                                if (ModTools.CostumeSkinUse(Player.Name, "Crocodile_2", false))
                                {
                                    Dictionary<EItemRarity, WeightedItemSelector> StoneList = [];
                                    foreach (int All in Spawner.unlockedStoneTablets)
                                    {
                                        ItemEntity Item = ItemDatabase.FindItemById(All);
                                        if (!Item) continue;
                                        if (__instance.appearedItems.Contains(Item.id)) continue;

                                        if (!StoneList.ContainsKey(Item.rarity))
                                        {
                                            StoneList.Add(Item.rarity, new WeightedItemSelector());
                                        }

                                        StoneList[Item.rarity].AddItem(new WeightedItem(Item, KeywordDatabase.GetConstValue("defaultItemDropWeight")));
                                    }
                                    if (StoneList.Count > 0)
                                    {
                                        Random random = new(__instance.CurrentSeed + 1999);
                                        EItemRarity key = Sephirite.RarityDice(__instance.type, random, Player.GetStatPercent(TextFile.Luck));
                                        if (!StoneList.TryGetValue(key, out WeightedItemSelector? Selector) || Selector == null)
                                            Selector = StoneList.Values.FirstOrDefault();
                                        if (Selector != null)
                                        {
                                            WeightedItem TargetItem = Selector.GetRandom(random);
                                            __instance.rewards.Add(new SephiriteRewardMetadata(ItemDatabase.GenerateInstanceID(random), TargetItem.item.id));
                                            __instance.appearedItems.Enqueue(TargetItem.item.id);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                if (ModConfig.ExtremeSimulation)
                {
                    __instance.NetworkfreeRerolledCounter = 0;
                }
            }

            /// <summary>
            /// 极限模拟战固定列 × 6 行：
            /// - 普通类型：4 列护符品质 + 1 列石板；
            /// - 固定神器（CHARM）：4 列护符，无石板列；
            /// - 固定石板（TABLET/TABLET_BOSS）：4 列石板品质，无单独石板列；
            ///   被 WEAKBOSSTABLET（根之退）限制时只出对应品质一列。
            /// 顺序不影响布局，UI 按物品类型和品质分列。返回 false 表示未接管，交回原版生成。
            /// </summary>
            private static bool GenerateExtremeRewards(Sephirite Seph, GameObject Actor, Sephirite.Type SephType)
            {
                if (Seph.isGenerated || Seph.isAcquired) return false;
                if (Actor == null || !Actor.TryGetComponent(out UnitAvatar Avatar)) return false;
                if (!Actor.TryGetComponent(out PlayerSpawner Spawner)) return false;

                ExtremeRewardPlan Plan = new(SephType);
                List<ItemEntity> AllCharms = Plan.UsesCharms ? BuildExtremeCharmPool(Spawner) : [];
                List<ItemEntity> AllTablets = Plan.UsesTablets ? BuildExtremeTabletPool(Spawner) : [];

                ExtremeGeneration Gen = new(Seph, Avatar, Seph.CurrentSeed);

                // 还原原版护符池的两条群体规则：已拥有唯一效果时排除其关联唯一物品；
                // 每轮最多出一个 isExtraDamage 物品。
                if (Plan.UsesCharms)
                {
                    Gen.Excluded.UnionWith(BuildExtremeCharmExclusions(Avatar, AllCharms));
                    ExcludeExtraDamageItems(Gen, AllCharms);
                }

                // 先算一次候选+权重，再按品质分列抽取，避免每个品质重复做筛选/权重计算。
                List<ExtremeCandidate> CharmCandidates = Plan.UsesCharms ? Gen.BuildCandidates(AllCharms) : [];
                List<ExtremeCandidate> TabletCandidates = Plan.UsesTablets ? Gen.BuildCandidates(AllTablets) : [];

                if (Plan.FixedTablet)
                {
                    if (Plan.RestrictedTablet is EItemRarity Only)
                        Gen.AddGroup(TabletCandidates, Only);
                    else
                        foreach (EItemRarity Rarity in ExtremeRarities)
                            Gen.AddGroup(TabletCandidates, Rarity);
                }
                else
                {
                    foreach (EItemRarity Rarity in ExtremeRarities)
                        Gen.AddGroup(CharmCandidates, Rarity);

                    if (!Plan.FixedCharm)
                        Gen.AddGroup(TabletCandidates, null);
                }

                if (Gen.Result.Count == 0) return false;

                Seph.rewards.Clear();
                foreach (SephiriteRewardMetadata Reward in Gen.Result)
                    Seph.rewards.Add(Reward);
                Seph.NetworkisGenerated = true;
                return true;
            }

            // 只从该玩家已解锁的护符/石板里选，不再用全物品库补足。
            private static List<ItemEntity> BuildExtremeCharmPool(PlayerSpawner Spawner)
            {
                List<ItemEntity> Pool = [];
                foreach (int Id in Spawner.unlockedCharms)
                {
                    ItemEntity Item = ItemDatabase.FindItemById(Id);
                    if (Item != null && Item.type == EItemType.Charm) Pool.Add(Item);
                }
                return Pool;
            }

            private static List<ItemEntity> BuildExtremeTabletPool(PlayerSpawner Spawner)
            {
                List<ItemEntity> Pool = [];
                foreach (int Id in Spawner.unlockedStoneTablets)
                {
                    ItemEntity Item = ItemDatabase.FindItemById(Id);
                    if (Item != null && Item.type == EItemType.StoneTablet) Pool.Add(Item);
                }
                return Pool;
            }

            /// <summary>一次极限奖励生成的状态：随机数、已选/排除集合、结果与按列加权抽取。</summary>
            private sealed class ExtremeGeneration
            {
                public readonly Sephirite Seph;
                public readonly UnitAvatar Avatar;
                public readonly Random Rand;
                public readonly HashSet<int> Used = [];
                public readonly HashSet<int> Excluded = [];
                public readonly List<SephiriteRewardMetadata> Result = [];

                public ExtremeGeneration(Sephirite Seph, UnitAvatar Avatar, int Seed)
                {
                    this.Seph = Seph;
                    this.Avatar = Avatar;
                    Rand = new Random(Seed);
                }

                public bool IsCandidate(ItemEntity? Item) => IsExtremeRewardCandidate(Seph, Avatar, Item, Excluded);

                /// <summary>一次性筛出候选并按原版权重预计算，后续各品质列复用。</summary>
                public List<ExtremeCandidate> BuildCandidates(List<ItemEntity> All)
                {
                    List<ExtremeCandidate> Pool = [];
                    foreach (ItemEntity Item in All)
                    {
                        if (!IsCandidate(Item)) continue;

                        int Weight = Mathf.Max(0, GetExtremeItemWeight(Item, Avatar));
                        if (Weight <= 0) continue;
                        Pool.Add(new ExtremeCandidate(Item, Weight));
                    }
                    return Pool;
                }

                /// <summary>按品质（Legend 含 Eternal；null 不限）补一列，最多 6 个；按原版权重不放回抽取。</summary>
                public void AddGroup(List<ExtremeCandidate> All, EItemRarity? Rarity)
                {
                    List<ExtremeCandidate> Pool = [];
                    foreach (ExtremeCandidate Candidate in All)
                    {
                        if (Used.Contains(Candidate.Item.id)) continue;
                        if (!ExtremeRarityMatches(Candidate.Item.rarity, Rarity)) continue;
                        Pool.Add(Candidate);
                    }

                    for (int i = 0; i < ExtremeRewardColumnCount && Pool.Count > 0; i++)
                    {
                        int Total = 0;
                        foreach (ExtremeCandidate Candidate in Pool) Total += Candidate.Weight;
                        if (Total <= 0) break;

                        int Roll = Rand.Next(1, Total + 1);
                        int Index = Pool.Count - 1;
                        for (int j = 0; j < Pool.Count; j++)
                        {
                            Roll -= Pool[j].Weight;
                            if (Roll <= 0)
                            {
                                Index = j;
                                break;
                            }
                        }

                        ItemEntity Picked = Pool[Index].Item;
                        Pool.RemoveAt(Index);
                        AddReward(Picked);
                    }
                }

                public void AddReward(ItemEntity Item)
                {
                    Used.Add(Item.id);
                    Result.Add(new SephiriteRewardMetadata(ItemDatabase.GenerateInstanceID(Rand), Item.id));
                    Seph.appearedItems.Enqueue(Item.id);
                    while (Seph.appearedItems.Count > Seph.appearLimit)
                        Seph.appearedItems.Dequeue();
                }
            }

            private readonly struct ExtremeCandidate
            {
                public readonly ItemEntity Item;
                public readonly int Weight;

                public ExtremeCandidate(ItemEntity Item, int Weight)
                {
                    this.Item = Item;
                    this.Weight = Weight;
                }
            }

            private static bool ExtremeRarityMatches(EItemRarity ItemRarity, EItemRarity? Rarity)
            {
                if (Rarity == null) return true;
                if (Rarity == EItemRarity.Legend)
                    return ItemRarity == EItemRarity.Legend || ItemRarity == EItemRarity.Eternal;
                return ItemRarity == Rarity;
            }

            /// <summary>护符用原版 GridInventory.GetItemDropWeight；其他（石板）用默认掉落权重。</summary>
            private static int GetExtremeItemWeight(ItemEntity Item, UnitAvatar Avatar)
            {
                if (Item.type == EItemType.Charm)
                    return Avatar.Inventory != null ? Avatar.Inventory.GetItemDropWeight(Item) : 1;
                return KeywordDatabase.GetConstValue("defaultItemDropWeight");
            }

            /// <summary>按原版 GenerateItems 的护符筛选规则判断候选；Excluded 为关联唯一物品/额外伤害组排除表。</summary>
            private static bool IsExtremeRewardCandidate(Sephirite Seph, UnitAvatar Avatar, ItemEntity? Item, HashSet<int> Excluded)
            {
                if (Item == null || Excluded.Contains(Item.id)) return false;
                if (Seph.appearedItems.Contains(Item.id)) return false;

                // 石板：原版只做“最近出现过”过滤，不检查 cannotBeReward / IsDisabledFor。
                if (Item.type == EItemType.StoneTablet) return true;

                if (Item.cannotBeReward || Item.IsDisabledFor(Avatar)) return false;
                if (Item.type != EItemType.Charm) return true;
                if (Item.resourcePrefab == null || !Item.resourcePrefab.TryGetComponent(out Charm_Basic Charm)) return false;
                if (!Charm.IsAdvancedUnlockedFor(Avatar)) return false;

                GridInventory? Inv = Avatar.Inventory;

                // 羁绊神器（Dual）：原版要求对应连击效果已启用且层数 > 0 才入池。
                if (Item.isDual)
                {
                    bool Active = false;
                    if (Inv != null)
                    {
                        foreach (string Category in Item.categories)
                        {
                            ComboEffectBase Combo = Inv.FindComboEffect(Category);
                            if (Combo != null && Combo.isEnabled && Combo.lastAppliedComboEffectCount > 0)
                            {
                                Active = true;
                                break;
                            }
                        }
                    }
                    if (!Active) return false;
                }

                // 武器相关护符：当前武器匹配才入池。
                if (Charm.isWeaponRelatedCharm)
                {
                    WeaponControllerSimple? Weapon = Avatar.GetComponent<WeaponControllerSimple>();
                    if (Weapon == null || Weapon.currentWeapon == null
                        || Weapon.currentWeapon.weaponType != Charm.relatedWeapon)
                        return false;
                }

                if (Inv == null) return true;
                if (!Inv.HasItem(Item, out _, out _, out _)) return true;

                // 已拥有：有羁绊（unique pair）时只排除满级；否则唯一效果不再出。
                if (Inv.uniquePairCount > 0)
                {
                    foreach (Charm_Basic Existing in Inv.charms.Values)
                    {
                        if (Existing != null && Existing.Item != null && Existing.Item.EntityID == Item.id)
                            return !Existing.IsUniquePairLevelMaxed;
                    }
                    return true;
                }
                return !Charm.isUniqueEffect;
            }

            /// <summary>原版：已拥有唯一效果护符时，把它的关联唯一物品从池中排除。</summary>
            private static HashSet<int> BuildExtremeCharmExclusions(UnitAvatar Avatar, List<ItemEntity> AllCharms)
            {
                HashSet<int> Excluded = [];
                GridInventory? Inv = Avatar.Inventory;
                if (Inv == null) return Excluded;

                foreach (ItemEntity Item in AllCharms)
                {
                    if (Item.type != EItemType.Charm || Item.resourcePrefab == null) continue;
                    if (!Item.resourcePrefab.TryGetComponent(out Charm_Basic Charm)) continue;
                    if (!Charm.isUniqueEffect || Charm.connectedUniqueItems == null || Charm.connectedUniqueItems.Count == 0) continue;
                    if (!Inv.HasItem(Item, out _, out _, out _)) continue;

                    foreach (ItemEntity Connected in Charm.connectedUniqueItems)
                    {
                        if (Connected != null) Excluded.Add(Connected.id);
                    }
                }
                return Excluded;
            }

            /// <summary>原版：一轮生成里 isExtraDamage 物品只随机保留一个。</summary>
            private static void ExcludeExtraDamageItems(ExtremeGeneration Gen, List<ItemEntity> AllCharms)
            {
                List<ItemEntity> ExtraDamage = [];
                foreach (ItemEntity Item in AllCharms)
                {
                    if (!Item.isExtraDamage) continue;
                    if (!Gen.IsCandidate(Item)) continue;
                    ExtraDamage.Add(Item);
                }
                if (ExtraDamage.Count <= 1) return;

                ItemEntity Chosen = ExtraDamage[Gen.Rand.Next(ExtraDamage.Count)];
                foreach (ItemEntity Item in ExtraDamage)
                {
                    if (Item != Chosen) Gen.Excluded.Add(Item.id);
                }
            }

        }

        [HarmonyPatch(typeof(GridInventory))]
        public static class GridInventory_Patch
        {
            [HarmonyPatch("AddStorage")]
            [HarmonyPrefix]
            static bool AddStorage_Prefix(GridInventory __instance, ref short add)
            {
                if (__instance.UnitAvatar is PlayerAvatar Player)
                {
                    if (ModTools.CostumeSkinUse(Player.Name, "Fox_3", false))
                    {
                        if (add > 0)
                        {
                            int Max = 32;
                            if (__instance.CurrentInventoryStorage + add > Max)
                            {
                                add = (short)(Max - __instance.CurrentInventoryStorage);
                            }
                            if (__instance.CurrentInventoryStorage > Max)
                                return false;
                        }
                    }
                }
                return true;
            }

            [HarmonyPatch("GetItemDropWeight")]
            [HarmonyPostfix]
            static void GetItemDropWeight_Postfix(GridInventory __instance, ItemEntity entity, ref int __result)
            {
                if (entity.categories.Contains(TextFile.Combo_Party))
                {
                    if (NetworkServer.connections.Count <= 1)
                        __result = 0;
                }
            }

            [HarmonyPatch("get_CurrentStoneTabletsCount")]
            [HarmonyPostfix]
            static void CurrentStoneTabletsCount_Postfix(GridInventory __instance, ref int __result)
            {
                int Stack = __instance.stoneTablets.Count;
                foreach (StoneTablet tablet in __instance.stoneTablets.Values.ToList())
                {
                    if (tablet.entityID == 2101)
                        Stack += 1;
                }
                foreach (FixedEngraving engraving in __instance.fixedEngravingsOnServer.ToList())
                {
                    Stack += 1;
                    if (engraving.entityID == 2101)
                        Stack += 1;
                }
                __result = Stack;
            }

            [HarmonyPatch("RestockStartingItem")]
            [HarmonyPrefix]
            static bool RestockStartingItem_Prefix(GridInventory __instance, int playerIdx)
            {
                foreach (ItemMetadata Starting in __instance.startingItems)
                {
                    NewItemOwnInstance? Existing = __instance.FindItemByInstanceID(Starting.instanceID);
                    if (Existing != null) continue;
                    __instance.AddItem(Starting, 0, notification: false);
                    DungeonManager.Instance.BoundOnServer(Starting.instanceID, playerIdx);
                    DungeonManager.Instance.OwnRestrictionOnServer(Starting.instanceID, ERestrictedOwnType.StartingItem);
                }
                return false;
            }
        }

        public static List<int> BondingItems = [];
        [HarmonyPatch(typeof(HardModeShardEntity))]
        public static class HardModeShardEntity_Patch
        {
            private const string HardModeShardKey = "[Star's Sephiria Mod]HardMode";

            [HarmonyPatch("GetConvertedDescription")]
            [HarmonyPostfix]
            static void GetConvertedDescription_Postfix(HardModeShardEntity __instance, int level, ref string __result)
            {
                if (__instance == null || __instance.shardKey != HardModeShardKey) return;

                int Level = Mathf.Clamp(level, 0, 4);
                string Key = "ModHardModeShard_HardMode_Description";
                if (Level > 0) Key += $"_{Level}";
                string Text = Tools.GetLocalization(Key);
                if (string.IsNullOrEmpty(Text) || Text == Key) return;

                string Effect = (Level <= 0 || Level > __instance.effectPerLevel.Length)
                    ? "-" : "<color=yellow>" + __instance.effectPerLevel[Level - 1] + "</color>";
                __result = Loc.Convert(Text, "EFFECT", Effect);
            }
        }

        [HarmonyPatch(typeof(PlayerSpawner))]
        public static class PlayerSpawner_Patch
        {
            [HarmonyPatch("OnStartServer")]
            [HarmonyPostfix]
            public static void OnStartServer_Postfix(PlayerSpawner __instance)
            {
                if (ModConfig.Instance.ModifyCharm)
                {
                    foreach (int ID in BondingItems)
                    {
                        if (ItemDatabase.FindItemById(ID).isDual) continue;
                        if (!__instance.unlockedCharms.Contains(ID))
                            __instance.unlockedCharms.Add(ID);
                    }
                }
            }
        }

        [HarmonyPatch(typeof(ComboEffect_FlameSword))]
        public static class ComboEffect_FlameSword_Patch
        {
            [HarmonyPatch("get_CurrentMinCooldownTime")]
            [HarmonyPostfix]
            static void GetCurrentMinCooldownTime_Postfix(ComboEffect_FlameSword __instance, ref float __result)
            {
                __result = Mathf.Max(0f, __instance.minCooldownTime / __instance.Networkavatar.GetStatMultiplier(TextFile.FlameSwordCooldown));
            }
        }

        [HarmonyPatch(typeof(CharacterDebuff))]
        public static class CharacterDebuff_Patch
        {
            private static GameObject? OrigFx = null;
            private static GameObject? PlasmaFx = null;

            [HarmonyPatch("CreateLoopFx")]
            [HarmonyPrefix]
            static void CreateLoopFx_Prefix(CharacterDebuff __instance)
            {
                if (__instance is CharacterDebuff_Frostbite)
                {
                    if (OrigFx == null) OrigFx = __instance.loopFxPrefab;
                    if (PlasmaFx == null) PlasmaFx = UnitDatabase.GetDebuff("PLASMA").loopFxPrefab;
                    if (OrigFx != null && PlasmaFx != null)
                    {
                        bool Plasma = __instance.NetworkAttacker.GetCustomStatUnsafe(TextFile.PlasmaActive) > 0;
                        bool ElectricIce = __instance.NetworkAttacker.GetCustomStatUnsafe(ModText.ElectricIce) > 0;
                        if (!Plasma) __instance.loopFxPrefab = OrigFx;
                        else if (Plasma && ElectricIce) __instance.loopFxPrefab = PlasmaFx;
                    }
                }
            }
        }

        [HarmonyPatch(typeof(CharacterDebuff_Frostbite))]
        public static class CharacterDebuff_Frostbite_Patch
        {
            [HarmonyPatch("get_MaxStackCount")]
            [HarmonyPostfix]
            static void GetMaxStackCount_Postfix(CharacterDebuff_Frostbite __instance, ref int __result)
            {
                __result = 99;
            }

            [HarmonyPatch("AddStack")]
            [HarmonyPostfix]
            static void AddStack_Postfix(CharacterDebuff_Frostbite __instance)
            {
                UnitAvatar Player = __instance.NetworkAttacker;
                int FreezeCount = 5 - Player.GetCustomStatUnsafe(TextFile.FreezeThreshold);
                bool Plasma = Player.GetCustomStatUnsafe(TextFile.PlasmaActive) > 0;
                bool ElectricIce = Player.GetCustomStatUnsafe(ModText.ElectricIce) > 0;
                if (ElectricIce)
                {
                    if (UnityEngine.Random.Range(0, 100) < Player.GetCustomStatUnsafe(TextFile.ElectricLuck))
                    {
                        __instance.NetworkCurrentStack = (sbyte)(__instance.CurrentStack + 1);
                    }
                    int CountMult = 2 + Player.GetCustomStatUnsafe(TextFile.ElectricStack);
                    if (Plasma)
                    {
                        CountMult += Player.GetCustomStatUnsafe(TextFile.BurnStack);
                        FreezeCount -= Player.GetCustomStatUnsafe(TextFile.BurnAdd);
                    }
                    if (__instance.NetworkTarget.monsterType != EMonsterType.Boss &&
                        __instance.NetworkTarget.monsterType != EMonsterType.Dummy)
                    {
                        FreezeCount = 1;
                    }
                    FreezeCount *= CountMult;
                }
                if (__instance.CurrentStack >= FreezeCount && __instance.NetworkTarget && Player)
                {
                    __instance.NetworkTarget.ApplyDebuff(__instance.freezeDebuffPrefab, Player);
                    __instance.NetworkCurrentStack -= (sbyte)FreezeCount;
                    UseFreezeEffect(__instance);
                    if (__instance.NetworkCurrentStack <= 0) __instance.RequestEnd();
                }
            }
        }

        [HarmonyPatch(typeof(CharacterDebuff_Freeze))]
        public static class CharacterDebuff_Freeze_Patch
        {
            public static readonly MethodInfo RpcChimFxMethod_Electric = AccessTools.Method(typeof(CharacterDebuff_Electric), "UserCode_RpcChimFx__UInt32__Vector2");
            public static readonly MethodInfo RpcChimFxMethod_Plasma = AccessTools.Method(typeof(CharacterDebuff_Plasma), "UserCode_RpcChimFx__UInt32__Vector2");

            private static float GetElectricIceDamage(CharacterDebuff_Freeze __instance)
            {
                UnitAvatar Player = __instance.NetworkAttacker;
                bool Plasma = Player.GetCustomStatUnsafe(TextFile.PlasmaActive) > 0;
                int FreezeCount = 5 - Player.GetCustomStatUnsafe(TextFile.FreezeThreshold);
                int CountMult = 2 + Player.GetCustomStatUnsafe(TextFile.ElectricStack);
                if (Plasma)
                {
                    CountMult += Player.GetCustomStatUnsafe(TextFile.BurnStack);
                    FreezeCount -= Player.GetCustomStatUnsafe(TextFile.BurnAdd);
                }
                if (__instance.NetworkTarget.monsterType != EMonsterType.Boss &&
                    __instance.NetworkTarget.monsterType != EMonsterType.Dummy)
                {
                    FreezeCount = 1;
                }
                int MaxFreezeCount = FreezeCount * CountMult;
                float Damage = Player.GetCustomStatUnsafe(TextFile.IceDamage) + Player.GetCustomStatUnsafe(TextFile.LightningDamage);
                if (Plasma)
                {
                    Damage += Player.GetCustomStatUnsafe(TextFile.FireDamage);
                    Damage /= 2f;
                    Damage *= Player.GetBurnMultiplier();
                    Damage *= Player.GetStatMultiplier(TextFile.PlasmaDamage);
                }
                Damage *= 0.4f * MaxFreezeCount;
                Damage *= 1f + MaxFreezeCount / FreezeCount * 0.1f;
                Damage *= 1f + 0.25f * Player.GetCustomStatUnsafe(TextFile.FreezeThreshold);
                Damage *= Player.GetStatMultiplier(TextFile.FreezeDamage);
                Damage *= Player.GetStatMultiplier(TextFile.ElectricDamage);
                Damage *= 1f + 0.5f * Player.GetStatPercent(TextFile.DebuffDuration);
                return Damage;
            }

            [HarmonyPatch("ApplyDamage")]
            [HarmonyPrefix]
            static bool ApplyDamage_Prefix(CharacterDebuff_Freeze __instance)
            {
                if (!__instance.NetworkAttacker) return true;

                UnitAvatar Player = __instance.NetworkAttacker;
                if (Player.GetCustomStatUnsafe(ModText.ElectricIce) > 0)
                {
                    bool Plasma = Player.GetCustomStatUnsafe(TextFile.PlasmaActive) > 0;
                    string DamageId = Plasma ? "[Star's Sephiria Mod]PlasmaCrystal" : "[Star's Sephiria Mod]ElectricIce";
                    float Damage = GetElectricIceDamage(__instance);
                    DamageInstance damage = DamageInstance.GetDamage(Player, DamageId, __instance.NetworkTarget.transform.position, 4294967295L, Damage, EDamageType.ElementalEffectDamage, EDamageFromType.None, Vector2.zero, 0, 0f);
                    damage.elementalType = EDamageElementalType.IceAndLightning;

                    Vector3 vector = __instance.NetworkTarget.transform.position + new Vector3(0f, __instance.NetworkTarget.TopdownActor.size.y * 0.5f);
                    if (Plasma)
                    {
                        damage.elementalType = EDamageElementalType.Chaos;
                        damage.SetCustomColor(true, PlasmaCrystalColor);
                        RpcChimFxMethod_Plasma?.Invoke(UnitDatabase.GetDebuff("PLASMA"), [Player.netId, (Vector2)vector]);
                    }
                    else RpcChimFxMethod_Electric?.Invoke(CombatManager.Instance.electricDebuffPrefab, [Player.netId, (Vector2)vector]);

                    __instance.NetworkTarget.ApplyDamage(damage);
                    if (__instance.NetworkTarget.StartStun(__instance.BuffDuration))
                    {
                        __instance.NetworkstunApplied = true;
                    }
                    return false;
                }
                return true;
            }
        }

        static void UseFreezeEffect(CharacterDebuff_Frostbite DeBuff)
        {
            UnitAvatar Player = DeBuff.NetworkAttacker;
            if (Player.IsModWeaponUseNet(WeaponIDs.FrozenSmelt))
            {
                if (!WeaponPatch.FrozenSmeltEffect.ContainsKey(Player))
                    WeaponPatch.FrozenSmeltEffect[Player] = 10;
                else
                {
                    WeaponPatch.FrozenSmeltEffect[Player] += 10;
                    if (WeaponPatch.FrozenSmeltEffect[Player] > 20)
                        WeaponPatch.FrozenSmeltEffect[Player] = 20;
                }
            }
            if (Player.IsModWeaponUseNet(WeaponIDs.GlacialBlade))
            {
                float Time = 3f * Player.GetStatMultiplier("BUFFDURATION");
                WeaponPatch.GlacialBladeEffect[Player] = new Timer(Time, true, true);
            }
        }

        static void ShootIceBullet(UnitAvatar Target, UnitAvatar Player, int Stack)
        {
            if (Tools.GetPro("CrossbowArrowIce", out var Pro))
            {
                float Rand = UnityEngine.Random.Range(0f, 360f);
                float Damage = Player.GetCustomStatUnsafe(TextFile.IceDamage) * 0.5f;
                Damage *= Player.GetStatMultiplier(TextFile.FinalWeaponDamage);
                Damage *= Player.GetStatMultiplier(TextFile.FreezeDamage, true);
                for (float i = 0f; i < 360f; i += 360f / Stack)
                {
                    Vector2 Offset = HorayUtility.GetVector2FromAngle(i + Rand);
                    Vector3 Pos = Target.transform.position + (Vector3)Offset * 2f;
                    Bullet.Pool.Spawn(Pro, Target.transform.position, true, EDamageFromType.None, "[Star's Sephiria Mod]IceSpike", Damage, 0, 0f, Player, Player.GetHostileFactionLayers(EDamageFromType.None), 0.3f, Target.transform.position, Pos, null, null, 0f, EDamageElementalType.Ice);
                }
            }
        }

        [HarmonyPatch(typeof(Bullet))]
        public static class Bullet_Patch
        {
            [HarmonyPatch("Initialize")]
            [HarmonyPrefix]
            static void Initialize_Prefix(Bullet __instance, ref bool canBeTransparentOnMultiplayer, float damage, UnitAvatar owner)
            {
                if (owner != null && owner.Leader != null && owner.Leader is PlayerAvatar)
                    canBeTransparentOnMultiplayer = true;
                if (__instance.gameObject != null && ToolBoxDebug.DisplayCustomStats)
                {
                    string prefabName = __instance.gameObject.name.Replace("(Clone)", "");
                    StarSephiriaMod.LogInfoProjectile($"子弹生成: {prefabName}, 伤害：{damage}, 来源：{owner?.name}");
                    StarSephiriaMod.LogInfoProjectile($"子弹移动类型：{__instance.MoveModule.GetType()}");
                    StarSephiriaMod.LogInfoProjectile($"子弹死亡类型：{__instance.DestroyModule.GetType()}");
                }
            }

            [HarmonyPatch("Initialize")]
            [HarmonyPostfix]
            static void Initialize_Postfix(Bullet __instance)
            {
                if (__instance == null) return;
                ModBulletDamageId? Marker = __instance.GetComponent<ModBulletDamageId>();
                if (Marker != null && !string.IsNullOrEmpty(Marker.DamageId))
                    __instance.damageId = Marker.DamageId;
            }
        }

        [HarmonyPatch(typeof(MeleeCollision))]
        public static class MeleeCollision_Patch
        {
            [HarmonyPatch("Initialize")]
            [HarmonyPrefix]
            static void Initialize_Prefix(ProjectileBase __instance, ref bool canBeTransparentOnMultiplayer, float damage, UnitAvatar owner)
            {
                if (owner != null && owner.Leader != null && owner.Leader is PlayerAvatar)
                    canBeTransparentOnMultiplayer = true;
                if (__instance.gameObject != null && ToolBoxDebug.DisplayCustomStats)
                {
                    string prefabName = __instance.gameObject.name.Replace("(Clone)", "");
                    StarSephiriaMod.LogInfoProjectile($"近战生成: {prefabName}, 伤害：{damage}, 来源：{owner?.name}");
                }
            }

            [HarmonyPatch("OnDespawn")]
            [HarmonyPrefix]
            static void OnDespawn_Prefix(MeleeCollision __instance)
            {
                if (__instance == null) return;
                WeaponPatch.SwiftRegretComboHit.Remove(__instance);
                if (WeaponPatch.SwiftRegretComboAttacks.TryGetValue(__instance, out var Player))
                {
                    WeaponPatch.SwiftRegretComboAttacks.Remove(__instance);
                    if (__instance.HitCount == 0)
                        WeaponPatch.ResetSwiftRegretCombo(Player);
                }
            }
        }

        [HarmonyPatch(typeof(ScreenFader))]
        public static class ScreenFader_Patch
        {
            private static readonly PropertyInfo? TestField = AccessTools.Property(typeof(ScreenFader), "IsTestMode");
            private static ScreenFader? LastFader;
            private static bool LastTestMode;

            [HarmonyPatch("Update")]
            [HarmonyPostfix]
            static void Update_Postfix(ScreenFader __instance)
            {
                if (!ModConfig.Instance.IsTestMode) return;
                bool TestMode = ModConfig.Instance.IsTestMode;
                if (LastFader == __instance && LastTestMode) return;
                LastFader = __instance;
                LastTestMode = true;
                TestField?.SetValue(__instance, true);
            }
        }

        [HarmonyPatch(typeof(PotionEffect_ElementalDamageBoost))]
        public static class PotionEffect_ElementalDamageBoost_Patch
        {
            [HarmonyPatch("SetStatusEffect")]
            [HarmonyPrefix]
            static bool SetStatusEffect_Prefix(PotionEffect_ElementalDamageBoost __instance, UnitAvatar avatar)
            {
                Tools.GetHighestDamageElemental(avatar, out string BaseName);
                if (!Tools.GetKeyWordToStatus(BaseName, out string StatusId)) return true;
                int Type = BaseStatsName.IndexOf(BaseName);

                avatar.AddOrphanedStatusInstance(StatusDatabase.CreateStatusEntity(StatusId, __instance.potionEffectValue));
                if (avatar.connectionToClient != null)
                    __instance.TargetShowEffect(avatar.connectionToClient, avatar.transform.position, Type);
                return false;
            }

            [HarmonyPatch("UserCode_TargetShowEffect__NetworkConnectionToClient__Vector2__Int32")]
            [HarmonyPrefix]
            static bool UserCode_TargetShowEffect_Prefix(PotionEffect_ElementalDamageBoost __instance, Vector2 pos, int type)
            {
                if (type != 4) return true;

                StatusInstance Status = StatusDatabase.CreateStatusEntity("WIND_DAMAGE", __instance.potionEffectValue);
                Loc.KeywordValue[] Keywords =
                [
                    new("STAT", Status.ToNameString(color: false, sprite: false)),
                    new("VALUE", Status.ToValueString())
                ];
                GameLogWriter.Instance.WriteLog(Loc.Convert(__instance.statLogString.ToString(), Keywords).Trim(), Color.white);
                UIManager.Pool.Spawn<UI_DamageParticle>(pos + UnityEngine.Random.insideUnitCircle)
                    .SetDamage(Status.ToSimpleString(reverse: true).Trim(), Color.white);
                return false;
            }
        }

        [HarmonyPatch(typeof(SalvageRewardCatalog))]
        public static class SalvageRewardCatalog_Patch
        {
            [HarmonyPatch("GetPool")]
            [HarmonyPostfix]
            static void GetPool_Postfix(EItemRarity __0, ref IReadOnlyList<SalvageReward> __result)
            {
                if (__0 != EItemRarity.Common && __0 != EItemRarity.Uncommon && __0 != EItemRarity.Rare) return;
                if (__result == null || __result.Count == 0) return;
                if (__result.Any(Reward => Reward.StatusID == "WIND_DAMAGE")) return;

                int FireValue = 0;
                foreach (SalvageReward Reward in __result)
                {
                    if (Reward.StatusID == "FIRE_DAMAGE")
                    {
                        FireValue = Reward.Value;
                        break;
                    }
                }
                if (FireValue == 0) return;

                List<SalvageReward> Pool = [.. __result];
                Pool.Add(new SalvageReward("WIND_DAMAGE", FireValue));
                __result = Pool;
            }
        }

    }
}
