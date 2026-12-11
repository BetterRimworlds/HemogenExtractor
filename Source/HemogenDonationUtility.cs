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
using Verse;
using Verse.AI;

namespace BetterRimworlds.HemogenExtractor;

public static class HemogenDonationUtility
{
    public const float BloodlossSeverity = 0.45f;
    public const int DonationTicks = 2500;

    private static HediffDef deathrestDef;
    private static ThingDef hospitalBedDef;
    private static RecipeDef extractHemogenRecipe;

    public static ThingDef HospitalBedDef => hospitalBedDef ??= DefDatabase<ThingDef>.GetNamed("HospitalBed");

    public static RecipeDef ExtractHemogenRecipe =>
        extractHemogenRecipe ??= DefDatabase<RecipeDef>.GetNamedSilentFail("ExtractHemogenPack");

    public static bool BedHasLinkedVitalsMonitor(Building_Bed bed)
    {
        CompAffectedByFacilities facilities = bed.TryGetComp<CompAffectedByFacilities>();
        if (facilities == null)
        {
            return false;
        }

        List<Thing> linked = facilities.LinkedFacilitiesListForReading;
        for (int i = 0; i < linked.Count; i++)
        {
            if (linked[i].def == ThingDefOf.VitalsMonitor)
            {
                return true;
            }
        }

        return false;
    }

    public static bool TryGetStation(Building_Bed bed, out CompBloodIVStation station)
    {
        station = null;
        if (bed == null)
        {
            return false;
        }

        CompAffectedByFacilities facilities = bed.TryGetComp<CompAffectedByFacilities>();
        if (facilities == null)
        {
            return false;
        }

        List<Thing> linked = facilities.LinkedFacilitiesListForReading;
        for (int i = 0; i < linked.Count; i++)
        {
            CompBloodIVStation comp = linked[i].TryGetComp<CompBloodIVStation>();
            if (comp != null)
            {
                station = comp;
                return true;
            }
        }

        return false;
    }

    public static bool PerkVisible(Building_Bed bed)
    {
        return bed != null
            && bed.Faction == Faction.OfPlayer
            && bed.def == HospitalBedDef
            && BedHasLinkedVitalsMonitor(bed)
            && TryGetStation(bed, out _);
    }

    public static bool BedSetupReady(Building_Bed bed, CompBloodIVStation station)
    {
        if (bed == null || station == null || !station.ServesBed(bed))
        {
            return false;
        }

        if (bed.def != HospitalBedDef || !bed.Spawned || bed.IsBrokenDown())
        {
            return false;
        }

        if (bed.Faction != Faction.OfPlayer || !bed.Medical || bed.ForPrisoners)
        {
            return false;
        }

        if (!station.Powered || station.parent.IsBrokenDown() || !station.parent.Spawned)
        {
            return false;
        }

        return BedHasLinkedVitalsMonitor(bed);
    }

    public static int MapDesiredTarget(Map map)
    {
        if (map == null)
        {
            return 0;
        }

        int max = 0;
        List<Thing> stations = map.listerThings.ThingsOfDef(HemogenExtractorDefOf.BloodIVStation);
        for (int i = 0; i < stations.Count; i++)
        {
            CompBloodIVStation comp = stations[i].TryGetComp<CompBloodIVStation>();
            if (comp != null && comp.AnyOperationalBed() && comp.DesiredPacks > max)
            {
                max = comp.DesiredPacks;
            }
        }

        return max;
    }

    public static int CountHemogenPacks(Map map)
    {
        if (map == null || !ModsConfig.BiotechActive)
        {
            return 0;
        }

        int count = map.resourceCounter.GetCount(ThingDefOf.HemogenPack);
        List<Thing> things = map.listerThings.ThingsOfDef(ThingDefOf.HemogenPack);
        for (int i = 0; i < things.Count; i++)
        {
            Thing thing = things[i];
            if (!thing.Spawned || thing.Position.GetSlotGroup(map) != null)
            {
                continue;
            }

            count += thing.stackCount;
        }

        return count;
    }

    public static bool ColonyWantsMore(Map map)
    {
        int target = MapDesiredTarget(map);
        if (target <= 0)
        {
            return false;
        }

        return CountHemogenPacks(map) + DonationsInProgress(map) < target;
    }

