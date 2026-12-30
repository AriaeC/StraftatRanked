using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using HeathenEngineering.DEMO;

namespace StraftatRanked;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;

    private static readonly Dictionary<ulong, string> patchedNames = new();
    private static readonly Dictionary<ulong, uint> eloScores = new();

    private void Awake()
    {
        // Plugin startup logic
        Logger = base.Logger;
        Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");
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
        }

        string newName = $"{item.PlayerName} ({eloScores[steamId]})";
        Logger.LogDebug($"Replaced {item.PlayerName} with : {newName}");
        patchedNames.Add(steamId, newName);
    }

    internal static void ReplaceChatPlayername(LobbyChatUILogic chat)
    {
        Logger.LogDebug("Message sent !");

    }
}
