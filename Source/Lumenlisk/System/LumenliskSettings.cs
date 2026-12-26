using Verse;

namespace Lumenlisk;

/// <summary>
/// Настройки мода: режим бегства.
/// </summary>
public sealed class LumenliskSettings : ModSettings
{
    // Режим бегства по умолчанию: зверь сам проверяет угрозы каждые полсекунды (CompLumenlisk.TryFlee).
    // False — экономный: угрозу замечает дерево мыслей (JobGiver_FleeLargePawns).
    public bool fleeCheckEveryHalfSecond = true;

    public override void ExposeData()
    {
        base.ExposeData();
        // Прежние поля весов (wildSpawnShare, wildBiomeWeights) больше не читаются: их узлы в старом файле настроек игра пропускает.
        Scribe_Values.Look(ref fleeCheckEveryHalfSecond, "fleeCheckEveryHalfSecond", true);
    }
}
