using HarmonyLib;
using Verse;

namespace Lumenlisk;

[StaticConstructorOnStartup]
public static class Lumenlisk_HarmonyInit
{
    static Lumenlisk_HarmonyInit()
    {
        var harmony = new Harmony("vesilya.lumenlisk");
        harmony.PatchAll(typeof(Lumenlisk_HarmonyInit).Assembly);
    }
}
