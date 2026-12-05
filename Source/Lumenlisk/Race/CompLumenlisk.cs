using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Lumenlisk;

public class CompLumenlisk : ThingComp
{
    // Сколько зверь помнит, кто его ранил.
    private const int AttackerMemoryTicks = 600;

    // Как далеко от зверя ищется свободная клетка для кокона.
    private const int CocoonSearchRadius = 4;

    private const string CocoonGizmoIcon = "UI/Commands/Lumenlisk_FormCocoon";

    private Pawn Pawn => (Pawn)parent;

    private CompProperties_Lumenlisk Props => (CompProperties_Lumenlisk)props;

    private Thing? lastAttacker;

    private int lastAttackerTick;

    // Решение дикого зверя о коконе принимается один раз и хранится в сейве.
    private bool cocoonRollMade;

    private bool willFormCocoon;

    // Все виды люменлисков. Новый вид в дефах добавляется и сюда — иначе для него не работает
    // бегство и гизмо кокона.
    public static bool IsLumenlisk(ThingDef? def)
    {
        return def == Lumenlisk_DefOf.Lumenlisk || def == Lumenlisk_DefOf.Lumenlisk_Domestic;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref lastAttackerTick, "lastAttackerTick", 0);
        Scribe_References.Look(ref lastAttacker, "lastAttacker");
        Scribe_Values.Look(ref cocoonRollMade, "cocoonRollMade", false);
        Scribe_Values.Look(ref willFormCocoon, "willFormCocoon", false);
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

    // Гизмо кокона — только у зверя игрока: чужого зверя игрок свернуть не может.
    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra())
        {
            yield return gizmo;
        }
        Pawn pawn = Pawn;
        if (pawn.Dead || pawn.Downed || pawn.Faction != Faction.OfPlayer)
        {
            yield break;
        }
        AcceptanceReport readiness = CocoonReadiness();
        yield return new Command_Action
        {
            defaultLabel = LumenliskKeys.CommandFormCocoon.Translate(),
            defaultDesc = LumenliskKeys.CommandFormCocoonDesc.Translate(pawn.LabelShort.CapitalizeFirst()),
            icon = ContentFinder<Texture2D>.Get(CocoonGizmoIcon),
            action = ConfirmFormCocoon,
            Disabled = !readiness.Accepted,
            disabledReason = readiness.Reason,
            Order = 25f
        };
    }

    private AcceptanceReport CocoonReadiness()
    {
        Pawn pawn = Pawn;
        if (!IsAdult(pawn))
        {
            return LumenliskKeys.CommandFormCocoonNotAdult.Translate();
        }
        if (pawn.needs.food.CurLevelPercentage <= Props.tamedCocoonMinFoodLevel)
        {
            return LumenliskKeys.CommandFormCocoonHungry.Translate();
        }
        return FindCocoonCell(pawn).IsValid
            ? AcceptanceReport.WasAccepted
            : LumenliskKeys.CommandFormCocoonCellBlocked.Translate();
    }

    // Зверь и его дрессировка теряются — поэтому подтверждение, как у забоя.
    private void ConfirmFormCocoon()
    {
        Pawn pawn = Pawn;
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
            LumenliskKeys.CommandFormCocoonConfirm.Translate(pawn.LabelShort.CapitalizeFirst()),
            delegate
            {
                if (pawn.Spawned && !pawn.Dead)
                {
                    FormCocoon();
                }
            },
            destructive: true));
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
        if (pawn.Faction != null || !IsAdult(pawn) || pawn.needs.food.CurLevelPercentage <= Props.cocoonMinFoodLevel)
        {
            return;
        }
        if (!cocoonRollMade)
        {
            // Не всякий дикий зверь сворачивается: решение принимается при первом выполнении условий.
            cocoonRollMade = true;
            willFormCocoon = Rand.Chance(Props.wildCocoonChance);
        }
        if (!willFormCocoon || !FindCocoonCell(pawn).IsValid || !Rand.MTBEventOccurs(Props.cocoonMtbTicks, 1f, Props.checkIntervalTicks))
        {
            return;
        }
        FormCocoon();
    }

    // Взрослый — зверь в последней стадии жизни своего вида: она считается от роста и совпадает
    // с внешним видом, а «Adult» смотрит только на возраст. Флаг Adult у стадии не годится:
    // у ванильной «молодой» стадии животных он стоит по умолчанию.
    private static bool IsAdult(Pawn pawn)
    {
        return pawn.ageTracker.CurLifeStageIndex >= pawn.ageTracker.MaxRaceLifeStageIndex;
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

    // Зверь не встанет туда, куда просят, поэтому берётся его клетка или ближайшая свободная:
    // иначе кнопка гаснет всякий раз, когда питомец стоит на кровати или столе.
    private static IntVec3 FindCocoonCell(Pawn pawn)
    {
        Map map = pawn.Map;
        IntVec3 best = IntVec3.Invalid;
        float bestDistance = float.MaxValue;
        for (int dx = -CocoonSearchRadius; dx <= CocoonSearchRadius; dx++)
        {
            for (int dz = -CocoonSearchRadius; dz <= CocoonSearchRadius; dz++)
            {
                IntVec3 cell = pawn.Position + new IntVec3(dx, 0, dz);
                if (!cell.InBounds(map) || !cell.Standable(map) || !CellFreeForCocoon(cell, map))
                {
                    continue;
                }
                float distance = cell.DistanceToSquared(pawn.Position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = cell;
                }
            }
        }
        return best;
    }

    // Зверь растворяется в коконе; тот помнит вид детёнышей и черты родителя.
    public void FormCocoon()
    {
        Pawn pawn = Pawn;
        if (!pawn.Spawned || pawn.Dead)
        {
            return;
        }
        Map map = pawn.Map;
        IntVec3 cell = FindCocoonCell(pawn);
        if (!cell.IsValid)
        {
            // Досюда добирается только режим разработчика: обычный путь требует свободную клетку.
            cell = pawn.Position;
        }
        string label = pawn.LabelShort;
        bool tamed = pawn.Faction != null;
        // Из кокона приручённого зверя — любого вида — выходят одомашненные детёныши, но без хозяина:
        // их нужно приручить, а этот вид приручается легко.
        PawnKindDef kind = (tamed ? Lumenlisk_DefOf.Lumenlisk_Domestic : pawn.def).race.AnyPawnKind;
        List<HediffDef> parentTraits = AnimalTraitsCompat.GetTraitDefs(pawn);

        // Без трупа, мысли и письма о смерти.
        pawn.Destroy(DestroyMode.Vanish);
        if (Find.WorldPawns.Contains(pawn))
        {
            Find.WorldPawns.RemovePawn(pawn);
        }
        pawn.Discard(silentlyRemoveReferences: true);

        Building_LumenliskCocoon cocoon = (Building_LumenliskCocoon)ThingMaker.MakeThing(Lumenlisk_DefOf.Lumenlisk_Cocoon);
        cocoon.SetupHatchlings(kind, parentTraits);
        GenSpawn.Spawn(cocoon, cell, map, WipeMode.Vanish);
        string text = (tamed ? LumenliskKeys.CocoonFormedTamed : LumenliskKeys.CocoonFormed).Translate(label).CapitalizeFirst();
        Messages.Message(text, cocoon, MessageTypeDefOf.NeutralEvent);
    }
}
