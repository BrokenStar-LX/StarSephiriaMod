using HarmonyLib;
using Mirror;
using SPMod.ModContent;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using static ComboEffectBase;
using static Miracle;
using static SPMod.Tool.ModuleComponents;
using static Unity.VisualScripting.Member;
using static UnityEngine.GraphicsBuffer;
using static WeaponSkillSubAction;
using Object = UnityEngine.Object;
using StatusGroup = Charm_StatusInstance.StatusGroup;

namespace SPMod.Tool
{
    /// <summary>
    /// SPMod 专属的武器/技能数据结构。通用注册类（ModItem/ModWeapon/ModFireData 等）已迁到
    /// <see cref="StarToolBox.ModuleComponents"/>；这里只保留风武器等内容自用的嵌套类型。
    /// </summary>
    public static class ModuleComponents
    {
        public class LegacyofTheIllusionistAttackData
        {
            public int Count;
            public float AttackTime;
            public float AttackSpeed = 1f;
            public float CharmDamageMult = 0f;
            public int AttackStack = 1;
            public bool Check = false;
            public LegacyofTheIllusionistAttackData(int count, float attackTime)
            {
                Count = count;
                AttackTime = attackTime;
            }

            public void Update(WeaponSimple_GreatSword Weapon, UnitAvatar Player)
            {
                if (Count > 0)
                {
                    if (AttackTime <= 0f)
                    {
                        UnitAvatar Target = PlayerInputController.SearchTargetNearestPoint(Player, Player.transform.position, 40f);
                        if (Target != null)
                        {
                            Weapon.StartCoroutine(LegacyofTheIllusionistShootBullt(Weapon, Player, Target));
                            Count -= 1;
                            AttackTime += 1f;
                        }
                    }
                    else AttackTime -= Time.deltaTime * AttackSpeed;
                }
            }

            private IEnumerator LegacyofTheIllusionistShootBullt(WeaponSimple_GreatSword Weapon, UnitAvatar Player, UnitAvatar Target)
            {
                if (!Player.IsInBattle)
                    yield break;
                if (Target == null)
                    yield break;
                if (!Tools.GetPro("GreatswordLaser", out GameObject? Pro))
                    yield break;

                for(int i = 0; i < AttackStack; i++)
                {
                    Vector3 Pos = Weapon.FirePosition(0);
                    Vector3 Vec = Vector3.Normalize(Target.transform.position - Pos);
                    string Id = "[Star's Sephiria Mod]LightPrism";
                    float Damage = Tools.BaseStatToMax(Player) * 2f;
                    float Mult = Player.GetStatMultiplier(TextFile.MagicDamageBonus);
                    Mult *= Player.GetStatMultiplier(TextFile.MPSkillDamage);
                    Mult *= 1f + CharmDamageMult;
                    Damage *= Mult;
                    Bullet a = Bullet.Pool.Spawn(Pro, Pos, true, EDamageFromType.DirectAttack, Id, Damage, 0, 0f, Player, Player.GetHostileFactionLayers(EDamageFromType.DirectAttack), 0.3f, Pos, Pos + Vec * 3f, null, null, 0f, EDamageElementalType.Chaos, true);
                    a.useCustomColorType = Bullet.ECustomColorType.Chaos;
                    a.customColor = ChaosColor;
                    a.additionalCriticalChancePercent += Player.GetStatPercent(TextFile.MagicCritical);
                    a.additionalCriticalDamageRate += Player.GetCustomStatUnsafe(TextFile.MagicCriticalDamageBonus);

                    yield return new WaitForSeconds(0.3f / AttackSpeed);
                }
            }
        }

        public class YuisShortDaggerData(UnitAvatar TargetPlayer, int ManaValue)
        {
            public UnitAvatar Player = TargetPlayer;
            public int Value = ManaValue;
            public Timer EffectTimer = new(ManaValue * 0.1f);
            public string DamageId = "[Star's Sephiria Mod]EnchantedBlade";
            public void GetAttack(UnitAvatar Target)
            {
                float BaseDamage = Tools.BaseStatToMax(Player) * 5f;
                float Mult = Player.GetSpecialAttackMultiplier(true, true, true);
                Mult *= Player.GetStatMultiplier(TextFile.MPSkillDamage);
                float Damage = BaseDamage * Mult;
                var Dam = DamageInstance.GetDamage(Player, DamageId, Target.transform.position, 4294967295L, Damage, EDamageType.Slice, EDamageFromType.DirectAttack, Vector2.zero, 0, 0f);
                Dam.SetCustomColor(true, MagicColor);
                Target.ApplyDamage(Dam);
            }
        }

