extern alias GSD2;

using System;
using HarmonyLib;

namespace PKOpenPaths.Patches;

/// <summary>
/// Unlocks the secret Kyaro Big Tree treasure (Hunter Orb, Trio Painting, and 80 Potch) in va05
/// and the subsequent Tenzan Pass scenic overlook in va13 early, while preserving Mukumuku's
/// early-game recruitment sequence and the va13 prologue cutscene.
///
/// Grounding & Mechanics:
/// 1. Kyaro Town back hill (va05, mapeventdat[0]):
///    The Big Tree (eventobj[22], runtime ID 0x1E at (64, 28)) has five Action (etyp=1) events:
///    - ev[9..11]: Mukumuku's 3-examine recruitment sequence, active only when:
///        flag[4] & 0x01 SET, flag[4] & 0x80 CLEAR (early Kyaro), flag[60] & 0x08 CLEAR (Mukumuku not recruited),
///        and flag[143] & 0x01 CLEAR.
///        Upon completion, ev[11] sets flag[60] |= 0x08 (Mukumuku recruited).
///    - ev[12]: Secret tree treasure event awarding Hunter Orb (flag[37] |= 0x02), Trio Painting (flag[37] |= 0x04),
///        and 80 Potch (flag[37] |= 0x08), then setting flag[37] |= 0x20 once all three are collected.
///        Vanilla eventForm (12 bytes): [0x03, 0x8F, 0x01,  0x04, 0x25, 0x20,  0x05, 0x1E,  0x09, 0x01,  0xFF, 0xFE]
///    - ev[13]: Scenic overlook warp to va13 once flag[37] & 0x20 is SET.
///        Vanilla eventForm (12 bytes): [0x03, 0x8F, 0x01,  0x03, 0x25, 0x20,  0x05, 0x1E,  0x09, 0x01,  0xFF, 0xFE]
///
///    Because EVENTCON.EventFormCheck does NOT break after the first matching event in eventdat[], simply
///    NOPing [0x03, 0x8F, 0x01] during early Kyaro would fire ev[12] simultaneously with ev[9] before Mukumuku
///    is recruited. To guarantee 100% Mukumuku compatibility:
///    - During early Kyaro (flag[4] & 0x80 CLEAR): replace [0x03, 0x8F, 0x01] with [0x03, 0x3C, 0x08]
///      (require flag[60] & 0x08 SET = Mukumuku already recruited) in ev[12] and ev[13].
///    - Past early Kyaro (flag[4] & 0x80 SET): ev[9..11] can never fire, so replace [0x03, 0x8F, 0x01] with
///      NOP padding [0x00, 0x00, 0x00] in ev[12] and ev[13].
///
/// 2. Tenzan Pass scenic overlook (va13, mapeventdat[0]):
///    va13 is shared between the prologue cutscene (flag[4] & 0x01 CLEAR) and the Big Tree scenic overlook
///    (entered via va05 ev[13] when flag[4] & 0x01 SET and flag[37] & 0x20 SET).
///    When entering va13 with flag[4] & 0x01 SET and flag[37] & 0x20 SET (never during the prologue):
///    - ev[2] (MapInit, 5 bytes): NOP [0x03, 0x8F, 0x01] -> spawns Riou (obj 0x0B) under the tree.
///    - ev[9] (Action/Return, 7 bytes): NOP [0x03, 0x8F, 0x01] -> waits for button press and warps back to va05 (65, 32).
///    - ev[4], ev[5], ev[7], ev[8]: Neutralize prologue-only events (which check flag[3] & 0x01 without checking
///      flag[4] & 0x01) so ev[4] cannot hijack the scenic overlook and soft-lock on a blank screen.
///    All modified eventForm arrays strictly preserve their exact vanilla byte lengths.
/// </summary>
public static class KyaroTreeTreasurePatch
{
    public static void Initialize(Harmony harmony)
    {
        try
        {
            harmony.PatchAll(typeof(EventInitPatch));
            Plugin.Log.LogInfo("[KyaroTreeTreasurePatch] Registered MACHICON.EventInit hook successfully.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"[KyaroTreeTreasurePatch] Failed to register hook: {ex}");
        }
    }

    [HarmonyPatch(typeof(GSD2::MACHICON), "EventInit")]
    public static class EventInitPatch
    {
        [HarmonyPrefix]
        public static void Prefix(GSD2::MACHICON __instance)
        {
            try
            {
                if (Plugin.Config == null || !Plugin.Config.EnableKyaroTreeTreasureEarly.Value)
                    return;

                var eventdata = __instance?.mdat?.eventdata;
                if (eventdata?.mapeventdat == null || eventdata.mapeventdat.Count == 0)
                    return;

                string asset = __instance.mdat.name ?? string.Empty;
                string raw = __instance.GetMapName() ?? string.Empty;

                bool isVa05 = asset.StartsWith("va05", StringComparison.OrdinalIgnoreCase)
                    || raw.StartsWith("va05", StringComparison.OrdinalIgnoreCase);

                bool isVa13 = asset.StartsWith("va13", StringComparison.OrdinalIgnoreCase)
                    || raw.StartsWith("va13", StringComparison.OrdinalIgnoreCase);

                if (isVa05)
                {
                    PatchVa05(__instance);
                }
                else if (isVa13)
                {
                    PatchVa13(__instance);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"[KyaroTreeTreasurePatch] Error in MACHICON.EventInit Prefix: {ex}");
            }
        }

        private static void PatchVa05(GSD2::MACHICON machicon)
        {
            var map0 = machicon.mdat.eventdata.mapeventdat[0];
            if (map0?.eventdat == null || map0.eventdat.Length <= 13)
                return;

            // Check if past early Kyaro (event_flag[4] & 0x80).
            // When early Kyaro is still active, gate ev[12..13] on Mukumuku recruited (flag[60] & 0x08)
            // so ev[9..11] and ev[12..13] are strictly mutually exclusive.
            bool pastEarlyKyaro = machicon.eventFlgCHK(4, 0x80);

            byte b0 = pastEarlyKyaro ? (byte)0x00 : (byte)0x03;
            byte b1 = pastEarlyKyaro ? (byte)0x00 : (byte)0x3C;
            byte b2 = pastEarlyKyaro ? (byte)0x00 : (byte)0x08;

            // ev[12]: Hunter Orb, Trio Painting, 80 Potch (exact 12 bytes preserved)
            if (map0.eventdat[12] != null)
            {
                map0.eventdat[12].eventForm = new byte[]
                {
                    b0, b1, b2,
                    0x04, 0x25, 0x20,
                    0x05, 0x1E,
                    0x09, 0x01,
                    0xFF, 0xFE
                };
            }

            // ev[13]: Scenic overlook warp to va13 once all 3 treasures are collected (exact 12 bytes preserved)
            if (map0.eventdat[13] != null)
            {
                map0.eventdat[13].eventForm = new byte[]
                {
                    b0, b1, b2,
                    0x03, 0x25, 0x20,
                    0x05, 0x1E,
                    0x09, 0x01,
                    0xFF, 0xFE
                };
            }

            Plugin.Log.LogInfo($"[KyaroTreeTreasurePatch] Unlocked Kyaro Big Tree treasure & scenic overlook in va05 mapeventdat[0] (mode={(pastEarlyKyaro ? "unconditional-NOP" : "post-Mukumuku-guard")}).");
        }

        private static void PatchVa13(GSD2::MACHICON machicon)
        {
            var map0 = machicon.mdat.eventdata.mapeventdat[0];
            if (map0?.eventdat == null || map0.eventdat.Length <= 9)
                return;

            // Only patch va13 when past the prologue (flag[4] & 0x01 SET) and tree treasures are collected (flag[37] & 0x20 SET).
            // During the prologue (flag[4] & 0x01 CLEAR), leave va13 100% vanilla.
            bool pastPrologue = machicon.eventFlgCHK(4, 0x01);
            bool treasuresCollected = machicon.eventFlgCHK(37, 0x20);
            if (!pastPrologue || !treasuresCollected)
                return;

            // ev[2] (MapInit, 5 bytes): spawn Riou (obj 0x0B) under the tree
            // Vanilla: [0x03, 0x8F, 0x01, 0xFF, 0xFE]
            if (map0.eventdat[2] != null)
            {
                map0.eventdat[2].eventForm = new byte[] { 0x00, 0x00, 0x00, 0xFF, 0xFE };
            }

            // ev[9] (Action/Return, 7 bytes): wait for key press and warp cleanly back to va05 (65, 32)
            // Vanilla: [0x03, 0x8F, 0x01, 0x07, 0x01, 0xFF, 0xFE]
            if (map0.eventdat[9] != null)
            {
                map0.eventdat[9].eventForm = new byte[] { 0x00, 0x00, 0x00, 0x07, 0x01, 0xFF, 0xFE };
            }

            // Neutralize prologue-only events ev[4], ev[5], ev[7], ev[8] so they cannot hijack the scenic overlook
            // (preserving exact vanilla byte lengths: 7, 9, 9, 9).
            if (map0.eventdat[4] != null)
            {
                map0.eventdat[4].eventForm = new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xFE };
            }

            if (map0.eventdat[5] != null)
            {
                map0.eventdat[5].eventForm = new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xFE };
            }

            if (map0.eventdat[7] != null)
            {
                map0.eventdat[7].eventForm = new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xFE };
            }

            if (map0.eventdat[8] != null)
            {
                map0.eventdat[8].eventForm = new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xFE };
            }

            Plugin.Log.LogInfo("[KyaroTreeTreasurePatch] Enabled Tenzan Pass scenic overlook in va13 mapeventdat[0] (Riou spawn + return warp to va05).");
        }
    }
}
