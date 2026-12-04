using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Lumenlisk;

/// <summary>
/// Люменлиск без глаз и чувствует вибрации: убегает от существ размером с колониста и крупнее,
/// а также от хищников, способных на него охотиться. Хук Animal_PreMain общий для всех животных,
/// поэтому чужие расы отсеиваются здесь же.
/// </summary>
public class JobGiver_FleeLargePawns : ThinkNode_JobGiver
{
    // Расстояние, с которого замечена угроза.
    private float threatRadius = 14f;

    // Насколько убегать от угрозы.
    private int fleeDistance = 24;

    // Минимальный размер пугающего существа; размер колониста — 1.
    private float minThreatBodySize = 1f;

    protected override Job? TryGiveJob(Pawn pawn)
    {
        // Хозяин рядом или зверь в строю — страх не берёт верх.
        if (pawn.def != Lumenlisk_DefOf.Lumenlisk || pawn.Drafted || !pawn.Awake()
            || ThinkNode_ConditionalShouldFollowMaster.ShouldFollowMaster(pawn))
        {
            return null;
        }
        Pawn? threat = FindThreat(pawn);
        return threat != null ? FleeUtility.FleeJob(pawn, threat, fleeDistance) : null;
    }

    private Pawn? FindThreat(Pawn pawn)
    {
        // Только что вылупившиеся детёныши колонистов не боятся — их можно приручить без погони.
        bool trustsColonists = pawn.health.hediffSet.HasHediff(Lumenlisk_DefOf.Lumenlisk_Hatchling);
        Faction? ownFaction = pawn.Faction;
        IReadOnlyList<Pawn> pawns = pawn.Map.mapPawns.AllPawnsSpawned;
        Pawn? threat = null;
        float bestDist = threatRadius;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn other = pawns[i];
            if (other == pawn || other.Dead || other.Downed)
            {
                continue;
            }
            // Мелкий хищник страшен, только если способен охотиться на добычу размером с этого зверя.
            bool large = other.BodySize >= minThreatBodySize;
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
}
