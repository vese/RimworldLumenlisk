using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Вес люменлиска по биомам: приводит список биомов зверя (RaceProperties.wildBiomes) в соответствие таблице настроек.
/// Игра выбирает вид очередной группы зверей по весам — commonality, делённый на средний размер группы; люменлиск
/// приходит по одному (wildGroupSize 1~1), так что его вес равен commonality.
/// </summary>
public static class WildBiomeWeights
{
    // BiomeDef.CommonalityOfAnimal отвечает из кэша — снимка весов, построенного при первом обращении.
    // После правки кэш сбрасывается; поля нет (другая версия игры) — новый вес видят только новые карты.
    private static readonly FieldInfo? CommonalityCache = typeof(BiomeDef).GetField("cachedAnimalCommonalities", BindingFlags.NonPublic | BindingFlags.Instance);

    public static void ApplyAll()
    {
        Apply(LumenliskMod.Settings.wildBiomeWeights);
    }

    public static void Apply(IReadOnlyDictionary<string, float> weights)
    {
        RaceProperties race = Lumenlisk_DefOf.Lumenlisk.race;
        race.wildBiomes ??= new List<AnimalBiomeRecord>();
        Sync(race.wildBiomes, weights, DefDatabase<BiomeDef>.GetNamedSilentFail);
        // Кэш общий на всех: сбрасывать надо и у биомов, из которых запись ушла.
        foreach (BiomeDef biome in DefDatabase<BiomeDef>.AllDefs)
        {
            CommonalityCache?.SetValue(biome, null);
        }
    }

    /// <summary>
    /// Меняет вес записей таблицы, убирает записи без строки или с нулевым весом, добавляет записи новым биомам
    /// (деф не найден — строка пропускается). Запись остаётся одна на биом. Возвращает true, если список изменился.
    /// </summary>
    public static bool Sync(List<AnimalBiomeRecord> records, IReadOnlyDictionary<string, float> weights, Func<string, BiomeDef?> findBiome)
    {
        bool changed = false;
        for (int i = records.Count - 1; i >= 0; i--)
        {
            AnimalBiomeRecord record = records[i];
            // Не выше нуля — и отрицательный, и NaN.
            bool kept = record.biome != null && weights.TryGetValue(record.biome.defName, out float weight) && weight > 0f;
            for (int j = 0; kept && j < i; j++)
            {
                kept = records[j].biome != record.biome;
            }
            if (!kept)
            {
                records.RemoveAt(i);
                changed = true;
            }
        }
        foreach (KeyValuePair<string, float> row in weights)
        {
            if (!(row.Value > 0f))
            {
                continue;
            }
            AnimalBiomeRecord? record = records.Find(r => r.biome != null && r.biome.defName == row.Key);
            if (record != null)
            {
                if (record.commonality != row.Value)
                {
                    record.commonality = row.Value;
                    changed = true;
                }
            }
            else if (findBiome(row.Key) is BiomeDef biome)
            {
                records.Add(new AnimalBiomeRecord { biome = biome, commonality = row.Value });
                changed = true;
            }
        }
        return changed;
    }
}

[StaticConstructorOnStartup]
public static class LumenliskStartup
{
    static LumenliskStartup()
    {
        LumenliskMod.Settings.EnsureDefaults(Lumenlisk_DefOf.Lumenlisk.race.wildBiomes);
        WildBiomeWeights.ApplyAll();
    }
}
