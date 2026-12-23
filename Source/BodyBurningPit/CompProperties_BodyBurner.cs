using Verse;

namespace BodyBurningPit;

/// <summary>Values that can be changed in the XML def. Burn time and wood use are in PitSettings.</summary>
public class CompProperties_BodyBurner : CompProperties
{
    /// <summary>Body size is clamped to this range, so rats aren't instant and thrumbos don't take a week.</summary>
    public float minBodySize = 0.25f;
    public float maxBodySize = 3f;

    /// <summary>Heat pushed into the room every second while burning, up to maxTemperature.</summary>
    public float heatPerSecond = 21f;
    public float maxTemperature = 28f;

    /// <summary>Looping sound while burning. Optional.</summary>
    public SoundDef soundBurning;

    /// <summary>Folder with the overlay textures (wood, body, fire).</summary>
    public string overlayFolder = "Things/Building/BodyBurningPit/";

    /// <summary>Size the overlays are drawn at, in cells. They are square and centred on the building.</summary>
    public float overlaySize = 2.3f;

    /// <summary>True if the overlays come in an H (horizontal) and V (vertical) version.</summary>
    public bool rotatedOverlays = false;

    /// <summary>True if there are extra flames drawn behind the wood and body.</summary>
    public bool fireBehind = false;

    /// <summary>How far down to draw the body when there is no wood to lie on, in cells.</summary>
    public float bodyDropWithoutWood = 0f;

    public CompProperties_BodyBurner()
    {
        compClass = typeof(CompBodyBurner);
    }
}
