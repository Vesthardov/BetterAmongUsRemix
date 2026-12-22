using BetterAmongUs.Modules.Support;
using BetterAmongUs.Patches.Client;

namespace BetterAmongUs.Data.Config;

internal static class BAUConfigs
{
    internal static BAUConfigEntry<bool> AntiCheat { get; } = new("Better Options", "AntiCheat", true);
    internal static BAUConfigEntry<bool> SendBetterRpc { get; } = new("Better Options", "SendBetterRpc", true);
    internal static BAUConfigEntry<bool> BetterNotifications { get; } = new("Better Options", "BetterNotifications", true);
    internal static BAUConfigEntry<bool> ForceOwnLanguage { get; } = new("Better Options", "ForceOwnLanguage", false);
    internal static BAUConfigEntry<bool> ChatDarkMode { get; } = new("Better Options", "ChatDarkMode", true);
    internal static BAUConfigEntry<bool> ChatInGameplay { get; } = new("Better Options", "ChatInGameplay", true);
    internal static BAUConfigEntry<bool> LobbyPlayerInfo { get; } = new("Better Options", "LobbyPlayerInfo", true);
    internal static BAUConfigEntry<bool> DisableLobbyTheme { get; } = new("Better Options", "DisableLobbyTheme", true);
    internal static BAUConfigEntry<bool> UnlockFPS { get; } = new("Better Options", "UnlockFPS", true);
    internal static BAUConfigEntry<bool> ShowFPS { get; } = new("Better Options", "ShowFPS", false);
    internal static BAUConfigEntry<bool> PingStabilization { get; } = new("Better Options", "PingStabilization", true);
    internal static BAUConfigEntry<bool> ShowFriendTag { get; } = new("Better Options", "ShowFriendTag", true);
    internal static BAUConfigEntry<bool> MinimapIcons { get; } = new("Better Options", "MinimapIcons", true);
    internal static BAUConfigEntry<bool> BetterMinimapColors { get; } = new("Better Options", "BetterMinimapColors", true);
    internal static BAUConfigEntry<bool> VentColorGroups { get; } = new("Better Options", "VentColorGroups", true);
    internal static BAUConfigEntry<bool> BetterColorblindText { get; } = new("Better Options", "BetterColorblindText", true);
    internal static BAUConfigEntry<bool> CompressSettingFiles { get; } = new("Better Options", "CompressSettingFiles", false);
    internal static BAUConfigEntry<string> CommandPrefix { get; } = new("Mod", "CommandPrefix", "/");
    internal static BAUConfigEntry<string> CustomFriendTag { get; } = new("Mod", "CustomFriendTag", "");
    internal static BAUConfigEntry<int> FavoriteColor { get; } = new("Mod", "FavoriteColor", -1);
    internal static BAUConfigEntry<int> SettingsPreset { get; } = new("Mod", "SettingsPreset", 0);

    internal static void LoadConfigs()
    {
        BAUModdedSupportEvents.OnBAUConfigEntriesLoadedEvent.InvokeAll([
            AntiCheat, SendBetterRpc, BetterNotifications,
            ForceOwnLanguage, ChatDarkMode, ChatInGameplay, LobbyPlayerInfo,
            DisableLobbyTheme, UnlockFPS, ShowFPS, PingStabilization, ShowFriendTag,
            MinimapIcons, VentColorGroups, CommandPrefix, CustomFriendTag,
            FavoriteColor, SettingsPreset
        ]);

        OptionsMenuBehaviourPatch.UpdateFrameRate();
        OptionsMenuBehaviourPatch.ApplyPingStabilization();
    }
}
