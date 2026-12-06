using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Даёт свет всем вещам из люмчешуи: комп добавляется в уже созданную вещь, потому что набор компов дефа
/// общий для всех вариантов материала и не зависит от Stuff.
/// </summary>
[HarmonyPatch(typeof(ThingWithComps), nameof(ThingWithComps.InitializeComps))]
public static class Patch_LeatherGlower
{
    // Свет вещей такой же, как у зверя и кокона: радиус 3 клетки, цвет (60, 130, 150) — в клетке вещи
    // и вокруг до 50% (потолок игры). Прежний свет — радиус 2 — на тёмном полу был еле виден.
    // Расчёт — в Specs/glow.md.
    private const float LeatherGlowRadius = 3f;

    private static readonly ColorInt LeatherGlowColor = new ColorInt(60, 130, 150, 0);

    private static readonly AccessTools.FieldRef<ThingWithComps, List<ThingComp>> Comps = AccessTools.FieldRefAccess<ThingWithComps, List<ThingComp>>("comps");

    private static readonly AccessTools.FieldRef<ThingWithComps, Dictionary<Type, ThingComp[]>?> CompsByType = AccessTools.FieldRefAccess<ThingWithComps, Dictionary<Type, ThingComp[]>?>("compsByType");

    public static void Postfix(ThingWithComps __instance)
    {
        if (__instance.Stuff != Lumenlisk_DefOf.Lumenlisk_Leather && __instance.def != Lumenlisk_DefOf.Lumenlisk_Leather)
        {
            return;
        }
        List<ThingComp> comps = Comps(__instance) ?? new List<ThingComp>();
        for (int i = 0; i < comps.Count; i++)
        {
            if (comps[i] is CompGlower)
            {
                return;
            }
        }
        CompGlower glower = new CompGlower
        {
            parent = __instance
        };
        glower.Initialize(new CompProperties_Glower
        {
            glowRadius = LeatherGlowRadius,
            glowColor = LeatherGlowColor
        });
        comps.Add(glower);
        Comps(__instance) = comps;
        // Кэш по типам собран без нового компа.
        CompsByType(__instance) = null;
    }
}
