using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Steamworks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StraftatRanked;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;
    internal static Matchmaking Matchmaking;

    private static readonly Dictionary<ulong, string> patchedNames = new();
    private static readonly Dictionary<ulong, ushort> eloScores = new();
    private static bool firstSetup = false;
    private static ushort myScore;

    private static GameObject rankedMenu;
    private static TextMeshProUGUI usernameObject;
    private static TextMeshProUGUI scoreObject;
    internal static GameObject cancelButton;

    private void Awake()
    {
        Logger = base.Logger;
        Matchmaking = new Matchmaking(this);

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
        usernameObject.text = client.PlayerName.Split(" ")[0];
        usernameObject.gameObject.SetActive(true);

        scoreObject.text = getScoreTextFrom(client.PlayerSteamID);
        scoreObject.gameObject.SetActive(true);

        client.PlayerName = patchedNames.TryGetValue(client.PlayerSteamID, out var name) ? name.Replace("\n", $" {GetRankFromElo(myScore)} (") + ")" : client.PlayerName;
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

        SteamMatchmaking.SetLobbyData(sid, MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_VERSION);
        SteamMatchmaking.SetLobbyData(sid, MyPluginInfo.PLUGIN_GUID + "_elo", myScore.ToString());
        SteamMatchmaking.SetLobbyData(sid, MyPluginInfo.PLUGIN_GUID + "_open", "0");
        Matchmaking.myLobby = sid;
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
            menu.transform.SetSiblingIndex(menu.transform.GetSiblingIndex() - 1);
            selection.SetActive(false);
            rankedMenu = menu;

            var player = Instantiate(controller.hatsMenu.GetComponentsInChildren<CanvasRenderer>()[1], menu.transform);
            var playerText = Instantiate(controller.hatsMenu.GetComponentInChildren<CanvasRenderer>(), menu.transform);
            var scoreText = Instantiate(controller.hatsMenu.GetComponentInChildren<CanvasRenderer>(), menu.transform);

            var OkButton = controller.hatsMenu.transform.Find("OKButton").gameObject;
            var rankedButton = Instantiate(OkButton, menu.transform);

            rankedButton.GetComponentInChildren<RectTransform>().sizeDelta = new Vector2(180f, 60f);
            TextMeshProUGUI rbt = (TextMeshProUGUI)rankedButton.GetComponentInChildren<Button>().targetGraphic;
            rbt.text = "1v1 Ranked";
            rbt.fontSize = 44f;

            var cancelButton = Instantiate(rankedButton, menu.transform);
            Plugin.cancelButton = cancelButton;
            TextMeshProUGUI cbt = (TextMeshProUGUI)cancelButton.GetComponentInChildren<Button>().targetGraphic;
            cbt.text = "Leave";
            cbt.color = Color.red;
            cbt.fontSize = 36f;

            rankedButton.GetComponentInChildren<Button>().onClick.AddListener(() => Matchmaking.StartSearch(myScore));
            cancelButton.GetComponentInChildren<Button>().onClick.AddListener(() => Matchmaking.StopSearch());

            var textComponent = playerText.GetComponentInChildren<TextMeshProUGUI>();
            usernameObject = textComponent;
            setupText(textComponent);

            var scoreComponent = scoreText.GetComponentInChildren<TextMeshProUGUI>();
            scoreObject = scoreComponent;
            setupText(scoreComponent);
            scoreComponent.alignment = TextAlignmentOptions.Left;

            playerText.transform.localPosition = new Vector3(-600f, -400f, 0f);
            scoreText.transform.localPosition = new Vector3(-100f, 200f, 0f);
            player.transform.localPosition = new Vector3(-600f, 0f, 0f);
            rankedButton.transform.localPosition = new Vector3(400f, 0f, 0f);
            cancelButton.transform.localPosition = new Vector3(0f, -400f, 0f);

            Plugin.cancelButton.SetActive(false);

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

    private static void setupText(TextMeshProUGUI textMesh)
    {
        textMesh.text = "";
        textMesh.gameObject.SetActive(false);
        textMesh.alignment = TextAlignmentOptions.Center;
    }

    private static string getScoreTextFrom(ulong id)
    {
        var elo = eloScores[id];

        return $"Elo: {elo}\nRank: {GetRankFromElo(elo)}";
    }

    private static string GetRankFromElo(ushort elo) => elo switch
    {
        < 450 => "<#C73>I",
        < 750 => "<#C73>II",
        < 1000 => "<#C73>III",
        < 1100 => "<#CCC>IV",
        < 1250 => "<#CCC>V",
        < 1450 => "<#CCC>VI",
        < 1700 => "<#FD0>VII",
        < 2050 => "<#FD0>VIII",
        < 2500 => "<#CFF>IX",
        _ => "<#FFF>X"
    };


}
