using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using PKOpenPaths.Patches;

namespace PKOpenPaths;

[BepInPlugin("faospark.pkopenpaths", "PK Open Paths", "1.1.1")]
[BepInDependency("faospark.pkcore", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("d3xMachina.suikoden_fix", BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BasePlugin
{
    public static Plugin Instance { get; private set; }
    public static new ManualLogSource Log;
    public static new ModConfiguration Config;

    public override void Load()
    {
        Instance = this;
        Log = base.Log;

        Log.LogInfo("Loading PKOpenPaths (Open Paths & Puzzle Solver Mod)...");

        Config = new ModConfiguration(base.Config);
        Config.Init();

        Harmony harmony = new Harmony("faospark.pkopenpaths");

        // Cave of the Wind Boulder Puzzle Solver
        if (Config.EnableCaveOfTheWindSolved.Value)
        {
            Log.LogInfo("Registering Cave of the Wind puzzle solver patch...");
            CaveOfTheWindPatch.Initialize(harmony);
        }

        // Tinto Mines Shortcuts
        if (Config.EnableTintoMinesShortcuts.Value)
        {
            Log.LogInfo("Registering Tinto Mines shortcuts patch...");
            TintoMinesPatch.Initialize(harmony);
        }

        // Forest Village Armor Shop Door
        if (Config.EnableForestVillageArmorShopUnlocked.Value)
        {
            Log.LogInfo("Registering Forest Village Armor Shop door unlock patch...");
            ForestVillageArmorShopPatch.Initialize(harmony);
        }

        // Kyaro Big Tree Treasure (Hunter Orb, Trio Painting, 80 Potch)
        if (Config.EnableKyaroTreeTreasureEarly.Value)
        {
            Log.LogInfo("Registering Kyaro Big Tree treasure unlock patch...");
            KyaroTreeTreasurePatch.Initialize(harmony);
        }

        // Rockaxe Castle Dungeon Escape Talisman
        if (Config.EnableRockaxeDungeonEscapeTalisman.Value)
        {
            Log.LogInfo("Registering Rockaxe Castle dungeon Escape Talisman patch...");
            RockaxeEscapeTalismanPatch.Initialize(harmony);
        }

        Log.LogInfo("PKOpenPaths loaded successfully!");
    }
}

