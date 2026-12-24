using BepInEx.Unity.IL2CPP.Utils;
using BetterAmongUs.Managers;
using BetterAmongUs.Modules;
using BetterAmongUs.Modules.Support;
using BetterAmongUs.Patches.Gameplay.UI.Chat;
using BetterAmongUs.Utilities;
using BetterAmongUs.Utilities.Extension;
using HarmonyLib;
using InnerNet;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BetterAmongUs.Patches.Client;

[HarmonyPatch]
internal static class ClientPatch
{
    private static GameObject? friendsButton;
    private static PassiveButton? rejoinButton;
    internal static int SavedLastGameId;

    internal static void Unpatch()
    {
        if (friendsButton != null)
        {
            friendsButton.SetSpriteColors(Color.white);
        }

        if (rejoinButton != null)
        {
            rejoinButton.gameObject.SetSpriteColors(Color.white);
        }
    }

    private static int GetLastGameId()
    {
        if (SavedLastGameId != 0) return SavedLastGameId;
        if (InnerNetClientPatch.LastGameId != 0) return InnerNetClientPatch.LastGameId;
        return 0;
    }

    private static string GetRejoinText(string key, params string[] formatting)
    {
        int langId = (int)Translator.GetTargetLanguageId();
        if (Translator.TranslateMaps.TryGetValue(key, out var map) &&
            map.TryGetValue(langId, out var text) && !string.IsNullOrEmpty(text))
        {
            return formatting.Length > 0 ? string.Format(text, formatting) : text;
        }

        if (Translator.TranslateMaps.TryGetValue(key, out var enMap) &&
            enMap.TryGetValue((int)SupportedLangs.English, out var enText))
        {
            return formatting.Length > 0 ? string.Format(enText, formatting) : enText;
        }

        return key;
    }

    [HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
    [HarmonyPostfix]
    private static void LobbyBehaviour_Start_Postfix()
    {
        // Скрываем полосу загрузки, когда уже зашли в лобби
        CustomLoadingBarManager.ToggleLoadingBar(false);

        if (AmongUsClient.Instance != null && AmongUsClient.Instance.GameId != 0 && AmongUsClient.Instance.NetworkMode == NetworkModes.OnlineGame)
        {
            SavedLastGameId = AmongUsClient.Instance.GameId;
        }
    }

    [HarmonyPatch(typeof(AccountTab), nameof(AccountTab.Awake))]
    [HarmonyPostfix]
    private static void AccountTab_Awake_Postfix(AccountTab __instance)
    {
        friendsButton = __instance.signInStatusComponent.friendsButton;
        if (friendsButton != null)
        {
            friendsButton.SetUIColors();
        }
    }

    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
    [HarmonyPostfix]
    private static void MainMenuManager_Start_Postfix(MainMenuManager __instance)
    {
        if (__instance.creditsButton == null || friendsButton == null) return;

        var parent = friendsButton.transform.parent;
        var existing = parent.Find("RejoinLastLobbyButton");
        if (existing != null)
        {
            UnityEngine.Object.Destroy(existing.gameObject);
        }

        rejoinButton = UnityEngine.Object.Instantiate(__instance.creditsButton, parent);
        rejoinButton.name = "RejoinLastLobbyButton";

        var aspect = rejoinButton.GetComponent<AspectPosition>();
        if (aspect != null)
        {
            UnityEngine.Object.Destroy(aspect);
        }

        // Ставим аккуратно слева от кнопки "Друзья" с нормальным масштабом
        rejoinButton.transform.localPosition = friendsButton.transform.localPosition + new Vector3(-2.75f, 0f, 0f);
        rejoinButton.transform.localScale = new Vector3(1f, 0.8f, 1f);

        // Расширяем сам спрайт и коллайдер кнопки, чтобы текст помещался с запасом
        foreach (var sr in rejoinButton.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.drawMode != SpriteDrawMode.Simple)
            {
                sr.size = new Vector2(3.4f, sr.size.y);
            }
        }
        var boxCollider = rejoinButton.GetComponent<BoxCollider2D>();
        if (boxCollider != null)
        {
            boxCollider.size = new Vector2(3.4f, boxCollider.size.y);
        }

        rejoinButton.gameObject.SetUIColors();

        int lastId = GetLastGameId();
        string codeName = lastId != 0
            ? GameCode.IntToGameName(lastId)
            : string.Empty;

        var textTMP = rejoinButton.GetComponentInChildren<TextMeshPro>(true);
        if (textTMP != null)
        {
            var translator = textTMP.GetComponent<TextTranslatorTMP>();
            if (translator != null)
            {
                UnityEngine.Object.Destroy(translator);
            }

            textTMP.transform.localPosition = new Vector3(0f, 0f, textTMP.transform.localPosition.z);
            var rect = textTMP.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.sizeDelta = new Vector2(3.2f, rect.sizeDelta.y);
            }
            textTMP.alignment = TextAlignmentOptions.Center;
            textTMP.enableWordWrapping = false;
            textTMP.overflowMode = TextOverflowModes.Overflow;
            textTMP.fontSize = 2.6f;

            textTMP.text = !string.IsNullOrEmpty(codeName)
                ? GetRejoinText("MainMenu.RejoinLastLobby", codeName)
                : GetRejoinText("MainMenu.RejoinLastLobby.Empty");
        }

