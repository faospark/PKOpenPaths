# Changelog - PKOpenPaths

## [2026-12-16]

### Changed
- **Rockaxe Castle Dungeon Escape Talisman (`vi06` & `vi08`)**:
  - Extended [RockaxeEscapeTalismanPatch.cs](Patches/RockaxeEscapeTalismanPatch.cs) to also activate inside the upper/inner Rockaxe Castle dungeon maps (`vi08`) in addition to `vi06` once Rockaxe has been liberated (`event_flag[20] & 0x01`).
  - Fixed the escape destination to constant `vi06_00` (`ano = 8`, `vno = 5`, `mno = 0`, coordinates `(1040, 528)`) so using the Escape Talisman from either `vi06` or `vi08` always warps cleanly to the `vi06_00` exit door.
  - Updated the `[Suikoden 2 Rockaxe Castle]` -> `EnableRockaxeDungeonEscapeTalisman` description in [ModConfiguration.cs](ModConfiguration.cs).

## [2026-12-14]

### Added
- **Kyaro Big Tree Secret Treasure & Scenic Overlook Early Unlock (`va05` & `va13`)**:
  - Implemented [KyaroTreeTreasurePatch.cs](Patches/KyaroTreeTreasurePatch.cs) hooking `MACHICON.EventInit` (`[HarmonyPrefix]`) on maps `va05` and `va13` (`mapeventdat[0]`).
  - Unlocks `va05` `ev[12]` (Hunter Orb, Trio Painting, and 80 Potch) and `ev[13]` (warp to the Tenzan Pass scenic overlook `va13`) without requiring the post-final-boss flag (`event_flag[143] & 0x01`).
  - **Mukumuku Early-Game Recruitment Protection**: Because `EVENTCON.EventFormCheck` continues evaluating subsequent events in `eventdat[]` without breaking on the first match, during early Kyaro (`event_flag[4] & 0x80` clear) the patch replaces `[0x03, 0x8F, 0x01]` with `[0x03, 0x3C, 0x08]` (requiring `event_flag[60] & 0x08` / Mukumuku already recruited) so `ev[9..11]` and `ev[12..13]` are strictly mutually exclusive; once Mukumuku is recruited on the 3rd examine, the 4th examine immediately yields the treasures without leaving the map. Past early Kyaro (`event_flag[4] & 0x80` set), the 3 bytes are replaced with NOP padding `[0x00, 0x00, 0x00]` so the treasures remain obtainable even if Mukumuku was skipped earlier.
  - **Scenic Overlook (`va13`) Support & Prologue Protection**: When entering `va13` past the prologue (`event_flag[4] & 0x01` set and `event_flag[37] & 0x20` set), NOPs `[0x03, 0x8F, 0x01]` in `ev[2]` (spawns Riou under the tree) and `ev[9]` (waits for input and returns cleanly to `va05`), and neutralizes prologue-only events `ev[4]`, `ev[5]`, `ev[7]`, and `ev[8]` so they cannot hijack the scene or soft-lock. During the prologue (`event_flag[4] & 0x01` clear), `va13` is left 100% vanilla.
  - Strictly preserves exact vanilla `eventForm` array lengths across all modified events.
  - Configurable via [ModConfiguration.cs](ModConfiguration.cs) under `[Suikoden 2 Kyaro Town]` -> `EnableKyaroTreeTreasureEarly` (default: `true`).
- **Rockaxe Castle Dungeon Escape Talisman (`vi06`, transferred from `PKCore`)**:
  - Moved `S2RockaxeEscapeTalismanPatch` from `PKCore` into [RockaxeEscapeTalismanPatch.cs](Patches/RockaxeEscapeTalismanPatch.cs) as a standalone `PKOpenPaths` patch (no `PKCore` dependency).
  - Enables Escape Talisman usage inside Rockaxe Castle dungeon (`vi06`) after Rockaxe liberation (`event_flag[20] & 0x01`), setting the escape destination to `vi06_00` `(1040, 528)` and restoring original escape coordinates on map leave or save menu open.
  - Configurable via [ModConfiguration.cs](ModConfiguration.cs) under `[Suikoden 2 Rockaxe Castle]` -> `EnableRockaxeDungeonEscapeTalisman` (default: `true`).

## [2026-11-02]

### Added
- **Forest Village Armor Shop Early Door Unlock (`ve02`)**:
  - Implemented [ForestVillageArmorShopPatch.cs](Patches/ForestVillageArmorShopPatch.cs) hooking `MACHICON.EventInit` (`[HarmonyPrefix]`) on map `ve02`.
  - Neutralizes `ev[4]` (MapInit blocker `obj[40]` spawn check: `[4, 114, 4, 255, 254]` -> `[0, 0, 0, 0, 254]`) and `ev[5]` (Talk "Closed." trigger: `[4, 114, 4, 5, 40, 255, 254]` -> `[0, 0, 0, 0, 0, 0, 254]`) in `mapeventdat[0]`.
  - Strictly preserves 100% exact bytecode array lengths (5 bytes for `ev[4]`, 7 bytes for `ev[5]`) to prevent parser desyncs.
  - Allows door `ev[6]` (`X: 54..58, Y: 128..129`) leading to Armor Shop interior `(46, 53)` (Shop 11) to open at any time regardless of Story Flag 114 Bit 4 (late-game Greenhill/Rockaxe council meeting).
  - Configurable via `ModConfiguration.cs` under `[Suikoden 2 Forest Village]` -> `EnableForestVillageArmorShopUnlocked` (default: `true`).
