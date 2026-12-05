using Verse;

namespace Lumenlisk;

/// <summary>
/// Настройки мода: доля люменлиска среди диких животных, приходящих на карту, и режим бегства.
/// </summary>
public sealed class LumenliskSettings : ModSettings
{
    public float wildSpawnShare = 0.001f;

    // Режим бегства по умолчанию: зверь сам проверяет угрозы каждые полсекунды (CompLumenlisk.TryFlee).
    // False — экономный: угрозу замечает дерево мыслей (JobGiver_FleeLargePawns).
    public bool fleeCheckEveryHalfSecond = true;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref wildSpawnShare, "wildSpawnShare", 0.001f);
        Scribe_Values.Look(ref fleeCheckEveryHalfSecond, "fleeCheckEveryHalfSecond", true);
    }
}

/// <summary>
/// Раз в игровой час пересчитывает вес люменлиска для биома карты: список зверей, приемлемых
/// по температуре, меняется с сезоном, и доля не должна уходить к тёплолюбивым зверям, которых
/// игра на карту не пускает.
/// </summary>
public class LumenliskWildlifeTracker : MapComponent
{
    private const int RefreshIntervalTicks = 2500;

    public LumenliskWildlifeTracker(Map map) : base(map)
    {
        // Веса задаются правкой дефов биомов, а дефы пересоздаются, например, при смене языка в главном
        // меню — статический конструктор при этом не выполняется повторно. Каждая новая карта получает
        // их заново, с учётом текущей настройки.
        WildSpawnShare.ApplyAll();
    }

    public override void MapComponentTick()
    {
        if (map.IsHashIntervalTick(RefreshIntervalTicks))
        {
            WildSpawnShare.Apply(map);
        }
    }
}
