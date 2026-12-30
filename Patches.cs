using HarmonyLib;
using TMPro;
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

    [HarmonyPatch(typeof(SteamLobby))]
    [HarmonyPatch("Update")]
    class LobbyFetchPatch
    {
        static void Postfix(SteamLobby __instance, MapsManager ___mapsManager) => Plugin.StartupMatch(__instance, ___mapsManager);
    }

    [HarmonyPatch(typeof(MenuController))]
    [HarmonyPatch(nameof(MenuController.ActivateMenu))]
    class MainMenuPatch
    {
        static void Postfix(MenuController __instance, GameObject menu) => Plugin.SetupMainScreen(__instance, menu);
    }

    [HarmonyPatch(typeof(VictoryMenu))]
    [HarmonyPatch("Start")]
    class MatchWinPatch
    {
        static void Prefix(VictoryMenu __instance) => Plugin.SendResults(__instance);
    }

    [HarmonyPatch(typeof(VictoryMenu))]
    [HarmonyPatch(nameof(VictoryMenu.OnInteract))]
    class MatchButtonsPatch
    {
        static bool Prefix(VictoryMenu __instance)
        {
            return false;
        }
    }

    [HarmonyPatch(typeof(SceneMotor))]
    [HarmonyPatch("Update")]
    class AkwardParametersPatch
    {
        static void Prefix(SceneMotor __instance) => Plugin.ForceParameters(__instance);
    }
}