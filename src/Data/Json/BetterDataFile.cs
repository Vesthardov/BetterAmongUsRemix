using BetterAmongUs.Generated;
using BetterAmongUs.Structs;
using BetterAmongUs.Utilities;
using System.Text.Json.Serialization;

namespace BetterAmongUs.Data.Json;

internal sealed class BetterDataFile : AbstractJsonFile
{
    internal override string FilePath => BetterDataManager.Files.dataFilePath;

    protected override bool Load()
    {
        var success = base.Load();
        if (success)
        {
            SelectedOutfitPreset = Math.Clamp(SelectedOutfitPreset, 0, 5);
            AllCheatData = [.. CheatData, .. SickoData, .. AUMData, .. KNData, .. MMCData];
            FriendTags ??= [];
        }
        return success;
    }

    internal override bool Save()
    {
        AllCheatData = [.. CheatData, .. SickoData, .. AUMData, .. KNData, .. MMCData];
        FriendTags ??= [];
        return base.Save();
    }

    internal string GetFriendTag(string? friendCode, string? puid)
    {
        if (FriendTags == null) return string.Empty;

        if (!string.IsNullOrEmpty(friendCode) && FriendTags.TryGetValue(friendCode, out var tagByCode) && !string.IsNullOrWhiteSpace(tagByCode))
            return tagByCode;

        if (!string.IsNullOrEmpty(puid) && FriendTags.TryGetValue(puid, out var tagByPuid) && !string.IsNullOrWhiteSpace(tagByPuid))
            return tagByPuid;

        return string.Empty;
    }

    internal void SetFriendTag(string key, string tag)
    {
        if (string.IsNullOrEmpty(key)) return;
        FriendTags ??= [];

        if (string.IsNullOrWhiteSpace(tag))
            FriendTags.Remove(key);
        else
            FriendTags[key] = tag.Trim();

        Save();
    }

    internal bool TryGetCheatInfo(NetworkedPlayerInfo data, out (string title, string hexColor) info)
    {
        info = ("", "");

        if (SickoData.Any(info => info.CheckPlayerData(data)))
        {
            info = (TranslationStrings.Player_SickoUser.LocalizedString, Colors.SickoHexColor);
            return true;
        }
        else if (AUMData.Any(info => info.CheckPlayerData(data)))
        {
            info = (TranslationStrings.Player_AUMUser.LocalizedString, Colors.AUMHexColor);
            return true;
        }
        else if (KNData.Any(info => info.CheckPlayerData(data)))
        {
            info = (TranslationStrings.Player_KNUser.LocalizedString, Colors.KNHexColor);
            return true;
        }
        else if (MMCData.Any(info => info.CheckPlayerData(data)))
        {
            info = (TranslationStrings.Player_MMCUser.LocalizedString, Colors.MMCHexColor);
            return true;
        }
        else if (CheatData.Any(info => info.CheckPlayerData(data)))
        {
            info = (TranslationStrings.Player_FlaggedPlayer.LocalizedString, Colors.CheaterHexColor);
            return true;
        }

        return false;
    }

    internal bool CheckPlayerData(NetworkedPlayerInfo data) =>
        CheckPlayerDataWithReason(data).check;

    internal (bool check, string reason) CheckPlayerDataWithReason(NetworkedPlayerInfo data)
    {
        foreach (var info in AllCheatData)
        {
            var (check, reason) = info.CheckPlayerDataWithReason(data);
            if (check)
            {
                return (true, reason);
            }
        }

        return (false, "");
    }

    internal HashSet<UserInfo> AllCheatData { get; set; } = [];

    [JsonPropertyName("selectedOutfitPreset")]
    public int SelectedOutfitPreset { get; set; } = 0;

    [JsonPropertyName("outfitData")]
    public HashSet<OutfitData> OutfitData { get; set; } = [new(), new(), new(), new(), new(), new()];

    [JsonPropertyName("friendTags")]
    public Dictionary<string, string> FriendTags { get; set; } = [];

    [JsonPropertyName("cheatData")]
    public HashSet<UserInfo> CheatData { get; set; } = [];

    [JsonPropertyName("sickoData")]
    public HashSet<UserInfo> SickoData { get; set; } = [];

    [JsonPropertyName("aumData")]
    public HashSet<UserInfo> AUMData { get; set; } = [];

    [JsonPropertyName("knData")]
    public HashSet<UserInfo> KNData { get; set; } = [];

    [JsonPropertyName("mmcData")]
    public HashSet<UserInfo> MMCData { get; set; } = [];
}
