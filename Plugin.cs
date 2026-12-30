using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Steamworks;

namespace StraftatRanked;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;
    internal static Matchmaking Matchmaking;

    private static readonly Dictionary<ulong, string> patchedNames = new();
    private static readonly Dictionary<ulong, short> eloScores = new();
    private static bool firstmessage = false;
    private static short myScore = 1000;

    private void Awake()
    {
        Logger = base.Logger;
        Matchmaking = new Matchmaking();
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
            myScore = 1000;
        }

        string newName = $"{item.PlayerName}\n{eloScores[steamId]}";
        Logger.LogInfo($"Replaced {item.PlayerName} with \"{newName}\"");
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
        Logger.LogInfo($"New lobby name \"{lobby.lobbyName}\"");

    }

    internal static void ConfigureLobby(SteamLobby lobby)
    {

        lobby.maxPlayers = 2;
        lobby.UpdatePlayerCountDisplay();

        lobby.SetLobbyType(ELobbyType.k_ELobbyTypeInvisible);
        lobby.UpdateLobbyType();

        lobby.SetAllowMidMatchJoining(false);
        lobby.SetGamemode(0);
        lobby.UpdateLobbySettingsData();

        var sid = new CSteamID(lobby.CurrentLobbyID);
        Matchmaking.myLobby = sid;

        SteamMatchmaking.SetLobbyData(sid, MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_VERSION);
        SteamMatchmaking.SetLobbyData(sid, "elo", myScore.ToString());
    }

    internal static void SetupMainScreen(MenuController controller)
    {

        if (!SteamLobby.Instance.inSteamLobby)
        {
            SteamLobby.Instance.Create();
        }

        if (!firstmessage)
        {
            PauseManager.Instance.WriteOfflineLog("Ranked STRAFTAT by AriaeC");
            PauseManager.Instance.WriteOfflineLog("Remember the mod is still in developpement");
            PauseManager.Instance.WriteOfflineLog("You may still find bugs");
            firstmessage = true;
        }
    }
}
