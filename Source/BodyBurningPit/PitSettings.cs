using RimWorld;
using UnityEngine;
using Verse;

namespace BodyBurningPit;

public enum BodyKind
{
    Human,
    Animal,
    Skeleton
}

/// <summary>Values the player can change under Options > Mod options. The initial values are the defaults.</summary>
public class PitSettings : ModSettings
{
    public const int DefaultBuildCost = 45;
    public const int DefaultHours = 12;
    public const int DefaultWood = 20;
    public const int DefaultSkeletonHours = 6;
    public const int DefaultSkeletonWood = 10;
    public const int DefaultShortHours = 6;
    public const int DefaultShortWood = 10;
    public const int DefaultCellarCost = 60;

    public int pitCost = DefaultBuildCost;
    public int pyreCost = DefaultBuildCost;
    public int cellarCost = DefaultCellarCost;
    public bool burnToCrisp;
    public int humanShortHours = DefaultShortHours;
    public int humanShortWood = DefaultShortWood;
    public int animalShortHours = DefaultShortHours;
    public int animalShortWood = DefaultShortWood;
    public int humanHours = DefaultHours;
    public int humanWood = DefaultWood;
    public int animalHours = DefaultHours;
    public int animalWood = DefaultWood;
    public int skeletonHours = DefaultSkeletonHours;
    public int skeletonWood = DefaultSkeletonWood;

    /// <summary>
    /// Ticks to burn a body of size 1. 2500 ticks = 1 in-game hour.
    /// "toCrisp" burns everything; otherwise the body is only burned down to a skeleton.
    /// </summary>
    public int TicksPerBodySize(BodyKind kind, bool toCrisp) => 2500 * kind switch
    {
        BodyKind.Skeleton => skeletonHours,
        BodyKind.Animal => toCrisp ? animalHours : animalShortHours,
        _ => toCrisp ? humanHours : humanShortHours
    };

    /// <summary>Wood used to burn a body of size 1.</summary>
    public float WoodPerBodySize(BodyKind kind, bool toCrisp) => kind switch
    {
        BodyKind.Skeleton => skeletonWood,
        BodyKind.Animal => toCrisp ? animalWood : animalShortWood,
        _ => toCrisp ? humanWood : humanShortWood
    };

    public void Reset()
    {
        pitCost = pyreCost = DefaultBuildCost;
        humanHours = animalHours = DefaultHours;
        humanWood = animalWood = DefaultWood;
        skeletonHours = DefaultSkeletonHours;
        skeletonWood = DefaultSkeletonWood;
        humanShortHours = animalShortHours = DefaultShortHours;
        humanShortWood = animalShortWood = DefaultShortWood;
        cellarCost = DefaultCellarCost;
        burnToCrisp = false;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref pitCost, "pitCost", DefaultBuildCost);
        Scribe_Values.Look(ref pyreCost, "pyreCost", DefaultBuildCost);
        Scribe_Values.Look(ref humanHours, "humanHours", DefaultHours);
        Scribe_Values.Look(ref humanWood, "humanWood", DefaultWood);
        Scribe_Values.Look(ref animalHours, "animalHours", DefaultHours);
        Scribe_Values.Look(ref animalWood, "animalWood", DefaultWood);
        Scribe_Values.Look(ref skeletonHours, "skeletonHours", DefaultSkeletonHours);
        Scribe_Values.Look(ref skeletonWood, "skeletonWood", DefaultSkeletonWood);
        Scribe_Values.Look(ref cellarCost, "cellarCost", DefaultCellarCost);
        Scribe_Values.Look(ref burnToCrisp, "burnToCrisp", false);
        Scribe_Values.Look(ref humanShortHours, "humanShortHours", DefaultShortHours);
        Scribe_Values.Look(ref humanShortWood, "humanShortWood", DefaultShortWood);
        Scribe_Values.Look(ref animalShortHours, "animalShortHours", DefaultShortHours);
        Scribe_Values.Look(ref animalShortWood, "animalShortWood", DefaultShortWood);
    }
}

