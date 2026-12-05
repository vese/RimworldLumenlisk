using RimWorld;
using Verse;
using Verse.AI;

namespace Lumenlisk;

/// <summary>
/// Экономный режим бегства: люменлиск замечает угрозу, только когда дерево мыслей подбирает ему новую
/// работу. Вставка в дерево Animal — ThinkTreeDef Lumenlisk_FleeLargePawns с тегом Animal_PreMain.
/// Действует, когда в настройках мода выключена проверка каждые полсекунды; кто считается угрозой —
/// CompLumenlisk.FindThreat, те же правила и числа, что и в режиме по умолчанию.
/// Хук Animal_PreMain общий для всех животных, поэтому чужие расы отсеиваются здесь же.
/// </summary>
public class JobGiver_FleeLargePawns : ThinkNode_JobGiver
{
    protected override Job? TryGiveJob(Pawn pawn)
    {
        // В режиме по умолчанию угрозу ловит проверка тиком — здесь она не нужна. Хозяин рядом или зверь
        // в строю — страх не берёт верх.
        if (LumenliskMod.Settings.fleeCheckEveryHalfSecond || !CompLumenlisk.IsLumenlisk(pawn.def) || pawn.Drafted || !pawn.Awake()
            || ThinkNode_ConditionalShouldFollowMaster.ShouldFollowMaster(pawn))
        {
            return null;
        }
        CompLumenlisk comp = pawn.TryGetComp<CompLumenlisk>();
        if (comp == null)
        {
            return null;
        }
        Pawn? threat = CompLumenlisk.FindThreat(pawn, comp.Props);
        return threat != null ? FleeUtility.FleeJob(pawn, threat, comp.Props.fleeDistance) : null;
    }
}
