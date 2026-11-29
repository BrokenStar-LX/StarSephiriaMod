using SPMod.ModContent;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using static SPMod.Tool.ModuleComponents;

namespace SPMod.Tool
{
    /// <summary>
    /// SPMod 自己的属性/文本常量。原版玩家属性已迁到 <see cref="StarToolBox.TextFile"/>；
    /// 这里保留模组自定义属性（STAT_ 前缀、风属性、风之刃等）以及服装/武器 tooltip 文本。
    /// </summary>
    public static class ModText
    {
        #region 模组属性文本（原版属性见 StarToolBox.TextFile）
        /// <summary>模组属性：侵蚀层数</summary>
        public const string CurrentRosion = "STAT_CURRENTROSION";
        /// <summary>模组属性：每获得x叶子增加1%所有伤害放大</summary>
        public const string CoinToDamage = "STAT_COINTODAMAGE";
        /// <summary>模组属性：消耗叶子时返还</summary>
        public const string ReturnCoin = "STAT_RETURNCOIN";
        /// <summary>模组属性：获得叶子时获得经验</summary>
        public const string CoinToExp = "STAT_COINTOEXP";
        /// <summary>模组属性：乐谱数量</summary>
        public const string ScoreCount = "STAT_SCORECOUNT";
        /// <summary>模组属性：许愿池额外容量计算</summary>
        public const string MaxDimensionPocket = "STAT_MAXDIMENSIONPOCKET";
        /// <summary>模组属性：背包额外槽位</summary>
        public const string BrInventorySlot = "STAT_BRINVENTORYSLOT";
        /// <summary>模组属性：防御力转所有伤害</summary>
        public const string DefenseToAllDamage = "STAT_DEFENSETOALLDAMAGE";
        /// <summary>模组属性：每获得xMP再生增加1%消耗MP伤害</summary>
        public const string MPRegenToDamage = "STAT_MPREGENTODAMAGE";
        /// <summary>模组属性：冰霜武具额外倍率</summary>
        public const string FrostRelicAddMult = "STAT_FROSTRELICADDMULT";
        /// <summary>模组属性：全体玩家防御</summary>
        public const string AllPlayerDefense = "STAT_ALLPLAYERDEFENSE";
        /// <summary>模组属性：全体玩家所有伤害</summary>
        public const string AllPlayerAllDamage = "STAT_ALLPLAYERALLDAMAGE";
        /// <summary>模组属性：全体玩家元素伤害</summary>
        public const string AllPlayerElementalDamage = "STAT_ALLPLAYERELEMENTALDAMAGE";
        /// <summary>模组属性：全体玩家暴击几率</summary>
        public const string AllPlayerCrit = "STAT_ALLPLAYERCRIT";
        /// <summary>模组属性：绝对戒指效果</summary>
        public const string InvincinleSpiceialAttack = "STAT_INVINCIBLESPECIALATTACK";
        /// <summary>模组属性：望远镜数量</summary>
        public const string TelescopeCount = "STAT_TELESCOPECOUNT";
        /// <summary>模组属性：圣海碎片效果计数器</summary>
        public const string ScaleOfTheAstralSeaEffect = "STAT_SCALEOFTHEASTRALSEAEFFECT";
        /// <summary>模组属性：生态球效果</summary>
        public const string EcologicalSphereEffect = "STAT_ECOLOGICALSPHEREEFFECT";
        /// <summary>模组属性：反击</summary>
        public const string StrikeBack = "STAT_STRIKEBACK";
        /// <summary>模组属性：电冰体效果</summary>
        public const string ElectricIce = "STAT_ELECTRICICE";
        /// <summary>模组属性：同伴继承反击</summary>
        public const string CompanionStrikeBack = "STAT_COMPANIONSTRIKEBACK";
        /// <summary>模组属性：风属性伤害</summary>
        public const string WindDamage = "WINDDAMAGE";
        /// <summary>模组属性：风蚀伤害</summary>
        public const string WindErosionDamage = "STAT_WINDEROSIONDAMAGE";
        /// <summary>模组属性：风蚀基础倍率</summary>
        public const string WindErosionMult = "STAT_WINDEROSIONMULT";
        /// <summary>模组属性：风蚀可触发次数</summary>
        public const string WindErosionCount = "STAT_WINDEROSIONCOUNT";
        /// <summary>模组属性：风蚀额外触发概率</summary>
        public const string WindErosionLuck = "STAT_WINDEROSIONLUCK";
        /// <summary>模组属性：风蚀暴击伤害</summary>
        public const string WindErosionCritDamage = "STAT_WINDEROSIONCRITDAMAGE";
        /// <summary>模组属性：空气钟倍率</summary>
        public const string WindErosionDot = "STAT_WINDEROSIONDOT";
        /// <summary>模组属性：风帆倍率</summary>
        public const string WindErosionOverFlow = "STAT_WINDEROSIONOVERFLOW";
        /// <summary>模组属性：风帆额外倍率</summary>
        public const string WindErosionOverFlowAdd = "STAT_WINDEROSIONOVERFLOWADD";
        /// <summary>模组属性：风帆基础伤害</summary>
        public const string WindErosionOverFlowBase = "STAT_WINDEROSIONOVERFLOWBASE";
        /// <summary>模组属性：强化青绿色宝珠</summary>
        public const string CyanOrbUP = "STAT_CYANORBUP";
        /// <summary>模组属性：风之刃伤害</summary>
        public const string WindSwordDamage = "STAT_WINDSWORDDAMAGE";
        /// <summary>模组属性：风之刃攻击速度</summary>
        public const string WindSwordSpeed = "STAT_WINDSWORDSPEED";
        /// <summary>模组属性：风之刃攻击范围</summary>
        public const string WindSwordRange = "STAT_WINDSWORDRANGE";
        /// <summary>模组属性：风之刃额外攻击次数</summary>
        public const string WindSwordCount = "STAT_WINDSWORDCOUNT";
        /// <summary>模组属性：风之刃暴击伤害</summary>
        public const string WindSwordCritDamage = "STAT_WINDSWORDCRITDAMAGE";
        /// <summary>模组属性：风之刃基础倍率</summary>
        public const string WindSwordMult = "STAT_WINDSWORDMULT";
        /// <summary>模组属性：风之刃·狂澜</summary>
        public const string WindSwordGreatSword = "STAT_WINDSWORD_GREATSWORD";
        /// <summary>模组属性：风之刃·湍流</summary>
        public const string WindSwordTurbulence = "STAT_WINDSWORD_TURBULENCE";
        /// <summary>模组属性：风之刃·风灵箭</summary>
        public const string WindSwordSpiritDraw = "STAT_WINDSWORD_SPIRITDRAW";
        /// <summary>模组属性：风枢效果</summary>
        public const string WindPivotEffect = "STAT_WIND_PIVOT_EFFECT";

