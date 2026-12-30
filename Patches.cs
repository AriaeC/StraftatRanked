using HarmonyLib;
using UnityEngine;

namespace StraftatRanked
{
    [HarmonyPatch(typeof(PlayerListItem))]
    [HarmonyPatch(nameof(PlayerListItem.SetPlayerValues))]
    class SetPlayerValuesPatch
    {
        static void Postfix(PlayerListItem __instance) => Plugin.ReplaceLobbyPlayerName(__instance);
    }

    [HarmonyPatch(typeof(ClientInstance))]
    [HarmonyPatch("Update")]
    class SendMessagePatch
    {
        static void Prefix(ClientInstance __instance) => Plugin.ReplaceChatPlayername(__instance);
    }

    [HarmonyPatch(typeof(SteamLobby))]
    [HarmonyPatch(nameof(SteamLobby.Create))]
    class CreateLobbyPatch
    {
        static void Prefix(SteamLobby __instance) => Plugin.ChangeLobbyName(__instance);
    }

    [HarmonyPatch(typeof(SteamLobby))]
    [HarmonyPatch("OnLobbyCreated")]
    class LobbyCreatedPatch
    {
        static void Postfix(SteamLobby __instance) => Plugin.ConfigureLobby(__instance);
    }

    [HarmonyPatch(typeof(MenuController))]
    [HarmonyPatch(nameof(MenuController.ActivateMenu))]
    class MainMenuPatch
    {
        static void Postfix(MenuController __instance, GameObject menu) => Plugin.SetupMainScreen(__instance, menu);
    }

    [HarmonyPatch(typeof(ClientInstance))]
    [HarmonyPatch(nameof(ClientInstance.ChangeReady))]
    class ReadyPlayerPatch
    {
        static void Postfix(ClientInstance __instance)
        {
            if (!__instance.Ready)
            {
                Plugin.Matchmaking.StartSearch(1000);
            }
            else
            {
                Plugin.Matchmaking.StopSearch();
            }
        }
    }
}