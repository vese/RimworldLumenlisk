using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Lumenlisk;

public class CompAbilityEffect_Pulse : CompAbilityEffect_WithDuration
{
    private new CompProperties_AbilityPulse Props => (CompProperties_AbilityPulse)props;

    public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
    {
        return Props.casterHediff != null && target.Pawn == parent.pawn || HediffFor(target.Pawn) != null;
    }

    public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
    {
        base.Apply(target, dest);
        if (Props.casterHediff != null)
        {
            AddOrReplace(parent.pawn, Props.casterHediff, Props.casterHediffTicks);
        }
        HediffDef? hediffDef = HediffFor(target.Pawn);
        if (hediffDef != null)
        {
            AddOrReplace(target.Pawn, hediffDef, GetDurationSeconds(target.Pawn).SecondsToTicks());
        }
    }

    // Не стакается: уже наложенный заменяется новым. Полезный эффект вешается на часть тела,
    // чтобы в карточке здоровья он не выглядел болезнью (LumenliskBuffPart).
    private static void AddOrReplace(Pawn pawn, HediffDef hediffDef, int ticks)
    {
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(hediffDef);
        if (existing != null)
        {
            pawn.health.RemoveHediff(existing);
        }
        Hediff hediff = HediffMaker.MakeHediff(hediffDef, pawn);
        hediff.TryGetComp<HediffComp_Disappears>().ticksToDisappear = ticks;
        pawn.health.AddHediff(hediff, hediffDef.isBad ? null : LumenliskBuffPart.For(pawn));
    }

    // Кольцо и вспышка расходятся от кастера даже без затронутых целей.
    public override void PostApplied(List<LocalTargetInfo> targets, Map map)
    {
        LumenliskEffects.CastPulse(parent.pawn, parent.def.EffectRadius, Props.ringFleck, Props.flashFleck, Props.sparkFleck, Props.moteFleck, Props.castSound);
    }

    // Союзник — пешка с фракцией, не враждебная зверю; мехов импульс не берёт. Правило общее
    // для импульса и ауры «Света живучести».
    public static bool IsAllyOf(Pawn caster, Pawn pawn)
    {
        return pawn != caster && pawn.Faction != null && caster.Faction != null
            && !caster.HostileTo(pawn) && !pawn.RaceProps.IsMechanoid;
    }

    private HediffDef? HediffFor(Pawn? pawn)
    {
        Pawn caster = parent.pawn;
        if (pawn == null || pawn == caster || pawn.RaceProps.IsMechanoid)
        {
            return null;
        }
        if (caster.Faction == null)
        {
            // Дикий зверь формально ни с кем не враждует: ему враг тот, кто напал на него или охотится на него.
            return caster.HostileTo(pawn) || caster.TryGetComp<CompLumenlisk>()?.TreatsAsEnemy(pawn) == true
                ? Props.hostileHediff
                : null;
        }
        return caster.HostileTo(pawn) ? Props.hostileHediff : IsAllyOf(caster, pawn) ? Props.allyHediff : null;
    }
}
