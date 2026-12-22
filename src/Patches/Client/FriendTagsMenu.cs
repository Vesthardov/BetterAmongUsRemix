using BetterAmongUs.Data;
using BetterAmongUs.Data.Config;
using BetterAmongUs.Generated;
using BetterAmongUs.Modules;
using BetterAmongUs.Utilities;
using BetterAmongUs.Utilities.Extension;
using TMPro;
using UnityEngine;

namespace BetterAmongUs.Patches.Client;

internal static class FriendTagsMenu
{
    private static GameObject? _overlayRoot;
    private static string? _editingFriendKey;
    private static string? _editingFriendName;
    private static string _inputBuffer = string.Empty;
    private static TextMeshPro? _statusText;
    private static TextMeshPro? _listText;
    private static readonly List<(string key, string name)> _friendsList = [];
    private static int _selectedIndex = 0;

    internal static bool IsOpen => _overlayRoot != null && _overlayRoot.activeSelf;

    internal static void Open(OptionsMenuBehaviour parentMenu)
    {
        if (_overlayRoot != null)
        {
            UnityEngine.Object.Destroy(_overlayRoot);
            _overlayRoot = null;
        }

        LoadFriendsList();
        _editingFriendKey = null;
        _inputBuffer = string.Empty;

        _overlayRoot = new GameObject("FriendTagsOverlay");
        _overlayRoot.transform.SetParent(parentMenu.transform);
        _overlayRoot.transform.localPosition = new Vector3(0f, 0f, -60f);
        _overlayRoot.transform.localScale = Vector3.one;

        var existingBg = parentMenu.GetComponentInChildren<SpriteRenderer>(true);
        var bgObj = new GameObject("BackgroundBlocker");
        bgObj.transform.SetParent(_overlayRoot.transform);
        bgObj.transform.localPosition = Vector3.zero;
        bgObj.transform.localScale = new Vector3(360f, 250f, 1f);
        var sr = bgObj.AddComponent<SpriteRenderer>();
        sr.sprite = CreateSolidSprite();
        if (existingBg != null && existingBg.sharedMaterial != null)
        {
            sr.sharedMaterial = existingBg.sharedMaterial;
            sr.sortingLayerID = existingBg.sortingLayerID;
        }
        sr.color = new Color(0.05f, 0.06f, 0.09f, 1f);
        sr.sortingOrder = 500;

        var collider = bgObj.AddComponent<BoxCollider2D>();
        collider.size = Vector2.one;
        var blockerBtn = bgObj.AddComponent<PassiveButton>();
        blockerBtn.OnClick = new();
        blockerBtn.OnMouseOver = new();
        blockerBtn.OnMouseOut = new();

        CreateCloseButton(parentMenu, _overlayRoot.transform);

        var titleObj = new GameObject("Title");
        titleObj.transform.SetParent(_overlayRoot.transform);
        titleObj.transform.localPosition = new Vector3(0f, 1.95f, -1f);
        var titleTmp = titleObj.AddComponent<TextMeshPro>();
        titleTmp.fontSize = 2.5f;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = new Color(0.22f, 0.74f, 0.97f);
        titleTmp.sortingOrder = 505;
        titleTmp.text = Translator.GetTargetLanguageId() == SupportedLangs.Russian
            ? "Настройка тегов друзей"
            : "Friend Tags Editor";

        var listObj = new GameObject("FriendsList");
        listObj.transform.SetParent(_overlayRoot.transform);
        listObj.transform.localPosition = new Vector3(0f, 0.15f, -1f);
        _listText = listObj.AddComponent<TextMeshPro>();
        _listText.fontSize = 1.8f;
        _listText.alignment = TextAlignmentOptions.TopLeft;
        _listText.rectTransform.sizeDelta = new Vector2(6.2f, 2.7f);
        _listText.color = Color.white;
        _listText.sortingOrder = 505;

        var statusObj = new GameObject("StatusHelp");
        statusObj.transform.SetParent(_overlayRoot.transform);
        statusObj.transform.localPosition = new Vector3(0f, -1.75f, -1f);
        _statusText = statusObj.AddComponent<TextMeshPro>();
        _statusText.fontSize = 1.6f;
        _statusText.alignment = TextAlignmentOptions.Center;
        _statusText.rectTransform.sizeDelta = new Vector2(6.4f, 0.8f);
        _statusText.color = new Color(0.8f, 0.85f, 0.9f);
        _statusText.sortingOrder = 505;

        RefreshView();
    }

    private static void CreateCloseButton(OptionsMenuBehaviour parentMenu, Transform parent)
    {
        var closeSource = parentMenu.transform.Find("CloseButton");
        if (closeSource != null)
        {
            var closeClone = UnityEngine.Object.Instantiate(closeSource.gameObject, parent);
            closeClone.name = "FriendTagsCloseButton";
            closeClone.transform.localPosition = new Vector3(-3.35f, 2.25f, -2f);
            closeClone.transform.localScale = new Vector3(0.75f, 0.75f, 1f);

            var sr = closeClone.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sortingOrder = 510;

            var btn = closeClone.GetComponent<PassiveButton>();
            if (btn != null)
            {
                btn.OnClick = new();
                btn.OnClick.AddListener(Close);
            }
            return;
        }

        var btnObj = new GameObject("CloseXButton");
        btnObj.transform.SetParent(parent);
        btnObj.transform.localPosition = new Vector3(-3.35f, 2.25f, -2f);

        var col = btnObj.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.6f, 0.6f);

