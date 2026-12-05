using System;
using System.Collections.Generic;
using System.Text;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Инструменты режима бога — гизмо на самих объектах (проходной постфикс Thing.GetGizmos, Patch_ThingGizmos):
/// срок кокона и вылупление, замеры света, атак, шанса попадания и боевых статов, случайная черта
/// Animal Traits System и доля люменлиска среди диких животных. Применение способностей без
/// дрессировки — гизмо способностей (Ability_Lumenlisk). Пунктов в меню действий разработчика у мода нет.
/// </summary>
public static class LumenliskDevTools
{
    private const string Prefix = "DEV: Lumenlisk: ";

    private const int SixHours = 15000;

    // Эффекты импульса на пешках: «дезориентирован» — врагам, «озарение» — союзникам.
    private static readonly HediffDef[] PulseEffects = { Lumenlisk_DefOf.Lumenlisk_Disoriented, Lumenlisk_DefOf.Lumenlisk_Illuminated };

    public static bool GodMode => Prefs.DevMode && DebugSettings.ShowDevGizmos;

    public static IEnumerable<Gizmo> GizmosFor(Thing thing)
    {
        if (!GodMode || !thing.Spawned)
        {
            yield break;
        }
        if (thing is Building_LumenliskCocoon cocoon)
        {
            yield return Button("DEV: cocoon -1 day", () => cocoon.ShiftHatchTick(-GenDate.TicksPerDay));
            yield return Button("DEV: cocoon -6 hours", () => cocoon.ShiftHatchTick(-SixHours));
            yield return Button("DEV: cocoon +1 day", () => cocoon.ShiftHatchTick(GenDate.TicksPerDay));
            yield return Button("DEV: cocoon hatches now", cocoon.Hatch);
            yield return Button("DEV: all cocoons -1 day", () => ForEachCocoon(other => other.ShiftHatchTick(-GenDate.TicksPerDay)));
            yield return Button("DEV: all cocoons hatches now", () => ForEachCocoon(other => other.Hatch()));
            yield return Button(Prefix + "glow here", () => PrintGlow(thing.Position, thing.Map));
            yield break;
        }
        if (thing is Pawn pawn)
        {
            yield return Button(Prefix + "melee verbs", () => PrintMeleeVerbs(pawn));
            yield return Button(Prefix + "combat stats", () => PrintCombatStats(pawn));
            if (FirstRangedVerb(pawn) != null)
            {
                yield return Button(Prefix + "shot report", () => StartShotReport(pawn));
            }
            if (pawn.RaceProps.Animal && AnimalTraitsCompat.Loaded)
            {
                yield return Button(Prefix + "random animal trait", () => GiveRandomAnimalTrait(pawn));
            }
            if (CompLumenlisk.IsLumenlisk(pawn.def))
            {
                yield return Button(Prefix + "spawn share", () => PrintSpawnShare(pawn.Map));
            }
            yield break;
        }
        if (thing.Stuff == Lumenlisk_DefOf.Lumenlisk_Leather || thing.def == Lumenlisk_DefOf.Lumenlisk_Leather)
        {
            yield return Button(Prefix + "glow here", () => PrintGlow(thing.Position, thing.Map));
        }
    }

    // Применяет способность без дрессировки и кулдауна — гизмо Ability_Lumenlisk.
    public static void Cast(Pawn pawn, AbilityDef abilityDef)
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

    private static Command_Action Button(string label, Action action)
    {
        return new Command_Action
        {
            defaultLabel = label,
            action = () => Safely(action)
        };
    }

