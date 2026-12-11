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
using Verse.AI;

namespace BetterRimworlds.HemogenExtractor;

public class JoyGiver_DonateBlood : JoyGiver
{
    public override float GetChance(Pawn pawn)
    {
        if (HemogenDonationUtility.FindDonationBed(pawn, ignoreQuota: false) == null)
        {
            return 0f;
        }

        return def.baseChance;
    }

    public override Job TryGiveJob(Pawn pawn)
    {
        Building_Bed bed = HemogenDonationUtility.FindDonationBed(pawn, ignoreQuota: false);
        if (bed == null)
        {
            return null;
        }

        return JobMaker.MakeJob(def.jobDef, bed);
    }
}
