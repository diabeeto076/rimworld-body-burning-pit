using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace BodyBurningPit;

/// <summary>
/// Burns whatever corpse the parent casket holds, using fuel from CompRefuelable.
/// No pawn is needed: it lights itself as soon as it has a body and fuel.
/// If fuel runs out it pauses, and carries on from the same point once refuelled.
/// </summary>
public class CompBodyBurner : ThingComp
{
    private const int EffectInterval = 60;
    private const int NoBody = -1;

    private int ticksBurned;
    private int burningBodyId = NoBody;
    private bool stripBeforeBurning = true;
    private bool burning;
    private bool skeletonsOnly;
    private int burningKind = NoBody;
    private bool burningToCrisp = true;

    /// <summary>The pawn the player told to bring a body here from the right-click menu.</summary>
    public Pawn orderedHauler;

    private CompRefuelable refuelable;
    private CompGlower glower;
    private Sustainer sustainer;

    public CompProperties_BodyBurner Props => (CompProperties_BodyBurner)props;

    public bool Burning => burning;

    public bool SkeletonsOnly => skeletonsOnly;

    public static bool IsSkeleton(Corpse body) => body.GetRotStage() == RotStage.Dessicated;

    // Fixed once burning starts, so a body rotting away mid-burn doesn't change the sums.
    private BodyKind KindOf(Corpse body)
    {
        if (body.thingIDNumber == burningBodyId && burningKind != NoBody)
        {
            return (BodyKind)burningKind;
        }
        if (IsSkeleton(body))
        {
            return BodyKind.Skeleton;
        }
        return body.InnerPawn?.RaceProps.Humanlike ?? true ? BodyKind.Human : BodyKind.Animal;
    }

    public Corpse Body
    {
        get
        {
            ThingOwner held = (parent as Building_Casket)?.GetDirectlyHeldThings();
            if (held == null)
            {
                return null;
            }
            for (int i = 0; i < held.Count; i++)
            {
                if (held[i] is Corpse corpse)
                {
                    return corpse;
                }
            }
            return null;
        }
    }

    private bool HasFuel => refuelable != null && refuelable.HasFuel;

    private float SizeFactor(Corpse body)
    {
        float size = body.InnerPawn != null ? body.InnerPawn.BodySize : 1f;
        return Mathf.Clamp(size, Props.minBodySize, Props.maxBodySize);
    }

    // Also fixed once burning starts, so changing the mod option mid-burn affects the next body.
    private bool ToCrisp(Corpse body) =>
        body.thingIDNumber == burningBodyId ? burningToCrisp : BodyBurningPitMod.Settings.burnToCrisp;

    private int TicksNeeded(Corpse body) => Mathf.Max(1, (int)(BodyBurningPitMod.Settings.TicksPerBodySize(KindOf(body), ToCrisp(body)) * SizeFactor(body)));

    private int TicksDone(Corpse body) => body.thingIDNumber == burningBodyId ? ticksBurned : 0;

