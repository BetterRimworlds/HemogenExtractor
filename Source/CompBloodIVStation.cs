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
using RimWorld;
using UnityEngine;
using Verse;

namespace BetterRimworlds.HemogenExtractor;

public class CompProperties_BloodIVStation : CompProperties
{
    public CompProperties_BloodIVStation()
    {
        compClass = typeof(CompBloodIVStation);
    }
}

public class CompBloodIVStation : ThingComp
{
    public const int MinDesiredPacks = 1;
    public const int MaxDesiredPacks = 250;
    public const int DefaultDesiredPacks = 10;

    private int desiredPacks = DefaultDesiredPacks;

    public int DesiredPacks => desiredPacks;

    public CompPowerTrader Power => parent.TryGetComp<CompPowerTrader>();

    public bool Powered => Power == null || Power.PowerOn;

    public override void PostExposeData()
    {
        Scribe_Values.Look(ref desiredPacks, "desiredPacks", DefaultDesiredPacks);
        desiredPacks = Mathf.Clamp(desiredPacks, MinDesiredPacks, MaxDesiredPacks);
    }

    public void SetDesiredPacks(int count)
    {
        desiredPacks = Mathf.Clamp(count, MinDesiredPacks, MaxDesiredPacks);
    }

    public IEnumerable<Building_Bed> LinkedBeds()
    {
        CompFacility facility = parent.TryGetComp<CompFacility>();
        if (facility == null)
        {
            yield break;
        }

        List<Thing> linked = facility.LinkedBuildings;
        for (int i = 0; i < linked.Count; i++)
        {
            if (linked[i] is Building_Bed bed)
            {
                yield return bed;
            }
        }
    }

    public bool ServesBed(Building_Bed bed)
    {
        if (bed == null)
        {
            return false;
        }

        foreach (Building_Bed linked in LinkedBeds())
        {
            if (linked == bed)
            {
                return true;
            }
        }

        return false;
    }

    public override string CompInspectStringExtra()
    {
        Building_Bed bed = FirstLinkedHospitalBed();
        if (bed == null)
        {
            return "HE_NeedHospitalBed".Translate();
        }

        if (!HemogenDonationUtility.BedHasLinkedVitalsMonitor(bed))
        {
            return "HE_NeedVitalsMonitor".Translate();
        }

        int have = HemogenDonationUtility.CountHemogenPacks(parent.Map);
        string line = "HE_StationInspect".Translate(desiredPacks, have);
        if (!Powered)
        {
            line += "\n" + "HE_StationUnpowered".Translate();
        }

        return line;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra())
        {
            yield return gizmo;
        }

        if (PerkVisible())
        {
            yield return HemogenDonationUtility.MakeDesiredSliderGizmo(this);
        }
    }

    public bool PerkVisible()
    {
        foreach (Building_Bed bed in LinkedBeds())
        {
            if (bed.def == HemogenDonationUtility.HospitalBedDef && HemogenDonationUtility.BedHasLinkedVitalsMonitor(bed))
            {
                return true;
            }
        }

        return false;
    }

    public bool AnyOperationalBed()
    {
        if (!Powered || parent.IsBrokenDown() || !parent.Spawned)
        {
            return false;
        }

        foreach (Building_Bed bed in LinkedBeds())
        {
            if (HemogenDonationUtility.BedSetupReady(bed, this))
            {
                return true;
            }
        }

        return false;
    }

    private Building_Bed FirstLinkedHospitalBed()
    {
        foreach (Building_Bed bed in LinkedBeds())
        {
            if (bed.def == HemogenDonationUtility.HospitalBedDef)
            {
                return bed;
            }
        }

        return null;
    }
}
