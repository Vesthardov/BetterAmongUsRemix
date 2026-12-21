using BepInEx.Unity.IL2CPP.Utils;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using BetterAmongUs.Data.Config;
using BetterAmongUs.Generated;
using BetterAmongUs.Managers;
using BetterAmongUs.Modules;
using BetterAmongUs.Modules.OptionItems;
using BetterAmongUs.Modules.Support;
using BetterAmongUs.MonoScripts.Extended;
using BetterAmongUs.Patches.Gameplay.UI.Chat;
using BetterAmongUs.Utilities;
using HarmonyLib;
using System.Collections;
using UnityEngine;

namespace BetterAmongUs.Patches.Gameplay.Player;

[HarmonyPatch]
internal static class PlayerControlPatch
{
    private static readonly HashSet<string> _cachedFriendIds = [];
    private static float _friendCacheTimer = 0f;

    internal static void RefreshFriendsCache()
    {
        try
        {
            if (FriendsListManager.Instance == null || FriendsListManager.Instance.Friends == null)
                return;

            _cachedFriendIds.Clear();
            foreach (var friend in FriendsListManager.Instance.Friends)
            {
                if (friend == null) continue;
                if (!string.IsNullOrEmpty(friend.FriendCode))
                    _cachedFriendIds.Add(friend.FriendCode);
                if (!string.IsNullOrEmpty(friend.FriendPuid))
                    _cachedFriendIds.Add(friend.FriendPuid);
            }
        }
        catch
        {
        }
    }

