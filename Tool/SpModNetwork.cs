using Mirror;
using System.Collections.Generic;
using UnityEngine;

namespace SPMod.Tool
{
    /// <summary>
    /// SPMod 专属网络通道：武器 HUD 同步与服装幻化。
    /// 通用 RPC 框架（事件/冷却/刀光/武器 FX）已迁到 <see cref="StarToolBox.ModNetwork"/>；
    /// 这里沿用同一个 ModId，额外注册 hud/transmog 通道。
    /// </summary>
    public static class SpModNetwork
    {
        private const string RpcHudSuffix = "hud";
        private const string RpcTransmogSuffix = "transmog";
        private const string CmdTransmogSetSuffix = "transmogSet";
        private const string CmdTransmogSyncSuffix = "transmogSync";

        private static string RpcHud => ModNetwork.ModId + ":" + RpcHudSuffix;
        private static string RpcTransmog => ModNetwork.ModId + ":" + RpcTransmogSuffix;
        private static string CmdTransmogSet => ModNetwork.ModId + ":" + CmdTransmogSetSuffix;
        private static string CmdTransmogSync => ModNetwork.ModId + ":" + CmdTransmogSyncSuffix;

        /// <summary>HUD 快照：SPMod 的武器层数/计时器。字段较多时按变化比较，避免每帧发包。</summary>
        private struct HudState
        {
            public int YuisMagic;
            public int HeidiHeat;
            public int MinimalismStack;
            public int EverfrostStack;
            public int RuadhsleaStacks;
            public int FrozenSmelt;
            public int LightningsWrath;
            public float DraftbladeRemain;
            public float DraftbladeTotal;
            public float RuadhsleaRemain;
            public float RuadhsleaTotal;
            public float FiaolasRemain;
            public float FiaolasTotal;
            public float GlacialBladeRemain;
            public float GlacialBladeTotal;
            public float OtterRemain;
            public float OtterTotal;
            public float BrownRabbitRemain;
            public float BrownRabbitTotal;
        }

        private static readonly Dictionary<UnitAvatar, HudState> LastHud = [];
        private static readonly Dictionary<UnitAvatar, float> LastHudTime = [];

        /// <summary>服务端的幻化缓存：PlayerAvatar netId → skinID，用于中途加入时补发。</summary>
        private static readonly Dictionary<uint, string> ServerTransmog = [];

        /// <summary>注册 SPMod 专属通道（hud/transmog）。通用通道由 ModNetwork.RegisterHandlers 负责。</summary>
        public static void RegisterHandlers()
        {
            ToolBoxLog.Network("注册 SPMod HUD/幻化网络通道");
            ModNetwork.RegisterHandlers();
            ModRpc.RegisterRpc<UnitAvatar>(ModNetwork.ModId, RpcHudSuffix, OnModWeaponHudRpc);
            ModRpc.RegisterRpc<PlayerAvatar>(ModNetwork.ModId, RpcTransmogSuffix, OnModTransmogRpc);
            ModRpc.RegisterCommand<PlayerAvatar>(ModNetwork.ModId, CmdTransmogSetSuffix, OnModTransmogSetCommand);
            ModRpc.RegisterCommand<PlayerAvatar>(ModNetwork.ModId, CmdTransmogSyncSuffix, OnModTransmogSyncCommand);
        }

        public static void RegisterClientHandlers()
        {
            ModNetwork.RegisterClientHandlers();
            RegisterHandlers();
        }

