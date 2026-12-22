using BetterAmongUs.Data;
using BetterAmongUs.Data.Config;
using BetterAmongUs.Data.Json;
using BetterAmongUs.Generated;
using BetterAmongUs.Managers;
using BetterAmongUs.Modules;
using BetterAmongUs.MonoScripts.Extended;
using BetterAmongUs.Patches.Gameplay.Player;
using BetterAmongUs.Patches.Gameplay.UI;
using BetterAmongUs.Patches.Gameplay.UI.Chat;
using BetterAmongUs.Utilities;
using BetterAmongUs.Utilities.Extension;
using HarmonyLib;
using Hazel.Udp;
using InnerNet;
using System.Diagnostics;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Patches.Client;

[HarmonyPatch]
internal static class OptionsMenuBehaviourPatch
{
    internal static TabGroup? BetterOptionsTab { get; private set; }
    private static IntPtr _configuredConnectionPtr = IntPtr.Zero;

    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Start))]
    [HarmonyPostfix]
    private static void Start_Postfix(OptionsMenuBehaviour __instance)
    {
        try
        {
            BetterOptionsTab = CreateTabPage(__instance, TranslationStrings.BetterOption.LocalizedString);
            SetupAllClientOptions(__instance);
            UpdateTabPositions(__instance);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error(ex);
        }
    }

    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Open))]
    [HarmonyPrefix]
    private static void Open_Prefix()
    {
        FriendTagsMenu.Close();
        if (BetterOptionsTab != null && BetterOptionsTab.Content != null)
        {
            BetterOptionsTab.Content.SetActive(false);
        }
    }

    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Update))]
    [HarmonyPostfix]
    private static void Update_Postfix()
    {
        FriendTagsMenu.Update();
    }

    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Close))]
    [HarmonyPrefix]
    private static void Close_Prefix()
    {
        FriendTagsMenu.Close();
        if (BetterOptionsTab != null && BetterOptionsTab.Content != null)
        {
            BetterOptionsTab.Content.SetActive(false);
        }
    }

    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.OpenTabGroup))]
    [HarmonyPrefix]
    private static void OpenTabGroup_Prefix(OptionsMenuBehaviour __instance, int index)
    {
        FriendTagsMenu.Close();
        if (BetterOptionsTab != null && BetterOptionsTab.Content != null)
        {
            BetterOptionsTab.Content.SetActive(false);
        }
    }

    [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.FixedUpdate))]
    [HarmonyPostfix]
    private static void InnerNetClient_FixedUpdate_Postfix(InnerNetClient __instance)
    {
        if (!BAUConfigs.PingStabilization.Value)
            return;

        if (__instance.connection != null && __instance.connection.Pointer != _configuredConnectionPtr)
        {
            var udpConn = __instance.connection.TryCast<UnityUdpClientConnection>();
            if (udpConn != null)
            {
                _configuredConnectionPtr = __instance.connection.Pointer;
                udpConn.KeepAliveInterval = 1500;
                udpConn.ResendPingMultiplier = 1.35f;
            }
        }
    }

    private static void SetupAllClientOptions(OptionsMenuBehaviour __instance)
    {
        if (__instance.DisableMouseMovement == null)
            return;

        ClientOptionItem.ClientOptions.Clear();

        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_AntiCheat, BAUConfigs.AntiCheat, 1, __instance);
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_SendBetterRpc, BAUConfigs.SendBetterRpc, 1, __instance, SendBetterRpcAction);
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_BetterNotifications, BAUConfigs.BetterNotifications, 1, __instance, BetterNotificationManager.ClearNotifications);
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_ForceOwnLanguage, BAUConfigs.ForceOwnLanguage, 1, __instance);
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_ChatDarkMode, BAUConfigs.ChatDarkMode, 1, __instance, () =>
        {
            if (GameState.IsInGame) ChatPatch.SetChatTheme();
        });
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_ChatInGame, BAUConfigs.ChatInGameplay, 1, __instance);
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_LobbyInfo, BAUConfigs.LobbyPlayerInfo, 1, __instance);
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_LobbyTheme, BAUConfigs.DisableLobbyTheme, 1, __instance, ToggleLobbyTheme);
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_UnlockFPS, BAUConfigs.UnlockFPS, 1, __instance, UpdateFrameRate);
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_ShowFPS, BAUConfigs.ShowFPS, 1, __instance);

        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_PingStabilization, BAUConfigs.PingStabilization, 2, __instance, ApplyPingStabilization);
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_ShowFriendTag, BAUConfigs.ShowFriendTag, 2, __instance);
        ClientOptionItem.CreateButton(TranslationStrings.BetterOption_EditFriendTags, 2, __instance, () => FriendTagsMenu.Open(__instance), () =>
        {
            bool cannotOpen = GameState.IsInGame;
            if (cannotOpen)
            {
                BetterNotificationManager.Notify(
                    Translator.GetTargetLanguageId() == SupportedLangs.Russian
                        ? "Настройка тегов друзей доступна только в главном меню!"
                        : "Friend tags editor is only available in the main menu!",
                    2.5f);
            }
            return !cannotOpen;
        });
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_MinimapIcons, BAUConfigs.MinimapIcons, 2, __instance, () =>
        {
            if (GameState.IsInGame) MiniMapBehaviourPatch.ForceCloseMiniMap();
        });
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_BetterMinimapColors, BAUConfigs.BetterMinimapColors, 2, __instance, () =>
        {
            if (GameState.IsInGame) MiniMapBehaviourPatch.ForceCloseMiniMap();
        });
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_VentColorGroups, BAUConfigs.VentColorGroups, 2, __instance, () =>
        {
            if (GameState.IsInGame) MiniMapBehaviourPatch.ForceCloseMiniMap();
        });
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_BetterColorblindText, BAUConfigs.BetterColorblindText, 2, __instance, () =>
        {
            if (GameState.IsInGame) CosmeticsLayerPatch.UpdateAllColorblindText();
        });
        ClientOptionItem.CreateToggle(TranslationStrings.BetterOption_CompressSettingFiles, BAUConfigs.CompressSettingFiles, 2, __instance, ConvertAllSettingFiles);

        if (!BAUPlugin.ModInfo.Starlight)
        {
            ClientOptionItem.CreateButton(TranslationStrings.BetterOption_SaveData, -1, __instance, OpenSaveData, () =>
            {
                bool cannotOpen = GameState.IsInGame && !GameState.IsLobby;
                if (cannotOpen)
                {
                    BetterNotificationManager.Notify("Cannot open save data while in gameplay!", 2.5f);
                }
                return !cannotOpen;
            });
        }

        ClientOptionItem.CreateButton(TranslationStrings.BetterOption_ToVanilla, -1, __instance, BAUPlugin.Instance!.UnloadBAU, () =>
        {
            bool cannotSwitch = GameState.IsInGame;
            if (cannotSwitch)
            {
                BetterNotificationManager.Notify("Unable to switch to vanilla while in game!", 2.5f);
            }
            return !cannotSwitch;
        });
    }

    internal static void ApplyPingStabilization()
    {
        bool enabled = BAUConfigs.PingStabilization.Value;
        Application.runInBackground = enabled;
        _configuredConnectionPtr = IntPtr.Zero;

        try
        {
            using var proc = Process.GetCurrentProcess();
            proc.PriorityClass = enabled ? ProcessPriorityClass.High : ProcessPriorityClass.Normal;
        }
        catch
        {
        }

        if (AmongUsClient.Instance != null)
        {
            AmongUsClient.Instance.MinSendInterval = 0.05f;
        }
    }
    private static void SendBetterRpcAction()
    {
        if (!GameState.IsInGame)
            return;

        foreach (var player in BAUPlugin.AllPlayerControls)
        {
            if (player.IsLocalPlayer()) continue;
            player.ExtendedData().HandshakeHandler.ResendSecretToPlayer();
        }
    }

    private static void ToggleLobbyTheme()
    {
        if (GameState.IsLobby && !BAUConfigs.DisableLobbyTheme.Value && LobbyBehaviour.Instance != null)
        {
            SoundManager.instance.CrossFadeSound("MapTheme", LobbyBehaviour.Instance.MapTheme, 0.5f, 1.5f);
        }
    }

    internal static void UpdateFrameRate()
    {
        bool unlock = BAUConfigs.UnlockFPS.Value;
        QualitySettings.vSyncCount = unlock ? 0 : 1;
        Application.targetFrameRate = unlock ? 240 : 60;
    }

    private static void OpenSaveData()
    {
        if (!File.Exists(BetterDataManager.Files.dataFilePath))
            return;

        Process.Start(new ProcessStartInfo
        {
            FileName = BetterDataManager.Files.dataFilePath,
            UseShellExecute = true,
            Verb = "open"
        });
    }

    private static void ConvertAllSettingFiles()
    {
        for (int i = 0; i < 10; i++)
        {
            if (i == BAUConfigs.SettingsPreset.Value)
            {
                BetterDataManager.Files.BetterGameSettingsFile.Save();
                continue;
            }

            string path = BetterDataManager.GetSettingsFilePathFromPreset(i);
            if (File.Exists(path))
            {
                var settings = new BetterGameSettingsFile
                {
                    OverrideFilePath = path
                };
                settings.Init();
            }
        }
    }

    private static TabGroup CreateTabPage(OptionsMenuBehaviour __instance, string name)
    {
        var tabPrefab = __instance.Tabs[0];
        var tab = UnityEngine.Object.Instantiate(tabPrefab, tabPrefab.transform.parent);

        tab.name = $"{name}Button";
        tab.DestroyTextTranslators();
        var tabText = tab.GetComponentInChildren<TextMeshPro>(true);
        if (tabText != null) tabText.SetText(name);
        tab.gameObject.SetActive(true);

        var content = new GameObject($"{name}Tab");
        content.SetActive(false);
        content.transform.SetParent(tab.Content.transform.parent);
        content.transform.localScale = Vector3.one;
        tab.Content = content;

        var button = tab.GetComponent<PassiveButton>();
        button.OnClick = new();
        button.OnClick.AddListener(() =>
        {
            if (__instance == null || __instance.Tabs == null) return;

            for (int i = 0; i < __instance.Tabs.Length; i++)
            {
                var t = __instance.Tabs[i];
                if (t != null && t.Content != null)
                {
                    t.Content.SetActive(false);
                }
            }

            if (tab.Content != null)
            {
                tab.Content.SetActive(true);
            }
        });

        return tab;
    }

    private static void UpdateTabPositions(OptionsMenuBehaviour __instance)
    {
        Vector3 basePos = new(0f, !GameState.InGame ? 0 : 2.5f, -1f);
        const float buttonSpacing = 0.55f;
        const float buttonWidth = 0.85f;

        List<TabGroup> allTabs = [.. __instance.Tabs];
        if (BetterOptionsTab != null)
        {
            allTabs.Add(BetterOptionsTab);
        }

        int activeCount = 0;
        foreach (var tabButton in allTabs)
        {
            if (tabButton != null && tabButton.gameObject.activeInHierarchy) activeCount++;
        }

        if (activeCount == 0)
            return;

        float totalWidth = (activeCount - 1) * buttonSpacing + activeCount * buttonWidth;
        float startX = basePos.x - (totalWidth / 2f) + (buttonWidth / 2f);

        int activeIndex = 0;
        foreach (var tabButton in allTabs)
        {
            if (tabButton == null || !tabButton.gameObject.activeInHierarchy) continue;

            float xPos = startX + activeIndex * (buttonWidth + buttonSpacing);
            tabButton.transform.localScale = new Vector3(0.85f, 1f, 1f);
            tabButton.transform.localPosition = new Vector3(xPos, basePos.y, basePos.z);
            activeIndex++;
        }
    }
}
