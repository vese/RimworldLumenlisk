using System;
using System.Collections.Generic;
using LudeonTK;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Lumenlisk;

public class CompLumenlisk : ThingComp
{
    // Сколько зверь помнит, кто его ранил.
    private const int AttackerMemoryTicks = 600;

    // Как далеко от зверя ищется свободная клетка для кокона.
    private const int CocoonSearchRadius = 4;

    private const string CocoonGizmoIcon = "UI/Commands/Lumenlisk_FormCocoon_3b7817";

    private Pawn Pawn => (Pawn)parent;

    // Параметры читает и экономный режим бегства (JobGiver_FleeLargePawns): числа одни для обоих режимов.
    internal CompProperties_Lumenlisk Props => (CompProperties_Lumenlisk)props;

    private Thing? lastAttacker;

    private int lastAttackerTick;

    // Решил ли дикий зверь свернуться в кокон. Хранится в сейве: решивший ждёт сытости сколько нужно.
    private bool willFormCocoon;

    // До какого тика зверь не принимает новое решение о коконе.
    private int nextCocoonDecisionTick;

    // Все виды люменлисков — их узнаёт узел дерева мыслей экономного режима (JobGiver_FleeLargePawns).
    // Новый вид в дефах добавляется и сюда, иначе для него не работает экономное бегство; бегство тиком
    // и гизмо кокона сидят в компе расы и от списка не зависят.
    public static bool IsLumenlisk(ThingDef? def)
    {
        return def == Lumenlisk_DefOf.Lumenlisk || def == Lumenlisk_DefOf.Lumenlisk_Domestic;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref lastAttackerTick, "lastAttackerTick", 0);
        Scribe_References.Look(ref lastAttacker, "lastAttacker");
        Scribe_Values.Look(ref willFormCocoon, "willFormCocoon", false);
        Scribe_Values.Look(ref nextCocoonDecisionTick, "nextCocoonDecisionTick", 0);
    }

    public override void CompTick()
    {
        if (LumenliskMod.Settings.fleeCheckEveryHalfSecond && parent.IsHashIntervalTick(Props.fleeCheckIntervalTicks))
        {
            TryFlee();
        }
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

    // Режим по умолчанию: зверь замечает угрозу сам, каждые fleeCheckIntervalTicks, и бросает любую работу.
    // Проверка только в дереве мыслей запаздывала: дерево опрашивается, когда кончается текущая работа,
    // а блуждание до цели не прерывается — зверь выходил прямо к колонисту и срывался на бег лишь изредка.
    // В экономном режиме (настройка мода) этот метод не вызывается — работает JobGiver_FleeLargePawns.
    private void TryFlee()
    {
        Pawn pawn = Pawn;
        // Зверь под началом лорда — в караване, в Formation — не убегает: как и ванильное бегение животных.
        if (!pawn.Spawned || !pawn.Awake() || pawn.Downed || pawn.Drafted || pawn.InMentalState || pawn.GetLord() != null
            || pawn.CurJob?.def == JobDefOf.Flee
            || ThinkNode_ConditionalShouldFollowMaster.ShouldFollowMaster(pawn)
            || PawnUtility.PlayerForcedJobNowOrSoon(pawn))
        {
            return;
        }
        Pawn? threat = FindThreat(pawn, Props);
        if (threat == null)
        {
            return;
        }
        Job? job = FleeUtility.FleeJob(pawn, threat, Props.fleeDistance);
        if (job == null)
        {
            return;
        }
        // Испуг — бегом: так зверь визуально отличает бегство от блуждания.
        job.locomotionUrgency = LocomotionUrgency.Sprint;
        pawn.jobs.StartJob(job, JobCondition.InterruptForced, null, false, true);
    }

    // Угроза — ближайшая пешка размером не меньше fleeMinThreatBodySize либо хищник, способный охотиться
    // на добычу размером с этого зверя, в радиусе fleeThreatRadius и по прямой видимости.
    internal static Pawn? FindThreat(Pawn pawn, CompProperties_Lumenlisk props)
    {
        // Только что вылупившиеся детёныши не боятся колонистов — их можно приручить без погони.
        bool trustsColonists = pawn.health.hediffSet.HasHediff(Lumenlisk_DefOf.Lumenlisk_Hatchling);
        Faction? ownFaction = pawn.Faction;
        IReadOnlyList<Pawn> pawns = pawn.Map.mapPawns.AllPawnsSpawned;
        Pawn? threat = null;
        float bestDist = props.fleeThreatRadius;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn other = pawns[i];
            if (other == pawn || other.Dead || other.Downed)
            {
                continue;
            }
            // Мелкий хищник страшен, только если способен охотиться на добычу размером с этого зверя:
            // кошка в Core — хищник, но её добыча не больше 0,25.
            bool large = other.BodySize >= props.fleeMinThreatBodySize;
            bool huntsUs = other.RaceProps.predator && other.RaceProps.maxPreyBodySize >= pawn.BodySize;
            if (!large && !huntsUs)
            {
                continue;
            }
            if (other.Faction != null && (other.Faction == ownFaction || (trustsColonists && other.Faction == Faction.OfPlayer)))
            {
                continue;
            }
            float dist = pawn.Position.DistanceTo(other.Position);
            if (dist < bestDist && GenSight.LineOfSight(pawn.Position, other.Position, pawn.Map))
            {
                threat = other;
                bestDist = dist;
            }
        }
        return threat;
    }

    // Импульс в ответ на боль — инстинкт: срабатывает и у дикого зверя, навык для него не нужен.
    public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
    {
        base.PostPostApplyDamage(dinfo, totalDamageDealt);
        if (totalDamageDealt > 0f && Pawn.Spawned && !Pawn.Dead)
        {
            // Помнит того, кто может быть врагом, — зверя, человека, турель: огонь без поджигателя подставляет
            // вместо стрелка себя и не должен затирать память о ранившем. Pawn здесь — свойство компа, поэтому
            // типы записаны с пространством имён.
            if (dinfo.Instigator is Verse.Pawn or Verse.Building)
            {
                lastAttacker = dinfo.Instigator;
                lastAttackerTick = Find.TickManager.TicksGame;
            }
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

    // Гизмо кокона — у зверя игрока; в режиме бога ещё и у дикого, и всегда доступное.
    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra())
        {
            yield return gizmo;
        }
        Pawn pawn = Pawn;
        if (pawn.Dead || pawn.Downed)
        {
            yield break;
        }
        bool godMode = DebugSettings.ShowDevGizmos;
        if (!godMode && pawn.Faction != Faction.OfPlayer)
        {
            yield break;
        }
        // Дикий зверь в режиме бога сворачивается без подтверждения: терять нечего.
        Action onClick = ConfirmFormCocoon;
        if (godMode && pawn.Faction != Faction.OfPlayer)
        {
            onClick = FormCocoon;
        }
        AcceptanceReport readiness = godMode ? AcceptanceReport.WasAccepted : CocoonReadiness();
        yield return new Command_Action
        {
            defaultLabel = LumenliskKeys.CommandFormCocoon.Translate(),
            defaultDesc = LumenliskKeys.CommandFormCocoonDesc.Translate(pawn.LabelShort.CapitalizeFirst(), Props.tamedCocoonMinFoodLevel.ToStringPercent()),
            icon = ContentFinder<Texture2D>.Get(CocoonGizmoIcon),
            action = onClick,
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
            return LumenliskKeys.CommandFormCocoonHungry.Translate(Props.tamedCocoonMinFoodLevel.ToStringPercent());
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
        if (pawn.Faction != null || !IsAdult(pawn))
        {
            return;
        }
        if (!willFormCocoon && !DecideAboutCocoon())
        {
            return;
        }
        // Решивший ждёт условий: сытости выше порога и свободной клетки рядом.
        if (pawn.needs.food.CurLevelPercentage <= Props.cocoonMinFoodLevel || !FindCocoonCell(pawn).IsValid || !Rand.MTBEventOccurs(Props.cocoonMtbTicks, 1f, Props.checkIntervalTicks))
        {
            return;
        }
        FormCocoon();
    }

    // Дикий зверь решает раз в игровые сутки, и каждый раз отказ не окончательный: за 60 взрослых дней
    // (год) шанс хотя бы раз решиться — около 84 %, за два года — около 97 %. Решивший запоминается до конца жизни.
    private bool DecideAboutCocoon()
    {
        int now = Find.TickManager.TicksGame;
        if (now < nextCocoonDecisionTick)
        {
            return false;
        }
        nextCocoonDecisionTick = now + GenDate.TicksPerDay;
        willFormCocoon = Rand.Chance(Props.wildCocoonDailyChance);
        return willFormCocoon;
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
                // Радиус — по прямой, как в спеке: углы квадрата поиска дальше 4 клеток не годятся.
                float distance = cell.DistanceToSquared(pawn.Position);
                if (distance <= CocoonSearchRadius * CocoonSearchRadius && distance < bestDistance)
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
            // Сюда добирается только гизмо режима бога: обычный путь требует свободную клетку.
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