        var tmp = btnObj.AddComponent<TextMeshPro>();
        tmp.text = "X";
        tmp.fontSize = 3.2f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.95f, 0.3f, 0.3f);
        tmp.sortingOrder = 510;

        var passive = btnObj.AddComponent<PassiveButton>();
        passive.OnClick = new();
        passive.OnClick.AddListener(Close);
    }

    internal static void Close()
    {
        if (_overlayRoot != null)
        {
            UnityEngine.Object.Destroy(_overlayRoot);
            _overlayRoot = null;
        }
        _editingFriendKey = null;
        _inputBuffer = string.Empty;
    }
    internal static void Update()
    {
        if (!IsOpen) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (_editingFriendKey != null)
            {
                _editingFriendKey = null;
                _inputBuffer = string.Empty;
                RefreshView();
            }
            else
            {
                Close();
            }
            return;
        }

        if (_editingFriendKey != null)
        {
            foreach (char c in Input.inputString)
            {
                if (c == '\b')
                {
                    if (_inputBuffer.Length > 0)
                        _inputBuffer = _inputBuffer[..^1];
                }
                else if (c == '\n' || c == '\r')
                {
                    BetterDataManager.Files.BetterDataFile.SetFriendTag(_editingFriendKey, _inputBuffer);
                    _editingFriendKey = null;
                    _inputBuffer = string.Empty;
                }
                else if (!char.IsControl(c) && _inputBuffer.Length < 16)
                {
                    _inputBuffer += c;
                }
            }
            RefreshView();
            return;
        }

        if (_friendsList.Count > 0)
        {
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            {
                _selectedIndex = (_selectedIndex - 1 + _friendsList.Count) % _friendsList.Count;
                RefreshView();
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            {
                _selectedIndex = (_selectedIndex + 1) % _friendsList.Count;
                RefreshView();
            }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                var (key, name) = _friendsList[_selectedIndex];
                _editingFriendKey = key;
                _editingFriendName = name;
                _inputBuffer = BetterDataManager.Files.BetterDataFile.GetFriendTag(key, key);
                RefreshView();
            }
            else if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace))
            {
                var (key, _) = _friendsList[_selectedIndex];
                BetterDataManager.Files.BetterDataFile.SetFriendTag(key, string.Empty);
                RefreshView();
            }
        }
    }

    private static void LoadFriendsList()
    {
        _friendsList.Clear();
        _selectedIndex = 0;

        try
        {
            if (FriendsListManager.Instance != null && FriendsListManager.Instance.Friends != null)
            {
                var friends = FriendsListManager.Instance.Friends;
                for (int i = 0; i < friends.Count; i++)
                {
                    var f = friends[i];
                    if (f == null) continue;
                    string key = !string.IsNullOrEmpty(f.FriendCode) ? f.FriendCode : f.FriendPuid;
                    if (string.IsNullOrEmpty(key)) continue;
                    string display = !string.IsNullOrEmpty(f.FriendCode) ? f.FriendCode : key;
                    _friendsList.Add((key, display));
                }
            }
        }
        catch
        {
        }
    }

    private static void RefreshView()
    {
        if (_listText == null || _statusText == null) return;
        bool isRu = Translator.GetTargetLanguageId() == SupportedLangs.Russian;

        if (_friendsList.Count == 0)
        {
            _listText.text = isRu
                ? "\nСписок друзей пуст или ещё не загружен.\nОткройте список друзей в игре (иконка справа сверху) и попробуйте снова."
                : "\nFriends list is empty or not loaded yet.\nOpen the in-game friends list first and try again.";
            _statusText.text = isRu ? "[ESC] или [X] Закрыть окно" : "[ESC] or [X] Close";
            return;
        }

        string defaultTag = string.IsNullOrWhiteSpace(BAUConfigs.CustomFriendTag.Value)
            ? TranslationStrings.Player_Friend.LocalizedString
            : BAUConfigs.CustomFriendTag.Value.Trim();

        int start = Math.Max(0, _selectedIndex - 4);
        int end = Math.Min(_friendsList.Count, start + 9);

        var lines = new List<string>();
        for (int i = start; i < end; i++)
        {
            var (key, name) = _friendsList[i];
            string customTag = BetterDataManager.Files.BetterDataFile.GetFriendTag(key, key);
            string shownTag = string.IsNullOrEmpty(customTag)
                ? defaultTag.ToColor("#94a3b8")
                : customTag.ToColor("#38bdf8");

            string pointer = i == _selectedIndex ? "> ".ToColor("#38bdf8") : "   ";
            lines.Add($"{pointer}{name}  —  [{shownTag}]");
        }

        _listText.text = string.Join("\n", lines);

        if (_editingFriendKey != null)
        {
            string typed = (_inputBuffer + "_").ToColor("#38bdf8");
            _statusText.text = isRu
                ? $"Тег для {_editingFriendName}: {typed}\n[Enter] Сохранить   [ESC] Отмена"
                : $"Tag for {_editingFriendName}: {typed}\n[Enter] Save   [ESC] Cancel";
        }
        else
        {
            _statusText.text = isRu
                ? "[↑/↓] Выбор   [Enter] Изменить тег   [Del] Сброс   [ESC / X] Закрыть"
                : "[↑/↓] Select   [Enter] Edit Tag   [Del] Reset   [ESC / X] Close";
        }
    }

    private static Sprite CreateSolidSprite()
    {
        var tex = new Texture2D(2, 2);
        tex.SetPixel(0, 0, Color.white);
        tex.SetPixel(1, 0, Color.white);
        tex.SetPixel(0, 1, Color.white);
        tex.SetPixel(1, 1, Color.white);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 100f);
    }
}