        public static void SendWeaponHud(UnitAvatar Avatar)
        {
            if (!NetworkServer.active || Avatar == null) return;

            HudState Msg = new();
            if (WeaponPatch.YuisShortDaggerMagic.TryGetValue(Avatar, out int YuisMagic)) Msg.YuisMagic = YuisMagic;
            if (WeaponPatch.HeidiDashAttack.TryGetValue(Avatar, out int HeidiHeat)) Msg.HeidiHeat = HeidiHeat;
            if (WeaponPatch.MinimalismDashAttack.TryGetValue(Avatar, out int Minimalism)) Msg.MinimalismStack = Minimalism;
            if (WeaponPatch.SilenceofEverfrostAttack.TryGetValue(Avatar, out int Everfrost)) Msg.EverfrostStack = Everfrost;
            if (WeaponPatch.RuadhsleaSpearBuff.TryGetValue(Avatar, out int RuadhsleaStacks)) Msg.RuadhsleaStacks = RuadhsleaStacks;
            if (WeaponPatch.FrozenSmeltEffect.TryGetValue(Avatar, out int FrozenSmelt)) Msg.FrozenSmelt = FrozenSmelt;
            if (WeaponPatch.LightningsWrathEffect.TryGetValue(Avatar, out int LightningsWrath)) Msg.LightningsWrath = LightningsWrath;
            if (WeaponPatch.DraftbladeAttack.TryGetValue(Avatar, out Timer Draftblade))
            {
                Msg.DraftbladeRemain = Draftblade.GetRemainingTime();
                Msg.DraftbladeTotal = Draftblade.time;
            }
            if (WeaponPatch.RuadhsleaSpearTime.TryGetValue(Avatar, out Timer Ruadhslea))
            {
                Msg.RuadhsleaRemain = Ruadhslea.GetRemainingTime();
                Msg.RuadhsleaTotal = Ruadhslea.time;
            }
            if (WeaponPatch.FiaolasJudgmentStaffBuff.TryGetValue(Avatar, out Timer Fiaolas))
            {
                Msg.FiaolasRemain = Fiaolas.GetRemainingTime();
                Msg.FiaolasTotal = Fiaolas.time;
            }
            if (WeaponPatch.GlacialBladeEffect.TryGetValue(Avatar, out Timer GlacialBlade))
            {
                Msg.GlacialBladeRemain = GlacialBlade.GetRemainingTime();
                Msg.GlacialBladeTotal = GlacialBlade.time;
            }
            if (StarSephiriaMod.Otter3_AddCrit.TryGetValue(Avatar, out Timer Otter))
            {
                Msg.OtterRemain = Otter.GetRemainingTime();
                Msg.OtterTotal = Otter.time;
            }
            if (StarSephiriaMod.BrownRabbit2Hit.TryGetValue(Avatar.Name, out Timer BrownRabbit))
            {
                Msg.BrownRabbitRemain = BrownRabbit.GetRemainingTime();
                Msg.BrownRabbitTotal = BrownRabbit.time;
            }

            bool HasPrev = LastHud.TryGetValue(Avatar, out HudState Prev);
            bool Changed = !HasPrev || !SameHud(Msg, Prev);

            if (IsHudEmpty(Msg))
            {
                LastHud[Avatar] = Msg;
                LastHudTime.Remove(Avatar);
                if (Changed && HasPrev) SendHud(Avatar, Msg);
                return;
            }

            // 非空快照每秒至少发一次，保证中途加入的客机能收到当前值
            bool Heartbeat = !LastHudTime.TryGetValue(Avatar, out float Last) || Time.time - Last >= 1f;
            if (!Changed && !Heartbeat) return;

            LastHud[Avatar] = Msg;
            LastHudTime[Avatar] = Time.time;
            SendHud(Avatar, Msg);
        }

        private static void SendHud(UnitAvatar Avatar, HudState Msg)
        {
            ModRpc.Send(Avatar, RpcHud, Writer =>
            {
                Writer.WriteVarInt(Msg.YuisMagic);
                Writer.WriteVarInt(Msg.HeidiHeat);
                Writer.WriteVarInt(Msg.MinimalismStack);
                Writer.WriteVarInt(Msg.EverfrostStack);
                Writer.WriteVarInt(Msg.RuadhsleaStacks);
                Writer.WriteVarInt(Msg.FrozenSmelt);
                Writer.WriteVarInt(Msg.LightningsWrath);
                Writer.WriteFloat(Msg.DraftbladeRemain);
                Writer.WriteFloat(Msg.DraftbladeTotal);
                Writer.WriteFloat(Msg.RuadhsleaRemain);
                Writer.WriteFloat(Msg.RuadhsleaTotal);
                Writer.WriteFloat(Msg.FiaolasRemain);
                Writer.WriteFloat(Msg.FiaolasTotal);
                Writer.WriteFloat(Msg.GlacialBladeRemain);
                Writer.WriteFloat(Msg.GlacialBladeTotal);
                Writer.WriteFloat(Msg.OtterRemain);
                Writer.WriteFloat(Msg.OtterTotal);
                Writer.WriteFloat(Msg.BrownRabbitRemain);
                Writer.WriteFloat(Msg.BrownRabbitTotal);
            });
        }

        /// <summary>玩家离开/销毁时清掉 HUD 缓存，避免字典残留。</summary>
        public static void RemoveHudCache(UnitAvatar Avatar)
        {
            if (Avatar == null) return;
            LastHud.Remove(Avatar);
            LastHudTime.Remove(Avatar);
        }