    internal static bool IsFriend(NetworkedPlayerInfo? info)
    {
        if (info == null || _cachedFriendIds.Count == 0)
            return false;

        if (!string.IsNullOrEmpty(info.FriendCode) && _cachedFriendIds.Contains(info.FriendCode))
            return true;

        if (!string.IsNullOrEmpty(info.Puid) && _cachedFriendIds.Contains(info.Puid))
            return true;

        return false;
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.FixedUpdate))]
    [HarmonyPostfix]
    private static void PlayerControl_FixedUpdate_Postfix(PlayerControl __instance)
    {
        if (__instance == null || __instance.Data == null || __instance.cosmetics == null || __instance.cosmetics.nameText == null)
            return;

        if (__instance.IsLocalPlayer())
        {
            _friendCacheTimer += Time.deltaTime;
            if (_friendCacheTimer >= 5f)
            {
                _friendCacheTimer = 0f;
                RefreshFriendsCache();
            }
            return;
        }

        if (IsFriend(__instance.Data))
        {
            string tag = $"<size=75%><color=#38bdf8>{TranslationStrings.Player_Friend.LocalizedString}</color></size>";
            string currentText = __instance.cosmetics.nameText.text;
            if (!string.IsNullOrEmpty(currentText) && !currentText.Contains(TranslationStrings.Player_Friend.LocalizedString))
            {
                __instance.cosmetics.nameText.text = $"{tag}\n{currentText}";
            }
        }
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Start))]
    [HarmonyPostfix]
    private static void PlayerControl_Start_Postfix(PlayerControl __instance, ref Il2CppSystem.Collections.IEnumerator __result)
    {
        BAUPlugin.AllPlayerControls.Add(__instance);
        OptionPlayerItem.UpdateAllValues();
        __result = Effects.Sequence(__result, CoStartPostfix(__instance).WrapToIl2Cpp());
    }

    private static IEnumerator CoStartPostfix(PlayerControl player)
    {
        if (GameState.IsLobby)
        {
            if (player.AmOwner)
            {
                RefreshFriendsCache();

                if (!BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_FavoriteColor))
                {
                    if (BAUConfigs.FavoriteColor.Value >= 0 && player.cosmetics.ColorId != (byte)BAUConfigs.FavoriteColor.Value)
                    {
                        player.CmdCheckColor((byte)BAUConfigs.FavoriteColor.Value);
                    }
                }

                if (GameState.IsModdedProtocol)
                {
                    BetterNotificationManager.Notify(TranslationStrings.AntiCheat_DisabledModdedProtocol.LocalizedString, 6f, true);
                }
            }
        }

        yield break;
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.OnDestroy))]
    [HarmonyPostfix]
    private static void PlayerControl_OnDestroy_Postfix(PlayerControl __instance)
    {
        BAUPlugin.AllPlayerControls.Remove(__instance);
        OptionPlayerItem.UpdateAllValues();
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Die))]
    [HarmonyPostfix]
    private static void PlayerControl_Die_Postfix(PlayerControl __instance)
    {
        if (__instance.IsLocalPlayer())
        {
            ChatPatch.UncensorPlayerChats();
        }
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer))]
    [HarmonyPostfix]
    private static void PlayerControl_MurderPlayer_Postfix(PlayerControl __instance, PlayerControl target, MurderResultFlags resultFlags)
    {
        if (__instance == null || target == null || target.Data == null || __instance.Data == null)
            return;

        BAUPlugin.Logger.LogPrivate($"{__instance.Data.PlayerName} Has killed {target.Data.PlayerName} as {__instance.Data.RoleType.GetRoleName()}", "EventLog");

        if (resultFlags.HasFlag(MurderResultFlags.Succeeded) || resultFlags.HasFlag(MurderResultFlags.DecisionByHost))
        {
            __instance.ExtendedData().RoleInfo.Kills += 1;
        }
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Shapeshift))]
    [HarmonyPostfix]
    private static void PlayerControl_Shapeshift_Postfix(PlayerControl __instance, PlayerControl targetPlayer, bool animate)
    {
        if (targetPlayer == null)
            return;

        if (BAUConfigs.BetterColorblindText.Value && !BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_CustomColorBlindText))
        {
            if (targetPlayer.Data.PlayerId == __instance.Data.PlayerId)
            {
                if (animate)
                {
                    __instance.StartCoroutine(CoSetColorEarly(__instance));
                }
            }
        }

        if (__instance != targetPlayer)
            BAUPlugin.Logger.LogPrivate($"{__instance.Data.PlayerName} Has Shapeshifted into {targetPlayer.Data.PlayerName}, did animate: {animate}", "EventLog");
        else
            BAUPlugin.Logger.LogPrivate($"{__instance.Data.PlayerName} Has Un-Shapeshifted, did animate: {animate}", "EventLog");
    }

    private static IEnumerator CoSetColorEarly(PlayerControl __instance)
    {
        yield return new WaitForSeconds(0.3f);
        __instance.cosmetics.SetColor(__instance.Data.Outfits[PlayerOutfitType.Default].ColorId);
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.SetRoleInvisibility))]
    [HarmonyPostfix]
    private static void PlayerControl_SetRoleInvisibility_Postfix(PlayerControl __instance, bool isActive, bool shouldAnimate)
    {
        if (isActive)
            BAUPlugin.Logger.LogPrivate($"{__instance.Data.PlayerName} Has Vanished as Phantom, did animate: {shouldAnimate}", "EventLog");
        else
            BAUPlugin.Logger.LogPrivate($"{__instance.Data.PlayerName} Has Appeared as Phantom, did animate: {shouldAnimate}", "EventLog");
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.SetName))]
    [HarmonyPostfix]
    private static void PlayerControl_SetName_Postfix(PlayerControl __instance, string playerName)
    {
        __instance.StartCoroutine(CoSetLastName(__instance, playerName));
    }

    private static IEnumerator CoSetLastName(PlayerControl player, string playerName)
    {
        while (player.Data == null || player.Data.ExtendedData() == null)
        {
            yield return null;
        }

        player.ExtendedData().NameSetAsLast = playerName;
    }

    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.BootFromVent))]
    [HarmonyPostfix]
    private static void PlayerPhysics_BootFromVent_Postfix(PlayerPhysics __instance, int ventId)
    {
        BAUPlugin.Logger.LogPrivate($"{__instance.myPlayer.Data.PlayerName} Has been booted from vent: {ventId}, as {__instance.myPlayer.Data.RoleType.GetRoleName()}", "EventLog");
    }

    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.CoEnterVent))]
    [HarmonyPostfix]
    private static void PlayerPhysics_CoEnterVent_Postfix(PlayerPhysics __instance, int id)
    {
        BAUPlugin.Logger.LogPrivate($"{__instance.myPlayer.Data.PlayerName} Has entered vent: {id}, as {__instance.myPlayer.Data.RoleType.GetRoleName()}", "EventLog");
    }

    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.CoExitVent))]
    [HarmonyPostfix]
    private static void PlayerPhysics_CoExitVent_Postfix(PlayerPhysics __instance, int id)
    {
        BAUPlugin.Logger.LogPrivate($"{__instance.myPlayer.Data.PlayerName} Has exit vent: {id}, as {__instance.myPlayer.Data.RoleType.GetRoleName()}", "EventLog");
    }
}