    // Ошибка инструмента не должна ронять отрисовку гизмо.
    private static void Safely(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            Log.Error($"[Lumenlisk] dev tool failed: {exception}");
        }
    }

    // Кокон исчезает при вылуплении, поэтому список копируется.
    private static void ForEachCocoon(Action<Building_LumenliskCocoon> action)
    {
        List<Thing> cocoons = new List<Thing>(Find.CurrentMap.listerThings.ThingsOfDef(Lumenlisk_DefOf.Lumenlisk_Cocoon));
        for (int i = 0; i < cocoons.Count; i++)
        {
            action((Building_LumenliskCocoon)cocoons[i]);
        }
    }

    // Доля люменлиска среди зверей, которые игра пускает на эту карту в этом сезоне.
    private static void PrintSpawnShare(Map map)
    {
        BiomeDef biome = map.Biome;
        float total = 0f;
        float own = 0f;
        int acceptable = 0;
        foreach (PawnKindDef kind in biome.AllWildAnimals)
        {
            if (!map.mapTemperature.SeasonAcceptableFor(kind.race))
            {
                continue;
            }
            float weight = biome.CommonalityOfAnimal(kind) / kind.wildGroupSize.Average;
            total += weight;
            acceptable++;
            if (CompLumenlisk.IsLumenlisk(kind.race))
            {
                own = weight;
            }
        }
        // В чужом биоме доля всегда ноль — говорить об этом прямо, а не оставлять читающему догадываться.
        bool livesHere = false;
        List<AnimalBiomeRecord> wildBiomes = Lumenlisk_DefOf.Lumenlisk.race.wildBiomes;
        for (int i = 0; i < wildBiomes.Count; i++)
        {
            if (wildBiomes[i].biome == biome)
            {
                livesHere = true;
                break;
            }
        }
        string note = livesHere ? "" : " — the lumenlisk does not live in this biome";
        Log.Message($"[Lumenlisk] spawn share in {biome.defName}: setting {WildSpawnShare.CurrentShare:P1}, effective {(total > 0f ? own / total : 0f):P2} ({acceptable} animal kinds acceptable in this season){note}");
    }

    // Свет клетки и её окружения без неба — так видно вклад источников, а не дневного света.
    // Область 7×7: хватает для света зверя, кокона и вещей (радиус 3) и почти для усиленного (радиус 5).
    // Сетка света пересчитывается покадрово, поэтому перед замером обновляется принудительно —
    // иначе без отрисовки (удалённый прогон) соседние клетки показывают старые значения.
    private static void PrintGlow(IntVec3 cell, Map map)
    {
        const int Radius = 3;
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

    // Отчёт по выбранным вместе со стрелком целям; если стрелок выбран один — клетку выбирает клик по карте.
    private static void StartShotReport(Pawn shooter)
    {
        bool reported = false;
        IReadOnlyList<object> selected = Find.Selector.SelectedObjectsListForReading;
        for (int i = 0; i < selected.Count; i++)
        {
            if (selected[i] is Thing { Spawned: true } target && target != shooter)
            {
                PrintShotReport(shooter, target.Position);
                reported = true;
            }
        }
        if (!reported)
        {
            Find.Targeter.BeginTargeting(TargetingParameters.ForCell(), (LocalTargetInfo target) => PrintShotReport(shooter, target.Cell));
        }
    }

    // Проверка эффектов в стрельбе: шанс попадания стрелка по клетке — без эффекта, с «озарением» и
    // с «дезориентирован». Так видно, что «озарение» снимает ровно штрафы дыма и погоды, а
    // «дезориентирован» режет шанс на 30 %.
    private static void PrintShotReport(Pawn shooter, IntVec3 target)
    {
        if (IncapableOfViolence(shooter))
        {
            return;
        }
        // Глаголы пешки лежат в разных списках: оружие, одежда с глаголами и собственные (импланты).
        Verb? verb = FirstRangedVerb(shooter);
        if (verb == null)
        {
            Messages.Message("The pawn has no ranged attack.", MessageTypeDefOf.RejectInput, false);
            return;
        }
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

    private static Verb? FirstRangedVerb(Pawn pawn)
    {
        Verb? verb = FirstRangedVerb(pawn.equipment?.AllEquipmentVerbs)
            ?? FirstRangedVerb(pawn.apparel?.AllApparelVerbs)
            ?? FirstRangedVerb(pawn.verbTracker.AllVerbs);
        return verb;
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
}
