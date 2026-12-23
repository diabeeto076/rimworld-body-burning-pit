using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace BodyBurningPit;

[DefOf]
public static class CeremonyDefOf
{
    public static DutyDef BBP_Mourn;
    public static InteractionDef BBP_Remember;
    public static ThoughtDef BBP_Remembered;

    static CeremonyDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(CeremonyDefOf));
}

/// <summary>
/// A send-off for a dead colonist. Stage one: everyone who can come gathers at the pit or pyre.
/// It ends when all are there with the body laid down, or after three hours. Stage two: an hour of
/// remembering, after which those present gain a mood memory. The burning itself carries on alone.
/// </summary>
public class LordJob_BurningCeremony : LordJob
{
    public const int MaxGatherTicks = 7500;   // 3 in-game hours
    public const int CeremonyTicks = 2500;    // 1 in-game hour
    public const float GatherRadius = 6f;

    private const int CheckInterval = 60;
    private const int TalkInterval = 200;
    private const int MemoryLines = 6;

    private Building_BodyBurningPit pit;
    private Pawn deceased;
    private Pawn organizer;
    private bool bodyDelivered;
    private int gatherTicks;

    public LordJob_BurningCeremony()
    {
    }

    public LordJob_BurningCeremony(Building_BodyBurningPit pit, Pawn deceased, Pawn organizer)
    {
        this.pit = pit;
        this.deceased = deceased;
        this.organizer = organizer;
    }

    public Building_BodyBurningPit Pit => pit;

    public override bool ShouldExistWithoutPawns => true;
    public override bool AddFleeToil => false;
    public override bool AllowStartNewGatherings => false;

    public static bool UnderwayOn(Map map)
    {
        foreach (Lord other in map.lordManager.lords)
        {
            if (other.LordJob is LordJob_BurningCeremony)
            {
                return true;
            }
        }
        return false;
    }

    public static void Start(Building_BodyBurningPit pit, Pawn deceased, Pawn organizer)
    {
        LordMaker.MakeNewLord(Faction.OfPlayer, new LordJob_BurningCeremony(pit, deceased, organizer), pit.Map);
        Messages.Message("BBP_CeremonyStarted".Translate(deceased.LabelShort), pit, MessageTypeDefOf.NeutralEvent);
    }

    public override StateGraph CreateGraph()
    {
        StateGraph graph = new StateGraph();
        LordToil gather = new LordToil_GatherForCeremony();
        LordToil remember = new LordToil_Remember();
        LordToil end = new LordToil_End();
        graph.AddToil(gather);
        graph.AddToil(remember);
        graph.AddToil(end);

        Transition begin = new Transition(gather, remember);
        begin.AddTrigger(new Trigger_TickCondition(ReadyToBegin));
        graph.AddTransition(begin);

        Transition finish = new Transition(remember, end);
        finish.AddTrigger(new Trigger_TicksPassed(CeremonyTicks));
        finish.AddPreAction(new TransitionAction_Custom(Finish));
        graph.AddTransition(finish);

        Transition callOff = new Transition(gather, end);
        callOff.AddSource(remember);
        callOff.AddTrigger(new Trigger_TickCondition(ShouldCallOff));
        callOff.AddPreAction(new TransitionAction_Custom(() =>
            Messages.Message("BBP_CeremonyCalledOff".Translate(deceased.LabelShort), MessageTypeDefOf.NegativeEvent)));
        graph.AddTransition(callOff);
        return graph;
    }

    public override void LordJobTick()
    {
        base.LordJobTick();
        if (lord.CurLordToil is LordToil_GatherForCeremony)
        {
            gatherTicks++;
        }
        if (!bodyDelivered && pit != null && pit.Body != null && pit.Body.InnerPawn == deceased)
        {
            bodyDelivered = true;
        }
        if (Find.TickManager.TicksGame % CheckInterval == 0)
        {
            UpdateAttendees();
        }
    }

    private bool ReadyToBegin()
    {
        if (!bodyDelivered || Find.TickManager.TicksGame % CheckInterval != 0 || lord.ownedPawns.Count == 0)
        {
            return false;
        }
        if (gatherTicks >= MaxGatherTicks)
        {
            return true;
        }
        // Wait for whoever carried the body, unless they are no longer able to come.
        if (organizer != null && !lord.ownedPawns.Contains(organizer) && CanAttend(organizer))
        {
            return false;
        }
        foreach (Pawn pawn in lord.ownedPawns)
        {
            if (!IsPresent(pawn))
            {
                return false;
            }
        }
        return true;
    }

    private bool ShouldCallOff()
    {
        if (pit == null || !pit.Spawned || Map.dangerWatcher.DangerRating == StoryDanger.High)
        {
            return true;
        }
        if (bodyDelivered)
        {
            // Nobody left who can attend.
            return gatherTicks >= MaxGatherTicks && lord.ownedPawns.Count == 0;
        }
        return gatherTicks >= MaxGatherTicks || (gatherTicks > CheckInterval && !BeingCarried());
    }

    private bool BeingCarried()
    {
        Job job = organizer?.CurJob;
        return job != null && job.targetB.Thing == pit && job.targetA.Thing is Corpse corpse
            && corpse.InnerPawn == deceased;
    }

    public bool IsPresent(Pawn pawn) =>
        pawn.Spawned && pawn.Position.InHorDistOf(pit.Position, GatherRadius);

    private bool CanAttend(Pawn pawn) =>
        pawn.Spawned && pawn.Map == Map && !pawn.Downed && !pawn.Drafted && !pawn.InMentalState
        && !pawn.DevelopmentalStage.Baby()
        && GatheringsUtility.ShouldGuestKeepAttendingGathering(pawn)
        && !pit.IsForbidden(pawn)
        && pawn.CanReach(pit, PathEndMode.Touch, Danger.Some);

