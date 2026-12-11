/*
 * This file is part of BetterRimworlds.HemogenExtractor, a Better Rimworlds Project.
 *
 * Copyright © 2026 Theodore R. Smith
 * Author: Theodore R. Smith <hopeseekr@gmail.com>
 *   GPG Fingerprint: D8EA 6E4D 5952 159D 7759  2BB4 EEB6 CE72 F441 EC41
 *   https://github.com/BetterRimworlds/BetterRimworlds.HemogenExtractor
 *
 * This file is licensed under the Creative Commons No-Derivations v4.0 License.
 */

using UnityEngine;
using Verse;

namespace BetterRimworlds.HemogenExtractor;

public class Settings : ModSettings
{
    public bool preferLeastSkilledDoctor = true;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref preferLeastSkilledDoctor, "brw.BetterRimworlds.HemogenExtractor.preferLeastSkilledDoctor", true);
    }

    public void DoSettingsWindowContents(Rect inRect)
    {
        Listing_Standard listing_Standard = new Listing_Standard();
        listing_Standard.Begin(inRect);

        listing_Standard.CheckboxLabeled(
            "HE_SettingPreferLeastSkilled".Translate(),
            ref preferLeastSkilledDoctor,
            "HE_SettingPreferLeastSkilledTooltip".Translate());

        listing_Standard.End();
    }
}