        #endregion
        #region 服装文本
        public static string Costume_PinkRabbit_2 => Tools.GetLocalization(nameof(Costume_PinkRabbit_2));
        public static string Costume_PinkRabbit_3 => Tools.GetLocalization(nameof(Costume_PinkRabbit_3));
        public static string Costume_MandarinRabbit_2 => Tools.GetLocalization(nameof(Costume_MandarinRabbit_2));
        public static string Costume_MandarinRabbit_3 => Tools.GetLocalization(nameof(Costume_MandarinRabbit_3));
        public static string Costume_BrownRabbit_2 => Tools.GetLocalization(nameof(Costume_BrownRabbit_2));
        public static string Costume_BrownRabbit_3 => Tools.GetLocalization(nameof(Costume_BrownRabbit_3));
        public static string Costume_WhiteWolf_2 => Tools.GetLocalization(nameof(Costume_WhiteWolf_2));
        public static string Costume_WhiteWolf_3 => Tools.GetLocalization(nameof(Costume_WhiteWolf_3));
        public static string Costume_Skeleton_1 => Tools.GetLocalization(nameof(Costume_Skeleton_1));
        public static string Costume_Skeleton_3 => Tools.GetLocalization(nameof(Costume_Skeleton_3));
        public static string Costume_FireCat_2 => Tools.GetLocalization(nameof(Costume_FireCat_2));
        public static string Costume_FireCat_3 => Tools.GetLocalization(nameof(Costume_FireCat_3));
        public static string Costume_Frog_2 => Tools.GetLocalization(nameof(Costume_Frog_2));
        public static string Costume_Frog_3 => Tools.GetLocalization(nameof(Costume_Frog_3));
        public static string Costume_WizardRabbit_2 => Tools.GetLocalization(nameof(Costume_WizardRabbit_2));
        public static string Costume_WizardRabbit_3 => Tools.GetLocalization(nameof(Costume_WizardRabbit_3));
        public static string Costume_Bat_2 => Tools.GetLocalization(nameof(Costume_Bat_2));
        public static string Costume_Bat_3 => Tools.GetLocalization(nameof(Costume_Bat_3));
        public static string Costume_Bird_2 => Tools.GetLocalization(nameof(Costume_Bird_2));
        public static string Costume_Bird_3 => Tools.GetLocalization(nameof(Costume_Bird_3));
        public static string Costume_Fox_2 => Tools.GetLocalization(nameof(Costume_Fox_2));
        public static string Costume_Fox_3 => Tools.GetLocalization(nameof(Costume_Fox_3));
        public static string Costume_Luck_2 => Tools.GetLocalization(nameof(Costume_Luck_2));
        public static string Costume_Luck_3 => Tools.GetLocalization(nameof(Costume_Luck_3));
        public static string Costume_Mole_2 => Tools.GetLocalization(nameof(Costume_Mole_2));
        public static string Costume_Mole_3 => Tools.GetLocalization(nameof(Costume_Mole_3));
        public static string Costume_HolyRabbit_2 => Tools.GetLocalization(nameof(Costume_HolyRabbit_2));
        public static string Costume_HolyRabbit_3 => Tools.GetLocalization(nameof(Costume_HolyRabbit_3));
        public static string Costume_Ghost_2 => Tools.GetLocalization(nameof(Costume_Ghost_2));
        public static string Costume_Ghost_3 => Tools.GetLocalization(nameof(Costume_Ghost_3));
        public static string Costume_Seren_2 => Tools.GetLocalization(nameof(Costume_Seren_2));
        public static string Costume_Seren_3 => Tools.GetLocalization(nameof(Costume_Seren_3));
        public static string Costume_Crocodile_2 => Tools.GetLocalization(nameof(Costume_Crocodile_2));
        public static string Costume_Crocodile_3 => Tools.GetLocalization(nameof(Costume_Crocodile_3));
        public static string Costume_WhiteRabbit_2 => Tools.GetLocalization(nameof(Costume_WhiteRabbit_2));
        public static string Costume_WhiteRabbit_3 => Tools.GetLocalization(nameof(Costume_WhiteRabbit_3));
        public static string Costume_RedHolyRabbit_2 => Tools.GetLocalization(nameof(Costume_RedHolyRabbit_2));
        public static string Costume_RedHolyRabbit_3 => Tools.GetLocalization(nameof(Costume_RedHolyRabbit_3));
        public static string Costume_DarkBrownRabbit_2 => Tools.GetLocalization(nameof(Costume_DarkBrownRabbit_2));
        public static string Costume_DarkBrownRabbit_3 => Tools.GetLocalization(nameof(Costume_DarkBrownRabbit_3));
        public static string Costume_Deer_1 => Tools.GetLocalization(nameof(Costume_Deer_1));
        public static string Costume_Deer_2 => Tools.GetLocalization(nameof(Costume_Deer_2));
        public static string Costume_Deer_3 => Tools.GetLocalization(nameof(Costume_Deer_3));
        public static string Costume_Squirrel_2 => Tools.GetLocalization(nameof(Costume_Squirrel_2));
        public static string Costume_Squirrel_3 => Tools.GetLocalization(nameof(Costume_Squirrel_3));
        public static string Costume_Otter_2 => Tools.GetLocalization(nameof(Costume_Otter_2));
        public static string Costume_Otter_3 => Tools.GetLocalization(nameof(Costume_Otter_3));
        public static string Costume_ArmoredRabbit_2 => Tools.GetLocalization(nameof(Costume_ArmoredRabbit_2));
        public static string Costume_ArmoredRabbit_3 => Tools.GetLocalization(nameof(Costume_ArmoredRabbit_3));
        public static string Costume_Turtle_2 => Tools.GetLocalization(nameof(Costume_Turtle_2));
        public static string Costume_Turtle_3 => Tools.GetLocalization(nameof(Costume_Turtle_3));
        public static string Costume_ForestCat_2 => Tools.GetLocalization(nameof(Costume_ForestCat_2));
        public static string Costume_ForestCat_3 => Tools.GetLocalization(nameof(Costume_ForestCat_3));
        #endregion
        #region 剑盾文本
        public static string Superconductor => Tools.GetLocalization(nameof(Superconductor));
        public static string BlindingSilence => Tools.GetLocalization(nameof(BlindingSilence));
        public static string BallistaSword => Tools.GetLocalization(nameof(BallistaSword));
        public static string CarrotSword => Tools.GetLocalization(nameof(CarrotSword));
        public static string CarrotSword2 => Tools.GetLocalization(nameof(CarrotSword2));
        public static string Excallion => Tools.GetLocalization(nameof(Excallion));
        public static string Rapier => Tools.GetLocalization(nameof(Rapier));
        public static string Rapier2 => Tools.GetLocalization(nameof(Rapier2));
        public static string KeenEyedRapier => Tools.GetLocalization(nameof(KeenEyedRapier));
        public static string StarTwinkle => Tools.GetLocalization(nameof(StarTwinkle));
        public static string ColdAnger => Tools.GetLocalization(nameof(ColdAnger));
        public static string StoneSword => Tools.GetLocalization(nameof(StoneSword));
        public static string TheIndomitable => Tools.GetLocalization(nameof(TheIndomitable));
        public static string WanderingAshes => Tools.GetLocalization(nameof(WanderingAshes));
        public static string MagicWand => Tools.GetLocalization(nameof(MagicWand));
        public static string PrismaticMagic => Tools.GetLocalization(nameof(PrismaticMagic));
        public static string GlacialBlade => Tools.GetLocalization(nameof(GlacialBlade));
        public static string BlizzardsEve => Tools.GetLocalization(nameof(BlizzardsEve));
        public static string GardenofNeedleIce => Tools.GetLocalization(nameof(GardenofNeedleIce));
        public static string GrippingFear => Tools.GetLocalization(nameof(GrippingFear));
        public static string GuardiansReturn => Tools.GetLocalization(nameof(GuardiansReturn));
        public static string FlameEaterHaetae => Tools.GetLocalization(nameof(FlameEaterHaetae));
        public static string SolisMissio => Tools.GetLocalization(nameof(SolisMissio));
        #endregion
        #region 大剑文本
        public static string BoneGearblade => Tools.GetLocalization(nameof(BoneGearblade));
        public static string CreakingSpine => Tools.GetLocalization(nameof(CreakingSpine));
        public static string FrostboundGreatsword => Tools.GetLocalization(nameof(FrostboundGreatsword));
        public static string EternalFrostGreatsword => Tools.GetLocalization(nameof(EternalFrostGreatsword));
        public static string IcicleSword => Tools.GetLocalization(nameof(IcicleSword));
        public static string GreatswordOfExorcism => Tools.GetLocalization(nameof(GreatswordOfExorcism));
        public static string RedSnakeCrush => Tools.GetLocalization(nameof(RedSnakeCrush));
        public static string SolisCineris => Tools.GetLocalization(nameof(SolisCineris));
        public static string TroublingDelight => Tools.GetLocalization(nameof(TroublingDelight));
        public static string PristineForm => Tools.GetLocalization(nameof(PristineForm));
        public static string LegacyoftheIllusionist => Tools.GetLocalization(nameof(LegacyoftheIllusionist));
        public static string Lazarion => Tools.GetLocalization(nameof(Lazarion));
        public static string CrimsonVortex => Tools.GetLocalization(nameof(CrimsonVortex));
        public static string TheInquisitor => Tools.GetLocalization(nameof(TheInquisitor));
        public static string WoodenClub => Tools.GetLocalization(nameof(WoodenClub));
        public static string MischievousPrank => Tools.GetLocalization(nameof(MischievousPrank));
        public static string SpikeClub => Tools.GetLocalization(nameof(SpikeClub));
        public static string LightningGreatSwordE3G => Tools.GetLocalization(nameof(LightningGreatSwordE3G));
        public static string LightningGreatSwordS3G => Tools.GetLocalization(nameof(LightningGreatSwordS3G));
        public static string SwarmingShadow => Tools.GetLocalization(nameof(SwarmingShadow));
        public static string SwiftRegret => Tools.GetLocalization(nameof(SwiftRegret));
        public static string Compliance => Tools.GetLocalization(nameof(Compliance));
        public static string ScatteredLonging => Tools.GetLocalization(nameof(ScatteredLonging));
        public static string Minimalism => Tools.GetLocalization(nameof(Minimalism));
        public static string TheSecond => Tools.GetLocalization(nameof(TheSecond));
        public static string BlackIronHalberd => Tools.GetLocalization(nameof(BlackIronHalberd));
        public static string Negligence => Tools.GetLocalization(nameof(Negligence));
        public static string LovingGaze => Tools.GetLocalization(nameof(LovingGaze));
        #endregion
        #region 匕首文本
        public static string SafeStart => Tools.GetLocalization(nameof(SafeStart));
        public static string LightlessBlade => Tools.GetLocalization(nameof(LightlessBlade));
        public static string PaleSmile => Tools.GetLocalization(nameof(PaleSmile));
        public static string LightningDagger => Tools.GetLocalization(nameof(LightningDagger));
        public static string OverhangingStormCloud => Tools.GetLocalization(nameof(OverhangingStormCloud));
        public static string LightningsWrath => Tools.GetLocalization(nameof(LightningsWrath));
        public static string TomeofMimicry => Tools.GetLocalization(nameof(TomeofMimicry));
        public static string Adonis => Tools.GetLocalization(nameof(Adonis));
        public static string HeatedBlade => Tools.GetLocalization(nameof(HeatedBlade));
        public static string SolisImber => Tools.GetLocalization(nameof(SolisImber));
        public static string JadeVestige => Tools.GetLocalization(nameof(JadeVestige));
        public static string UnboundImmersion => Tools.GetLocalization(nameof(UnboundImmersion));
        public static string FierceHumming => Tools.GetLocalization(nameof(FierceHumming));
        public static string CreepingDespair => Tools.GetLocalization(nameof(CreepingDespair));
        public static string DifficultTrial => Tools.GetLocalization(nameof(DifficultTrial));
        public static string ShadowofHope => Tools.GetLocalization(nameof(ShadowofHope));
        public static string AbsoluteEnvy => Tools.GetLocalization(nameof(AbsoluteEnvy));
        public static string AcademyMagicSwordLiberation => Tools.GetLocalization(nameof(AcademyMagicSwordLiberation));
        public static string DarkVeil => Tools.GetLocalization(nameof(DarkVeil));
        public static string FrozenSmelt => Tools.GetLocalization(nameof(FrozenSmelt));
        public static string Drífa => Tools.GetLocalization(nameof(Drífa));
        #endregion
        #region 弩文本
        public static string ExplosiveDevice => Tools.GetLocalization(nameof(ExplosiveDevice));
        public static string TheBarnacle => Tools.GetLocalization(nameof(TheBarnacle));
        public static string Twin => Tools.GetLocalization(nameof(Twin));
        public static string BountyHunter => Tools.GetLocalization(nameof(BountyHunter));
        public static string GunpowderSynthesis => Tools.GetLocalization(nameof(GunpowderSynthesis));
        public static string PurpleJacket => Tools.GetLocalization(nameof(PurpleJacket));
        public static string KalimsForm => Tools.GetLocalization(nameof(KalimsForm));
        public static string MarkStabilization => Tools.GetLocalization(nameof(MarkStabilization));
        public static string CloudGatherer => Tools.GetLocalization(nameof(CloudGatherer));
        public static string Minigun => Tools.GetLocalization(nameof(Minigun));
        public static string AccelerationCore => Tools.GetLocalization(nameof(AccelerationCore));
        public static string M9199 => Tools.GetLocalization(nameof(M9199));
        public static string XRA9 => Tools.GetLocalization(nameof(XRA9));
        public static string M9200 => Tools.GetLocalization(nameof(M9200));
        public static string MiniCannon => Tools.GetLocalization(nameof(MiniCannon));
        public static string SolisIubar => Tools.GetLocalization(nameof(SolisIubar));
        public static string RapidFreezeCrystal => Tools.GetLocalization(nameof(RapidFreezeCrystal));
        public static string ExpansionDevice => Tools.GetLocalization(nameof(ExpansionDevice));
        public static string RapidFireDevice => Tools.GetLocalization(nameof(RapidFireDevice));
        public static string EquippedwithGuidanceModule => Tools.GetLocalization(nameof(EquippedwithGuidanceModule));
        public static string RadiantDial => Tools.GetLocalization(nameof(RadiantDial));
        #endregion
        #region 太刀文本
        public static string Heidi => Tools.GetLocalization(nameof(Heidi));
        public static string SolisEkli => Tools.GetLocalization(nameof(SolisEkli));
        public static string BlazingHelbanus => Tools.GetLocalization(nameof(BlazingHelbanus));
        public static string LibrarySpectralSealingSociety => Tools.GetLocalization(nameof(LibrarySpectralSealingSociety));
        public static string LibrarySpectralSealingSociety2 => Tools.GetLocalization(nameof(LibrarySpectralSealingSociety2));
        public static string AdamahOath => Tools.GetLocalization(nameof(AdamahOath));
        public static string YuisShortDagger => Tools.GetLocalization(nameof(YuisShortDagger));
        public static string RendbladeHeavenrend => Tools.GetLocalization(nameof(RendbladeHeavenrend));
        public static string RendbladeRuinDance => Tools.GetLocalization(nameof(RendbladeRuinDance));
        public static string RendbladeDriftingWillow => Tools.GetLocalization(nameof(RendbladeDriftingWillow));
        public static string LongBladeOnohara => Tools.GetLocalization(nameof(LongBladeOnohara));
        public static string BeastMarksSwordHou => Tools.GetLocalization(nameof(BeastMarksSwordHou));
        public static string FamedSwordMuramasa => Tools.GetLocalization(nameof(FamedSwordMuramasa));
        public static string WinterSmithsDraftblade => Tools.GetLocalization(nameof(WinterSmithsDraftblade));
        public static string SilenceofEverfrost => Tools.GetLocalization(nameof(SilenceofEverfrost));
        public static string FragmentofNastrond => Tools.GetLocalization(nameof(FragmentofNastrond));
        public static string LightningFlash => Tools.GetLocalization(nameof(LightningFlash));
        public static string CeruleanCloudSwordArges => Tools.GetLocalization(nameof(CeruleanCloudSwordArges));
        public static string BreakplateBlade => Tools.GetLocalization(nameof(BreakplateBlade));
        #endregion
        #region 长棍文本
        public static string StaffOfGreatMight => Tools.GetLocalization(nameof(StaffOfGreatMight));
        public static string SolisBraca => Tools.GetLocalization(nameof(SolisBraca));
        public static string Viduka => Tools.GetLocalization(nameof(Viduka));
        public static string Nephorhax => Tools.GetLocalization(nameof(Nephorhax));
        public static string RuadhsleaSpear => Tools.GetLocalization(nameof(RuadhsleaSpear));
        public static string IlonicasSpiritStaff => Tools.GetLocalization(nameof(IlonicasSpiritStaff));
        public static string FuarscaSpear => Tools.GetLocalization(nameof(FuarscaSpear));
        public static string ScaleOfTheAstralSea => Tools.GetLocalization(nameof(ScaleOfTheAstralSea));
        public static string RinglessStaff => Tools.GetLocalization(nameof(RinglessStaff));
        public static string WeightOfTheSea => Tools.GetLocalization(nameof(WeightOfTheSea));
        public static string Malaspina => Tools.GetLocalization(nameof(Malaspina));
        public static string OraclesStaff => Tools.GetLocalization(nameof(OraclesStaff));
        public static string FiaolasJudgmentStaff => Tools.GetLocalization(nameof(FiaolasJudgmentStaff));
        public static string SacredJar => Tools.GetLocalization(nameof(SacredJar));
        public static string FormlessDance => Tools.GetLocalization(nameof(FormlessDance));
        public static string Successor => Tools.GetLocalization(nameof(Successor));
        #endregion

