using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Мягкая интеграция с Animal Traits System (luved.animaltraits): детёныши из кокона получают черты
/// по его правилам. Мод откладывает новорождённых до обычных родов (Hediff_Pregnant.DoBirthSpawn),
/// а кокон родами не является — без этой прослойки детёныши остались бы без черт и висели бы в его
/// очереди до чужих родов. Обращение — только reflection по имени класса: сборки мода у нас нет.
/// </summary>
public static class AnimalTraitsCompat
{
    private const string SystemTypeName = "AnimalTraitExtension.AnimalTraitAssignmentSystem";

    private const string NotificationsTypeName = "AnimalTraitExtension.AnimalTraitNotifications";

    private const string TraitPrefix = "AnimalTrait_";

    private const string MarkerTrait = "AnimalTrait_Common";

    private static readonly Type? AssignmentSystem = AccessTools.TypeByName(SystemTypeName);

    private static readonly MethodInfo? TryAssign = AssignmentSystem?.GetMethod("TryAssignTraitToAnimal", BindingFlags.Public | BindingFlags.Static);

    private static readonly MethodInfo? Notify = AccessTools.TypeByName(NotificationsTypeName)?.GetMethod("NotifyIfNeeded", BindingFlags.Public | BindingFlags.Static);

    private static readonly FieldInfo? PendingNewborns = AssignmentSystem?.GetField("PendingNewborns", BindingFlags.Public | BindingFlags.Static);

    private static bool warned;

    public static bool Loaded => TryAssign != null && PendingNewborns != null;

    // Черты родителя: то, что мод мог бы унаследовать. Кокон хранит их до вылупления.
    public static List<HediffDef> GetTraitDefs(Pawn pawn)
    {
        List<HediffDef> traits = new List<HediffDef>();
        if (!Loaded || pawn.health?.hediffSet?.hediffs == null)
        {
            return traits;
        }
        for (int i = 0; i < pawn.health.hediffSet.hediffs.Count; i++)
        {
            HediffDef def = pawn.health.hediffSet.hediffs[i].def;
            if (def.defName.StartsWith(TraitPrefix) && def.defName != MarkerTrait && !traits.Contains(def))
            {
                traits.Add(def);
            }
        }
        return traits;
    }

    // Вызывается после того, как детёныш появился на карте.
    public static void AssignTraits(Pawn hatchling, List<HediffDef> parentTraits)
    {
        if (!Loaded)
        {
            return;
        }
        try
        {
            RemoveFromNewbornQueue(hatchling);
            // Сам родитель к этому моменту растворился, поэтому наследование идёт через «носителя» —
            // пустую пешку с его чертами, переданную моду как мать.
            Pawn? carrier = null;
            if (parentTraits.Count > 0)
            {
                carrier = MakeCarrier(hatchling.def, parentTraits);
            }
            object?[] arguments = { hatchling, carrier, null };
            TryAssign!.Invoke(null, arguments!);
            Notify?.Invoke(null, new object[] { hatchling, true });
        }
        catch (Exception exception)
        {
            WarnOnce(exception);
        }
    }

    private static void RemoveFromNewbornQueue(Pawn hatchling)
    {
        if (PendingNewborns?.GetValue(null) is ICollection<int> queue)
        {
            queue.Remove(hatchling.thingIDNumber);
        }
    }

    // Пешка в том состоянии, в каком её оставляет ThingMaker.MakeThing + CreateInitialComponents:
    // без тела и возраста, но с хедиффами и связями — моду при наследовании нужно только это.
    private static Pawn? MakeCarrier(ThingDef race, List<HediffDef> traits)
    {
        try
        {
            Pawn carrier = (Pawn)ThingMaker.MakeThing(race);
            carrier.kindDef = race.race.AnyPawnKind;
            PawnComponentsUtility.CreateInitialComponents(carrier);
            for (int i = 0; i < traits.Count; i++)
            {
                carrier.health.AddHediff(HediffMaker.MakeHediff(traits[i], carrier));
            }
            return carrier;
        }
        catch (Exception exception)
        {
            // Наследование не удалось — детёныш всё равно получит случайные черты.
            WarnOnce(exception);
            return null;
        }
    }

    private static void WarnOnce(Exception exception)
    {
        if (!warned)
        {
            warned = true;
            Log.Warning($"[Lumenlisk] Animal Traits System: не удалось назначить черты детёнышу из кокона — {exception.GetType().Name}: {exception.Message}");
        }
    }
}
