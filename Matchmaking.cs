using System.Collections;
using Steamworks;
using UnityEngine;

namespace StraftatRanked;

public class Matchmaking
{
    public CSteamID myLobby = CSteamID.Nil;

    private CallResult<LobbyMatchList_t> lobbyList;

    public void StartSearch(short score)
    {
        lobbyList ??= CallResult<LobbyMatchList_t>.Create(OnLobbyList);
        Plugin.Logger.LogInfo("Started lobby research");
        Plugin.Logger.LogInfo("Listing lobbies...");

        SteamMatchmaking.AddRequestLobbyListStringFilter(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_VERSION, ELobbyComparison.k_ELobbyComparisonEqual);
        lobbyList.Set(SteamMatchmaking.RequestLobbyList());
    }
    public void StopSearch()
    {
        lobbyList.Cancel();
        Plugin.Logger.LogInfo("Stopped lobby research");
    }
    void HostLobby()
    {
        SteamLobby.Instance.SetLobbyType(ELobbyType.k_ELobbyTypeInvisible);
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
            }
        }

        Plugin.Logger.LogInfo("No compatible lobby found");
        PauseManager.Instance.WriteOfflineLog("Hosting lobby for ranked...");
        HostLobby();
    }
}