        public static void ResetHudCache()
        {
            LastHud.Clear();
            LastHudTime.Clear();
        }

        private static bool SameHud(in HudState A, in HudState B)
        {
            return A.YuisMagic == B.YuisMagic
                && A.HeidiHeat == B.HeidiHeat
                && A.MinimalismStack == B.MinimalismStack
                && A.EverfrostStack == B.EverfrostStack
                && A.RuadhsleaStacks == B.RuadhsleaStacks
                && A.FrozenSmelt == B.FrozenSmelt
                && A.LightningsWrath == B.LightningsWrath
                && A.DraftbladeRemain == B.DraftbladeRemain
                && A.DraftbladeTotal == B.DraftbladeTotal
                && A.RuadhsleaRemain == B.RuadhsleaRemain
                && A.RuadhsleaTotal == B.RuadhsleaTotal
                && A.FiaolasRemain == B.FiaolasRemain
                && A.FiaolasTotal == B.FiaolasTotal
                && A.GlacialBladeRemain == B.GlacialBladeRemain
                && A.GlacialBladeTotal == B.GlacialBladeTotal
                && A.OtterRemain == B.OtterRemain
                && A.OtterTotal == B.OtterTotal
                && A.BrownRabbitRemain == B.BrownRabbitRemain
                && A.BrownRabbitTotal == B.BrownRabbitTotal;
        }

        private static bool IsHudEmpty(in HudState M)
        {
            return M.YuisMagic == 0
                && M.HeidiHeat == 0
                && M.MinimalismStack == 0
                && M.EverfrostStack == 0
                && M.RuadhsleaStacks == 0
                && M.FrozenSmelt == 0
                && M.LightningsWrath == 0
                && M.DraftbladeRemain == 0f
                && M.RuadhsleaRemain == 0f
                && M.FiaolasRemain == 0f
                && M.GlacialBladeRemain == 0f
                && M.OtterRemain == 0f
                && M.BrownRabbitRemain == 0f;
        }

        private static void OnModWeaponHudRpc(UnitAvatar Avatar, NetworkReader Reader)
        {
            if (NetworkServer.active) return;

            int YuisMagic = Reader.ReadVarInt();
            int HeidiHeat = Reader.ReadVarInt();
            int MinimalismStack = Reader.ReadVarInt();
            int EverfrostStack = Reader.ReadVarInt();
            int RuadhsleaStacks = Reader.ReadVarInt();
            int FrozenSmelt = Reader.ReadVarInt();
            int LightningsWrath = Reader.ReadVarInt();
            float DraftbladeRemain = Reader.ReadFloat();
            float DraftbladeTotal = Reader.ReadFloat();
            float RuadhsleaRemain = Reader.ReadFloat();
            float RuadhsleaTotal = Reader.ReadFloat();
            float FiaolasRemain = Reader.ReadFloat();
            float FiaolasTotal = Reader.ReadFloat();
            float GlacialBladeRemain = Reader.ReadFloat();
            float GlacialBladeTotal = Reader.ReadFloat();
            float OtterRemain = Reader.ReadFloat();
            float OtterTotal = Reader.ReadFloat();
            float BrownRabbitRemain = Reader.ReadFloat();
            float BrownRabbitTotal = Reader.ReadFloat();

            ApplyHudInt(WeaponPatch.YuisShortDaggerMagic, Avatar, YuisMagic);
            ApplyHudInt(WeaponPatch.HeidiDashAttack, Avatar, HeidiHeat);
            ApplyHudInt(WeaponPatch.MinimalismDashAttack, Avatar, MinimalismStack);
            ApplyHudInt(WeaponPatch.SilenceofEverfrostAttack, Avatar, EverfrostStack);
            ApplyHudInt(WeaponPatch.RuadhsleaSpearBuff, Avatar, RuadhsleaStacks);
            ApplyHudInt(WeaponPatch.FrozenSmeltEffect, Avatar, FrozenSmelt);
            ApplyHudInt(WeaponPatch.LightningsWrathEffect, Avatar, LightningsWrath);

            ApplyHudTimer(WeaponPatch.DraftbladeAttack, Avatar, DraftbladeRemain, DraftbladeTotal);
            ApplyHudTimer(WeaponPatch.RuadhsleaSpearTime, Avatar, RuadhsleaRemain, RuadhsleaTotal);
            ApplyHudTimer(WeaponPatch.FiaolasJudgmentStaffBuff, Avatar, FiaolasRemain, FiaolasTotal);
            ApplyHudTimer(WeaponPatch.GlacialBladeEffect, Avatar, GlacialBladeRemain, GlacialBladeTotal);
            ApplyHudTimer(StarSephiriaMod.Otter3_AddCrit, Avatar, OtterRemain, OtterTotal);
            ApplyHudTimer(StarSephiriaMod.BrownRabbit2Hit, Avatar.Name, BrownRabbitRemain, BrownRabbitTotal);
        }

