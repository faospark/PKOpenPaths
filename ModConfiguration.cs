using BepInEx.Configuration;

namespace PKOpenPaths;

public sealed class ModConfiguration
{
    private readonly ConfigFile _config;

    // Suikoden 2 Cave of the Wind Puzzle Boulders
    public ConfigEntry<bool> EnableCaveOfTheWindSolved { get; private set; }

    // Suikoden 2 Tinto Mines Shortcuts
    public ConfigEntry<bool> EnableTintoMinesShortcuts { get; private set; }

    // Suikoden 2 Forest Village Armor Shop Door
    public ConfigEntry<bool> EnableForestVillageArmorShopUnlocked { get; private set; }

    // Suikoden 2 Kyaro Big Tree Treasure
    public ConfigEntry<bool> EnableKyaroTreeTreasureEarly { get; private set; }

    // Suikoden 2 Rockaxe Castle Dungeon Escape Talisman
    public ConfigEntry<bool> EnableRockaxeDungeonEscapeTalisman { get; private set; }

    public ModConfiguration(ConfigFile config)
    {
        _config = config;
    }

    public void Init()
    {
        EnableCaveOfTheWindSolved = _config.Bind(
            "Suikoden 2 Cave of the Wind",
            "EnableCaveOfTheWindSolved",
            true,
            "Automatically places the puzzle boulders in Cave of the Wind (vd06) into their wind-blocking positions, allowing immediate passage without pushing boulders."
        );

        EnableTintoMinesShortcuts = _config.Bind(
            "Suikoden 2 Tinto Mines",
            "EnableTintoMinesShortcuts",
            true,
            "Removes rock blockages and barrier triggers in Tinto Mines (vg02, vg15) to open convenient shortcuts."
        );

        EnableForestVillageArmorShopUnlocked = _config.Bind(
            "Suikoden 2 Forest Village",
            "EnableForestVillageArmorShopUnlocked",
            true,
            "Unlocks the exterior door to the Armor Shop in Forest Village (ve02) early, removing the first Greenhill mission story flag requirement."
        );

        EnableKyaroTreeTreasureEarly = _config.Bind(
            "Suikoden 2 Kyaro Town",
            "EnableKyaroTreeTreasureEarly",
            true,
            "Unlocks the Kyaro Big Tree secret treasure (Hunter Orb, Trio Painting, and 80 Potch) in va05 without requiring the post-final-boss flag, while preserving Mukumuku's early-game recruitment."
        );

        EnableRockaxeDungeonEscapeTalisman = _config.Bind(
            "Suikoden 2 Rockaxe Castle",
            "EnableRockaxeDungeonEscapeTalisman",
            true,
            "Allows using the Escape Talisman inside the Rockaxe Castle dungeon (vi06, vi08) once Rockaxe has been liberated (event_flag[20] bit 0x01), returning to vi06_00 in front of the exit door."
        );
    }
}

