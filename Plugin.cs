using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using HeathenEngineering.SteamworksIntegration;
using HeathenEngineering.SteamworksIntegration.API;

namespace StraftatRanked;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;

    private static readonly Dictionary<ulong, string> patchedNames = new();
    private static readonly Dictionary<ulong, short> eloScores = new();

    private void Awake()
    {
        Logger = base.Logger;
        Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_NAME} is loaded!");
        new Harmony(MyPluginInfo.PLUGIN_GUID).PatchAll();
    }

    internal static void ReplaceLobbyPlayerName(PlayerListItem item)
    {
        ulong steamId = item.PlayerSteamID;

        if (patchedNames.TryGetValue(steamId, out var name))
        {
            item.PlayerNameText.text = name;
            return;
        }

        if (!eloScores.ContainsKey(steamId))
        {
            eloScores.Add(steamId, 1000);
        }

        string newName = $"{item.PlayerName} ({eloScores[steamId]})";
        Logger.LogDebug($"Replaced {item.PlayerName} with : {newName}");
        patchedNames.Add(steamId, newName);
    }

    internal static void ReplaceChatPlayername(ClientInstance client)
    {
        client.PlayerName = patchedNames.TryGetValue(client.PlayerSteamID, out var name) ? name : client.PlayerName;
    }

    internal static void ChangeLobbyName(SteamLobby lobby)
    {
        var steamId = lobby.localSteamUser.AccountId.m_AccountID;
        var elo = eloScores.TryGetValue(steamId, out var e) ? e : 1000;
        lobby.lobbyName = $"Ranked 1v1 ({elo})";
        Logger.LogDebug($"New lobby name : {lobby.lobbyName}");
    }

    internal static void ConfigureLobby(SteamLobby lobby)
    {
        lobby.maxPlayers = 2;
        lobby.UpdatePlayerCountDisplay();

        lobby.SetLobbyType(Steamworks.ELobbyType.k_ELobbyTypePrivate);
        lobby.UpdateLobbyType();

        lobby.SetAllowMidMatchJoining(false);
        lobby.SetGamemode(0);
        lobby.UpdateLobbySettingsData();


    }
}
