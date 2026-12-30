using System.Collections.Generic;
using HarmonyLib;
using HeathenEngineering.DEMO;
using TMPro;

namespace StraftatRanked
{
    [HarmonyPatch(typeof(PlayerListItem))]
    [HarmonyPatch(nameof(PlayerListItem.SetPlayerValues))]
    class SetPlayerValuesPatch
    {
        static void Postfix(PlayerListItem __instance) => Plugin.ReplaceLobbyPlayerName(__instance);
    }

    [HarmonyPatch(typeof(LobbyChatUILogic))]
    [HarmonyPatch("HandleChatMessage")]
    class SendMessagePatch
    {
        static void Prefix(LobbyChatUILogic __instance) => Plugin.ReplaceChatPlayername(__instance);
    }
}