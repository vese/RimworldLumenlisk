using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lumenlisk;

public class HediffComp_VitalityAura : HediffComp
{
    private HediffCompProperties_VitalityAura Props => (HediffCompProperties_VitalityAura)props;

    private int nextRefreshTick;

    private int nextMoteTick;

    public override void CompPostTickInterval(ref float severityAdjustment, int delta)
    {
        if (!Pawn.Spawned)
        {
            return;
        }
        int ticksGame = Find.TickManager.TicksGame;
        if (ticksGame >= nextRefreshTick)
        {
            nextRefreshTick = ticksGame + Props.refreshTicks;
            RefreshAllies();
        }
        if (Props.moteFleck != null && ticksGame >= nextMoteTick)
        {
            nextMoteTick = ticksGame + Props.moteTicks;
            ThrowMote();
        }
    }

    private void RefreshAllies()
    {
        Pawn caster = Pawn;
        IReadOnlyList<Pawn> pawns = caster.Map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn pawn = pawns[i];
            if (pawn.health?.hediffSet != null && CompAbilityEffect_Pulse.IsAllyOf(caster, pawn)
                && pawn.Position.DistanceTo(caster.Position) <= Props.radius)
            {
                Refresh(pawn);
            }
        }
    }

    // Продлевает уже наложенный эффект вместо повторного добавления — без мигания в карточке здоровья.
    private void Refresh(Pawn pawn)
    {
        Hediff? hediff = pawn.health.hediffSet.GetFirstHediffOfDef(Props.allyHediff);
        if (hediff == null)
        {
            hediff = HediffMaker.MakeHediff(Props.allyHediff, pawn);
            // Баф числится на части тела — иначе карточка здоровья подписывает его красным «Всё тело».
            pawn.health.AddHediff(hediff, LumenliskBuffPart.For(pawn));
        }
        hediff.TryGetComp<HediffComp_Disappears>().ticksToDisappear = Props.allyHediffTicks;
    }

    private void ThrowMote()
    {
        Pawn caster = Pawn;
        Vector3 loc = caster.DrawPos + new Vector3(Rand.Range(-0.5f, 0.5f), 0f, Rand.Range(-0.35f, 0.35f));
        if (!loc.ShouldSpawnMotesAt(caster.Map))
        {
            return;
        }
        FleckCreationData data = FleckMaker.GetDataStatic(loc, caster.Map, Props.moteFleck, Rand.Range(0.22f, 0.45f));
        data.velocity = new Vector3(Rand.Range(-0.15f, 0.15f), Rand.Range(0.6f, 1.3f), Rand.Range(-0.15f, 0.15f));
        caster.Map.flecks.CreateFleck(data);
    }
}
