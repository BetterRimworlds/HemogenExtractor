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

using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace BetterRimworlds.HemogenExtractor;

[HarmonyPatch(typeof(Building_Bed), nameof(Building_Bed.GetGizmos))]
public static class Patch_Building_Bed_GetGizmos
{
    public static void Postfix(Building_Bed __instance, ref IEnumerable<Gizmo> __result)
    {
        if (!HemogenDonationUtility.PerkVisible(__instance)
            || !HemogenDonationUtility.TryGetStation(__instance, out CompBloodIVStation station))
        {
            return;
        }

        __result = Append(__result, HemogenDonationUtility.MakeDesiredSliderGizmo(station));
    }

    private static IEnumerable<Gizmo> Append(IEnumerable<Gizmo> source, Gizmo extra)
    {
        foreach (Gizmo gizmo in source)
        {
            yield return gizmo;
        }

        yield return extra;
    }
}

[HarmonyPatch(typeof(Building_Bed), nameof(Building_Bed.GetFloatMenuOptions))]
public static class Patch_Building_Bed_GetFloatMenuOptions
{
    public static void Postfix(Building_Bed __instance, Pawn selPawn, ref IEnumerable<FloatMenuOption> __result)
    {
        FloatMenuOption option = DonateOption(__instance, selPawn);
        if (option == null)
        {
            return;
        }

        __result = Append(__result, option);
    }

    private static FloatMenuOption DonateOption(Building_Bed bed, Pawn pawn)
    {
        if (!HemogenDonationUtility.PerkVisible(bed) || pawn == null || !pawn.RaceProps.Humanlike)
        {
            return null;
        }

        if (pawn.IsPrisoner || pawn.IsQuestLodger() || (!pawn.IsColonist && !pawn.IsSlaveOfColony))
        {
            return null;
        }

        string label = "HE_DonateHemogen".Translate();
        if (!HemogenDonationUtility.CanDonate(pawn, bed, ignoreQuota: true, out string reason))
        {
            return new FloatMenuOption(label + ": " + reason, null);
        }

        return FloatMenuUtility.DecoratePrioritizedTask(
            new FloatMenuOption(label, () =>
            {
                Job job = JobMaker.MakeJob(HemogenExtractorDefOf.DonateHemogen, bed);
                pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            }),
            pawn,
            bed);
    }

    private static IEnumerable<FloatMenuOption> Append(IEnumerable<FloatMenuOption> source, FloatMenuOption extra)
    {
        foreach (FloatMenuOption option in source)
        {
            yield return option;
        }

        yield return extra;
    }
}

[HarmonyPatch(typeof(Building_Bed), nameof(Building_Bed.GetInspectString))]
public static class Patch_Building_Bed_GetInspectString
{
    public static void Postfix(Building_Bed __instance, ref string __result)
    {
        if (!HemogenDonationUtility.PerkVisible(__instance)
            || !HemogenDonationUtility.TryGetStation(__instance, out CompBloodIVStation station))
        {
            return;
        }

        int have = HemogenDonationUtility.CountHemogenPacks(__instance.Map);
        string line = "HE_BedInspect".Translate(station.DesiredPacks, have);
        if (__result.NullOrEmpty())
        {
            __result = line;
        }
        else
        {
            __result += "\n" + line;
        }
    }
}