    private float Progress(Corpse body) => Mathf.Clamp01((float)TicksDone(body) / TicksNeeded(body));

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        refuelable = parent.GetComp<CompRefuelable>();
        glower = parent.GetComp<CompGlower>();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref ticksBurned, "ticksBurned", 0);
        Scribe_Values.Look(ref burningBodyId, "burningBodyId", NoBody);
        Scribe_Values.Look(ref stripBeforeBurning, "stripBeforeBurning", true);
        Scribe_Values.Look(ref burning, "burning", false);
        Scribe_Values.Look(ref skeletonsOnly, "skeletonsOnly", false);
        Scribe_Values.Look(ref burningKind, "burningKind", NoBody);
        // Missing in saves from before 1.4, where every burn was a full one.
        Scribe_Values.Look(ref burningToCrisp, "burningToCrisp", true);
        Scribe_References.Look(ref orderedHauler, "orderedHauler", false);
    }

    public override void CompTick()
    {
        base.CompTick();
        if (!parent.Spawned)
        {
            return;
        }

        if (parent.IsHashIntervalTick(EffectInterval))
        {
            (parent as Building_BodyBurningPit)?.EjectForeignItems();
        }

        Corpse body = Body;
        // There is nothing left to burn on a skeleton, unless burning to a crisp.
        if (body != null && body.thingIDNumber != burningBodyId && IsSkeleton(body) && !BodyBurningPitMod.Settings.burnToCrisp)
        {
            SetBurning(false);
            if (parent.IsHashIntervalTick(EffectInterval))
            {
                (parent as Building_BodyBurningPit)?.PutOut(body);
            }
            return;
        }
        SetBurning(body != null && HasFuel);
        if (!burning)
        {
            return;
        }

        if (body.thingIDNumber != burningBodyId)
        {
            StartNewBody(body);
        }

        ticksBurned++;
        // Fuel per tick is the same for every body; bigger bodies simply burn for longer.
        BodyKind kind = KindOf(body);
        PitSettings settings = BodyBurningPitMod.Settings;
        bool toCrisp = ToCrisp(body);
        refuelable.ConsumeFuel(settings.WoodPerBodySize(kind, toCrisp) / settings.TicksPerBodySize(kind, toCrisp));
        DoEffects();

        if (ticksBurned >= TicksNeeded(body))
        {
            FinishBody(body);
        }
    }

    private void StartNewBody(Corpse body)
    {
        burningKind = NoBody;
        burningKind = (int)KindOf(body);
        burningToCrisp = BodyBurningPitMod.Settings.burnToCrisp;
        burningBodyId = body.thingIDNumber;
        ticksBurned = 0;
        if (stripBeforeBurning)
        {
            CorpseStripper.Strip(body);
        }
    }

    private void FinishBody(Corpse body)
    {
        bool toCrisp = ToCrisp(body);
        ticksBurned = 0;
        burningBodyId = NoBody;
        burningKind = NoBody;
        SetBurning(false);

        CompRottable rot = body.GetComp<CompRottable>();
        if (toCrisp || rot == null)
        {
            // Anything still worn or carried is destroyed along with the corpse.
            body.Destroy(DestroyMode.Vanish);
            return;
        }

        // With stripping off the gear is still on the body, and it burns.
        Pawn pawn = body.InnerPawn;
        pawn?.apparel?.DestroyAll();
        pawn?.equipment?.DestroyAllEquipment();
        pawn?.inventory?.DestroyAll();
        rot.RotImmediately(RotStage.Dessicated);
        (parent as Building_BodyBurningPit)?.PutOut(body);
    }

    private void SetBurning(bool value)
    {
        if (burning == value)
        {
            return;
        }
        burning = value;
        glower?.UpdateLit(parent.Map);
    }

    private void DoEffects()
    {
        if (Props.soundBurning != null)
        {
            if (sustainer == null || sustainer.Ended)
            {
                sustainer = Props.soundBurning.TrySpawnSustainer(SoundInfo.InMap(parent, MaintenanceType.PerTick));
            }
            sustainer?.Maintain();
        }

        if (!parent.IsHashIntervalTick(EffectInterval))
        {
            return;
        }

        if (parent.AmbientTemperature < Props.maxTemperature)
        {
            GenTemperature.PushHeat(parent, Props.heatPerSecond);
        }

        Vector3 pos = parent.DrawPos;
        pos.x += Rand.Range(-0.45f, 0.45f);
        pos.z += Rand.Range(-0.1f, 0.5f);
        FleckMaker.ThrowSmoke(pos, parent.Map, Rand.Range(1f, 1.6f));
        if (Rand.Chance(0.35f))
        {
            FleckMaker.ThrowMicroSparks(pos, parent.Map);
        }
    }

    public override void PostDraw()
    {
        base.PostDraw();
        bool vertical = Props.rotatedOverlays && parent.Rotation.IsHorizontal;
        OverlaySet art = PitGraphics.For(Props, vertical);
        bool hasFuel = HasFuel;
        // Offset by ID so neighbouring fires don't flicker in step.
        int frame = (Find.TickManager.TicksGame / 9 + parent.thingIDNumber) % OverlaySet.FireFrames;
        Vector3 pos = parent.DrawPos;

        if (burning && art.FireBehind != null)
        {
            pos.y += 0.01f;
            art.FireBehind[frame].Draw(pos, Rot4.North, parent, 0f);
        }

        if (hasFuel)
        {
            pos.y += 0.01f;
            art.Wood.Draw(pos, Rot4.North, parent, 0f);
        }

        Corpse body = Body;
        if (body != null)
        {
            pos.y += 0.01f;
            Vector3 bodyPos = pos;
            if (!hasFuel)
            {
                bodyPos.z -= Props.bodyDropWithoutWood;
            }
            Graphic graphic = Progress(body) < 0.4f ? art.Body : art.BodyCharred;
            graphic.Draw(bodyPos, Rot4.North, parent, 0f);
        }

        if (burning)
        {
            pos.y += 0.01f;
            art.Fire[frame].Draw(pos, Rot4.North, parent, 0f);
        }
    }

    public override string CompInspectStringExtra()
    {
        Corpse body = Body;
        if (body == null)
        {
            return "BBP_Empty".Translate();
        }

        string percent = Progress(body).ToStringPercent();
        if (!HasFuel)
        {
            return "BBP_WaitingForFuel".Translate(percent);
        }
        int ticksLeft = Mathf.Max(0, TicksNeeded(body) - TicksDone(body));
        return "BBP_Burning".Translate(percent, ticksLeft.ToStringTicksToPeriod());
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra())
        {
            yield return gizmo;
        }

        if (parent.Faction != Faction.OfPlayer)
        {
            yield break;
        }

        yield return new Command_Toggle
        {
            defaultLabel = "BBP_StripLabel".Translate(),
            defaultDesc = "BBP_StripDesc".Translate(),
            icon = PitGraphics.StripIcon,
            isActive = () => stripBeforeBurning,
            toggleAction = () => stripBeforeBurning = !stripBeforeBurning
        };

        if (BodyBurningPitMod.Settings.burnToCrisp)
        {
            yield return new Command_Toggle
            {
                defaultLabel = "BBP_SkeletonsLabel".Translate(),
                defaultDesc = "BBP_SkeletonsDesc".Translate(),
                icon = parent.def.uiIcon,
                isActive = () => skeletonsOnly,
                toggleAction = () => skeletonsOnly = !skeletonsOnly
            };
        }

        if (DebugSettings.ShowDevGizmos && Body != null)
        {
            yield return new Command_Action
            {
                defaultLabel = "DEV: Burn 25%",
                action = () =>
                {
                    if (burning && Body != null)
                    {
                        ticksBurned += TicksNeeded(Body) / 4;
                    }
                }
            };
        }
    }
}
