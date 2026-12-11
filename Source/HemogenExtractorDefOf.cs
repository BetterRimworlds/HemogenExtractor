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

using RimWorld;
using Verse;

namespace BetterRimworlds.HemogenExtractor;

[DefOf]
public static class HemogenExtractorDefOf
{
    public static ThingDef BloodIVStation;
    public static JobDef DonateHemogen;
    public static JoyKindDef DonatingBlood;
    public static ThoughtDef DonatedBlood;

    static HemogenExtractorDefOf()
    {
        DefOfHelper.EnsureInitializedInCtor(typeof(HemogenExtractorDefOf));
    }
}