    private void UpdateAttendees()
    {
        if (pit == null || !pit.Spawned)
        {
            return;
        }
        for (int i = lord.ownedPawns.Count - 1; i >= 0; i--)
        {
            Pawn pawn = lord.ownedPawns[i];
            if (!CanAttend(pawn))
            {
                lord.Notify_PawnLost(pawn, PawnLostCondition.LeftVoluntarily);
            }
        }

        List<Pawn> colonists = new List<Pawn>(Map.mapPawns.FreeColonistsSpawned);
        foreach (Pawn pawn in colonists)
        {
            // Player orders (including carrying the body) and emergencies are finished first.
            Job job = pawn.CurJob;
            if (pawn.GetLord() != null || !CanAttend(pawn)
                || (job != null && (job.playerForced || job.def == JobDefOf.TendPatient || job.def == JobDefOf.BeatFire)))
            {
                continue;
            }
            lord.AddPawn(pawn);
            pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        }
    }

    /// <summary>Every so often someone present shares a memory with someone beside them.</summary>
    public void TalkAboutDeceased()
    {
        if (Find.TickManager.TicksGame % TalkInterval != 0)
        {
            return;
        }
        List<Pawn> present = new List<Pawn>();
        foreach (Pawn pawn in lord.ownedPawns)
        {
            if (IsPresent(pawn) && pawn.Awake())
            {
                present.Add(pawn);
            }
        }
        if (!present.TryRandomElement(out Pawn speaker))
        {
            return;
        }
        MoteMaker.ThrowText(speaker.DrawPos, Map,
            ("BBP_Memory" + Rand.RangeInclusive(1, MemoryLines)).Translate(deceased.LabelShort), 3.5f);

        present.Remove(speaker);
        if (present.TryRandomElement(out Pawn listener)
            && speaker.interactions != null && speaker.interactions.CanInteractNowWith(listener, CeremonyDefOf.BBP_Remember))
        {
            speaker.interactions.TryInteractWith(listener, CeremonyDefOf.BBP_Remember);
        }
    }

    private void Finish()
    {
        foreach (Pawn pawn in lord.ownedPawns)
        {
            if (!IsPresent(pawn) || pawn.needs?.mood == null)
            {
                continue;
            }
            Thought_Memory memory = (Thought_Memory)ThoughtMaker.MakeThought(CeremonyDefOf.BBP_Remembered);
            memory.otherPawn = deceased;
            pawn.needs.mood.thoughts.memories.TryGainMemory(memory);
        }
        Messages.Message("BBP_CeremonyFinished".Translate(deceased.LabelShort), pit, MessageTypeDefOf.PositiveEvent);
    }

    public override string GetReport(Pawn pawn) => "BBP_CeremonyReport".Translate(deceased.LabelShort);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref pit, "pit");
        Scribe_References.Look(ref deceased, "deceased", true);
        Scribe_References.Look(ref organizer, "organizer");
        Scribe_Values.Look(ref bodyDelivered, "bodyDelivered", false);
        Scribe_Values.Look(ref gatherTicks, "gatherTicks", 0);
    }
}

public class LordToil_GatherForCeremony : LordToil
{
    public override void UpdateAllDuties()
    {
        Building_BodyBurningPit pit = ((LordJob_BurningCeremony)lord.LordJob).Pit;
        foreach (Pawn pawn in lord.ownedPawns)
        {
            pawn.mindState.duty = new PawnDuty(CeremonyDefOf.BBP_Mourn, pit);
        }
    }
}

public class LordToil_Remember : LordToil_GatherForCeremony
{
    public override void LordToilTick()
    {
        base.LordToilTick();
        ((LordJob_BurningCeremony)lord.LordJob).TalkAboutDeceased();
    }
}

/// <summary>Stand in a loose circle around the pit or pyre.</summary>
public class JobGiver_Mourn : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)
    {
        Thing pit = pawn.mindState.duty?.focus.Thing;
        if (pit == null || !pit.Spawned)
        {
            return null;
        }
        CellRect footprint = pit.OccupiedRect();
        IntVec3 cell = pawn.Position;
        if (!IsGoodSpot(cell, pawn, pit, footprint)
            && !footprint.ExpandedBy(3).Cells.InRandomOrder().TryRandomElementByWeight(
                c => IsGoodSpot(c, pawn, pit, footprint) ? 1f / (1f + c.DistanceToSquared(pit.Position)) : 0f, out cell))
        {
            return null;
        }
        Job job = JobMaker.MakeJob(JobDefOf.StandAndBeSociallyActive, cell);
        job.locomotionUrgency = LocomotionUrgency.Jog;
        job.expiryInterval = 300;
        return job;
    }

    private static bool IsGoodSpot(IntVec3 cell, Pawn pawn, Thing pit, CellRect footprint)
    {
        Map map = pawn.Map;
        if (!cell.InBounds(map) || footprint.Contains(cell) || !footprint.ExpandedBy(3).Contains(cell)
            || !cell.Standable(map) || cell.IsForbidden(pawn) || !GenSight.LineOfSight(cell, pit.Position, map, true)
            || !pawn.CanReach(cell, PathEndMode.OnCell, Danger.Some))
        {
            return false;
        }
        // One mourner per cell.
        foreach (Pawn other in pawn.GetLord()?.ownedPawns ?? new List<Pawn>())
        {
            if (other != pawn && (other.Position == cell || other.CurJob?.targetA.Cell == cell))
            {
                return false;
            }
        }
        return true;
    }
}