        public class SuccessorBoltData(ActiveSkill_Bolt Bolt, float CharmMult = 1f, int ExAttackStack = 1)
        {
            public EDamageElementalType Elemental = Bolt.elementalType;
            public float Base = Bolt.defaultDamageByLevel.SafeRandomAccess(Bolt.Level);
            public float Mult = Bolt.damagePercentByLevel.SafeRandomAccess(Bolt.Level);
            public int Count = (int)Bolt.fireCount * ExAttackStack;
            public bool isMultiShot = (bool)isMultiShotField.GetValue(Bolt);
            public int MultiShotCount = (int)multiShotCountField.GetValue(Bolt);
            public float MultiShotMult = (float)multiShotDamageRatioField.GetValue(Bolt);
            public float CharmDamageMult = CharmMult;
            public static FieldInfo isMultiShotField = AccessTools.Field(typeof(ActiveSkill_Bolt), "isMultiShot");
            public static FieldInfo multiShotCountField = AccessTools.Field(typeof(ActiveSkill_Bolt), "multiShotCount");
            public static FieldInfo multiShotDamageRatioField = AccessTools.Field(typeof(ActiveSkill_Bolt), "multiShotDamageRatio");
        }

        public class CloudAttackData
        {
            public bool StartAttack = false;
            public UnitAvatar Player;
            public UnitAvatar Target;
            public float DamageMult;
            public int Count;
            public float AttackCooling;
            public CloudAttackData(UnitAvatar player, UnitAvatar target, float damageMult = 1f, float attackCooling = 0.2f, int count = 1)
            {
                Player = player;
                Target = target;
                DamageMult = damageMult;
                AttackCooling = attackCooling;
                Count = count;
            }
            public IEnumerator UpdateCloudAttack(ComboEffect_DarkCloud ComboEffect)
            {
                if (ComboEffect == null) yield break;
                if (ComboEffect.comboCount < 2) yield break;
                if (ComboEffect.darkCloud <= 0) yield break;
                if (Target == null) yield break;
                if (Target.IsDead) yield break;

                for (int i = 0; i < Count; i++)
                {
                    ComboEffect.UseCloudToTarget(Target, (int)(DamageMult * 100f));
                    yield return new WaitForSeconds(AttackCooling);
                }
                StarSephiriaPatches.ModCloudAttack.Remove(this);
                yield break;
            }
        }

        public class HeatedBladeAttackData
        {
            public UnitAvatar Player;
            public UnitAvatar Target;
            public float Time;
            public HeatedBladeAttackData(UnitAvatar player, UnitAvatar target, float time)
            {
                Player = player;
                Target = target;
                Time = time;
            }
        }

