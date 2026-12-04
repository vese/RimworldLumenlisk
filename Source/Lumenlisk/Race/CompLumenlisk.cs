using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Lumenlisk;

public class CompLumenlisk : ThingComp
{
    // Сколько зверь помнит, кто его ранил.
    private const int AttackerMemoryTicks = 600;

    private Pawn Pawn => (Pawn)parent;

    private CompProperties_Lumenlisk Props => (CompProperties_Lumenlisk)props;

    private Thing? lastAttacker;

    private int lastAttackerTick;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref lastAttackerTick, "lastAttackerTick", 0);
        Scribe_References.Look(ref lastAttacker, "lastAttacker");
    }

    public override void CompTick()
    {
        if (!Pawn.Spawned || !parent.IsHashIntervalTick(Props.checkIntervalTicks))
        {
            return;
        }
        if (!Pawn.Awake() || Pawn.Dead || Pawn.Downed || Pawn.InMentalState)
        {
            return;
        }
        TryAutoCastDisorientation();
        TryFormCocoon();
    }

    // Импульс в ответ на боль — инстинкт: срабатывает и у дикого зверя, навык для него не нужен.
    public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
    {
        base.PostPostApplyDamage(dinfo, totalDamageDealt);
        if (totalDamageDealt > 0f && Pawn.Spawned && !Pawn.Dead)
        {
            lastAttacker = dinfo.Instigator;
            lastAttackerTick = Find.TickManager.TicksGame;
            Pawn.abilities.GetAbility(Lumenlisk_DefOf.Lumenlisk_Disorientation)?.QueueCastingJob(Pawn, LocalTargetInfo.Invalid);
        }
    }

    // Дикий зверь формально ни с кем не враждует: враг для него тот, кто недавно ранил его или охотится на него.
    public bool TreatsAsEnemy(Thing thing)
    {
        if (thing == Pawn)
        {
            return false;
        }
        if (thing == lastAttacker && Find.TickManager.TicksGame - lastAttackerTick <= AttackerMemoryTicks)
        {
            return true;
        }
        return thing is Pawn { CurJob: not null } hunter && hunter.jobs.curDriver is JobDriver_Hunt hunt && hunt.Victim == Pawn;
    }

    private void TryAutoCastDisorientation()
    {
        // Гизмо скрыто, пока навык не выучен, — тем же признаком пользуется автоматика «враг рядом».
        Ability ability = Pawn.abilities.GetAbility(Lumenlisk_DefOf.Lumenlisk_Disorientation);
        if (ability != null && ability.GizmosVisible() && FindNearbyThreat(ability) != null)
        {
            ability.QueueCastingJob(Pawn, LocalTargetInfo.Invalid);
        }
    }

    private Pawn? FindNearbyThreat(Ability ability)
    {
        Pawn pawn = Pawn;
        List<IAttackTarget> targets = pawn.Map.attackTargetsCache.GetPotentialTargetsFor(pawn);
        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i].Thing is Pawn { Dead: false, Downed: false } threat
                && threat.Position.InHorDistOf(pawn.Position, Props.threatRadius)
                && ability.verb.verbProps.targetParams.CanTarget(threat))
            {
                return threat;
            }
        }
        return null;
    }

    private void TryFormCocoon()
    {
        Pawn pawn = Pawn;
        if (pawn.Faction != null || !pawn.ageTracker.Adult || pawn.needs.food.CurLevelPercentage <= Props.cocoonMinFoodLevel)
        {
            return;
        }
        if (!CellFreeForCocoon(pawn.Position, pawn.Map) || !Rand.MTBEventOccurs(Props.cocoonMtbTicks, 1f, Props.checkIntervalTicks))
        {
            return;
        }
        FormCocoon();
    }

    private static bool CellFreeForCocoon(IntVec3 cell, Map map)
    {
        if (map.edificeGrid[cell] != null)
        {
            return false;
        }
        List<Thing> thingList = cell.GetThingList(map);
        for (int i = 0; i < thingList.Count; i++)
        {
            if (thingList[i] is Building)
            {
                return false;
            }
        }
        return true;
    }

    private void FormCocoon()
    {
        Pawn pawn = Pawn;
        Map map = pawn.Map;
        IntVec3 cell = pawn.Position;
        string label = pawn.LabelShort;

        // Зверь растворяется в коконе: без трупа, мысли и письма о смерти.
        pawn.Destroy(DestroyMode.Vanish);
        if (Find.WorldPawns.Contains(pawn))
        {
            Find.WorldPawns.RemovePawn(pawn);
        }
        pawn.Discard(silentlyRemoveReferences: true);

        Building_LumenliskCocoon cocoon = (Building_LumenliskCocoon)GenSpawn.Spawn(Lumenlisk_DefOf.Lumenlisk_Cocoon, cell, map, WipeMode.Vanish);
        Messages.Message(LumenliskKeys.CocoonFormed.Translate(label).CapitalizeFirst(), cocoon, MessageTypeDefOf.NeutralEvent);
    }
}
