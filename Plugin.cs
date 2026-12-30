using System.Collections.Generic;
using System.Numerics;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Steamworks;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.UIR;

namespace StraftatRanked;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;
    internal static Matchmaking Matchmaking;

    private static readonly Dictionary<ulong, string> patchedNames = new();
    private static readonly Dictionary<ulong, short> eloScores = new();
    private static bool firstSetup = false;
    private static short myScore = 1000;

    private static GameObject rankedMenu;
    private static TextMeshProUGUI usernameObject;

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
        usernameObject.text = ClientInstance.Instance.PlayerName.Split(" ")[0];
        usernameObject.gameObject.SetActive(true);

        client.PlayerName = patchedNames.TryGetValue(client.PlayerSteamID, out var name) ? name.Replace("\n", " (") + ")" : client.PlayerName;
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

        lobby.SetLobbyType(ELobbyType.k_ELobbyTypePrivate);
        lobby.UpdateLobbyType();

        lobby.SetAllowMidMatchJoining(false);
        lobby.SetGamemode(0);
        lobby.UpdateLobbySettingsData();

        var sid = new CSteamID(lobby.CurrentLobbyID);
        Matchmaking.myLobby = sid;

        SteamMatchmaking.SetLobbyData(sid, MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_VERSION);
        SteamMatchmaking.SetLobbyData(sid, MyPluginInfo.PLUGIN_GUID + "_elo", myScore.ToString());
        SteamMatchmaking.SetLobbyData(sid, MyPluginInfo.PLUGIN_GUID + "_open", "0");
    }

    internal static void SetupMainScreen(MenuController controller, GameObject selection)
    {

        if (!firstSetup)
        {
            firstSetup = true;
            PauseManager.Instance.WriteOfflineLog("Ranked STRAFTAT by AriaeC");
            PauseManager.Instance.WriteOfflineLog("Remember the mod is still in developpement");
            PauseManager.Instance.WriteOfflineLog("You may still find bugs");


            var menu = Instantiate(new GameObject(), controller.transform);
            menu.name = "--RANKED MENU--";
            selection.SetActive(false);
            rankedMenu = menu;

            var player = Instantiate(controller.hatsMenu.GetComponentsInChildren<CanvasRenderer>()[1], menu.transform);
            var playerText = Instantiate(controller.hatsMenu.GetComponentInChildren<CanvasRenderer>(), menu.transform);

            var textComponent = playerText.GetComponentInChildren<TextMeshProUGUI>();

            usernameObject = textComponent;
            textComponent.text = "";
            textComponent.gameObject.SetActive(false);
            textComponent.alignment = TextAlignmentOptions.Center;

            playerText.transform.position = new UnityEngine.Vector3(450f, 150f, 0f);
            player.transform.position = new UnityEngine.Vector3(450f, 500f, 0f);


            SteamLobby.Instance.Create();
        }

        if (selection.name == "--PLAY MENU--")
        {
            controller.playMenu.SetActive(false);
            rankedMenu.SetActive(true);
        }
        else
        {
            rankedMenu.SetActive(false);
        }
    }
}
