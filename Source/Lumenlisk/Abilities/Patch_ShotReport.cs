using HarmonyLib;
using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// «Озарение»: стрелок с этим эффектом не страдает от погоды и слепящего дыма — ванильные множители
/// шанса попадания `factorFromWeather` и `factorFromCoveringGas` становятся равными 1. Так же работает
/// компонент уникального оружия `CompUniqueWeapon.IgnoreAccuracyMaluses`. Темнота, укрытия и
/// дистанция — другие множители, их постфикс не трогает.
/// Шансы попадания ShotReport считает лениво из этих полей, поэтому постфикс успевает до их чтения.
/// </summary>
[HarmonyPatch(typeof(ShotReport), nameof(ShotReport.HitReportFor))]
public static class Patch_ShotReport
{
    // Инструмент разработчика «print shot report» читает те же поля, чтобы показать числа.
    internal static readonly AccessTools.StructFieldRef<ShotReport, float> FactorFromWeather = AccessTools.StructFieldRefAccess<ShotReport, float>("factorFromWeather");

    internal static readonly AccessTools.StructFieldRef<ShotReport, float> FactorFromCoveringGas = AccessTools.StructFieldRefAccess<ShotReport, float>("factorFromCoveringGas");

    public static void Postfix(Thing caster, ref ShotReport __result)
    {
        if (caster is Pawn { Dead: false } pawn && pawn.health.hediffSet.HasHediff(Lumenlisk_DefOf.Lumenlisk_Illuminated))
        {
            FactorFromWeather(ref __result) = 1f;
            FactorFromCoveringGas(ref __result) = 1f;
        }
    }
}