        public class MomentAttackData
        {
            public UnitAvatar Player;
            public UnitAvatar Target;
            public int Count;
            public float TickTimer = 0.1f;
            public float BaseDamage = 0;
            public MomentAttackData(UnitAvatar player, UnitAvatar target, float damage, int count = 1)
            {
                Player = player;
                Target = target;
                Count = count;
                BaseDamage = damage;
            }
            public float GetDamage()
            {
                float Value = BaseDamage * 0.8f;
                Value *= Player.GetSpecialAttackMultiplier(IncludeWeaponDamage: true, IncludeDirectWeaponDamage: true);
                Value *= Player.GetDebuffMultiplier();
                return Value;
            }
            public IEnumerator UpdateMomentAttack(WeaponSimple_Katana Weapon)
            {
                if (Player == null) yield break;
                if (Target == null) yield break;
                if (Weapon == null) yield break;

                float Damage = GetDamage();
                Vector3 EulerAngles = Weapon.Networkowner.shoulder.transform.eulerAngles;
                for (int i = 0; i < Count; i++)
                {
                    if (Player.IsDead) yield break;
                    if (Target.IsDead) yield break;
                    if (Weapon == null) yield break;

                    int Max = 1;
                    float UseDamage = Damage * (1f + i * 0.05f);
                    if (Player.GetCustomStatUnsafe(ModText.WindErosionLuck) > UnityEngine.Random.Range(0, 100)) Max += 1;
                    for (int k = 0; k < Max; k++)
                    {
                        float Value = UnityEngine.Random.Range(0f, 360f);
                        EulerAngles.z += Value;

                        Vector3 Position = Target.TopdownActor.Position_Center;
                        NewWeaponFireData Data = LoadModContent.WindKatana_Moment.Data;
                        var Dam = DamageInstance.GetDamage(Player, "Weapon_SpecialAttack", Target.transform.position, 4294967295L, UseDamage,
                            EDamageType.Slice, EDamageFromType.DirectAttack, Vector2.zero, 0, 0f);
                        Dam.elementalType = ModElements.Wind;
                        Dam.ignoreDebuff = true;
                        Target.ApplyDamage(Dam);
                        if (NetworkClient.active)
                            Weapon.CreateBasicAttackSwingFxFullyManual(Data, Position, EulerAngles);
                        ModNetwork.SendWeaponSwingFx(Weapon.netId, ModNetwork.SwingFxMoment, Position, EulerAngles);
                    }
                    yield return new WaitForSeconds(TickTimer);
                }
                yield break;
            }
        }

        public class AirValveZone
        {
            public static readonly Dictionary<UnitAvatar, AirValveZone> Active = [];
            public const byte FxPulse = 0;
            public const byte FxTrigger = 1;

            public UnitAvatar Player;
            public Vector3 Position;
            public Coroutine? Handle;
            public MonoBehaviour? Host;
            public int Generation;

            private const float Radius = 3f;
            private const float Interval = 0.5f;
            private const int TickCount = 20;

            public AirValveZone(UnitAvatar player, Vector3 position)
            {
                Player = player;
                Position = position;
            }

            public static void Trigger(WeaponSimple_Crossbow Weapon, UnitAvatar Player, Vector3 Position)
            {
                if (Weapon == null || Player == null) return;

                if (Active.TryGetValue(Player, out AirValveZone? Zone) && Zone != null)
                {
                    if (Zone.Host != null && Zone.Handle != null)
                        Zone.Host.StopCoroutine(Zone.Handle);
                    Zone.Position = Position;
                }
                else
                {
                    Zone = new AirValveZone(Player, Position);
                    Active[Player] = Zone;
                }

                Zone.Host = Weapon;
                Zone.Handle = Weapon.StartCoroutine(Zone.Run(Weapon));

                Vector3 FxPos = Position;
                FxPos.y += 0.5f;
                PlayFx(FxPos, FxTrigger, Player);
                ModNetwork.SendWeaponFx(Player.netId, FxPos, FxTrigger);
            }

            private static void PlayFx(Vector3 Position, byte Event, UnitAvatar Owner)
            {
                if (!NetworkClient.active) return;
                int OwnerIndex = Owner != null && Owner.isOwned ? 1 : 0;
                var fx = ModFxPool.Spawn(Event == FxTrigger ? "AirValveGround" : "CyanOrb", Position, OwnerIndex);
                if (Event != FxTrigger)
                {
                    fx?.SetColor(new Color(1f, 1f, 1f, 0.2f));
                    fx?.SetScale(Vector3.one * 1.85f);
                }
            }