        public static bool InitializationCostumeText = false;
        public static Dictionary<string, string> CostumeTextMap = [];
        public static bool InitializationWeaponText = false;
        public static Dictionary<int, (string, int)> WeaponTextMap = [];
        public static void LoadText()
        {
            if (!InitializationCostumeText && ModConfig.Instance.EnableCostumeModifier)
            {
                InitializationCostumeText = true;
                CostumeTextMap = new Dictionary<string, string>
                {
                    {"PinkRabbit_2", GetCostumeTooltip(Costume_PinkRabbit_2)},
                    {"PinkRabbit_3", GetCostumeTooltip(Costume_PinkRabbit_3)},
                    {"MandarinRabbit_2", GetCostumeTooltip(Costume_MandarinRabbit_2)},
                    {"MandarinRabbit_3", GetCostumeTooltip(Costume_MandarinRabbit_3)},
                    {"BrownRabbit_2", GetCostumeTooltip(Costume_BrownRabbit_2)},
                    {"BrownRabbit_3", GetCostumeTooltip(Costume_BrownRabbit_3)},
                    {"WhiteWolf_2", GetCostumeTooltip(Costume_WhiteWolf_2)},
                    {"WhiteWolf_3", GetCostumeTooltip(Costume_WhiteWolf_3)},
                    {"Skeleton_1", GetCostumeTooltip(Costume_Skeleton_1)},
                    {"Skeleton_3", GetCostumeTooltip(Costume_Skeleton_3)},
                    {"FireCat_2", GetCostumeTooltip(Costume_FireCat_2)},
                    {"FireCat_3", GetCostumeTooltip(Costume_FireCat_3)},
                    {"Frog_2", GetCostumeTooltip(Costume_Frog_2)},
                    {"Frog_3", GetCostumeTooltip(Costume_Frog_3)},
                    {"WizardRabbit_2", GetCostumeTooltip(Costume_WizardRabbit_2)},
                    {"WizardRabbit_3", GetCostumeTooltip(Costume_WizardRabbit_3)},
                    {"Bat_2", GetCostumeTooltip(Costume_Bat_2)},
                    {"Bat_3", GetCostumeTooltip(Costume_Bat_3)},
                    {"Bird_2", GetCostumeTooltip(Costume_Bird_2)},
                    {"Bird_3", GetCostumeTooltip(Costume_Bird_3)},
                    {"Fox_2", GetCostumeTooltip(Costume_Fox_2)},
                    {"Fox_3", GetCostumeTooltip(Costume_Fox_3)},
                    {"Luck_2", GetCostumeTooltip(Costume_Luck_2)},
                    {"Luck_3", GetCostumeTooltip(Costume_Luck_3)},
                    {"Mole_2", GetCostumeTooltip(Costume_Mole_2)},
                    {"Mole_3", GetCostumeTooltip(Costume_Mole_3)},
                    {"HolyRabbit_2", GetCostumeTooltip(Costume_HolyRabbit_2)},
                    {"HolyRabbit_3", GetCostumeTooltip(Costume_HolyRabbit_3)},
                    {"Ghost_2", GetCostumeTooltip(Costume_Ghost_2)},
                    {"Ghost_3", GetCostumeTooltip(Costume_Ghost_3)},
                    {"Seren_2", GetCostumeTooltip(Costume_Seren_2)},
                    {"Seren_3", GetCostumeTooltip(Costume_Seren_3)},
                    {"Crocodile_2", GetCostumeTooltip(Costume_Crocodile_2)},
                    {"Crocodile_3", GetCostumeTooltip(Costume_Crocodile_3)},
                    {"WhiteRabbit_2", GetCostumeTooltip(Costume_WhiteRabbit_2)},
                    {"WhiteRabbit_3", GetCostumeTooltip(Costume_WhiteRabbit_3)},
                    {"RedHolyRabbit_2", GetCostumeTooltip(Costume_RedHolyRabbit_2)},
                    {"RedHolyRabbit_3", GetCostumeTooltip(Costume_RedHolyRabbit_3)},
                    {"DarkBrownRabbit_2", GetCostumeTooltip(Costume_DarkBrownRabbit_2)},
                    {"DarkBrownRabbit_3", GetCostumeTooltip(Costume_DarkBrownRabbit_3)},
                    {"Deer_1", GetCostumeTooltip(Costume_Deer_1)},
                    {"Deer_2", GetCostumeTooltip(Costume_Deer_2)},
                    {"Deer_3", GetCostumeTooltip(Costume_Deer_3)},
                    {"Squirrel_2", GetCostumeTooltip(Costume_Squirrel_2)},
                    {"Squirrel_3", GetCostumeTooltip(Costume_Squirrel_3)},
                    {"Otter_2", GetCostumeTooltip(Costume_Otter_2)},
                    {"Otter_3", GetCostumeTooltip(Costume_Otter_3)},
                    {"ArmoredRabbit_2", GetCostumeTooltip(Costume_ArmoredRabbit_2)},
                    {"ArmoredRabbit_3", GetCostumeTooltip(Costume_ArmoredRabbit_3)},
                    {"Turtle_2", GetCostumeTooltip(Costume_Turtle_2)},
                    {"Turtle_3", GetCostumeTooltip(Costume_Turtle_3)},
                    {"ForestCat_2", GetCostumeTooltip(Costume_ForestCat_2)},
                    {"ForestCat_3", GetCostumeTooltip(Costume_ForestCat_3)},
                };
            }
            if (!InitializationWeaponText && ModConfig.Instance.EnableWeaponModifier)
            {
                InitializationWeaponText = true;
                WeaponTextMap = new Dictionary<int, (string, int)>
                {
                    #region 剑盾
                    {WeaponIDs.Superconductor, (GetWeaponTooltip(Superconductor), WeaponIDs.Conductor)},
                    {WeaponIDs.BallistaSword, (GetWeaponTooltip(BallistaSword), WeaponIDs.Conductor)},
                    {WeaponIDs.BlindingSilence, (GetWeaponTooltip(BlindingSilence), WeaponIDs.Conductor)},
                    {WeaponIDs.CarrotSword, (GetWeaponTooltip(CarrotSword), WeaponIDs.DefaultSwordandShield)},
                    {WeaponIDs.CarrotSword2, (GetWeaponTooltip(CarrotSword2), WeaponIDs.CarrotSword)},
                    {WeaponIDs.Excallion, (GetWeaponTooltip(Excallion), WeaponIDs.CarrotSword)},
                    {WeaponIDs.Rapier, (GetWeaponTooltip(Rapier), WeaponIDs.DefaultSwordandShield)},
                    {WeaponIDs.Rapier2, (GetWeaponTooltip(Rapier2), WeaponIDs.Rapier)},
                    {WeaponIDs.KeenEyedRapier, (GetWeaponTooltip(KeenEyedRapier), WeaponIDs.Rapier)},
                    {WeaponIDs.StarTwinkle, (GetWeaponTooltip(StarTwinkle), WeaponIDs.ProtectionoftheFuzz)},
                    {WeaponIDs.ColdAnger, (GetWeaponTooltip(ColdAnger), WeaponIDs.ProtectionoftheFuzz)},
                    {WeaponIDs.StoneSword, (GetWeaponTooltip(StoneSword), WeaponIDs.ProtectionoftheFuzz)},
                    {WeaponIDs.TheIndomitable, (GetWeaponTooltip(TheIndomitable), WeaponIDs.UnityofOffenseandDefense)},
                    {WeaponIDs.WanderingAshes, (GetWeaponTooltip(WanderingAshes), WeaponIDs.UnityofOffenseandDefense)},
                    {WeaponIDs.MagicWand, (GetWeaponTooltip(MagicWand), WeaponIDs.DefaultSwordandShield)},
                    {WeaponIDs.PrismaticMagic, (GetWeaponTooltip(PrismaticMagic), WeaponIDs.MagicWand)},
                    {WeaponIDs.GlacialBlade, (GetWeaponTooltip(GlacialBlade), WeaponIDs.FrostShard)},
                    {WeaponIDs.BlizzardsEve, (GetWeaponTooltip(BlizzardsEve), WeaponIDs.FrostShard)},
                    {WeaponIDs.GardenofNeedleIce, (GetWeaponTooltip(GardenofNeedleIce), WeaponIDs.FrostShard)},
                    {WeaponIDs.GrippingFear, (GetWeaponTooltip(GrippingFear), WeaponIDs.TinyDestruction)},
                    {WeaponIDs.GuardiansReturn, (GetWeaponTooltip(GuardiansReturn), WeaponIDs.TinyDestruction)},
                    {WeaponIDs.FlameEaterHaetae, (GetWeaponTooltip(FlameEaterHaetae), WeaponIDs.Incendium)},
                    {WeaponIDs.SolisMissio, (GetWeaponTooltip(SolisMissio), WeaponIDs.Incendium)},
                    #endregion
                    #region 大剑
                    {WeaponIDs.BoneGearblade, (GetWeaponTooltip(BoneGearblade), WeaponIDs.SteelGreatsword)},
                    {WeaponIDs.CreakingSpine, (GetWeaponTooltip(CreakingSpine), WeaponIDs.BoneGearblade)},
                    {WeaponIDs.BloodlettingGearblade, ("", WeaponIDs.BoneGearblade)},
                    {WeaponIDs.FrostboundGreatsword, (GetWeaponTooltip(FrostboundGreatsword), WeaponIDs.SteelGreatsword)},
                    {WeaponIDs.EternalFrostGreatsword, (GetWeaponTooltip(EternalFrostGreatsword), WeaponIDs.FrostboundGreatsword)},
                    {WeaponIDs.IcicleSword, (GetWeaponTooltip(IcicleSword), WeaponIDs.FrostboundGreatsword)},
                    {WeaponIDs.GreatswordOfExorcism, (GetWeaponTooltip(GreatswordOfExorcism), WeaponIDs.FrostboundGreatsword)},
                    {WeaponIDs.RedSnakeCrush, (GetWeaponTooltip(RedSnakeCrush), WeaponIDs.TheEmberforged)},
                    {WeaponIDs.SolisCineris, (GetWeaponTooltip(SolisCineris), WeaponIDs.TheEmberforged)},
                    {WeaponIDs.TroublingDelight, (GetWeaponTooltip(TroublingDelight), WeaponIDs.SteelGreatsword)},
                    {WeaponIDs.LegacyofTheIllusionist, (GetWeaponTooltip(LegacyoftheIllusionist), WeaponIDs.TroublingDelight)},
                    {WeaponIDs.PristineForm, (GetWeaponTooltip(PristineForm), WeaponIDs.TroublingDelight)},
                    {WeaponIDs.Lazarion, (GetWeaponTooltip(Lazarion), WeaponIDs.TroublingDelight)},
                    {WeaponIDs.CrimsonVortex, (GetWeaponTooltip(CrimsonVortex), WeaponIDs.CrimsonThorn)},
                    {WeaponIDs.TheInquisitor, (GetWeaponTooltip(TheInquisitor), WeaponIDs.CrimsonThorn)},
                    {WeaponIDs.WoodenClub, (GetWeaponTooltip(WoodenClub), WeaponIDs.SteelGreatsword)},
                    {WeaponIDs.MischievousPrank, (GetWeaponTooltip(MischievousPrank), WeaponIDs.WoodenClub)},
                    {WeaponIDs.SpikeClub, (GetWeaponTooltip(SpikeClub), WeaponIDs.WoodenClub)},
                    {WeaponIDs.Negligence, (GetWeaponTooltip(Negligence), WeaponIDs.Hypersensitivity)},
                    {WeaponIDs.LovingGaze, (GetWeaponTooltip(LovingGaze), WeaponIDs.Hypersensitivity)},
                    {WeaponIDs.LightningGreatSwordE3G, (GetWeaponTooltip(LightningGreatSwordE3G), WeaponIDs.LightningGreatSwordE2G)},
                    {WeaponIDs.LightningGreatSwordS3G, (GetWeaponTooltip(LightningGreatSwordS3G), WeaponIDs.LightningGreatSwordE2G)},
                    {WeaponIDs.SwarmingShadow, (GetWeaponTooltip(SwarmingShadow), WeaponIDs.SteelGreatsword)},
                    {WeaponIDs.SwiftRegret, (GetWeaponTooltip(SwiftRegret), WeaponIDs.SwarmingShadow)},
                    {WeaponIDs.Compliance, (GetWeaponTooltip(Compliance), WeaponIDs.SwarmingShadow)},
                    {WeaponIDs.ScatteredLonging, (GetWeaponTooltip(ScatteredLonging), WeaponIDs.SwarmingShadow)},
                    {WeaponIDs.Minimalism, (GetWeaponTooltip(Minimalism), WeaponIDs.SteelGreatsword)},
                    {WeaponIDs.TheSecond, (GetWeaponTooltip(TheSecond), WeaponIDs.Minimalism)},
                    {WeaponIDs.BlackIronHalberd, (GetWeaponTooltip(BlackIronHalberd), WeaponIDs.Minimalism)},
                    #endregion
                    #region 匕首
                    {WeaponIDs.SafeStart, (GetWeaponTooltip(SafeStart), WeaponIDs.Dagger)},
                    {WeaponIDs.LightlessBlade, (GetWeaponTooltip(LightlessBlade), WeaponIDs.SafeStart)},
                    {WeaponIDs.PaleSmile, (GetWeaponTooltip(PaleSmile), WeaponIDs.SafeStart)},
                    {WeaponIDs.LightningDagger, (GetWeaponTooltip(LightningDagger), WeaponIDs.Dagger)},
                    {WeaponIDs.LightningsWrath, (GetWeaponTooltip(LightningsWrath), WeaponIDs.LightningDagger)},
                    {WeaponIDs.OverhangingStormCloud, (GetWeaponTooltip(OverhangingStormCloud), WeaponIDs.LightningDagger)},
                    {WeaponIDs.TomeOfMimicry, (GetWeaponTooltip(TomeofMimicry), WeaponIDs.AcademyEnchantedSword)},
                    {WeaponIDs.AcademyMagicSwordLiberation, (GetWeaponTooltip(AcademyMagicSwordLiberation), WeaponIDs.AcademyEnchantedSword)},
                    {WeaponIDs.DarkVeil, (GetWeaponTooltip(DarkVeil), WeaponIDs.AlpineEdelweiss)},
                    {WeaponIDs.Adonis, (GetWeaponTooltip(Adonis), WeaponIDs.AlpineEdelweiss)},
                    {WeaponIDs.HeatedBlade, (GetWeaponTooltip(HeatedBlade), WeaponIDs.FireDagger)},
                    {WeaponIDs.SolisImber, (GetWeaponTooltip(SolisImber), WeaponIDs.FireDagger)},
                    {WeaponIDs.JadeVestige, (GetWeaponTooltip(JadeVestige), WeaponIDs.Dagger)},
                    {WeaponIDs.UnboundImmersion, (GetWeaponTooltip(UnboundImmersion), WeaponIDs.JadeVestige)},
                    {WeaponIDs.FierceHumming, (GetWeaponTooltip(FierceHumming), WeaponIDs.JadeVestige)},
                    {WeaponIDs.CreepingDespair, (GetWeaponTooltip(CreepingDespair), WeaponIDs.AridBreeze)},
                    {WeaponIDs.DifficultTrial, (GetWeaponTooltip(DifficultTrial), WeaponIDs.AridBreeze)},
                    {WeaponIDs.ShadowofHope, (GetWeaponTooltip(ShadowofHope), WeaponIDs.OverTheDoorstep)},
                    {WeaponIDs.AbsoluteEnvy, (GetWeaponTooltip(AbsoluteEnvy), WeaponIDs.OverTheDoorstep)},
                    {WeaponIDs.FrozenSmelt, (GetWeaponTooltip(FrozenSmelt), WeaponIDs.DormantFrost)},
                    {WeaponIDs.Drífa, (GetWeaponTooltip(Drífa), WeaponIDs.DormantFrost)},
                    #endregion
                    #region 弩
                    {WeaponIDs.ExplosiveDevice, (GetWeaponTooltip(ExplosiveDevice), WeaponIDs.ScattershotShooter)},
                    {WeaponIDs.GunpowderSynthesis, (GetWeaponTooltip(GunpowderSynthesis), WeaponIDs.ScattershotShooter)},
                    {WeaponIDs.TheBarnacle, (GetWeaponTooltip(TheBarnacle), WeaponIDs.ScattershotShooter)},
                    {WeaponIDs.KalimsForm, (GetWeaponTooltip(KalimsForm), WeaponIDs.Kagumede)},
                    {WeaponIDs.PurpleJacket, (GetWeaponTooltip(PurpleJacket), WeaponIDs.Kagumede)},
                    {WeaponIDs.MarkStabilization, (GetWeaponTooltip(MarkStabilization), WeaponIDs.UnstableLightningMark)},
                    {WeaponIDs.CloudGatherer, (GetWeaponTooltip(CloudGatherer), WeaponIDs.UnstableLightningMark)},
                    {WeaponIDs.Minigun, (GetWeaponTooltip(Minigun), WeaponIDs.UnstableLightningMark)},
                    {WeaponIDs.AccelerationCore, (GetWeaponTooltip(AccelerationCore), WeaponIDs.ReloadDevice)},
                    {WeaponIDs.Twin, (GetWeaponTooltip(Twin), WeaponIDs.ReloadDevice)},
                    {WeaponIDs.BountyHunter, (GetWeaponTooltip(BountyHunter), WeaponIDs.ReloadDevice)},
                    {WeaponIDs.M9199, (GetWeaponTooltip(M9199), WeaponIDs.ColossalCrossbow)},
                    {WeaponIDs.XRA9, (GetWeaponTooltip(XRA9), WeaponIDs.M9199)},
                    {WeaponIDs.M9200, (GetWeaponTooltip(M9200), WeaponIDs.M9199)},
                    {WeaponIDs.MiniCannon, (GetWeaponTooltip(MiniCannon), WeaponIDs.FireMine)},
                    {WeaponIDs.SolisIubar, (GetWeaponTooltip(SolisIubar), WeaponIDs.FireMine)},
                    {WeaponIDs.EquippedwithGuidanceModule, (GetWeaponTooltip(EquippedwithGuidanceModule), WeaponIDs.FireMine)},
                    {WeaponIDs.RapidFreezeCrystal, (GetWeaponTooltip(RapidFreezeCrystal), WeaponIDs.FrostVeil)},
                    {WeaponIDs.ExpansionDevice, (GetWeaponTooltip(ExpansionDevice), WeaponIDs.FrostVeil)},
                    {WeaponIDs.RapidFireDevice, (GetWeaponTooltip(RapidFireDevice), WeaponIDs.EnhancedSpecialBolts)},
                    {WeaponIDs.RadiantDial, (GetWeaponTooltip(RadiantDial), WeaponIDs.EnhancedSpecialBolts)},
                    #endregion
                    #region 太刀
                    {WeaponIDs.Heidi, (GetWeaponTooltip(Heidi), WeaponIDs.Helbanus)},
                    {WeaponIDs.SolisEkli, (GetWeaponTooltip(SolisEkli), WeaponIDs.Helbanus)},
                    {WeaponIDs.BlazingHelbanus, (GetWeaponTooltip(BlazingHelbanus), WeaponIDs.Helbanus)},
                    {WeaponIDs.LibrarySpectralSealingSociety, (GetWeaponTooltip(LibrarySpectralSealingSociety), WeaponIDs.Blade)},
                    {WeaponIDs.LibrarySpectralSealingSociety2,(GetWeaponTooltip(LibrarySpectralSealingSociety2), WeaponIDs.LibrarySpectralSealingSociety)},
                    {WeaponIDs.AdamahOath, (GetWeaponTooltip(AdamahOath), WeaponIDs.TheAwaitingAzureblade)},
                    {WeaponIDs.YuisShortDagger, (GetWeaponTooltip(YuisShortDagger), WeaponIDs.TheAwaitingAzureblade)},
                    {WeaponIDs.RendbladeHeavenrend, (GetWeaponTooltip(RendbladeHeavenrend), WeaponIDs.Blade)},
                    {WeaponIDs.RendbladeRuinDance, (GetWeaponTooltip(RendbladeRuinDance), WeaponIDs.RendbladeHeavenrend)},
                    {WeaponIDs.RendbladeDriftingWillow, (GetWeaponTooltip(RendbladeDriftingWillow), WeaponIDs.RendbladeHeavenrend)},
                    {WeaponIDs.LongBladeOnohara, (GetWeaponTooltip(LongBladeOnohara), WeaponIDs.Blade)},
                    {WeaponIDs.BeastMarksSwordHou, (GetWeaponTooltip(BeastMarksSwordHou), WeaponIDs.LongBladeOnohara)},
                    {WeaponIDs.FamedSwordMuramasa, (GetWeaponTooltip(FamedSwordMuramasa), WeaponIDs.LongBladeOnohara)},
                    {WeaponIDs.WinterSmithsDraftblade, (GetWeaponTooltip(WinterSmithsDraftblade), WeaponIDs.Blade)},
                    {WeaponIDs.SilenceofEverfrost, (GetWeaponTooltip(SilenceofEverfrost), WeaponIDs.WinterSmithsDraftblade)},
                    {WeaponIDs.FragmentofNastrond, (GetWeaponTooltip(FragmentofNastrond), WeaponIDs.WinterSmithsDraftblade)},
                    {WeaponIDs.LightningFlash, (GetWeaponTooltip(LightningFlash), WeaponIDs.ThunderSwordBronte)},
                    {WeaponIDs.CeruleanCloudSwordArges, (GetWeaponTooltip(CeruleanCloudSwordArges), WeaponIDs.ThunderSwordBronte)},
                    {WeaponIDs.BreakplateBlade, (GetWeaponTooltip(BreakplateBlade), WeaponIDs.ArmorBender)},
                    #endregion
                    #region 长棍
                    {WeaponIDs.StaffOfGreatMight, (GetWeaponTooltip(StaffOfGreatMight), WeaponIDs.FlourishStaff)},
                    {WeaponIDs.IlonicasSpiritStaff, (GetWeaponTooltip(IlonicasSpiritStaff), WeaponIDs.FlourishStaff)},
                    {WeaponIDs.SolisBraca, (GetWeaponTooltip(SolisBraca), WeaponIDs.StaffOfEmbers)},
                    {WeaponIDs.FiaolasJudgmentStaff, (GetWeaponTooltip(FiaolasJudgmentStaff), WeaponIDs.StaffOfEmbers)},
                    {WeaponIDs.Viduka, (GetWeaponTooltip(Viduka), WeaponIDs.StaffOfStorms)},
                    {WeaponIDs.Nephorhax, (GetWeaponTooltip(Nephorhax), WeaponIDs.StaffOfStorms)},
                    {WeaponIDs.RuadhsleaSpear, (GetWeaponTooltip(RuadhsleaSpear), WeaponIDs.GeoroidSpear)},
                    {WeaponIDs.FuarscaSpear, (GetWeaponTooltip(FuarscaSpear), WeaponIDs.GeoroidSpear)},
                    {WeaponIDs.ScaleOfTheAstralSea, (GetWeaponTooltip(ScaleOfTheAstralSea), WeaponIDs.DistantStarlight)},
                    {WeaponIDs.RinglessStaff, (GetWeaponTooltip(RinglessStaff), WeaponIDs.DivineIronStaff)},
                    {WeaponIDs.WeightOfTheSea, (GetWeaponTooltip(WeightOfTheSea), WeaponIDs.DivineIronStaff)},
                    {WeaponIDs.Malaspina, (GetWeaponTooltip(Malaspina), WeaponIDs.StaffOfRime)},
                    {WeaponIDs.OraclesStaff, (GetWeaponTooltip(OraclesStaff), WeaponIDs.StaffOfRime)},
                    {WeaponIDs.SacredJar, (GetWeaponTooltip(SacredJar), WeaponIDs.Javelin)},
                    {WeaponIDs.FormlessDance, (GetWeaponTooltip(FormlessDance), WeaponIDs.Javelin)},
                    {WeaponIDs.Successor, (GetWeaponTooltip(Successor), WeaponIDs.Javelin)},
                    #endregion
                };
                KeywordDatabase.Modify("WeaponAction_LightningSpear", modifier => modifier.description = GetModTooltip("Superconductor_Effect"));
                KeywordDatabase.Modify("WeaponAction_CarrotAttack", modifier => modifier.description = GetModTooltip("CarrotSword2_Effect"));
                KeywordDatabase.Modify("WeaponAction_ShieldBash", modifier => modifier.description = GetModTooltip("StoneSword_Effect"));
                KeywordDatabase.Modify("Buff_RisingDread", modifier => modifier.description = GetModTooltip("GrippingFear_Effect"));
                KeywordDatabase.Modify("WeaponAction_ShieldThrow", modifier => modifier.description = GetModTooltip("GuardiansReturn_Effect"));
                KeywordDatabase.Modify("WeaponAction_Strike", modifier => modifier.description = GetModTooltip("FlameEaterHaetae_Effect"));
                KeywordDatabase.Modify("WeaponAction_FlameEater", modifier => modifier.description = GetModTooltip("FlameEaterHaetae_Effect2"));
                KeywordDatabase.Modify("WeaponAction_SolisMissio", modifier => modifier.description = GetModTooltip("SolisMissio_Effect"));
                KeywordDatabase.Modify("WeaponAction_Greatsword_Reassemble", modifier => modifier.description = GetModTooltip("BoneGearblade_Effect"));
                KeywordDatabase.Modify("WeaponAction_AmethystConjuration", modifier => modifier.description = GetModTooltip("Lazarion_Effect"));
                KeywordDatabase.Modify("WeaponAction_Greatsword_WoundExplosion", modifier => modifier.description = GetModTooltip("TheInquisitor_Effect"));
                KeywordDatabase.Modify("WeaponAction_ThrowDagger", modifier => modifier.description = GetModTooltip("HeatedBlade_Effect"));
                KeywordDatabase.Modify("WeaponAction_Dagger_BladeZone", modifier => modifier.description = GetModTooltip("ShadowofHope_Effect"));
                KeywordDatabase.Modify("WeaponAction_FuryMP", modifier => modifier.description = GetModTooltip("AcademyMagicSwordLiberation_Effect"));
                KeywordDatabase.Modify("Buff_ThrowComp", modifier => modifier.description = GetModTooltip("DarkVeil_Effect"));
                KeywordDatabase.Modify("WeaponAction_AmmoCompression", modifier => modifier.description = GetModTooltip("M9199_Effect"));
                KeywordDatabase.Modify("WeaponAction_Overheat", modifier => modifier.description = GetModTooltip("Heidi_Effect"));
                KeywordDatabase.Modify("WeaponAction_Eclipse", modifier => modifier.description = GetModTooltip("SolisEkli_Effect"));
                KeywordDatabase.Modify("WeaponAction_SheathAttackFast", modifier => modifier.description = GetModTooltip("FamedSwordMuramasa_Effect"));
                KeywordDatabase.Modify("FrostRelic_Nastrond", modifier => modifier.description = GetModTooltip("FragmentofNastrond_Effect"));
                KeywordDatabase.Modify("WeaponAction_Issen", modifier => modifier.description = GetModTooltip("LightningFlash_Effect"));
                KeywordDatabase.Modify("WeaponAction_FlameSpear", modifier => modifier.description = GetModTooltip("SolisBraca_Effect"));
                KeywordDatabase.Modify("WeaponAction_ThrowCloudBottle", modifier => modifier.description = GetModTooltip("Nephorhax_Effect"));
                KeywordDatabase.Modify("WeaponAction_StaffBolt", modifier => modifier.description = GetModTooltip("IlonicasSpiritStaff_Effect"));
                KeywordDatabase.Modify("WeaponAction_StaffCrystalExplosion", modifier => modifier.description = GetModTooltip("ScaleOfTheAstralSea_Effect"));
                KeywordDatabase.Modify("Buff_StaffGuardExtend", modifier => modifier.description = GetModTooltip("WeightOfTheSea_Effect"));
                KeywordDatabase.Modify("WeaponAction_DeflectingIce", modifier => modifier.description = GetModTooltip("SilenceofEverfrost_Effect"));
                KeywordDatabase.Modify("Buff_Hardening", modifier => modifier.description = GetModTooltip("BreakplateBlade_Effect"));
                KeywordDatabase.Modify("WeaponAction_MoneyWhirlwind", modifier => modifier.description = GetModTooltip("MischievousPrank_Effect"));
                KeywordDatabase.Modify("WeaponAction_C4BombExplosion", modifier => modifier.description = GetModTooltip("TheBarnacle_Effect"));
                KeywordDatabase.Modify("Buff_EnhancedReassemble", modifier => modifier.description = GetModTooltip("BloodlettingGearblade"));
                KeywordDatabase.Modify("WeaponAction_CloudSlash", modifier => modifier.description = GetModTooltip("CeruleanCloudSwordArges_Effect1"));
                KeywordDatabase.Modify("ResidualLightning", modifier => modifier.description = GetModTooltip("CeruleanCloudSwordArges_Effect2"));
                KeywordDatabase.Modify("Buff_Katana_Nanmu", modifier => modifier.description = GetModTooltip("RendbladeRuinDance_Effect"));
                KeywordDatabase.Modify("Buff_Greatsword_ChainSlash", modifier => modifier.description = GetModTooltip("ScatteredLonging_Effect"));
                KeywordDatabase.Modify("WeaponAction_Greatsword_DualSlash", modifier => modifier.description = GetModTooltip("ScatteredLonging_Effect2"));
                KeywordDatabase.Modify("Debuff_Exposed", modifier => modifier.description = GetModTooltip("KeenEyedRapier_Effect"));
                KeywordDatabase.Modify("LightArrow", modifier => modifier.description = GetModTooltip("RadiantDial_Effect"));
                KeywordDatabase.Modify("WeaponAction_FullBloom", modifier => modifier.description = GetModTooltip("RadiantDial_Effect2"));
            }
        }

