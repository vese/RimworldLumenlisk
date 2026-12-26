using System;
using System.Collections.Generic;
using System.Text;
using LudeonTK;
using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Инструменты режима бога — гизмо на самих объектах (проходной постфикс Thing.GetGizmos, Patch_ThingGizmos):
/// срок кокона и вылупление, замер шанса попадания. Способности в режиме бога применяются обычными
/// гизмо способностей — у нетренированного зверя они и так работают. Пунктов в меню действий
/// разработчика у мода нет.
/// </summary>
public static class LumenliskDevTools
{
    private const string Prefix = "DEV: Lumenlisk: ";

    private const int SixHours = 15000;

    // Эффекты импульса на пешках: «дезориентирован» — врагам, «озарение» — союзникам.
    private static readonly HediffDef[] PulseEffects = { Lumenlisk_DefOf.Lumenlisk_Disoriented, Lumenlisk_DefOf.Lumenlisk_Illuminated };

    public static bool GodMode => Prefs.DevMode && DebugSettings.ShowDevGizmos;

    // Thing.GetGizmos вызывается у выделенной вещи каждый кадр, а итератор с yield создаёт объект при
    // каждом вызове. Вне режима бога возвращается общая пустая последовательность.
    private static readonly Gizmo[] NoGizmos = [];

    public static IEnumerable<Gizmo> GetGizmosFor(Thing thing)
    {
        return GodMode && thing.Spawned ? GetDevGizmos(thing) : NoGizmos;
    }

    private static IEnumerable<Gizmo> GetDevGizmos(Thing thing)
    {
        if (thing is Building_LumenliskCocoon cocoon)
        {
            yield return Button("DEV: cocoon -1 day", () => cocoon.ShiftHatchTick(-GenDate.TicksPerDay));
            yield return Button("DEV: cocoon -6 hours", () => cocoon.ShiftHatchTick(-SixHours));
            yield return Button("DEV: cocoon +1 day", () => cocoon.ShiftHatchTick(GenDate.TicksPerDay));
            yield return Button("DEV: cocoon hatches now", cocoon.Hatch);
            yield break;
        }
        if (thing is Pawn pawn && FirstRangedVerb(pawn) != null)
        {
            yield return Button(Prefix + "shot report", () => StartShotReport(pawn));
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
        try
        {
            action();
        }
        finally
        {
            for (int i = 0; i < worn.Length; i++)
            {
                Hediff? hediff = worn[i];
                if (hediff != null)
                {
                    pawn.health.AddHediff(hediff, hediff.Part);
                }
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
}
