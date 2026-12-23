using Verse;

namespace BodyBurningPit;

/// <summary>A normal glower that only lights up while a body is burning.</summary>
public class CompGlowerWhileBurning : CompGlower
{
    protected override bool ShouldBeLitNow =>
        base.ShouldBeLitNow && (parent.GetComp<CompBodyBurner>()?.Burning ?? false);
}
