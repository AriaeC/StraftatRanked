using System;
using System.Collections;
using Steamworks;
using UnityEngine;

namespace StraftatRanked;

public class Matchmaking
{
    internal readonly MonoBehaviour runner;

    public Matchmaking(MonoBehaviour runner) => this.runner = runner;

    public CSteamID myLobby = CSteamID.Nil;

    private CallResult<LobbyMatchList_t> lobbyList;
    internal Coroutine search;
    internal bool foundMatch, matchEnded;
    private bool recievedLobbyList, hosting;

    private const byte kFactor = 32;

    public void StartSearch(ushort score)
    {
        if (search == null)
        {
            hosting = false;
            lobbyList ??= CallResult<LobbyMatchList_t>.Create(OnLobbyList);
            Plugin.Logger.LogInfo("Started lobby research");
            PauseManager.Instance.WriteOfflineLog("Started opponent research");

            search = runner.StartCoroutine(Search(score));
            Plugin.cancelButton.SetActive(true);
        }
    }
    public void StopSearch()
    {
        lobbyList.Cancel();
        runner.StopCoroutine(search);
        search = null;

        var lobby = SteamLobby.Instance;

        lobby.SetLobbyType(ELobbyType.k_ELobbyTypePrivate);
        lobby.UpdateLobbyType();
        SteamMatchmaking.SetLobbyData(myLobby, MyPluginInfo.PLUGIN_GUID + "_open", "0");
        Plugin.cancelButton.SetActive(false);

        Plugin.Logger.LogInfo("Stopped lobby research");
        PauseManager.Instance.WriteOfflineLog("Stopped Matchmaking research");
    }

    internal static void MatchWin(ulong myId, ulong oponentId)
    {
        var playerElo = Plugin.eloScores[myId];
        var opponentElo = Plugin.eloScores[oponentId];

        double expectedScore = 1.0 / (1.0 + Math.Pow(10.0, (opponentElo - playerElo) / 400.0));
        int delta = (int)Math.Round(kFactor * (1.0 - expectedScore));

        Plugin.eloScores[myId] += (ushort)Math.Max(1, delta);
        Plugin.myScore = Plugin.eloScores[myId];
    }

    internal static void MatchLost(ulong myId, ulong oponentId)
    {
        var playerElo = Plugin.eloScores[myId];
        var opponentElo = Plugin.eloScores[oponentId];

        double expectedScore = 1.0 / (1.0 + Math.Pow(10.0, (opponentElo - playerElo) / 400.0));
        int delta = (int)Math.Round(kFactor * (0.0 - expectedScore));

        Plugin.eloScores[myId] += (ushort)Math.Min(-1, delta);
        Plugin.myScore = Plugin.eloScores[myId];
    }

    private IEnumerator Search(ushort score)
    {
        yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(3f, 4f));

        foundMatch = false;
        int tolerance = 100;

        while (!foundMatch)
        {
            SteamMatchmaking.AddRequestLobbyListStringFilter(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_VERSION, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListStringFilter(MyPluginInfo.PLUGIN_GUID + "_open", "1", ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListStringFilter(MyPluginInfo.PLUGIN_GUID + "_elo", (Plugin.myScore - tolerance).ToString(), ELobbyComparison.k_ELobbyComparisonEqualToOrGreaterThan);
            SteamMatchmaking.AddRequestLobbyListStringFilter(MyPluginInfo.PLUGIN_GUID + "_elo", (Plugin.myScore + tolerance).ToString(), ELobbyComparison.k_ELobbyComparisonEqualToOrLessThan);
            SteamMatchmaking.AddRequestLobbyListNearValueFilter(MyPluginInfo.PLUGIN_GUID + "_elo", score);

            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);

            recievedLobbyList = false;
            lobbyList.Set(SteamMatchmaking.RequestLobbyList());
            Plugin.Logger.LogDebug("Listing lobbies...");
            while (!recievedLobbyList) yield return null;

            tolerance = Math.Min(tolerance + 25, 300);
            yield return new WaitForSecondsRealtime(1f);
        }

        yield break;
    }

    private void TryHostLobby()
    {
        if (!hosting)
        {
            var lobby = SteamLobby.Instance;

            PauseManager.Instance.WriteOfflineLog("Hosting lobby for ranked");
            lobby.SetLobbyType(ELobbyType.k_ELobbyTypeInvisible);
            lobby.UpdateLobbyType();

            SteamMatchmaking.SetLobbyData(myLobby, MyPluginInfo.PLUGIN_GUID + "_open", "1");

            hosting = true;
        }
    }

    private void OnLobbyList(LobbyMatchList_t result, bool ioFailure)
    {
        for (int i = 0; i < result.m_nLobbiesMatching; i++)
        {
            CSteamID lobby = SteamMatchmaking.GetLobbyByIndex(i);
            Plugin.Logger.LogDebug($"{lobby.m_SteamID}: ver={SteamMatchmaking.GetLobbyData(lobby, MyPluginInfo.PLUGIN_GUID)}, open={SteamMatchmaking.GetLobbyData(lobby, MyPluginInfo.PLUGIN_GUID + "_open")}, elo={SteamMatchmaking.GetLobbyData(lobby, MyPluginInfo.PLUGIN_GUID + "_elo")}");
            if (lobby == myLobby) continue;
            Plugin.Logger.LogInfo($"Found lobby {lobby.m_SteamID}");

            // Si on héberge déjà, seul le lobby à l'ID le plus élevé se déplace.
            // Sans cette règle, deux hôtes pourraient échanger leurs places.
            if (myLobby != CSteamID.Nil && lobby.m_SteamID > myLobby.m_SteamID) continue;

            if (myLobby != CSteamID.Nil)
            {
                PauseManager.Instance.WriteOfflineLog("Ranked match found");
                SteamLobby.Instance.JoinLobby(lobby);
                Plugin.cancelButton.SetActive(false);
                myLobby = lobby;
                foundMatch = true;
            }
        }

        Plugin.Logger.LogDebug("No compatible lobby found");

        TryHostLobby();
        recievedLobbyList = true;
    }
}