        rejoinButton.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        rejoinButton.OnClick.AddListener((Action)(() =>
        {
            int targetId = GetLastGameId();
            if (targetId == 0)
            {
                Utils.ShowPopUp(GetRejoinText("MainMenu.RejoinLastLobby.NotFound"));
                return;
            }

            // Блокируем повторный клик и показываем анимацию/прогресс подключения
            rejoinButton.enabled = false;
            if (textTMP != null)
            {
                textTMP.text = $"{GameCode.IntToGameName(targetId)}...";
            }

            if (DestroyableSingleton<AccountManager>.InstanceExists)
            {
                DestroyableSingleton<AccountManager>.Instance.ShowWaitingForJoin();
            }

            CustomLoadingBarManager.ToggleLoadingBar(true);
            CustomLoadingBarManager.SetLoadingPercent(50f, $"Rejoining {GameCode.IntToGameName(targetId)}...");

            AmongUsClient.Instance.StartCoroutine(
                AmongUsClient.Instance.CoJoinOnlineGameFromCode(targetId)
            );
        }));

        rejoinButton.gameObject.SetActive(true);
    }

    [HarmonyPatch(typeof(SignInStatusComponent), nameof(SignInStatusComponent.SetOnline))]
    [HarmonyPrefix]
    private static bool SignInStatusComponent_SetOnline_Prefix()
    {
        var varSupportedVersions = BAUPlugin.ModInfo.SupportedAmongUsVersions;
        Version currentVersion = new(BAUPlugin.AppVersion);
        Version firstSupportedVersion = new(varSupportedVersions.First());
        Version lastSupportedVersion = new(varSupportedVersions.Last());

        if (currentVersion > firstSupportedVersion)
        {
            var verText = $"<b>{varSupportedVersions.First()}</b>";
            if (firstSupportedVersion != lastSupportedVersion)
            {
                verText = $"<b>{varSupportedVersions.Last()}</b> - <b>{varSupportedVersions.First()}</b>";
            }

            Utils.ShowPopUp($"<size=200%>-= <color=#ff2200><b>Warning</b></color> =-</size>\n\n" +
                $"<size=125%><color=#0dff00>Better Among Us {BAUPlugin.ModInfo.VERSION_STRING}</color>\nsupports <color=#4f92ff>Among Us {verText}</color>,\n" +
                $"<color=#4f92ff>Among Us <b>{BAUPlugin.AppVersion}</b></color> is above the supported versions!\n" +
                $"<color=#ae1700>You may encounter minor to game breaking bugs.</color></size>");
        }
        else if (currentVersion < lastSupportedVersion)
        {
            var verText = $"<b>{varSupportedVersions.First()}</b>";
            if (firstSupportedVersion != lastSupportedVersion)
            {
                verText = $"<b>{varSupportedVersions.Last()}</b> - <b>{varSupportedVersions.First()}</b>";
            }

            Utils.ShowPopUp($"<size=200%>-= <color=#ff2200><b>Warning</b></color> =-</size>\n\n" +
                $"<size=125%><color=#0dff00>Better Among Us {BAUPlugin.ModInfo.VERSION_STRING}</color>\nsupports <color=#4f92ff>Among Us {verText}</color>,\n" +
                $"<color=#4f92ff>Among Us <b>{BAUPlugin.AppVersion}</b></color> is below the supported versions!\n" +
                $"<color=#ae1700>You may encounter minor to game breaking bugs.</color></size>");
        }

        return true;
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.ExitGame))]
    [HarmonyPrefix]
    private static void AmongUsClient_ExitGame_Prefix(AmongUsClient __instance)
    {
        if (__instance != null && __instance.GameId != 0 && __instance.NetworkMode == NetworkModes.OnlineGame)
        {
            SavedLastGameId = __instance.GameId;
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.ExitGame))]
    [HarmonyPostfix]
    private static void AmongUsClient_ExitGame_Postfix(DisconnectReasons reason)
    {
        // Hide custom loading bar when exiting game
        CustomLoadingBarManager.ToggleLoadingBar(false);

        BAUPlugin.Logger.Log($"Client has left game for: {Enum.GetName(reason)}", "AmongUsClientPatch");
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    [HarmonyPrefix]
    private static void AmongUsClient_OnGameEnd_Prefix(AmongUsClient __instance)
    {
        // Preserve all player GameObjects during scene transitions
        __instance.StartCoroutine(CoMovePlayerData());
    }

    private static IEnumerator CoMovePlayerData()
    {
        foreach (var data in GameData.Instance.AllPlayers)
        {
            if (data == null || data.gameObject == null)
                continue;

            UnityEngine.Object.DontDestroyOnLoad(data.gameObject);
        }

        while (SceneManager.GetActiveScene().name == Constants.ONLINE_SCENE)
        {
            yield return null;
        }

        if (SceneManager.GetActiveScene().name == "EndGame")
        {
            foreach (var data in GameData.Instance.AllPlayers)
            {
                if (data == null || data.gameObject == null)
                    continue;

                SceneManager.MoveGameObjectToScene(data.gameObject, SceneManager.GetActiveScene());
            }
        }
        else
        {
            foreach (var data in GameData.Instance.AllPlayers)
            {
                if (data == null || data.gameObject == null)
                    continue;

                UnityEngine.Object.Destroy(data.gameObject);
            }
            GameData.Instance.AllPlayers.Clear();
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.CoStartGame))]
    [HarmonyPostfix]
    private static void AmongUsClient_CoStartGame_Postfix(AmongUsClient __instance)
    {
        // Censor in-game chat
        ChatPatch.CensorPlayerChats();

        // Start custom loading sequence
        if (!BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_CustomLoadingBar))
        {
            __instance.StartCoroutine(CoLoading());
        }
    }

    private static IEnumerator CoLoading()
    {
        // Show custom loading bar
        CustomLoadingBarManager.ToggleLoadingBar(true);

        // Run different loading logic for host vs client
        if (GameState.IsHost)
        {
            yield return CoLoadingHost();
        }
        else
        {
            yield return CoLoadingClient();
        }

        // Mark loading as complete and hide bar after delay
        CustomLoadingBarManager.SetLoadingPercent(100f, "Complete");
        yield return new WaitForSeconds(0.25f);
        CustomLoadingBarManager.ToggleLoadingBar(false);
    }

    private static IEnumerator CoLoadingHost()
    {
        var client = AmongUsClient.Instance.GetClient(AmongUsClient.Instance.ClientId);
        var clients = AmongUsClient.Instance.allClients;

        while (BAUPlugin.AllPlayerControls.Count > 0 && BAUPlugin.AllPlayerControls.Any(pc => !pc.roleAssigned))
        {
            if (!GameState.IsInGame)
            {
                CustomLoadingBarManager.ToggleLoadingBar(false);
                yield break;
            }

            string loadingText = "Initializing Game";
            float progress = 0f;

            if (AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started)
            {
                loadingText = "Starting Game Session";
                progress = 0.1f;
            }
            else if (LobbyBehaviour.Instance)
            {
                loadingText = "Loading";
                progress = 0.2f;
            }
            else if (!ShipStatus.Instance || AmongUsClient.Instance.ShipLoadingAsyncHandle.IsValid())
            {
                bool isShipLoading = AmongUsClient.Instance.ShipLoadingAsyncHandle.IsValid();

                loadingText = isShipLoading ? "Loading Ship Async" : "Spawning Ship";
                progress = isShipLoading ? 0.3f : 0.4f;
            }
            else if (BAUPlugin.AllPlayerControls.Any(player => !player.roleAssigned))
            {
                int totalPlayers = BAUPlugin.AllPlayerControls.Count;
                int assignedPlayers = BAUPlugin.AllPlayerControls.Count(pc => pc.roleAssigned);
                float assignmentProgress = (float)assignedPlayers / Mathf.Max(1, totalPlayers);

                loadingText = $"Assigning Roles ({assignedPlayers}/{totalPlayers})";
                progress = 0.4f + 0.3f * assignmentProgress;
            }
            else if (!client.IsReady)
            {
                int readyClients = clients.CountIl2Cpp(c => c != null && c.Character != null && c.IsReady);
                int totalClients = clients.CountIl2Cpp(c => c != null && c.Character != null);

                loadingText = $"Waiting for Players ({readyClients}/{totalClients})";
                progress = 0.8f + 0.2f * readyClients / Mathf.Max(1, totalClients);
            }

            int percent = Mathf.RoundToInt(progress * 100f);
            CustomLoadingBarManager.SetLoadingPercent(percent, loadingText);

            yield return null;
        }
    }

    private static IEnumerator CoLoadingClient()
    {
        var client = AmongUsClient.Instance.GetClient(AmongUsClient.Instance.ClientId);
        var clients = AmongUsClient.Instance.allClients;

        while (BAUPlugin.AllPlayerControls.Count > 0 && BAUPlugin.AllPlayerControls.Any(pc => !pc.roleAssigned))
        {
            if (GameState.IsHost)
            {
                yield return CoLoadingHost();
                yield break;
            }

            if (!GameState.IsInGame)
            {
                CustomLoadingBarManager.ToggleLoadingBar(false);
                yield break;
            }

            string loadingText = "Initializing Game";
            float progress = 0;

            if (AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started)
            {
                loadingText = "Starting Game Session";
                progress = 0.1f;
            }
            else if (LobbyBehaviour.Instance)
            {
                loadingText = "Loading";
                progress = 0.25f;
            }
            else if (!ShipStatus.Instance || AmongUsClient.Instance.ShipLoadingAsyncHandle.IsValid())
            {
                bool isShipLoading = AmongUsClient.Instance.ShipLoadingAsyncHandle.IsValid();

                loadingText = isShipLoading ? "Loading Ship Async" : "Spawning Ship";
                progress = isShipLoading ? 0.35f : 0.4f;
            }
            else if (!client.IsReady)
            {
                loadingText = "Finalizing Connection";
                progress = 0.75f;
            }
            else
            {
                int readyClients = clients.CountIl2Cpp(c => c != null && c.Character != null && c.IsReady);
                int totalClients = clients.CountIl2Cpp(c => c != null && c.Character != null);

                loadingText = $"Waiting for Players ({readyClients}/{totalClients})";
                progress = 0.85f + 0.15f * readyClients / Mathf.Max(1, totalClients);
            }

            int percent = Mathf.RoundToInt(progress * 100f);
            CustomLoadingBarManager.SetLoadingPercent(percent, loadingText);

            yield return null;
        }
    }
}

