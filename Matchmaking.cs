using System.Collections;
using Steamworks;
using UnityEngine;

namespace StraftatRanked;

public class Matchmaking
{
    readonly MonoBehaviour runner;

    public Matchmaking(MonoBehaviour runner) => this.runner = runner;

    public CSteamID myLobby = CSteamID.Nil;

    private CallResult<LobbyMatchList_t> lobbyList;
    private Coroutine search;
    private bool recievedLobbyList, foundMatch, hosting;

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

    private IEnumerator Search(ushort score)
    {
        foundMatch = false;

        while (!foundMatch)
        {

            // int tolerance = 100;
            SteamMatchmaking.AddRequestLobbyListStringFilter(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_VERSION, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListStringFilter(MyPluginInfo.PLUGIN_GUID + "_open", "1", ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListNearValueFilter(MyPluginInfo.PLUGIN_GUID + "_elo", score);

            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);

            recievedLobbyList = false;
            lobbyList.Set(SteamMatchmaking.RequestLobbyList());
            Plugin.Logger.LogDebug("Listing lobbies...");
            while (!recievedLobbyList) yield return null;

            yield return new WaitForSeconds(2f);
        }

        yield break;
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
    void TryHostLobby()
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

    void OnLobbyList(LobbyMatchList_t result, bool ioFailure)
    {
        for (int i = 0; i < result.m_nLobbiesMatching; i++)
        {
            CSteamID lobby = SteamMatchmaking.GetLobbyByIndex(i);
            if (lobby == myLobby) continue;
            Plugin.Logger.LogInfo($"Found lobby {lobby.m_SteamID}");

            // Si on héberge déjà, seul le lobby à l'ID le plus élevé se déplace.
            // Sans cette règle, deux hôtes pourraient échanger leurs places.
            if (myLobby != CSteamID.Nil && lobby.m_SteamID > myLobby.m_SteamID) continue;

            if (myLobby != CSteamID.Nil)
            {
                PauseManager.Instance.WriteOfflineLog("Ranked match found");
                SteamLobby.Instance.JoinLobby(lobby);
                myLobby = lobby;
                foundMatch = true;
            }
        }

        Plugin.Logger.LogDebug("No compatible lobby found");

        TryHostLobby();
        recievedLobbyList = true;
    }
}