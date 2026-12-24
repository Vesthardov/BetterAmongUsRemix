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
    private static TextMeshPro? rejoinTextTMP;
    private static int lastLangId = -1;
    private static bool isRejoining;
    private static float animTimer;
    private static int animDots = 1;
    private static float langCheckTimer;
    internal static int SavedLastGameId;
    internal static string SavedLastGameCode = string.Empty;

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
        if (!string.IsNullOrEmpty(SavedLastGameCode))
        {
            int parsed = GameCode.GameNameToInt(SavedLastGameCode);
            if (parsed != 0) return parsed;
        }
        if (InnerNetClientPatch.LastGameId != 0) return InnerNetClientPatch.LastGameId;
        return 0;
    }

    private static string GetLastGameCode()
    {
        if (!string.IsNullOrEmpty(SavedLastGameCode)) return SavedLastGameCode;
        int id = GetLastGameId();
        return id != 0 ? GameCode.IntToGameName(id) : string.Empty;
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

    private static void UpdateRejoinButtonText()
    {
        if (rejoinTextTMP == null || isRejoining) return;

        string codeName = GetLastGameCode();

        rejoinTextTMP.text = !string.IsNullOrEmpty(codeName)
            ? GetRejoinText("MainMenu.RejoinLastLobby", codeName)
            : GetRejoinText("MainMenu.RejoinLastLobby.Empty");
        rejoinTextTMP.ForceMeshUpdate();
    }

    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Update))]
    [HarmonyPostfix]
    private static void GameStartManager_Update_Postfix(GameStartManager __instance)
    {
        if (AmongUsClient.Instance == null || AmongUsClient.Instance.NetworkMode != NetworkModes.OnlineGame) return;

        if (AmongUsClient.Instance.GameId != 0)
        {
            SavedLastGameId = AmongUsClient.Instance.GameId;
            SavedLastGameCode = GameCode.IntToGameName(SavedLastGameId);
        }
        else if (__instance != null && __instance.GameRoomNameCode != null && !string.IsNullOrEmpty(__instance.GameRoomNameCode.text))
        {
            string rawCode = __instance.GameRoomNameCode.text.Trim();
            if (rawCode.Length == 6)
            {
                SavedLastGameCode = rawCode;
                SavedLastGameId = GameCode.GameNameToInt(rawCode);
            }
        }
    }

    [HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
    [HarmonyPostfix]
    private static void LobbyBehaviour_Start_Postfix()
    {
        isRejoining = false;
        CustomLoadingBarManager.ToggleLoadingBar(false);

        if (AmongUsClient.Instance != null && AmongUsClient.Instance.GameId != 0 && AmongUsClient.Instance.NetworkMode == NetworkModes.OnlineGame)
        {
            SavedLastGameId = AmongUsClient.Instance.GameId;
            SavedLastGameCode = GameCode.IntToGameName(SavedLastGameId);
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

        isRejoining = false;
        lastLangId = -1;
        animTimer = 0f;
        animDots = 1;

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

        rejoinButton.transform.localPosition = friendsButton.transform.localPosition + new Vector3(-2.55f, 0f, 0f);
        rejoinButton.transform.localScale = new Vector3(1f, 0.8f, 1f);

        foreach (var sr in rejoinButton.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.drawMode != SpriteDrawMode.Simple)
            {
                sr.size = new Vector2(2.65f, sr.size.y);
            }
            sr.transform.localPosition = Vector3.zero;
        }
        var boxCollider = rejoinButton.GetComponent<BoxCollider2D>();
        if (boxCollider != null)
        {
            boxCollider.offset = Vector2.zero;
            boxCollider.size = new Vector2(2.65f, boxCollider.size.y);
        }

        var oldTMP = rejoinButton.GetComponentInChildren<TextMeshPro>(true);
        var fontAsset = oldTMP != null ? oldTMP.font : null;
        var fontMaterial = oldTMP != null ? oldTMP.fontSharedMaterial : null;
        if (oldTMP != null)
        {
            UnityEngine.Object.Destroy(oldTMP.gameObject);
        }

        var textObj = new GameObject("RejoinText");
        textObj.transform.SetParent(rejoinButton.transform, false);
        textObj.transform.localPosition = new Vector3(0f, 0f, -1f);
        textObj.transform.localScale = Vector3.one;

        rejoinTextTMP = textObj.AddComponent<TextMeshPro>();
        if (fontAsset != null) rejoinTextTMP.font = fontAsset;
        if (fontMaterial != null) rejoinTextTMP.fontSharedMaterial = fontMaterial;
        rejoinTextTMP.alignment = TextAlignmentOptions.Center;
        rejoinTextTMP.enableWordWrapping = false;
        rejoinTextTMP.overflowMode = TextOverflowModes.Overflow;
        rejoinTextTMP.fontSize = 2.1f;
        rejoinTextTMP.color = Color.white;

        var rect = rejoinTextTMP.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.sizeDelta = new Vector2(2.5f, 0.6f);
            rect.anchoredPosition = Vector2.zero;
        }

        // Обновляем ссылку на новый текст в ButtonRolloverHandler, чтобы не было NullReference при наведении
        var rollover = rejoinButton.GetComponent<ButtonRolloverHandler>();
        if (rollover != null)
        {
            rollover.Target = rejoinTextTMP;
        }

        rejoinButton.gameObject.SetUIColors();

        lastLangId = (int)Translator.GetTargetLanguageId();
        UpdateRejoinButtonText();

        rejoinButton.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        rejoinButton.OnClick.AddListener((Action)(() =>
        {
            if (isRejoining) return;

            int targetId = GetLastGameId();
            if (targetId == 0)
            {
                Utils.ShowPopUp(GetRejoinText("MainMenu.RejoinLastLobby.NotFound"));
                return;
            }

            isRejoining = true;
            animTimer = 0f;
            animDots = 1;

            if (rejoinTextTMP != null)
            {
                string baseWord = Translator.GetTargetLanguageId() == SupportedLangs.Russian
                    ? "Подключение"
                    : "Connecting";
                rejoinTextTMP.text = baseWord + ".";
                rejoinTextTMP.ForceMeshUpdate();
            }

            AmongUsClient.Instance.StartCoroutine(CoDelayedJoin(targetId));
        }));

        rejoinButton.gameObject.SetActive(true);
        // Принудительно вызываем состояние "курсор вне кнопки", чтобы рамка была видна сразу без наведения
        rejoinButton.ReceiveMouseOut();
    }

    private static IEnumerator CoDelayedJoin(int targetId)
    {
        // Даём анимации точек проиграться перед стартом подключения
        yield return new WaitForSeconds(0.75f);
        AmongUsClient.Instance.NetworkMode = NetworkModes.OnlineGame;
        yield return AmongUsClient.Instance.CoJoinOnlineGameFromCode(targetId);
    }

    [HarmonyPatch(typeof(SignInStatusComponent), nameof(SignInStatusComponent.Update))]
    [HarmonyPostfix]
    private static void SignInStatusComponent_Update_Postfix()
    {
        if (rejoinButton == null || rejoinTextTMP == null || !rejoinButton.gameObject.activeInHierarchy) return;

        if (isRejoining)
        {
            animTimer += Time.deltaTime;
            if (animTimer >= 0.22f)
            {
                animTimer = 0f;
                animDots = animDots >= 3 ? 1 : animDots + 1;

                string baseWord = Translator.GetTargetLanguageId() == SupportedLangs.Russian
                    ? "Подключение"
                    : "Connecting";
                rejoinTextTMP.text = baseWord + new string('.', animDots);
                rejoinTextTMP.ForceMeshUpdate();
            }
            return;
        }

        langCheckTimer += Time.deltaTime;
        if (langCheckTimer >= 0.25f)
        {
            langCheckTimer = 0f;
            int currentLangId = (int)Translator.GetTargetLanguageId();
            if (currentLangId != lastLangId)
            {
                lastLangId = currentLangId;
                UpdateRejoinButtonText();
            }
        }
    }
    [HarmonyPatch(typeof(SignInStatusComponent), nameof(SignInStatusComponent.SetOnline))]
    [HarmonyPrefix]
    private static bool SignInStatusComponent_SetOnline_Prefix()
    {
        var varSupportedVersions = BAUPlugin.ModInfo.SupportedAmongUsVersions;
        Version currentVersion = new(BAUPlugin.AppVersion);
        Version firstSupportedVersion = new(varSupportedVersions.First());
        Version lastSupportedVersion = new(varSupportedVersions.Last());

        if (currentVersion > firstSupportedVersion || currentVersion < lastSupportedVersion)
        {
            var verText = firstSupportedVersion != lastSupportedVersion
                ? $"{varSupportedVersions.Last()} - {varSupportedVersions.First()}"
                : $"{varSupportedVersions.First()}";

            string stateWord = currentVersion > firstSupportedVersion ? "above" : "below";

            Utils.ShowPopUp($"-= <color=#ff2200>Warning</color> =-\n\n" +
                $"<color=#0dff00>Better Among Us {BAUPlugin.ModInfo.VERSION_STRING}</color>\nsupports <color=#4f92ff>Among Us {verText}</color>,\n" +
                $"<color=#4f92ff>Among Us {BAUPlugin.AppVersion}</color> is {stateWord} the supported versions!\n" +
                $"<color=#ae1700>You may encounter minor to game breaking bugs.</color>");
        }

        return true;
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.ExitGame))]
    [HarmonyPrefix]
    private static void AmongUsClient_ExitGame_Prefix(AmongUsClient __instance)
    {
        isRejoining = false;
        if (__instance != null && __instance.GameId != 0 && __instance.NetworkMode == NetworkModes.OnlineGame)
        {
            SavedLastGameId = __instance.GameId;
            SavedLastGameCode = GameCode.IntToGameName(SavedLastGameId);
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.ExitGame))]
    [HarmonyPostfix]
    private static void AmongUsClient_ExitGame_Postfix(DisconnectReasons reason)
    {
        isRejoining = false;
        CustomLoadingBarManager.ToggleLoadingBar(false);
        BAUPlugin.Logger.Log($"Client has left game for: {Enum.GetName(reason)}", "AmongUsClientPatch");
    }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    [HarmonyPrefix]
    private static void AmongUsClient_OnGameEnd_Prefix(AmongUsClient __instance)
    {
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
        ChatPatch.CensorPlayerChats();

        if (!BAUModdedSupportFlags.HasFlag(BAUModdedSupportFlags.Disable_CustomLoadingBar))
        {
            __instance.StartCoroutine(CoLoading());
        }
    }

    private static IEnumerator CoLoading()
    {
        CustomLoadingBarManager.ToggleLoadingBar(true);

        if (GameState.IsHost)
        {
            yield return CoLoadingHost();
        }
        else
        {
            yield return CoLoadingClient();
        }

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
