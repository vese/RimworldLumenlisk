using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Lumenlisk;

public class CompLumenlisk : ThingComp
{
    private Pawn Pawn => (Pawn)parent;

    private CompProperties_Lumenlisk Props => (CompProperties_Lumenlisk)props;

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

    // Импульс в ответ на боль — даже спящего и лежащего зверя.
    public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
    {
        base.PostPostApplyDamage(dinfo, totalDamageDealt);
        if (totalDamageDealt > 0f && Pawn.Spawned && !Pawn.Dead)
        {
            CastDisorientation();
        }
    }

    private void TryAutoCastDisorientation()
    {
        Ability? ability = Disorientation;
        if (ability != null && FindNearbyThreat(ability) != null)
        {
            ability.QueueCastingJob(Pawn, LocalTargetInfo.Invalid);
        }
    }

    private void CastDisorientation()
    {
        Disorientation?.QueueCastingJob(Pawn, LocalTargetInfo.Invalid);
    }

    // Гизмо скрыто, пока навык не выучен, — этим же признаком пользуется автоматика.
    private Ability? Disorientation
    {
        get
        {
            Ability ability = Pawn.abilities.GetAbility(Lumenlisk_DefOf.Lumenlisk_Disorientation);
            return ability != null && ability.GizmosVisible() ? ability : null;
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