        private static void ApplyHudInt(Dictionary<UnitAvatar, int> Target, UnitAvatar Avatar, int Value)
        {
            if (Value > 0)
            {
                if (!Target.TryGetValue(Avatar, out int Old) || Old != Value)
                    Target[Avatar] = Value;
            }
            else Target.Remove(Avatar);
        }

        private static void ApplyHudTimer(Dictionary<UnitAvatar, Timer> Target, UnitAvatar Avatar, float Remain, float Total)
        {
            if (Remain <= 0f || Total <= 0f)
            {
                Target.Remove(Avatar);
                return;
            }
            if (!Target.TryGetValue(Avatar, out Timer T) || T == null)
                Target[Avatar] = T = new Timer(Total, false);
            T.time = Total;
            T.SetTimer(Total - Remain);
        }

        private static void ApplyHudTimer(Dictionary<string, Timer> Target, string Name, float Remain, float Total)
        {
            if (Remain <= 0f || Total <= 0f)
            {
                Target.Remove(Name);
                return;
            }
            if (!Target.TryGetValue(Name, out Timer T) || T == null)
                Target[Name] = T = new Timer(Total, false);
            T.time = Total;
            T.SetTimer(Total - Remain);
        }

        /// <summary>客户端把本机玩家的幻化上报给服务器；SkinID 为空表示取消。</summary>
        public static void SendTransmogSet(PlayerAvatar Player, string SkinID)
        {
            if (Player == null || !NetworkClient.active) return;
            ModRpc.SendCommand(Player, CmdTransmogSet, Writer => Writer.WriteString(SkinID ?? string.Empty));
        }

        /// <summary>客户端向服务器要一份所有玩家的幻化，用于中途加入或重生后补数据。</summary>
        public static void SendTransmogSync(PlayerAvatar Player)
        {
            if (Player == null || !NetworkClient.active) return;
            ModRpc.SendCommand(Player, CmdTransmogSync);
        }

        /// <summary>服务端单位销毁时清掉幻化缓存，避免 netId 复用时把上一局的外观发给新角色。</summary>
        public static void OnUnitDespawnedServerside(UnitAvatar Avatar)
        {
            if (Avatar == null) return;
            ServerTransmog.Remove(Avatar.netId);
        }

        private static void OnModTransmogSetCommand(PlayerAvatar Player, NetworkReader Reader, NetworkConnectionToClient Sender)
        {
            if (!NetworkServer.active) return;

            string SkinID = Reader.ReadString();
            if (string.IsNullOrEmpty(SkinID)) ServerTransmog.Remove(Player.netId);
            else ServerTransmog[Player.netId] = SkinID;

            // 拥有者本地已经应用过外观，广播时跳过，避免同一个皮肤重建两次
            ModRpc.Send(Player, RpcTransmog, Writer => Writer.WriteString(SkinID), includeOwner: false);
        }

        private static void OnModTransmogSyncCommand(PlayerAvatar Player, NetworkReader Reader, NetworkConnectionToClient Sender)
        {
            if (!NetworkServer.active) return;

            List<uint>? Stale = null;
            foreach (KeyValuePair<uint, string> Pair in ServerTransmog)
            {
                PlayerAvatar? Target = ModNetwork.Resolve<PlayerAvatar>(Pair.Key);
                if (Target == null)
                {
                    if (Stale == null) Stale = [];
                    Stale.Add(Pair.Key);
                    continue;
                }
                ModRpc.SendTo(Sender, Target, RpcTransmog, Writer => Writer.WriteString(Pair.Value));
            }
            if (Stale == null) return;
            foreach (uint NetId in Stale) ServerTransmog.Remove(NetId);
        }

        private static void OnModTransmogRpc(PlayerAvatar Player, NetworkReader Reader)
        {
            CostumeTransmog_Patch.OnNetworkTransmog(Player, Reader.ReadString());
        }
    }
}
