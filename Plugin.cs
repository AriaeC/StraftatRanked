using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    private const byte ROUNDS = 6;
    private const ushort BASE_ELO = 750;
    internal static new ManualLogSource Logger;
    internal static Matchmaking Matchmaking;

    private static readonly Dictionary<ulong, string> patchedNames = new();
    internal static readonly Dictionary<ulong, ushort> eloScores = new();
    private static bool firstSetup = false;
    internal static ushort myScore;

    private static GameObject rankedMenu;
    private static TextMeshProUGUI usernameObject;
    private static TextMeshProUGUI scoreObject;
    internal static GameObject cancelButton;

    private void Awake()
    {
        Logger = base.Logger;
        Matchmaking = new Matchmaking(this);
        new Harmony(MyPluginInfo.PLUGIN_GUID).PatchAll();

        Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_NAME} is loaded!");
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
            eloScores.Add(steamId, BASE_ELO);
            myScore = BASE_ELO;
        }

        string newName = $"{item.PlayerName} {GetRankFromElo(eloScores[steamId])}";
        Logger.LogInfo($"Replaced {item.PlayerName} with \"{newName}\"");
        patchedNames.Add(steamId, newName);
    }

    internal static void ReplaceChatPlayername(ClientInstance client)
    {

        if (client.PlayerSteamID == patchedNames.Keys.First())
        {
            usernameObject.text = client.PlayerName.Split(" ")[0];
            usernameObject.gameObject.SetActive(true);

            scoreObject.text = getScoreTextFrom(client.PlayerSteamID);
            scoreObject.gameObject.SetActive(true);
        }

        client.PlayerName = patchedNames.TryGetValue(client.PlayerSteamID, out var name) ? name + $" ({eloScores[client.PlayerSteamID]})" : client.PlayerName;
    }

    internal static void ChangeLobbyName(SteamLobby lobby)
    {
        var steamId = lobby.localSteamUser.AccountId.m_AccountID;
        var elo = eloScores.TryGetValue(steamId, out var e) ? e : BASE_ELO;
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
            cancelButton.GetComponentInChildren<Button>().onClick.AddListener(Matchmaking.StopSearch);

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
            Matchmaking.runner.StartCoroutine(LobbyCheck());
        }

        if (selection.name == "--PLAY MENU--")
        {
            controller.playMenu.transform.position *= 8;
            // controller.playMenu.SetActive(false);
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
        < 450 => "<color=#C73>I</color>",
        < 750 => "<color=#C73>II</color>",
        < 1000 => "<color=#C73>III</color>",
        < 1100 => "<color=#CCC>IV</color>",
        < 1250 => "<color=#CCC>V</color>",
        < 1450 => "<color=#CCC>VI</color>",
        < 1700 => "<color=#FD0>VII</color>",
        < 2050 => "<color=#FD0>VIII</color>",
        < 2500 => "<color=#CFF>IX</color>",
        _ => "<#FFF>X"
    };

    internal static void StartupMatch(SteamLobby instance, MapsManager maps)
    {
        var sid = new CSteamID(instance.CurrentLobbyID);
        if (SteamMatchmaking.GetLobbyData(sid, MyPluginInfo.PLUGIN_GUID + "_elo") != myScore.ToString())
        {
            SteamMatchmaking.SetLobbyData(sid, MyPluginInfo.PLUGIN_GUID + "_elo", myScore.ToString());
        }

        if (instance.players.Count > 1 && Matchmaking.search != null)
        {
            Matchmaking.runner.StopCoroutine(Matchmaking.search);
            Matchmaking.search = null;
            LobbyController.Instance.ReadyPlayer();

            if (instance.lobbyManager.IsPlayerOwner)
            {
                GUIUtility.systemCopyBuffer = "H4sIAAAAAAAAA2VSXWvcMBD8K4f6GoqUpE0JJXAfNPQlhFxpCKWIPXt9FidrxUq+1i39712fjromb7sz9szO2L9VgA7VrUoHFyPywhzNooO4iER+8fFNo/WdeXujLpSASd1+U0vGAFa/F2jD4ILVRsb7PmPYIe+t1rJuK2ga8rUL+x7PEAU6gn0iqLeuxgn50uKGuhEo0kbbpc+yrlvICP1PMbMPdM+QUjHdU2j8YJ+F5h8wCPgJqkw8FKc1Mbua2OoPr31fab+T7QHJnnOZGTluK/gFIGJXMsutW+nr0UMlsS5PbDpgti94mJY1U0otOBbocxflbjwpLWvandsoblfj+MguUSjwTN9cT5Ibqlps5Yxy/jOm/NV5D3vRu54nGHWO4FsQupArYKFKmnMdKwiHDkOev3ozxV16j0Mpd2p87V3TpFlDYytPGPudd9VM4L+Y+t8XhSAKyNQn2/ieOEXg2QnGnB79fqHyEMf/MnoYvEtZ/fkL2R11HqsCAAA=";
                maps.ImportPlaylistFromClipboard();
                maps.UpdatePlaylists(true);
                maps.SetActivePlaylist(maps.Playlists.Count - 1);
                maps.activePlaylistIndex = maps.Playlists.Count - 1;
                Logger.LogInfo("Created and selected tournament playlist !");

                Matchmaking.runner.StartCoroutine(StartMatch(instance));
            }

        }

    }

    internal static void ForceParameters(SceneMotor instance)
    {
        instance.roundAmount = ROUNDS;
    }

    internal static void SendResults(VictoryMenu instance)
    {
        if (!Matchmaking.matchEnded)
        {

            foreach (ClientInstance client in ClientInstance.playerInstances.Values)
            {
                var team = ScoreManager.Instance.GetTeamId(client.PlayerId);
                var points = ScoreManager.Instance.GetPoints(team);

                Logger.LogInfo($"Player \"{client.PlayerName}\" => {points}pts");

                // Skips own id to get 2 different Steam ids
                if (patchedNames.Keys.First() == client.PlayerSteamID) continue;

                if (points == ROUNDS)
                {
                    Matchmaking.MatchWin(client.PlayerSteamID, patchedNames.Keys.First());
                    Matchmaking.MatchLost(patchedNames.Keys.First(), client.PlayerSteamID);
                }
                else
                {
                    Matchmaking.MatchWin(patchedNames.Keys.First(), client.PlayerSteamID);
                    Matchmaking.MatchLost(client.PlayerSteamID, patchedNames.Keys.First());
                }
            }

            Matchmaking.runner.StartCoroutine(LeaveMatch());
            Matchmaking.matchEnded = true;
        }
    }

    private static IEnumerator LobbyCheck()
    {
        while (true)
        {
            if (SteamLobby.Instance.CurrentLobbyID != Matchmaking.myLobby.m_SteamID || Matchmaking.myLobby == CSteamID.Nil)
            {
                if (Matchmaking.search == null)
                {
                    SteamLobby.Instance.Create();
                }
            }

            yield return new WaitForSecondsRealtime(1f);
        }
    }

    internal static IEnumerator StartMatch(SteamLobby lobby)
    {
        yield return new WaitForSecondsRealtime(4f);
        lobby.startAutomatically = true;
        lobby.AutomaticStart();
    }

    internal static IEnumerator LeaveMatch()
    {
        yield return new WaitForSecondsRealtime(10f);
        SteamLobby.Instance.LeaveLobby();
        MapsManager.Instance.RemovePlaylist(MapsManager.Instance.Playlists.Count - 1);
        Matchmaking.myLobby = CSteamID.Nil;
        Matchmaking.matchEnded = false;
    }

}
