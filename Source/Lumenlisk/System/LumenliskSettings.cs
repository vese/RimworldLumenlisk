using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Настройки мода: вес люменлиска по биомам и режим бегства.
/// </summary>
public sealed class LumenliskSettings : ModSettings
{
    // defName биома → вес вида в нём (commonality). Биома нет в таблице или вес 0 — зверь туда не приходит.
    // Хранится именем, а не ссылкой: биом из мода, который выключили, не должен ломать загрузку настроек.
    public Dictionary<string, float> wildBiomeWeights = new Dictionary<string, float>();

    // Таблицу правили. Пока нет, при загрузке она заполняется стартовыми весами из wildBiomes дефа зверя —
    // XML-патч стартовых весов действует у всех, кто ещё не трогал таблицу.
    public bool wildBiomeWeightsEdited;

    // Режим бегства по умолчанию: зверь сам проверяет угрозы каждые полсекунды (CompLumenlisk.TryFlee).
    // False — экономный: угрозу замечает дерево мыслей (JobGiver_FleeLargePawns).
    public bool fleeCheckEveryHalfSecond = true;

    public void EnsureDefaults(IEnumerable<AnimalBiomeRecord> records)
    {
        if (wildBiomeWeightsEdited)
        {
            return;
        }
        wildBiomeWeights.Clear();
        foreach (AnimalBiomeRecord record in records)
        {
            if (record.biome != null && record.commonality > 0f && !wildBiomeWeights.ContainsKey(record.biome.defName))
            {
                wildBiomeWeights.Add(record.biome.defName, record.commonality);
            }
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref wildBiomeWeights, "wildBiomeWeights", LookMode.Value, LookMode.Value);
        // Пустой словарь игра не записывает, а при загрузке пропущенного узла оставляет null: пустая таблица — это «никуда не приходит».
        wildBiomeWeights ??= new Dictionary<string, float>();
        Scribe_Values.Look(ref wildBiomeWeightsEdited, "wildBiomeWeightsEdited", false);
        Scribe_Values.Look(ref fleeCheckEveryHalfSecond, "fleeCheckEveryHalfSecond", true);
    }
}

/// <summary>
/// Заново применяет веса биомов для каждой новой карты: веса лежат в общих дефах, а дефы пересоздаются, например,
/// при смене языка в главном меню — статический конструктор при этом не выполняется повторно.
/// </summary>
public class LumenliskWildlifeTracker : MapComponent
{
    public LumenliskWildlifeTracker(Map map) : base(map)
    {
        WildBiomeWeights.ApplyAll();
    }
}
