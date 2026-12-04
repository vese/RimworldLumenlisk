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
    // Свет вещей слабее света зверя: радиус 2 клетки, около 50% в клетке вещи (потолок игры) и 24%
    // в соседних по прямой. Цвет в пять раз ярче прежнего (14, 30, 35) при радиусе 1: те 20% в одной
    // клетке на тёмном полу были почти неразличимы. Расчёт — в Specs/glow.md.
    private const float LeatherGlowRadius = 2f;

    private static readonly ColorInt LeatherGlowColor = new ColorInt(70, 150, 175, 0);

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
