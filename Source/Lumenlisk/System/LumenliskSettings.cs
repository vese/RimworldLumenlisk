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
/// Пересчитывает вес люменлиска для биома карты: открытой — в первый тик после перехода на неё и дальше
/// раз в игровой час; карта в фоне — раз в час, пока открыта карта другого биома или открытой карты нет.
/// Список зверей, приемлемых по температуре, меняется с сезоном, и доля не должна уходить к тёплолюбивым
/// зверям, которых игра на карту не пускает.
/// </summary>
public class LumenliskWildlifeTracker : MapComponent
{
    private const int RefreshIntervalTicks = 2500;

    // Карта, для которой вес считался в последний раз. Вес лежит в общих дефах биома, а сезонные списки
    // зверей у карт одного биома разные: после перехода на другую карту вес пересчитывается сразу,
    // не в ближайший час.
    private static Map? lastAppliedMap;

    public LumenliskWildlifeTracker(Map map) : base(map)
    {
        // Веса задаются правкой дефов биомов, а дефы пересоздаются, например, при смене языка в главном
        // меню — статический конструктор при этом не выполняется повторно. Каждая новая карта получает
        // их заново, с учётом текущей настройки.
        WildSpawnShare.ApplyAll();
    }

    public override void MapComponentTick()
    {
        // Вес лежит в общих дефах биома, а сезонные списки зверей у карт одного биома разные: пока открыта карта
        // того же биома, считает только она — иначе карты перетирали бы вес друг друга. Карта другого биома пишет
        // в свои дефы и считает даже в фоне: дикие звери приходят и на неё, а её список меняется с сезоном.
        Map current = Find.CurrentMap;
        if (current != map && current != null && current.Biome == map.Biome)
        {
            return;
        }
        if (lastAppliedMap != map)
        {
            lastAppliedMap = map;
            WildSpawnShare.Apply(map);
        }
        if (map.IsHashIntervalTick(RefreshIntervalTicks))
        {
            WildSpawnShare.Apply(map);
        }
    }

    public override void MapRemoved()
    {
        if (lastAppliedMap == map)
        {
            lastAppliedMap = null;
        }
    }
}
