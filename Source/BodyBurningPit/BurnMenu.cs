using RimWorld;
using Verse;
using Verse.AI;

namespace BodyBurningPit;

/// <summary>"Burn at pit" when right-clicking a corpse. The game finds these classes by itself.</summary>
public class FloatMenuOptionProvider_BurnAtPit : FloatMenuOptionProvider
{
    protected override bool Drafted => false;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => true;

    protected override FloatMenuOption GetSingleOptionFor(Thing clickedThing, FloatMenuContext context) =>
        BurnMenu.OptionFor(clickedThing, context, false);
}

/// <summary>"Burn on pyre" when right-clicking a corpse.</summary>
public class FloatMenuOptionProvider_BurnOnPyre : FloatMenuOptionProvider
{
    protected override bool Drafted => false;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => true;

    protected override FloatMenuOption GetSingleOptionFor(Thing clickedThing, FloatMenuContext context) =>
        BurnMenu.OptionFor(clickedThing, context, true);
}

public static class BurnMenu
{
    public static FloatMenuOption OptionFor(Thing clickedThing, FloatMenuContext context, bool pyre)
    {
        Pawn pawn = context.FirstSelectedPawn;
        if (pawn == null || clickedThing is not Corpse corpse || !corpse.Spawned)
        {
            return null;
        }

        Building_BodyBurningPit best = FindPit(pawn, corpse, pyre, out bool pitExists, out bool pitFree);

        if (!pitExists)
        {
            return null; // No pit on this map: don't clutter the menu.
        }
        if (pawn.WorkTypeIsDisabled(WorkTypeDefOf.Hauling))
        {
            return Unavailable(pyre, "BBP_CannotHaul");
        }
        if (!pitFree)
        {
            return Unavailable(pyre, pyre ? "BBP_PyresInUse" : "BBP_PitsInUse");
        }
        if (best == null || !pawn.CanReach(corpse, PathEndMode.Touch, Danger.Deadly, false, false, TraverseMode.ByPawn))
        {
            return Unavailable(pyre, "BBP_NoPath");
        }

        string key = pyre ? "BBP_BurnOnPyre" : "BBP_BurnAtPit";
        bool bestHasFuel = best.GetComp<CompRefuelable>()?.HasFuel ?? false;
        string label = (bestHasFuel ? key : key + "NoFuel").Translate();
        return FloatMenuUtility.DecoratePrioritizedTask(
            new FloatMenuOption(label, () => best.OrderBurn(pawn, corpse)), pawn, corpse, "ReservedBy", null);
    }

    /// <summary>The best empty pit (or pyre) this pawn can carry the body to, or null.</summary>
    public static Building_BodyBurningPit FindPit(Pawn pawn, Corpse corpse, bool pyre, out bool pitExists, out bool pitFree)
    {
        pitExists = false;
        pitFree = false;
        Building_BodyBurningPit best = null;
        int bestDistance = 0;
        bool bestHasFuel = false;

        foreach (Building_BodyBurningPit pit in corpse.Map.listerBuildings.AllBuildingsColonistOfClass<Building_BodyBurningPit>())
        {
            if (pit is Building_VikingPyre != pyre || !pit.CanEverBurn(corpse))
            {
                continue;
            }
            pitExists = true;
            if (pit.Body != null)
            {
                continue;
            }
            pitFree = true;
            if (!pawn.CanReserveAndReach(pit, PathEndMode.Touch, Danger.Deadly, 1, -1, null, true))
            {
                continue;
            }

            // Prefer a pit with wood in it, then the closest to the body.
            bool hasFuel = pit.GetComp<CompRefuelable>()?.HasFuel ?? false;
            int distance = pit.Position.DistanceToSquared(corpse.Position);
            if (best == null || (hasFuel && !bestHasFuel) || (hasFuel == bestHasFuel && distance < bestDistance))
            {
                best = pit;
                bestDistance = distance;
                bestHasFuel = hasFuel;
            }
        }
        return best;
    }

    // An option without an action shows greyed out.
    private static FloatMenuOption Unavailable(bool pyre, string reasonKey) =>
        new FloatMenuOption((pyre ? "BBP_CannotBurnOnPyre" : "BBP_CannotBurnAtPit").Translate(reasonKey.Translate()), null);
}
