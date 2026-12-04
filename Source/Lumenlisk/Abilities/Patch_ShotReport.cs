using HarmonyLib;
using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// «Эхолокация»: стрелок с этим эффектом не страдает от погоды и слепящего дыма.
/// Шансы попадания ShotReport считает лениво из этих полей, поэтому постфикс успевает до их чтения.
/// </summary>
[HarmonyPatch(typeof(ShotReport), nameof(ShotReport.HitReportFor))]
public static class Patch_ShotReport
{
    private static readonly AccessTools.StructFieldRef<ShotReport, float> FactorFromWeather = AccessTools.StructFieldRefAccess<ShotReport, float>("factorFromWeather");

    private static readonly AccessTools.StructFieldRef<ShotReport, float> FactorFromCoveringGas = AccessTools.StructFieldRefAccess<ShotReport, float>("factorFromCoveringGas");

    public static void Postfix(Thing caster, ref ShotReport __result)
    {
        if (caster is Pawn { Dead: false } pawn && pawn.health.hediffSet.HasHediff(Lumenlisk_DefOf.Lumenlisk_Echolocation))
        {
            FactorFromWeather(ref __result) = 1f;
            FactorFromCoveringGas(ref __result) = 1f;
        }
    }
}
