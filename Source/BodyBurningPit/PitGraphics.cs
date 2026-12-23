using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace BodyBurningPit;

/// <summary>Overlay graphics for one building in one orientation.</summary>
public class OverlaySet
{
    public const int FireFrames = 4;

    public readonly Graphic Wood;
    public readonly Graphic Body;
    public readonly Graphic BodyCharred;
    public readonly Graphic[] Fire;
    public readonly Graphic[] FireBehind;

    private readonly string folder;
    private readonly string suffix;
    private readonly float size;

    public OverlaySet(CompProperties_BodyBurner props, bool vertical)
    {
        folder = props.overlayFolder;
        suffix = !props.rotatedOverlays ? "" : vertical ? "V" : "H";
        size = props.overlaySize;

        Wood = Load("Wood", ShaderDatabase.Cutout);
        Body = Load("Body", ShaderDatabase.Cutout);
        BodyCharred = Load("BodyCharred", ShaderDatabase.Cutout);
        Fire = LoadFire(props.fireBehind ? "FireFront" : "Fire");
        FireBehind = props.fireBehind ? LoadFire("FireBack") : null;
    }

    private Graphic[] LoadFire(string name)
    {
        Graphic[] frames = new Graphic[FireFrames];
        for (int i = 0; i < FireFrames; i++)
        {
            frames[i] = Load(name + (char)('A' + i), ShaderDatabase.TransparentPostLight);
        }
        return frames;
    }

    private Graphic Load(string name, Shader shader) =>
        GraphicDatabase.Get<Graphic_Single>(folder + name + suffix, shader, new Vector2(size, size), Color.white);
}

[StaticConstructorOnStartup]
public static class PitGraphics
{
    public static readonly Texture2D StripIcon =
        ContentFinder<Texture2D>.Get("UI/BodyBurningPit/StripBeforeBurning", true);

    private static readonly Dictionary<string, OverlaySet> Cache = new Dictionary<string, OverlaySet>();

    /// <summary>Loaded the first time a building is drawn, then reused.</summary>
    public static OverlaySet For(CompProperties_BodyBurner props, bool vertical)
    {
        string key = vertical ? props.overlayFolder + "|V" : props.overlayFolder;
        if (!Cache.TryGetValue(key, out OverlaySet set))
        {
            set = new OverlaySet(props, vertical);
            Cache[key] = set;
        }
        return set;
    }
}
