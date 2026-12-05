using System;
using System.Collections.Generic;
using System.Text;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Инструменты режима разработчика, категория «Lumenlisk»: ускорить или закончить рост кокона,
/// свернуть зверя в кокон мимо условий, применить способности без дрессировки, прочитать свет клетки,
/// атаки зверя, шанс попадания и боевые статы.
/// Версии «all cocoons…» действуют сразу на все коконы карты.
/// </summary>
public static class DebugActions_Lumenlisk
{
    [DebugAction("Lumenlisk", "Lumenlisk: cocoon -1 day", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void CocoonMinusDay()
    {
        ForEachCocoonAt(UI.MouseCell(), delegate(Building_LumenliskCocoon cocoon)
        {
            cocoon.ShiftHatchTick(-GenDate.TicksPerDay);
        });
    }

    [DebugAction("Lumenlisk", "Lumenlisk: cocoon +1 day", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void CocoonPlusDay()
    {
        ForEachCocoonAt(UI.MouseCell(), delegate(Building_LumenliskCocoon cocoon)
        {
            cocoon.ShiftHatchTick(GenDate.TicksPerDay);
        });
    }

    [DebugAction("Lumenlisk", "Lumenlisk: cocoon hatches now", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void CocoonHatchNow()
    {
        ForEachCocoonAt(UI.MouseCell(), delegate(Building_LumenliskCocoon cocoon)
        {
            cocoon.Hatch();
        });
    }

    [DebugAction("Lumenlisk", "Lumenlisk: form cocoon now", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void FormCocoonNow(Pawn pawn)
    {
        pawn.TryGetComp<CompLumenlisk>()?.FormCocoon();
    }

    [DebugAction("Lumenlisk", "Lumenlisk: cast disorientation now", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void CastDisorientationNow(Pawn pawn)
    {
        Cast(pawn, Lumenlisk_DefOf.Lumenlisk_Disorientation);
    }

    [DebugAction("Lumenlisk", "Lumenlisk: start vitality light now", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void CastVitalityLightNow(Pawn pawn)
    {
        Cast(pawn, Lumenlisk_DefOf.Lumenlisk_VitalityLight);
    }

    [DebugAction("Lumenlisk", "Lumenlisk: all cocoons -1 day", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void AllCocoonsMinusDay()
    {
        int count = 0;
        List<Thing> cocoons = AllCocoons();
        for (int i = 0; i < cocoons.Count; i++)
        {
            ((Building_LumenliskCocoon)cocoons[i]).ShiftHatchTick(-GenDate.TicksPerDay);
            count++;
        }
        Report("Lumenlisk: cocoon -1 day", count);
    }

    [DebugAction("Lumenlisk", "Lumenlisk: all cocoons hatches now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void AllCocoonsHatchNow()
    {
        List<Thing> cocoons = AllCocoons();
        for (int i = 0; i < cocoons.Count; i++)
        {
            ((Building_LumenliskCocoon)cocoons[i]).Hatch();
        }
        Report("Lumenlisk: cocoon hatches now", cocoons.Count);
    }

    // Свет клетки и её окружения без неба — так видно вклад источников, а не дневного света.
    // Область 7×7: хватает для обычного света зверя (радиус 3) и почти для усиленного (радиус 5).
    // Сетка света пересчитывается покадрово, поэтому перед замером обновляется принудительно —
    // иначе без отрисовки (удалённый прогон) соседние клетки показывают старые значения.
    [DebugAction("Lumenlisk", "Lumenlisk: print cell glow", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void PrintCellGlow()
    {
        const int Radius = 3;
        IntVec3 cell = UI.MouseCell();
        Map map = Find.CurrentMap;
        GlowGrid glow = map.glowGrid;
        glow.GlowGridUpdate_First();
        List<string> rows = new List<string>();
        for (int dz = Radius; dz >= -Radius; dz--)
        {
            List<string> values = new List<string>();
            for (int dx = -Radius; dx <= Radius; dx++)
            {
                IntVec3 c = cell + new IntVec3(dx, 0, dz);
                values.Add(c.InBounds(map) ? glow.GroundGlowAt(c, false, true).ToString("F2") : "--");
            }
            rows.Add(string.Join(" ", values));
        }
        List<string> things = new List<string>();
        List<Thing> cellThings = cell.GetThingList(map);
        for (int i = 0; i < cellThings.Count; i++)
        {
            Thing thing = cellThings[i];
            things.Add(thing.Stuff != null ? $"{thing.def.defName}[{thing.Stuff.defName}]" : thing.def.defName);
        }
        Log.Message($"[Lumenlisk] glow at {cell} (north on top, sky ignored):\n{string.Join("\n", rows)}\nThings: {string.Join(", ", things)}\nWith sky: {glow.GroundGlowAt(cell):F2}; color {glow.VisualGlowAt(cell)}");
    }

    // Почему зверь может или не может драться: части тела с группами и доступность каждого глагола.
    [DebugAction("Lumenlisk", "Lumenlisk: print melee verbs", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void PrintMeleeVerbs(Pawn pawn)
    {
        HediffSet hediffSet = pawn.health.hediffSet;
        HashSet<BodyPartRecord> present = new HashSet<BodyPartRecord>(hediffSet.GetNotMissingParts());
        LifeStageDef lifeStage = pawn.ageTracker.CurLifeStage;
        StringBuilder text = new StringBuilder();
        text.AppendLine($"[Lumenlisk] {pawn}; life stage {lifeStage.defName}, melee damage x{lifeStage.meleeDamageFactor}, stat x{pawn.GetStatValue(StatDefOf.MeleeDamageFactor)}");
        List<BodyPartRecord> parts = pawn.RaceProps.body.AllParts;
        for (int i = 0; i < parts.Count; i++)
        {
            BodyPartRecord part = parts[i];
            List<string> groups = new List<string>();
            for (int j = 0; j < part.groups.Count; j++)
            {
                groups.Add(part.groups[j].defName);
            }
            text.AppendLine($"  part {part.def.defName} [{string.Join(", ", groups)}]: health {hediffSet.GetPartHealth(part)}/{part.def.GetMaxHealth(pawn)}, present: {present.Contains(part)}");
        }
        List<Verb> verbs = pawn.verbTracker.AllVerbs;
        for (int i = 0; i < verbs.Count; i++)
        {
            Verb verb = verbs[i];
            text.AppendLine($"  verb {verb.GetType().Name} '{verb.verbProps.label}', tool {verb.tool?.id}, group {verb.verbProps.AdjustedLinkedBodyPartsGroup(verb.tool)?.defName}: melee {verb.IsMeleeAttack}, available {verb.Available()}, usable {verb.IsStillUsableBy(pawn)}, damage factor {verb.verbProps.GetDamageFactorFor(verb, pawn):F2}");
        }
        Log.Message(text.ToString());
    }

    // Эффекты импульса на пешках: «дезориентирован» — врагам, «озарение» — союзникам.
    private static readonly HediffDef[] PulseEffects = { Lumenlisk_DefOf.Lumenlisk_Disoriented, Lumenlisk_DefOf.Lumenlisk_Illuminated };

    // Проверка эффектов в стрельбе: шанс попадания выбранного стрелка по клетке под курсором —
    // без эффекта, с «озарением» и с «дезориентирован». Так видно, что «озарение» снимает ровно
    // штрафы дыма и погоды, а «дезориентирован» режет шанс на 30 %.
    [DebugAction("Lumenlisk", "Lumenlisk: print shot report", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void PrintShotReport()
    {
        Pawn? shooter = Find.Selector.SingleSelectedThing as Pawn;
        if (shooter == null || !shooter.Spawned)
        {
            Messages.Message("Select a spawned pawn first.", MessageTypeDefOf.RejectInput, false);
            return;
        }
        if (IncapableOfViolence(shooter))
        {
            return;
        }
        // Глаголы пешки лежат в разных списках: оружие, одежда с глаголами и собственные (импланты).
        Verb? verb = FirstRangedVerb(shooter.equipment?.AllEquipmentVerbs)
            ?? FirstRangedVerb(shooter.apparel?.AllApparelVerbs)
            ?? FirstRangedVerb(shooter.verbTracker.AllVerbs);
        if (verb == null)
        {
            Messages.Message("The pawn has no ranged attack.", MessageTypeDefOf.RejectInput, false);
            return;
        }
        IntVec3 target = UI.MouseCell();
        StringBuilder text = new StringBuilder();
        text.AppendLine($"[Lumenlisk] shot report: {shooter}, {verb.verbProps.label}, target {target}, distance {shooter.Position.DistanceTo(target):F1}");
        WithoutHediffs(shooter, PulseEffects, delegate
        {
            BodyPartRecord? part = LumenliskBuffPart.For(shooter);
            text.AppendLine($"  buff goes on: {(part != null ? part.Label : "whole body")}");
            text.AppendLine(DescribeShot(shooter, verb, target, "without effects"));
            WithHediff(shooter, Lumenlisk_DefOf.Lumenlisk_Illuminated, delegate
            {
                text.AppendLine(DescribeShot(shooter, verb, target, "with illumination"));
            });
            WithHediff(shooter, Lumenlisk_DefOf.Lumenlisk_Disoriented, delegate
            {
                text.AppendLine(DescribeShot(shooter, verb, target, "with disorientation"));
            });
        });
        Log.Message(text.ToString());
    }

    private static Verb? FirstRangedVerb(IEnumerable<Verb>? verbs)
    {
        if (verbs == null)
        {
            return null;
        }
        foreach (Verb candidate in verbs)
        {
            if (candidate is Verb_LaunchProjectile projectile)
            {
                return projectile;
            }
        }
        return null;
    }

    private static string DescribeShot(Pawn shooter, Verb verb, IntVec3 target, string state)
    {
        ShotReport report = ShotReport.HitReportFor(shooter, verb, target);
        return $"  {state}: hit chance {report.AimOnTargetChance:P1}, weather x{Patch_ShotReport.FactorFromWeather(ref report):F2}, smoke x{Patch_ShotReport.FactorFromCoveringGas(ref report):F2}\n{report.GetTextReadout()}";
    }

    // Как эффекты импульса меняют статы пешки: без эффекта, с «дезориентирован», с «озарением».
    // Статы точности игра считает из «очков» навыка через кривую, поэтому эффект задан множителями
    // готового шанса — и проверять надо итоговые числа.
    [DebugAction("Lumenlisk", "Lumenlisk: print combat stats", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void PrintCombatStats(Pawn pawn)
    {
        if (IncapableOfViolence(pawn))
        {
            return;
        }
        StatDef[] stats =
        {
            StatDefOf.ShootingAccuracyFactor_Touch, StatDefOf.ShootingAccuracyFactor_Short,
            StatDefOf.ShootingAccuracyFactor_Medium, StatDefOf.ShootingAccuracyFactor_Long,
            StatDefOf.MeleeHitChance, StatDefOf.MoveSpeed
        };
        float[,] values = new float[PulseEffects.Length + 1, stats.Length];
        WithoutHediffs(pawn, PulseEffects, delegate
        {
            for (int i = 0; i < stats.Length; i++)
            {
                values[0, i] = pawn.GetStatValue(stats[i]);
            }
            for (int j = 0; j < PulseEffects.Length; j++)
            {
                int row = j + 1;
                WithHediff(pawn, PulseEffects[j], delegate
                {
                    for (int i = 0; i < stats.Length; i++)
                    {
                        values[row, i] = pawn.GetStatValue(stats[i]);
                    }
                });
            }
        });
        StringBuilder text = new StringBuilder();
        text.AppendLine($"[Lumenlisk] combat stats: {pawn}");
        text.AppendLine($"  {"stat",-34} {"base",8} {"disoriented",13} {"illuminated",12}");
        for (int i = 0; i < stats.Length; i++)
        {
            text.AppendLine($"  {stats[i].defName,-34} {values[0, i],8:F2} {values[1, i],13:F2} {values[2, i],12:F2}");
        }
        Log.Message(text.ToString());
    }

    // Пешке, неспособной к насилию, игра не считает шанс попадания и в режиме разработчика пишет
    // в лог ошибку «disabled stat» — замер для неё отменяется с сообщением.
    private static bool IncapableOfViolence(Pawn pawn)
    {
        if (!pawn.WorkTagIsDisabled(WorkTags.Violent))
        {
            return false;
        }
        Messages.Message("The pawn is incapable of violence.", MessageTypeDefOf.RejectInput, false);
        return true;
    }

    // Выполняет действие без эффектов импульса: уже наложенные снимаются на время и возвращаются после,
    // иначе множители сложились бы.
    private static void WithoutHediffs(Pawn pawn, HediffDef[] hediffDefs, Action action)
    {
        Hediff?[] worn = new Hediff?[hediffDefs.Length];
        for (int i = 0; i < hediffDefs.Length; i++)
        {
            worn[i] = pawn.health.hediffSet.GetFirstHediffOfDef(hediffDefs[i]);
            if (worn[i] != null)
            {
                pawn.health.RemoveHediff(worn[i]);
            }
        }
        action();
        for (int i = 0; i < worn.Length; i++)
        {
            Hediff? hediff = worn[i];
            if (hediff != null)
            {
                pawn.health.AddHediff(hediff, hediff.Part);
            }
        }
    }

    // Выполняет действие с эффектом, наложенным так же, как это делает импульс.
    private static void WithHediff(Pawn pawn, HediffDef hediffDef, Action action)
    {
        Hediff hediff = HediffMaker.MakeHediff(hediffDef, pawn);
        pawn.health.AddHediff(hediff, hediffDef.isBad ? null : LumenliskBuffPart.For(pawn));
        action();
        pawn.health.RemoveHediff(hediff);
    }


    // Для проверки с Animal Traits System: выдаёт зверю случайную черту этого мода, чтобы увидеть
    // наследование черт через кокон.
    [DebugAction("Lumenlisk", "Lumenlisk: give random animal trait", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void GiveRandomAnimalTrait(Pawn pawn)
    {
        List<HediffDef> traits = new List<HediffDef>();
        List<HediffDef> defs = DefDatabase<HediffDef>.AllDefsListForReading;
        for (int i = 0; i < defs.Count; i++)
        {
            HediffDef def = defs[i];
            if (def.defName.StartsWith("AnimalTrait_") && def.defName != "AnimalTrait_Common" && !pawn.health.hediffSet.HasHediff(def))
            {
                traits.Add(def);
            }
        }
        if (traits.Count == 0)
        {
            Messages.Message("No animal traits found.", MessageTypeDefOf.RejectInput, false);
            return;
        }
        HediffDef trait = traits.RandomElement();
        pawn.health.AddHediff(trait, null);
        Log.Message($"[Lumenlisk] {pawn} got {trait.defName} ({trait.LabelCap})");
    }

    private static void Cast(Pawn pawn, AbilityDef abilityDef)
    {
        try
        {
            LocalTargetInfo target = pawn;
            pawn.abilities.GetAbility(abilityDef)?.Activate(target, target);
        }
        catch (Exception exception)
        {
            Log.Warning($"[Lumenlisk] {abilityDef.defName}: {exception}");
        }
    }

    private static void ForEachCocoonAt(IntVec3 cell, Action<Building_LumenliskCocoon> action)
    {
        // Действие удаляет кокон из списка вещей клетки, поэтому сначала список копируется.
        List<Building_LumenliskCocoon> cocoons = new List<Building_LumenliskCocoon>();
        List<Thing> things = cell.GetThingList(Find.CurrentMap);
        for (int i = 0; i < things.Count; i++)
        {
            if (things[i] is Building_LumenliskCocoon cocoon)
            {
                cocoons.Add(cocoon);
            }
        }
        for (int j = 0; j < cocoons.Count; j++)
        {
            action(cocoons[j]);
        }
        Report("Lumenlisk: cocoon here", cocoons.Count);
    }

    private static List<Thing> AllCocoons()
    {
        return new List<Thing>(Find.CurrentMap.listerThings.ThingsOfDef(Lumenlisk_DefOf.Lumenlisk_Cocoon));
    }

    private static void Report(string label, int count)
    {
        Log.Message($"[Lumenlisk] {label}: {count} cocoon(s)");
        if (count == 0)
        {
            Messages.Message("No lumenlisk cocoon here.", MessageTypeDefOf.RejectInput, false);
        }
    }
}
