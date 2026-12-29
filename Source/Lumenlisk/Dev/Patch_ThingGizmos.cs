using System.Collections.Generic;
using HarmonyLib;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Добавляет инструменты режима бога (LumenliskDevTools) к гизмо любой вещи — пешки, кокона, вещи
/// из люмчешуи. Thing.GetGizmos — итератор: для таких методов Harmony поддерживает «проходной»
/// постфикс — параметр того же типа, что возвращаемое значение, получает перечисление игры,
/// а возвращённое перечисление его заменяет. Pawn и ThingWithComps переопределяют GetGizmos,
/// но вызывают base.GetGizmos(), поэтому постфикс достаётся и им.
/// Итератор-обёртка создаётся при каждом вызове GetGizmos — это цена способа; вне режима бога мод
/// ничего не добавляет и новых объектов не создаёт (LumenliskDevTools.GetGizmosFor).
/// </summary>
[HarmonyPatch(typeof(Thing), nameof(Thing.GetGizmos))]
public static class Patch_ThingGizmos
{
    // Сначала гизмо игры, затем гизмо мода.
    private static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> values, Thing __instance)
    {
        foreach (Gizmo gizmo in values)
        {
            yield return gizmo;
        }
        foreach (Gizmo gizmo in LumenliskDevTools.GetGizmosFor(__instance))
        {
            yield return gizmo;
        }
    }
}
