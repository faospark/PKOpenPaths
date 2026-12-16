extern alias GSD2;

using System;
using HarmonyLib;

namespace PKOpenPaths.Patches;

/// <summary>
/// Enables Escape Talisman usage inside the Rockaxe Castle dungeon (vi06, vi08)
/// once the Rockaxe liberation story is completed (event_flag[20] bit 0x01),
/// and sets the escape destination to vi06_00 at (1040, 528) in front of the exit door.
/// </summary>
public static class RockaxeEscapeTalismanPatch
{
    public static bool IsEnabled => Plugin.Config?.EnableRockaxeDungeonEscapeTalisman?.Value == true;

    private const int FlagMatildaStory = 20;       // Bit 0x01: Rockaxe liberated
    private const int RockaxeAreaNo = 8;           // vi
    private const int RockaxeDungeonTownNo = 5;    // vi06 (0-based: vi01=0 .. vi06=5, vi07=6, vi08=7)
    private const int RockaxeDungeonExitMapNo = 0; // vi06_00
    private const ushort EscapeDestX = 130;        // 130 * 8 = 1040 (P.x)
    private const ushort EscapeDestY = 66;         // 66 * 8 = 528  (P.y)

    private static bool _isOnRockaxeDungeon = false;
    private static bool _isPatched = false;
    private static int _origSAreaNo;
    private static int _origSTownNo;
    private static int _origSMapNo;
    private static ushort _origSX;
    private static ushort _origSY;

    public static void Initialize(Harmony harmony)
    {
        try
        {
            harmony.PatchAll(typeof(OnMapInitPrefixPatch));
            harmony.PatchAll(typeof(ESurinukeChkPostfixPatch));
            harmony.PatchAll(typeof(ESurinukeGoPrefixPatch));
            harmony.PatchAll(typeof(SaveMenuInitPrefixPatch));
            Plugin.Log.LogInfo("[RockaxeEscapeTalismanPatch] Registered Rockaxe Castle dungeon Escape Talisman hooks successfully.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"[RockaxeEscapeTalismanPatch] Failed to register hooks: {ex}");
        }
    }

    public static bool IsActiveForCurrentMap()
    {
        if (!IsEnabled || !_isOnRockaxeDungeon)
            return false;

        var gw = GSD2::OldSrcBase.game_work;
        if (gw == null || gw.event_flag == null || gw.event_flag.Length <= FlagMatildaStory)
            return false;

        return (gw.event_flag[FlagMatildaStory] & 0x01) != 0;
    }

    public static void ApplyForMap(GSD2::MACHICON machicon)
    {
        if (machicon == null)
            return;

        string asset = machicon.mdat?.name ?? string.Empty;
        string raw = machicon.GetMapName() ?? string.Empty;

        bool isRockaxeDungeon = asset.StartsWith("vi06", StringComparison.OrdinalIgnoreCase)
            || raw.StartsWith("vi06", StringComparison.OrdinalIgnoreCase)
            || asset.StartsWith("vi08", StringComparison.OrdinalIgnoreCase)
            || raw.StartsWith("vi08", StringComparison.OrdinalIgnoreCase);

        _isOnRockaxeDungeon = isRockaxeDungeon;

        var gw = GSD2::OldSrcBase.game_work;
        if (gw == null || gw.game_data == null || gw.event_flag == null || gw.event_flag.Length <= FlagMatildaStory)
            return;

        if (isRockaxeDungeon && IsEnabled && (gw.event_flag[FlagMatildaStory] & 0x01) != 0)
        {
            var gd = gw.game_data;
            if (!_isPatched)
            {
                _origSAreaNo = gd.s_area_no;
                _origSTownNo = gd.s_town_no;
                _origSMapNo = gd.s_map_no;
                _origSX = gd.s_x;
                _origSY = gd.s_y;
                _isPatched = true;
            }

            SetEscapeDestination(gd);
            string mapLabel = !string.IsNullOrEmpty(raw) ? raw : asset;
            Plugin.Log.LogInfo($"[RockaxeEscapeTalismanPatch] Escape destination patched on {mapLabel}: dest=vi06_00 (ano={RockaxeAreaNo}, vno={RockaxeDungeonTownNo}, mno={RockaxeDungeonExitMapNo}, {EscapeDestX * 8},{EscapeDestY * 8})");
        }
        else if (_isPatched)
        {
            RestoreDestination();
        }
    }

    public static void SetEscapeDestination(GSD2::GAME_DATA gd)
    {
        if (gd == null) return;
        gd.s_area_no = RockaxeAreaNo;
        gd.s_town_no = RockaxeDungeonTownNo;
        gd.s_map_no = RockaxeDungeonExitMapNo;
        gd.s_x = EscapeDestX;
        gd.s_y = EscapeDestY;
    }

    public static void RestoreDestination()
    {
        if (!_isPatched) return;

        var gw = GSD2::OldSrcBase.game_work;
        if (gw != null && gw.game_data != null)
        {
            var gd = gw.game_data;
            gd.s_area_no = _origSAreaNo;
            gd.s_town_no = _origSTownNo;
            gd.s_map_no = _origSMapNo;
            gd.s_x = _origSX;
            gd.s_y = _origSY;
        }
        _isPatched = false;
    }

    [HarmonyPatch(typeof(GSD2::MACHICON), nameof(GSD2::MACHICON.OnMapInit))]
    public static class OnMapInitPrefixPatch
    {
        [HarmonyPrefix]
        public static void Prefix(GSD2::MACHICON __instance)
        {
            if (__instance == null) return;
            try
            {
                ApplyForMap(__instance);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[RockaxeEscapeTalismanPatch] Error in OnMapInit Prefix: {ex}");
            }
        }
    }

    [HarmonyPatch(typeof(GSD2::MACHICON), nameof(GSD2::MACHICON.ESurinukeChk))]
    public static class ESurinukeChkPostfixPatch
    {
        [HarmonyPostfix]
        public static void Postfix(ref int __result)
        {
            // ESurinukeChk returns 0 = usable, 1 = disabled.
            if (__result != 0 && IsActiveForCurrentMap())
                __result = 0;
        }
    }

    [HarmonyPatch(typeof(GSD2::MACHICON), nameof(GSD2::MACHICON.ESurinukeGo))]
    public static class ESurinukeGoPrefixPatch
    {
        [HarmonyPrefix]
        public static void Prefix()
        {
            if (!IsActiveForCurrentMap())
                return;

            var gw = GSD2::OldSrcBase.game_work;
            if (gw?.game_data != null)
                SetEscapeDestination(gw.game_data);
        }
    }

    [HarmonyPatch(typeof(GSD2::UISaveLoad2), nameof(GSD2::UISaveLoad2.Init))]
    public static class SaveMenuInitPrefixPatch
    {
        [HarmonyPrefix]
        public static void Prefix()
        {
            RestoreDestination();
        }
    }
}
