using RimWorld;
using Verse;

namespace BodyBurningPit;

/// <summary>
/// A grave that never fills up: it takes skeletons only, and whatever goes in is gone for good.
/// Being a corpse casket gives it the storage tab, so colonists haul skeletons here by themselves.
/// </summary>
public class Building_BoneCellar : Building_CorpseCasket
{
    public override bool Accepts(Thing thing) =>
        thing is Corpse corpse && !HasAnyContents && CompBodyBurner.IsSkeleton(corpse)
        && ((this as IStoreSettingsParent).GetStoreSettings()?.AllowedToAccept(corpse) ?? false);

    protected override void Tick()
    {
        base.Tick();
        // Done here, not as the body goes in, so the hauling job can finish cleanly first.
        if (HasAnyContents)
        {
            GetDirectlyHeldThings().ClearAndDestroyContents(DestroyMode.Vanish);
        }
    }
}
