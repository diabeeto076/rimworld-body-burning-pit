using System;
using System.Reflection;
using Verse;

namespace BodyBurningPit;

/// <summary>
/// Drops a corpse's gear next to the pit using the game's own Corpse.Strip.
/// It is looked up by name because its optional parameters have changed between game
/// versions; this way the mod keeps working whichever form the game has.
/// </summary>
public static class CorpseStripper
{
    private static readonly MethodInfo StripMethod = FindStripMethod();

    private static MethodInfo FindStripMethod()
    {
        foreach (MethodInfo method in typeof(Corpse).GetMethods(BindingFlags.Instance | BindingFlags.Public))
        {
            if (method.Name == "Strip" && Array.TrueForAll(method.GetParameters(), p => p.IsOptional))
            {
                return method;
            }
        }
        return null;
    }

    public static void Strip(Corpse corpse)
    {
        if (StripMethod == null)
        {
            Log.WarningOnce("[Body Burning Pit] Could not find Corpse.Strip; gear will burn with the body.", 81726354);
            return;
        }
        ParameterInfo[] parameters = StripMethod.GetParameters();
        object[] args = new object[parameters.Length];
        for (int i = 0; i < args.Length; i++)
        {
            args[i] = parameters[i].DefaultValue;
        }
        StripMethod.Invoke(corpse, args);
    }
}
