using BetterAmongUs.Enums;
using BetterAmongUs.Generated;
using BetterAmongUs.Modules.Support;
using BetterAmongUs.MonoScripts.Extended;
using Hazel;
using InnerNet;
using UnityEngine;

namespace BetterAmongUs.Modules.AntiCheat;

internal abstract class RPCHandler
{
    internal static readonly RPCHandler?[] allHandlers = [.. RegisterRPCHandlerAttribute.Instances];
    internal InnerNetClient innerNetClient => AmongUsClient.Instance;
    internal virtual byte CallId => byte.MaxValue;
    internal virtual byte GameDataTag => byte.MaxValue;
    internal virtual bool LocalHandling { get; set; }
    protected static bool CancelAsHost => !GameState.IsHost;

    internal static bool CheckRange(Vector2 pos1, Vector2 pos2, float range) => Vector2.Distance(pos1, pos2) <= range;

    internal virtual void Handle(PlayerControl? sender, MessageReader reader) { }
    internal virtual void HandleGameData(MessageReader reader) { }
    internal virtual void HandleCheatRpcCheck(PlayerControl? sender, MessageReader reader) { }
    internal virtual bool HandleAntiCheatCancel(PlayerControl? sender, MessageReader reader) => true;
    internal virtual void HandleAntiCheat(PlayerControl? sender, MessageReader reader) { }
    internal virtual bool BetterHandle(PlayerControl? sender, MessageReader reader) => true;

    protected static PlayerControl? catchedSender;
    protected static HandlerFlag catchedHandlerFlag = HandlerFlag.Handle;

    internal static bool HandleRPC(byte calledId, PlayerControl? sender, MessageReader reader, HandlerFlag handlerFlag)
    {
        catchedSender = sender;
        catchedHandlerFlag = handlerFlag;
        bool cancel = false;

        if (handlerFlag == HandlerFlag.CheatRpcCheck && sender != null && !sender.AmOwner)
        {
            if (IsSuspiciousRpcSignature(calledId, sender))
            {
                BAUPlugin.Logger.LogCheat($"{sender.ExtendedData()?.RealName ?? sender.name} Flagged by Malum/RPC heuristic: CallId={calledId}");
            }
        }

        foreach (var handler in allHandlers)
        {
            if (handler == null) continue;

            if (handlerFlag != HandlerFlag.HandleGameDataTag && calledId == handler.CallId)
            {
                if (BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_RPCHandler + handler.GetType().Name)
                    || BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_RPCHandler + handler.GetType().Name + ":" + Enum.GetName(handlerFlag)))
                {
                    break;
                }

                try
                {
                    switch (handlerFlag)
                    {
                        case HandlerFlag.Handle:
                            handler.Handle(sender, reader);
                            break;
                        case HandlerFlag.AntiCheatCancel:
                            cancel = !handler.HandleAntiCheatCancel(sender, reader);
                            break;
                        case HandlerFlag.AntiCheat:
                            handler.HandleAntiCheat(sender, reader);
                            break;
                        case HandlerFlag.CheatRpcCheck:
                            handler.HandleCheatRpcCheck(sender, reader);
                            break;
                        case HandlerFlag.BetterHost:
                            cancel = !handler.BetterHandle(sender, reader);
                            break;
                    }

                    if (!cancel) break;
                }
                catch
                {
                }
            }
            else if (handlerFlag == HandlerFlag.HandleGameDataTag && calledId == handler.GameDataTag)
            {
                if (BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_RPCHandler + handler.GetType().Name)
                    || BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_RPCHandler + handler.GetType().Name + ":" + Enum.GetName(handlerFlag)))
                {
                    break;
                }

                try
                {
                    handler.HandleGameData(reader);
                }
                catch (Exception ex)
                {
                    BAUPlugin.Logger.Error(ex);
                }
            }
        }

        return !cancel;
    }

    private static bool IsSuspiciousRpcSignature(byte calledId, PlayerControl sender)
    {
        if (sender.Data == null) return false;

        // Характерные аномалии чит-меню (MalumMenu / KN):
        // 1. Отправка игрового убийства не-предателем или в лобби
        if (calledId == (byte)RpcCalls.MurderPlayer && (!GameState.IsInGame || GameState.IsLobby || sender.Data.Role?.IsImpostor != true))
            return true;

        // 2. Попытка заразить / защитить / превратиться вне матча или без соответствующей роли
        if (calledId == (byte)RpcCalls.ProtectPlayer && (!GameState.IsInGame || GameState.IsLobby))
            return true;

        // 3. Невалидные значения уровня или скорости у игрока (типичный спуфинг в MalumMenu)
        if (sender.Data.PlayerLevel > 10000)
            return true;

        if (sender.MyPhysics != null && sender.MyPhysics.Speed > 15f)
            return true;

        return false;
    }

    internal void LogRpcInfo(string info, PlayerControl? player = null)
    {
        string Name = Enum.GetName((RpcCalls)CallId) ?? Enum.GetName((CustomRPC)CallId) ?? $"Unregistered({CallId})";
        Name = $"[{Enum.GetName(catchedHandlerFlag)}] > " + Name;
        BAUPlugin.Logger.LogCheat($"{catchedSender?.ExtendedData()?.RealName ?? player.ExtendedData()?.RealName ?? string.Empty} {Name}: {info}");
    }

    internal string GetFormatActionText()
    {
        string Name = Enum.GetName((RpcCalls)CallId) ?? Enum.GetName((CustomRPC)CallId) ?? $"Unregistered({CallId})";
        return TranslationStrings.AntiCheat_InvalidActionRPC.Format(Name);
    }

    internal string GetFormatSetText()
    {
        string Name = Enum.GetName((RpcCalls)CallId) ?? Enum.GetName((CustomRPC)CallId) ?? $"Unregistered({CallId})";
        return TranslationStrings.AntiCheat_InvalidSetRPC.Format(Name);
    }
}