        // 颜色标签（不变）
        private const string GreenColorTag = "<color=#00FF00>";
        private const string RedColorTag = "<color=#FF0000>";
        private const string ColorEndTag = "</color>";

        // 所有本地化文本
        private static string GreenTag => Tools.GetLocalization("Tooltip_GreenTag");
        private static string RedTag => Tools.GetLocalization("Tooltip_RedTag");
        public static void InitTooltipLocalization()
        {
            InitializationCostumeText = false;
            InitializationWeaponText = false;
            // 包括工具库自带的通用词条；描述统一用 ModKeyword_{ID}_Effect。
            foreach (ModKeyWord Data in ToolBoxContent.Keywords)
            {
                KeywordDatabase.Modify(Data.ID, modifier =>
                {
                    modifier.description = GetModTooltip($"ModKeyword_{Data.ID}_Effect");
                });
            }
        }

        private static string ConvertTooltipLine(string line)
        {
            line = FormatLine(line);
            line = KeywordDatabase.Convert(line);
            return AddStringIcon(line);
        }

        public static string GetCostumeTooltip(string OrigString)
        {
            if (string.IsNullOrEmpty(OrigString))
            {
                return string.Empty;
            }
            try
            {
                StringBuilder stringBuilder = new();
                string greenTag = GreenTag;
                string redTag = RedTag;
                string[] lines = OrigString.Split(['\n'], StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    string tempLine = line.Trim();
                    if (string.IsNullOrEmpty(tempLine))
                    {
                        continue;
                    }
                    string lineColor = "";
                    if (tempLine.Contains(greenTag, StringComparison.Ordinal))
                    {
                        lineColor = GreenColorTag;
                        tempLine = tempLine.Replace(greenTag, "").Trim();
                    }
                    else if (tempLine.Contains(redTag, StringComparison.Ordinal))
                    {
                        lineColor = RedColorTag;
                        tempLine = tempLine.Replace(redTag, "").Trim();
                    }
                    string formattedLine = ConvertTooltipLine(tempLine);
                    if (!string.IsNullOrEmpty(lineColor) && !string.IsNullOrEmpty(formattedLine))
                    {
                        formattedLine = $"{lineColor}{formattedLine}{ColorEndTag}";
                    }
                    if (!string.IsNullOrWhiteSpace(formattedLine))
                    {
                        stringBuilder.Append("- ").AppendLine(formattedLine);
                    }
                }
                return stringBuilder.ToString().TrimEnd('\r', '\n');
            }
            catch(Exception ex)
            {
                StarSephiriaMod.LogError($"服装提示加载失败{ex}");
                return Tools.GetLocalization("Tooltip_LoadFailed");
            }
        }
        public static string GetWeaponTooltip(string OrigString)
        {
            if (string.IsNullOrEmpty(OrigString))
            {
                return string.Empty;
            }
            try
            {
                StringBuilder stringBuilder = new();
                string[] lines = OrigString.Split(['\n'], StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    string tempLine = line.Trim();
                    if (string.IsNullOrEmpty(tempLine))
                    {
                        continue;
                    }
                    string formattedLine = ConvertTooltipLine(tempLine);
                    if (string.IsNullOrWhiteSpace(formattedLine))
                    {
                        continue;
                    }
                    if (stringBuilder.Length > 0)
                    {
                        stringBuilder.Append('\n');
                    }
                    stringBuilder.Append(formattedLine);
                }
                return stringBuilder.ToString();
            }
            catch (Exception ex)
            {
                StarSephiriaMod.LogError($"武器提示加载失败{ex}");
                return Tools.GetLocalization("Tooltip_LoadFailed");
            }
        }
        public static LocalizedString GetModTooltip(string Name)
        {
            string Text = ConvertTooltipLine(Tools.GetLocalization(Name));
            return new LocalizedString(Text);
        }
        public static string AddStringIcon(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return string.Empty;
            }
            try
            {
                line = line.Replace("{VALUE}", "");
                line = line.Replace(Tools.GetLocalization("AddIcon_Source_AttackCount"), Tools.GetLocalization("AddIcon_Target_AttackCount"));
                line = line.Replace(Tools.GetLocalization("AddIcon_Source_ExtraTrigger"), Tools.GetLocalization("AddIcon_Target_ExtraTrigger"));
                line = line.Replace(Tools.GetLocalization("AddIcon_Source_ExtraPickup"), Tools.GetLocalization("AddIcon_Target_ExtraPickup"));
                line = line.Replace(Tools.GetLocalization("AddIcon_Source_SwordEnergy"), $"{Tools.GetLocalization("AddIcon_Target_SwordEnergy")}{KeywordDatabase.GetEntity("PhysicalDamage").GetIcon()}");
                line = line.Replace(Tools.GetLocalization("AddIcon_Source_ExtraDamage"), Tools.GetLocalization("AddIcon_Target_DamageDealt"));
                return line;
            }
            catch (Exception ex)
            {
                StarSephiriaMod.LogError($"自定义文本替换失败{ex}");
                return line;
            }
        }

        private static readonly Regex tokenRegex = new(
            @"\{(?<sign>[+\-])(?<value>\d+(?:\.\d+)?%?)\}|\{(?<mul>[×xX])(?<percent>\d+(?:\.\d+)?)%\}",
            RegexOptions.Compiled);
        public static string FormatLine(string line)
        {
            try
            {
                return tokenRegex.Replace(line, match =>
                {
                    if (match.Groups["mul"].Success)
                    {
                        int percent = int.Parse(match.Groups["percent"].Value);
                        string Mtext = $"×{percent}%";

                        return percent >= 100
                            ? $" {GreenColorTag}{Mtext}{ColorEndTag} "
                            : $" {RedColorTag}{Mtext}{ColorEndTag} ";
                    }

                    string value = match.Groups["value"].Value;
                    bool isAdd = match.Groups["sign"].Value == "+";
                    string text = isAdd ? $"+{value}" : $"-{value}";

                    return isAdd
                        ? $" {GreenColorTag}{text}{ColorEndTag} "
                        : $" {RedColorTag}{text}{ColorEndTag} ";
                });
            }
            catch (Exception ex)
            {
                StarSephiriaMod.LogError($"符号文本替换失败{ex}");
                return line;
            }
        }
    }
}
