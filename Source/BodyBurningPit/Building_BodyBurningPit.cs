using RimWorld;
using Verse;
using Verse.AI;

namespace BodyBurningPit;

/// <summary>
/// The pit is a "corpse casket", the same family as graves. That gives us the storage tab,
/// normal corpse hauling, saving, and dropping the body if the pit is deconstructed.
/// The base class does not enforce what may go in, so this class does.
/// All burning logic lives in <see cref="CompBodyBurner"/>.
/// </summary>
public class Building_BodyBurningPit : Building_CorpseCasket
{
    private CompBodyBurner Burner => GetComp<CompBodyBurner>();

    public Corpse Body => Burner?.Body;

    /// <summary>Every haul to the pit asks this first, both when picking a target and on the way.</summary>
    public override bool Accepts(Thing thing)
    {
        if (thing is not Corpse corpse || Body != null || !CanEverBurn(corpse))
        {
            return false;
        }
        // A direct order beats the storage filter, but only for that body and while it is being carried out.
        if (IsOrderedDelivery(corpse))
        {
            return true;
        }
        bool skeletonsOnly = BodyBurningPitMod.Settings.burnToCrisp && Burner.SkeletonsOnly;
        return FilterAllows(corpse) && (!skeletonsOnly || CompBodyBurner.IsSkeleton(corpse));
    }

    /// <summary>True for any body the pit can physically take, whatever the player's filter says.</summary>
    public bool CanEverBurn(Corpse corpse)
    {
        if (!BodyBurningPitMod.Settings.burnToCrisp && CompBodyBurner.IsSkeleton(corpse))
        {
            return false;
        }
        StorageSettings possible = (this as IStoreSettingsParent)?.GetParentStoreSettings();
        return possible == null || possible.AllowedToAccept(corpse);
    }

    private bool FilterAllows(Corpse corpse)
    {
        StorageSettings chosen = (this as IStoreSettingsParent)?.GetStoreSettings();
        return chosen != null && chosen.AllowedToAccept(corpse);
    }

    private bool IsOrderedDelivery(Corpse corpse)
    {
        Job job = Burner?.orderedHauler?.CurJob;
        return job != null && job.targetA.Thing == corpse && job.targetB.Thing == this;
    }

    public bool OrderBurn(Pawn hauler, Corpse corpse)
    {
        // Bodies of enemies are often forbidden; a direct order implies permission.
        corpse.SetForbidden(false, false);
        Job job = HaulAIUtility.HaulToContainerJob(hauler, corpse, this);
        if (job == null || Burner == null)
        {
            return false;
        }
        Burner.orderedHauler = hauler;
        return hauler.jobs.TryTakeOrderedJob(job, JobTag.Misc, false);
    }

    /// <summary>Safety net: puts anything that isn't the body on the ground beside the pit.</summary>
    public void EjectForeignItems()
    {
        ThingOwner held = GetDirectlyHeldThings();
        Corpse body = Body;
        for (int i = held.Count - 1; i >= 0; i--)
        {
            Thing thing = held[i];
            if (thing != body)
            {
                held.TryDrop(thing, Position, Map, ThingPlaceMode.Near, thing.stackCount, out _, null, IsOutsidePit);
            }
        }
    }

    /// <summary>Lays the body on the ground beside the pit. Tried again later if there is no room.</summary>
    public void PutOut(Corpse body)
    {
        if (GetDirectlyHeldThings().TryDrop(body, Position, Map, ThingPlaceMode.Near, 1, out Thing dropped, null, IsOutsidePit))
        {
            dropped.SetForbidden(false, false);
        }
    }

    private bool IsOutsidePit(IntVec3 cell) => !GenAdj.OccupiedRect(this).Contains(cell);
}

/// <summary>The raised pyre. Works exactly like the pit; it has its own class so it gets its own right-click option.</summary>
public class Building_VikingPyre : Building_BodyBurningPit
{
}
