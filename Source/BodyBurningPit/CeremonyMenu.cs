using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace BodyBurningPit;

/// <summary>
/// "Burning ceremony" when right-clicking a dead colonist, or a pit or pyre that already holds one.
/// The game finds this class by itself.
/// </summary>
public class FloatMenuOptionProvider_BurningCeremony : FloatMenuOptionProvider
{
    protected override bool Drafted => false;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;

    public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
    {
        Pawn pawn = context.FirstSelectedPawn;
        if (pawn == null || !clickedThing.Spawned)
        {
            yield break;
        }

        if (clickedThing is Building_BodyBurningPit holder)
        {
            Pawn inside = holder.Body?.InnerPawn;
            if (inside != null && inside.IsColonist)
            {
                yield return Blocked(holder.Map)
                    ?? new FloatMenuOption("BBP_Ceremony".Translate(), () => LordJob_BurningCeremony.Start(holder, inside, null));
            }
        }
        else if (clickedThing is Corpse corpse && corpse.InnerPawn != null && corpse.InnerPawn.IsColonist)
        {
            foreach (bool pyre in new[] { false, true })
            {
                FloatMenuOption option = OptionForCorpse(pawn, corpse, pyre);
                if (option != null)
                {
                    yield return option;
                }
            }
        }
    }

    private static FloatMenuOption OptionForCorpse(Pawn pawn, Corpse corpse, bool pyre)
    {
        Building_BodyBurningPit best = BurnMenu.FindPit(pawn, corpse, pyre, out bool exists, out bool free);
        if (!exists)
        {
            return null;
        }
        string label = (pyre ? "BBP_CeremonyOnPyre" : "BBP_CeremonyAtPit").Translate();
        FloatMenuOption blocked = Blocked(corpse.Map);
        if (blocked != null)
        {
            return blocked;
        }

        string reason = null;
        if (!pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) || pawn.WorkTypeIsDisabled(WorkTypeDefOf.Hauling))
        {
            reason = "BBP_CannotHaul";
        }
        else if (!free)
        {
            reason = pyre ? "BBP_PyresInUse" : "BBP_PitsInUse";
        }
        else if (best == null || !pawn.CanReach(corpse, PathEndMode.Touch, Danger.Deadly))
        {
            reason = "BBP_NoPath";
        }
        else if (!(best.GetComp<CompRefuelable>()?.HasFuel ?? false))
        {
            reason = "BBP_NeedsWood";
        }
        if (reason != null)
        {
            return new FloatMenuOption("BBP_Cannot".Translate(label, reason.Translate()), null);
        }

        return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label, () =>
        {
            if (best.OrderBurn(pawn, corpse))
            {
                LordJob_BurningCeremony.Start(best, corpse.InnerPawn, pawn);
            }
        }), pawn, corpse, "ReservedBy", null);
    }

    /// <summary>A greyed-out entry if no ceremony can be held on this map right now, otherwise null.</summary>
    private static FloatMenuOption Blocked(Map map)
    {
        string reason = LordJob_BurningCeremony.UnderwayOn(map) ? "BBP_CeremonyUnderway"
            : map.dangerWatcher.DangerRating == StoryDanger.High ? "BBP_TooDangerous"
            : null;
        return reason == null ? null
            : new FloatMenuOption("BBP_Cannot".Translate("BBP_Ceremony".Translate(), reason.Translate()), null);
    }
}