            public IEnumerator Run(WeaponSimple_Crossbow Weapon)
            {
                int Gen = ++Generation;
                float Damage = Player.GetCustomStatUnsafe(ModText.WindDamage) * 0.2f;
                Damage *= Player.GetSpecialAttackMultiplier(IncludeWeaponDamage: true);
                for (int i = 0; i < TickCount; i++)
                {
                    if (Gen != Generation) yield break;
                    if (Player == null || Player.IsDead) break;

                    foreach (UnitAvatar Target in Tools.SearchEnemiesInRange(Player, Position, Radius))
                    {
                        if (Target == null || Target.IsDead) continue;

                        var Dam = DamageInstance.GetDamage(Player, "Weapon_SpecialAttack", Target.transform.position, 4294967295L, Damage,
                            EDamageType.Slice, EDamageFromType.None, Vector2.zero, 0, 0f);
                        Dam.elementalType = ModElements.Wind;
                        Target.ApplyDamage(Dam);

                        bool falg = false;
                        foreach (CharacterDebuff Debuff in Target.Debuffs)
                        {
                            if (Debuff is CharacterDebuff_WindErosion)
                            {
                                if (Debuff.CurrentStack >= Debuff.MaxStackCount)
                                    falg = true;
                                break;
                            }
                        }
                        if (!falg) Target.ApplyDebuff(LoadModContent.WindErosion.Prefab, Player);
                    }
                    PlayFx(Position, FxPulse, Player);
                    if (Weapon != null)
                        ModNetwork.SendWeaponFx(Player.netId, Position, FxPulse);
                    yield return new WaitForSeconds(Interval);
                }
                if (Player != null && Active.TryGetValue(Player!, out AirValveZone? Current) && Current == this)
                    Active.Remove(Player!);
            }
        }

        public class ForgeAttackData(UnitAvatar player, UnitAvatar target, int count = 30)
        {
            public UnitAvatar Player = player;
            public UnitAvatar Target = target;
            public int Count = count;
            public float Interval = 0.4f;
            private float Timer;

            public void Refresh(UnitAvatar player, int count = 30)
            {
                Player = player;
                Count = count;
            }

            public bool TriggerNow()
            {
                if (Player == null || Player.IsDead) return true;
                if (Target == null || Target.IsDead) return true;
                if (Count <= 0) return true;
                Count--;
                Tick();
                return Count <= 0;
            }

            public float GetDamage()
            {
                float Value = Player.GetCustomStatUnsafe(ModText.WindDamage) * 0.5f;
                Charm_WindSword? WindSword = Player.FindPlayerCharm<Charm_WindSword>();
                if (WindSword != null)
                    Value *= 1f + WindSword.RequestCharmDamageBonusOnRoot() * 0.01f;
                Value *= Player.GetStatMultiplier(ModText.WindSwordDamage);
                Value *= Player.GetSpecialAttackMultiplier(IncludeWeaponDamage: true);
                return Value;
            }

            public bool Update(float DeltaTime)
            {
                if (Player == null || Player.IsDead) return true;
                if (Target == null || Target.IsDead) return true;

                Timer += DeltaTime;
                while (Timer >= Interval && Count > 0)
                {
                    Timer -= Interval;
                    Count--;
                    Tick();
                    if (Target == null || Target.IsDead) return true;
                }
                return Count <= 0;
            }

            private void Tick()
            {
                float Damage = GetDamage();
                if (Damage <= 0f) return;

                DamageInstance Dam = DamageInstance.GetDamage(Player, "Weapon_SpecialAttack", Target.transform.position, 4294967295L, Damage,
                    EDamageType.Slice, EDamageFromType.DirectAttack, Vector2.zero, 0, 0f);
                Dam.elementalType = ModElements.Wind;
                Target.ApplyDamage(Dam);
                PlayFx();
            }

            private static float FxHeight;
            private static bool FxHeightSearched;

            private static float GetFxHeight()
            {
                if (!FxHeightSearched)
                {
                    FxHeightSearched = true;
                    Sprite? FxSprite = Tools.LoadModSpriteForPath("EffectFx", "WindForge_FX0");
                    if (FxSprite != null)
                        FxHeight = FxSprite.rect.height / Mathf.Max(1f, FxSprite.pixelsPerUnit);
                }
                return FxHeight;
            }

            private void PlayFx()
            {
                if (Target == null) return;
                Vector3 Pos = Target.transform.position;
                Pos.y += GetFxHeight() * 0.25f;
                if (NetworkClient.active)
                    ModFxPool.Spawn("WindForge", Pos, Player.isOwned ? 1 : 0);
                ModNetwork.SendWeaponFx(Player.netId, Pos, SpModFxEvents.WeaponFxWindForge);
            }
        }
    }
}
