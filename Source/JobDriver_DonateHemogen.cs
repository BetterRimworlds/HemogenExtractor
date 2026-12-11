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

public class JobDriver_DonateHemogen : JobDriver
{
    private const int MaxWaitForDoctorTicks = 10000;
    private const int SkillFallbackIntervalTicks = 750;

    private Bill_Medical donationBill;
    private float initialBloodLoss;
    private int ticksWaited;

    private Building_Bed Bed => job.GetTarget(TargetIndex.A).Thing as Building_Bed;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref donationBill, "donationBill");
        Scribe_Values.Look(ref initialBloodLoss, "initialBloodLoss", 0f);
        Scribe_Values.Look(ref ticksWaited, "ticksWaited", 0);
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        Building_Bed bed = Bed;
        if (bed == null)
        {
            return false;
        }

        return pawn.Reserve(bed, job, bed.SleepingSlotsCount, 0, null, errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => !StillReady());

        yield return GoToBed();
        yield return WaitForDoctorExtraction();
        yield return FinishDonation();
    }

    private bool StillReady()
    {
        Building_Bed bed = Bed;
        if (bed == null || !HemogenDonationUtility.TryGetStation(bed, out CompBloodIVStation station))
        {
            return false;
        }

        if (HemogenDonationUtility.IsUnderThreat(bed.Map) && !IsDoctorOperatingOn(pawn))
        {
            return false;
        }

        return HemogenDonationUtility.BedSetupReady(bed, station);
    }

    private Toil GoToBed()
    {
        Toil toil = ToilMaker.MakeToil("GoToExtractorBed");
        toil.initAction = () =>
        {
            Pawn actor = toil.actor;
            Building_Bed bed = (Building_Bed)actor.CurJob.targetA.Thing;
            IntVec3 slot = RestUtility.GetBedSleepingSlotPosFor(actor, bed);
            if (actor.Position == slot)
            {
                actor.jobs.curDriver.ReadyForNextToil();
            }
            else
            {
                actor.pather.StartPath(slot, PathEndMode.OnCell);
            }
        };
        toil.defaultCompleteMode = ToilCompleteMode.PatherArrival;
        toil.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        return toil;
    }

    private Toil WaitForDoctorExtraction()
    {
        Toil toil = ToilMaker.MakeToil("WaitForHemogenExtraction");
        toil.initAction = () =>
        {
            Pawn actor = toil.actor;
            Building_Bed bed = (Building_Bed)actor.CurJob.targetA.Thing;
            if (!bed.OccupiedRect().Contains(actor.Position))
            {
                actor.jobs.EndCurrentJob(JobCondition.Incompletable);
                return;
            }

            actor.jobs.posture = PawnPosture.LayingInBed;
            actor.mindState.lastBedDefSleptIn = bed.def;
            PortraitsCache.SetDirty(actor);

            initialBloodLoss = HemogenDonationUtility.GetBloodLossSeverity(actor);
            ticksWaited = 0;
            donationBill = HemogenDonationUtility.ScheduleExtractionBill(actor);
            if (donationBill == null)
            {
                actor.jobs.EndCurrentJob(JobCondition.Incompletable);
            }
        };
        toil.tickAction = () =>
        {
            Pawn actor = toil.actor;
            if (actor.jobs.posture != PawnPosture.LayingInBed)
            {
                actor.jobs.posture = PawnPosture.LayingInBed;
            }

            // Same per-tick gain as JoyUtility.JoyTickCheckEnd. That helper ends the
            // job when the schedule leaves recreation, which would cancel the operation.
            Need_Joy joy = actor.needs?.joy;
            JoyKindDef joyKind = actor.CurJob?.def?.joyKind;
            if (joy != null && joyKind != null)
            {
                joy.GainJoy(actor.CurJob.def.joyGainRate * 0.36f / 2500f, joyKind);
            }

            if (donationBill == null
                || donationBill.deleted
                || actor.BillStack == null
                || !actor.BillStack.Bills.Contains(donationBill))
            {
                actor.jobs.curDriver.ReadyForNextToil();
                return;
            }

            ticksWaited++;
            if (HemogenExtractor.Settings.preferLeastSkilledDoctor
                && ticksWaited % SkillFallbackIntervalTicks == 0
                && donationBill.allowedSkillRange.max < 20
                && !IsDoctorOperatingOn(actor))
            {
                HemogenDonationUtility.WidenExtractionDoctorSkill(actor, donationBill);
            }

            if (ticksWaited >= MaxWaitForDoctorTicks && !IsDoctorOperatingOn(actor))
            {
                actor.jobs.EndCurrentJob(JobCondition.Incompletable);
            }
        };
        toil.AddFinishAction(() =>
        {
            Pawn actor = toil.actor;
            if (actor.jobs != null)
            {
                actor.jobs.posture = PawnPosture.Standing;
                PortraitsCache.SetDirty(actor);
            }

            HemogenDonationUtility.CancelExtractionBill(actor, donationBill);
            donationBill = null;
        });
        toil.defaultCompleteMode = ToilCompleteMode.Never;
        toil.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        toil.FailOn(() => !StillReady());
        return toil;
    }

    private Toil FinishDonation()
    {
        Toil toil = ToilMaker.MakeToil("FinishHemogenDonation");
        toil.initAction = () => HemogenDonationUtility.CompleteDoctorDonation(toil.actor, initialBloodLoss);
        toil.defaultCompleteMode = ToilCompleteMode.Instant;
        return toil;
    }

    private static bool IsDoctorOperatingOn(Pawn patient)
    {
        Map map = patient?.Map;
        if (map == null)
        {
            return false;
        }

        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn other = pawns[i];
            if (other != patient
                && other.CurJobDef == JobDefOf.DoBill
                && other.CurJob?.targetA.Thing == patient)
            {
                return true;
            }
        }

        return false;
    }
}