public class BodyBurningPitMod : Mod
{
    public static PitSettings Settings { get; private set; }

    private Vector2 scroll;
    private float viewHeight = 600f;

    public BodyBurningPitMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<PitSettings>();
    }

    public override string SettingsCategory() => "Body Burning Pit";

    public override void DoSettingsWindowContents(Rect inRect)
    {
        Rect view = new Rect(0f, 0f, inRect.width - 20f, viewHeight);
        Widgets.BeginScrollView(inRect, ref scroll, view);
        Listing_Standard list = new Listing_Standard();
        list.Begin(new Rect(0f, 0f, view.width, 2000f));

        list.CheckboxLabeled("BBP_SettingsCrisp".Translate(), ref Settings.burnToCrisp, "BBP_SettingsCrispDesc".Translate());

        list.GapLine();
        list.Label("BBP_SettingsBuild".Translate());
        Row(list, "BBP_SettingsPitCost", ref Settings.pitCost, 5, 300);
        Row(list, "BBP_SettingsPyreCost", ref Settings.pyreCost, 5, 300);
        Row(list, "BBP_SettingsCellarCost", ref Settings.cellarCost, 5, 300);

        // The sliders edit the values for whichever way of burning is switched on.
        list.GapLine();
        list.Label("BBP_SettingsHuman".Translate());
        if (Settings.burnToCrisp)
        {
            Row(list, "BBP_SettingsWood", ref Settings.humanWood, 1, 100);
            Row(list, "BBP_SettingsHours", ref Settings.humanHours, 1, 48);
        }
        else
        {
            Row(list, "BBP_SettingsWood", ref Settings.humanShortWood, 1, 100);
            Row(list, "BBP_SettingsHours", ref Settings.humanShortHours, 1, 48);
        }

        list.GapLine();
        list.Label("BBP_SettingsAnimal".Translate());
        if (Settings.burnToCrisp)
        {
            Row(list, "BBP_SettingsWood", ref Settings.animalWood, 1, 100);
            Row(list, "BBP_SettingsHours", ref Settings.animalHours, 1, 48);
        }
        else
        {
            Row(list, "BBP_SettingsWood", ref Settings.animalShortWood, 1, 100);
            Row(list, "BBP_SettingsHours", ref Settings.animalShortHours, 1, 48);
        }

        // Skeletons can only be burned away when burning to a crisp.
        if (Settings.burnToCrisp)
        {
            list.GapLine();
            list.Label("BBP_SettingsSkeleton".Translate());
            Row(list, "BBP_SettingsWood", ref Settings.skeletonWood, 1, 100);
            Row(list, "BBP_SettingsHours", ref Settings.skeletonHours, 1, 48);
        }

        list.GapLine();
        list.Label("BBP_SettingsNote".Translate());
        if (list.ButtonText("BBP_SettingsReset".Translate(), null, 0.4f))
        {
            Settings.Reset();
        }

        viewHeight = list.CurHeight + 10f;
        list.End();
        Widgets.EndScrollView();
    }

    private static void Row(Listing_Standard list, string key, ref int value, int min, int max) =>
        value = Mathf.RoundToInt(list.SliderLabeled(key.Translate(value), value, min, max));

    public override void WriteSettings()
    {
        base.WriteSettings();
        BuildCosts.Apply();
    }
}

/// <summary>Copies the chosen build costs onto the building defs, at startup and when settings close.</summary>
[StaticConstructorOnStartup]
public static class BuildCosts
{
    static BuildCosts() => Apply();

    public static void Apply()
    {
        Set("BBP_BodyBurningPit", BodyBurningPitMod.Settings.pitCost);
        Set("BBP_VikingPyre", BodyBurningPitMod.Settings.pyreCost);
        Set("BBP_BoneCellar", BodyBurningPitMod.Settings.cellarCost);
        // The game remembers cost lists once worked out.
        CostListCalculator.Reset();
    }

    private static void Set(string defName, int cost)
    {
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
        if (def != null)
        {
            def.costStuffCount = cost;
        }
    }
}