    private static int DonationsInProgress(Map map)
    {
        int count = 0;
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i].CurJobDef == HemogenExtractorDefOf.DonateHemogen)
            {
                count++;
            }
        }

        return count;
    }

    public static bool CanDonate(Pawn pawn, Building_Bed bed, bool ignoreQuota, out string reason)
    {
        reason = null;
        if (!ModsConfig.BiotechActive || ExtractHemogenRecipe == null)
        {
            reason = "HE_BiotechRequired".Translate();
            return false;
        }

        if (IsUnderThreat(pawn.Map))
        {
            reason = "HE_ActiveThreat".Translate();
            return false;
        }

        if (!TryGetStation(bed, out CompBloodIVStation station) || !BedSetupReady(bed, station))
        {
            reason = "HE_BedNotReady".Translate();
            return false;
        }

        if (!IsDonor(pawn, out reason))
        {
            return false;
        }

        if (!HasAvailableDoctor(pawn))
        {
            reason = "HE_NoDoctor".Translate();
            return false;
        }

        if (bed.IsForbidden(pawn))
        {
            reason = "HE_Forbidden".Translate();
            return false;
        }

        if (bed.OwnersForReading.Count > 0 && !bed.OwnersForReading.Contains(pawn))
        {
            reason = "HE_BedOwned".Translate();
            return false;
        }

        if (!bed.AnyUnoccupiedSleepingSlot && !PawnAlreadyInBed(bed, pawn))
        {
            reason = "HE_BedOccupied".Translate();
            return false;
        }

        if (!ignoreQuota && !ColonyWantsMore(pawn.Map))
        {
            reason = "HE_QuotaMet".Translate();
            return false;
        }

        IntVec3 slot = RestUtility.GetBedSleepingSlotPosFor(pawn, bed);
        if (!pawn.CanReach(slot, PathEndMode.OnCell, Danger.Some))
        {
            reason = "HE_CantReach".Translate();
            return false;
        }

        if (!pawn.CanReserve(bed, bed.SleepingSlotsCount, 0))
        {
            reason = "HE_Reserved".Translate();
            return false;
        }

        return true;
    }

    public static float GetBloodLossSeverity(Pawn pawn)
    {
        Hediff bloodLoss = pawn?.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.BloodLoss);
        return bloodLoss?.Severity ?? 0f;
    }

    public static bool HasPendingExtractionBill(Pawn pawn)
    {
        RecipeDef recipe = ExtractHemogenRecipe;
        if (pawn?.BillStack == null || recipe == null)
        {
            return false;
        }

        List<Bill> bills = pawn.BillStack.Bills;
        for (int i = 0; i < bills.Count; i++)
        {
            if (bills[i].recipe == recipe && !bills[i].deleted)
            {
                return true;
            }
        }

        return false;
    }

    public static Bill_Medical ScheduleExtractionBill(Pawn pawn)
    {
        if (pawn == null || pawn.Dead || !ModLister.CheckBiotech("Hemogen extraction"))
        {
            return null;
        }

        RecipeDef recipe = ExtractHemogenRecipe;
        if (recipe == null || HasPendingExtractionBill(pawn))
        {
            return null;
        }

        Bill_Medical bill = HealthCardUtility.CreateSurgeryBill(pawn, recipe, null, sendMessages: false);
        if (bill != null && HemogenExtractor.Settings.preferLeastSkilledDoctor)
        {
            int initialMax = NextDoctorMedicineSkill(pawn, afterSkill: -1);
            bill.allowedSkillRange = new IntRange(0, initialMax);
        }

        return bill;
    }

    public static void WidenExtractionDoctorSkill(Pawn donor, Bill_Medical bill)
    {
        if (donor == null || bill == null || bill.deleted || bill.allowedSkillRange.max >= 20)
        {
            return;
        }

        int nextMax = NextDoctorMedicineSkill(donor, afterSkill: bill.allowedSkillRange.max);
        bill.allowedSkillRange = new IntRange(0, nextMax);
    }

    public static void CancelExtractionBill(Pawn pawn, Bill_Medical bill)
    {
        if (pawn == null || bill == null || bill.deleted)
        {
            return;
        }

        if (pawn.BillStack != null && pawn.BillStack.Bills.Contains(bill))
        {
            pawn.BillStack.Delete(bill);
        }
    }

    public static void CompleteDoctorDonation(Pawn pawn, float initialBloodLoss)
    {
        if (pawn == null || pawn.Dead || !ModLister.CheckBiotech("Hemogen extraction"))
        {
            return;
        }

        // Only reward if the ExtractHemogenPack operation actually drew blood
        // rather than the bill being manually cancelled.
        if (GetBloodLossSeverity(pawn) <= initialBloodLoss + 0.01f)
        {
            return;
        }

        pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(HemogenExtractorDefOf.DonatedBlood);

        Messages.Message(
            "HE_DonatedHemogen".Translate(pawn.Named("PAWN")),
            pawn,
            MessageTypeDefOf.PositiveEvent,
            historical: false);
    }

    public static bool HasAvailableDoctor(Pawn donor)
    {
        Map map = donor?.Map;
        if (map == null)
        {
            return false;
        }

        IReadOnlyList<Pawn> pawns = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
        for (int i = 0; i < pawns.Count; i++)
        {
            if (IsEligibleDoctor(pawns[i], donor))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsEligibleDoctor(Pawn candidate, Pawn donor)
    {
        if (candidate == null || candidate == donor || candidate.Dead || candidate.Downed || candidate.InMentalState)
        {
            return false;
        }

        if (candidate.IsColonyMech)
        {
            return candidate.RaceProps.mechEnabledWorkTypes != null
                && candidate.RaceProps.mechEnabledWorkTypes.Contains(WorkTypeDefOf.Doctor);
        }

        if (!candidate.IsColonist && !candidate.IsSlaveOfColony)
        {
            return false;
        }

        if (candidate.WorkTypeIsDisabled(WorkTypeDefOf.Doctor))
        {
            return false;
        }

        return candidate.workSettings != null && candidate.workSettings.WorkIsActive(WorkTypeDefOf.Doctor);
    }

    private static int GetDoctorMedicineSkill(Pawn candidate)
    {
        if (candidate.skills != null)
        {
            SkillRecord medicine = candidate.skills.GetSkill(SkillDefOf.Medicine);
            if (medicine != null)
            {
                return medicine.Level;
            }
        }

        if (candidate.IsColonyMech)
        {
            return candidate.RaceProps.mechFixedSkillLevel;
        }

        return 0;
    }

    private static int NextDoctorMedicineSkill(Pawn donor, int afterSkill)
    {
        Map map = donor?.Map;
        if (map == null)
        {
            return 20;
        }

        int bestAwake = int.MaxValue;
        int bestAny = int.MaxValue;

        IReadOnlyList<Pawn> pawns = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn candidate = pawns[i];
            if (!IsEligibleDoctor(candidate, donor))
            {
                continue;
            }

            int level = GetDoctorMedicineSkill(candidate);
            if (level <= afterSkill)
            {
                continue;
            }

            if (level < bestAny)
            {
                bestAny = level;
            }

            if (!candidate.Drafted && candidate.Awake() && level < bestAwake)
            {
                bestAwake = level;
            }
        }

        if (bestAwake != int.MaxValue)
        {
            return bestAwake;
        }

        return bestAny != int.MaxValue ? bestAny : 20;
    }

    public static Building_Bed FindDonationBed(Pawn pawn, bool ignoreQuota)
    {
        if (pawn?.Map == null)
        {
            return null;
        }

        Building_Bed best = null;
        float bestDist = float.MaxValue;
        List<Thing> beds = pawn.Map.listerThings.ThingsOfDef(HospitalBedDef);
        for (int i = 0; i < beds.Count; i++)
        {
            if (beds[i] is not Building_Bed bed || !CanDonate(pawn, bed, ignoreQuota, out _))
            {
                continue;
            }

            float dist = pawn.Position.DistanceToSquared(bed.Position);
            if (dist < bestDist)
            {
                best = bed;
                bestDist = dist;
            }
        }

        return best;
    }

    public static Command_Action MakeDesiredSliderGizmo(CompBloodIVStation station)
    {
        Command_Action command = new Command_Action();
        int have = CountHemogenPacks(station.parent.Map);
        command.defaultLabel = "HE_DesiredPacksLabel".Translate(station.DesiredPacks, have);
        command.defaultDesc = "HE_DesiredPacksDesc".Translate(CompBloodIVStation.MinDesiredPacks, CompBloodIVStation.MaxDesiredPacks);
        command.icon = ThingDefOf.HemogenPack.uiIcon;
        command.action = () =>
        {
            Find.WindowStack.Add(new Dialog_Slider(
                (string)"HE_DesiredPacksSlider".Translate(),
                CompBloodIVStation.MinDesiredPacks,
                CompBloodIVStation.MaxDesiredPacks,
                station.SetDesiredPacks,
                station.DesiredPacks));
        };
        return command;
    }

    private static bool PawnAlreadyInBed(Building_Bed bed, Pawn pawn)
    {
        for (int i = 0; i < bed.SleepingSlotsCount; i++)
        {
            if (bed.GetCurOccupant(i) == pawn)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsDonor(Pawn pawn, out string reason)
    {
        reason = null;
        if (pawn == null || pawn.Dead || !pawn.RaceProps.Humanlike)
        {
            reason = "HE_NotColonist".Translate();
            return false;
        }

        if (pawn.IsPrisoner || pawn.IsQuestLodger() || (!pawn.IsColonist && !pawn.IsSlaveOfColony))
        {
            reason = "HE_NotColonist".Translate();
            return false;
        }

        if (!pawn.DevelopmentalStage.Adult())
        {
            reason = "HE_TooYoung".Translate();
            return false;
        }

        if (pawn.Drafted)
        {
            reason = "HE_Drafted".Translate();
            return false;
        }

        if (!pawn.health.capacities.CapableOf(PawnCapacityDefOf.Moving))
        {
            reason = "HE_CantMove".Translate();
            return false;
        }

        if (!pawn.health.CanBleed)
        {
            reason = "HE_CantBleed".Translate();
            return false;
        }

        if (pawn.genes != null && pawn.genes.Xenotype == XenotypeDefOf.Sanguophage)
        {
            reason = "HE_Sanguophage".Translate();
            return false;
        }

        if (pawn.genes != null && pawn.genes.HasActiveGene(GeneDefOf.Hemogenic))
        {
            reason = "HE_Hemogenic".Translate();
            return false;
        }

        if (IsDeathresting(pawn))
        {
            reason = "HE_Deathresting".Translate();
            return false;
        }

        if (HasPendingExtractionBill(pawn))
        {
            reason = "HE_AlreadyScheduled".Translate();
            return false;
        }

        if (IsPregnant(pawn))
        {
            reason = "HE_Pregnant".Translate();
            return false;
        }

        if (HasInfectiousSickness(pawn))
        {
            reason = "HE_Sick".Translate();
            return false;
        }

        if (!HasEnoughBlood(pawn))
        {
            reason = "HE_NotEnoughBlood".Translate();
            return false;
        }

        return true;
    }

    public static bool IsUnderThreat(Map map)
    {
        return map != null && GenHostility.AnyHostileActiveThreatToPlayer(map, countDormantPawnsAsHostile: false);
    }

    private static bool IsPregnant(Pawn pawn)
    {
        List<Hediff> hediffs = pawn?.health?.hediffSet?.hediffs;
        if (hediffs == null)
        {
            return false;
        }

        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff hediff = hediffs[i];
            if (hediff is Hediff_Pregnant
                || hediff.def == HediffDefOf.PregnantHuman
                || hediff.def == HediffDefOf.Pregnant)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasInfectiousSickness(Pawn pawn)
    {
        List<Hediff> hediffs = pawn?.health?.hediffSet?.hediffs;
        if (hediffs == null)
        {
            return false;
        }

        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff hediff = hediffs[i];
            if (hediff is Hediff_Injury || hediff.def == HediffDefOf.ToxicBuildup)
            {
                continue;
            }

            if (hediff.def.isInfection || hediff.TryGetComp<HediffComp_Immunizable>() != null)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasEnoughBlood(Pawn pawn)
    {
        Hediff bloodLoss = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss);
        float severity = bloodLoss?.Severity ?? 0f;
        // Stay under extreme (0.60), which is life-threatening. One pack is 0.45.
        return severity + BloodlossSeverity < 0.6f;
    }

    private static bool IsDeathresting(Pawn pawn)
    {
        if (!ModsConfig.BiotechActive)
        {
            return false;
        }

        deathrestDef ??= DefDatabase<HediffDef>.GetNamedSilentFail("Deathrest");
        return deathrestDef != null && pawn.health.hediffSet.HasHediff(deathrestDef);
    }
}
