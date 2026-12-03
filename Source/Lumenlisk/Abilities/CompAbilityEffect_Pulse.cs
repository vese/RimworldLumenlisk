using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Lumenlisk;

public class CompAbilityEffect_Pulse : CompAbilityEffect_WithDuration
{
    private new CompProperties_AbilityPulse Props => (CompProperties_AbilityPulse)props;

    public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
    {
        return HediffFor(target.Pawn) != null;
    }

    public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
    {
        base.Apply(target, dest);
        Pawn pawn = target.Pawn;
        HediffDef? hediffDef = HediffFor(pawn);
        if (hediffDef == null)
        {
            return;
        }
        // Не стакается: уже наложенный заменяется новым.
        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(hediffDef);
        if (existing != null)
        {
            pawn.health.RemoveHediff(existing);
        }
        Hediff hediff = HediffMaker.MakeHediff(hediffDef, pawn);
        hediff.TryGetComp<HediffComp_Disappears>().ticksToDisappear = GetDurationSeconds(pawn).SecondsToTicks();
        pawn.health.AddHediff(hediff);
    }

    // Кольцо импульса расходится от кастера даже без целей.
    public override void PostApplied(List<LocalTargetInfo> targets, Map map)
    {
        FleckCreationData data = FleckMaker.GetDataStatic(parent.pawn.DrawPos, map, Lumenlisk_DefOf.Lumenlisk_PulseRing, parent.def.EffectRadius * 1.9f);
        map.flecks.CreateFleck(data);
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
        return caster.HostileTo(pawn) ? Props.hostileHediff : pawn.Faction != null ? Props.allyHediff : null;
    }
}
