using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Доля люменлиска среди диких животных: вес вида в каждом биоме пересчитывается под настройку мода.
/// Игра выбирает вид очередного зверя по весам — commonality, делённый на средний размер группы;
/// чтобы доля равнялась D, вес люменлиска = D / (1 − D) × сумма весов остальных зверей биома.
/// Формула точна, пока люменлиск приходит по одному (wildGroupSize 1~1 — вес вида делится на его же
/// средний размер группы), и приблизительна на побережье, при загрязнении и с мутаторами клетки: их
/// множители игра применяет сама.
/// </summary>
public static class WildSpawnShare
{
    // BiomeDef.CommonalityOfAnimal отвечает из кэша — снимка весов, построенного при первом обращении.
    // После правки весов кэш сбрасывается; поля нет (другая версия игры) — остаются веса из XML.
    private static readonly FieldInfo? CommonalityCache = typeof(BiomeDef).GetField("cachedAnimalCommonalities", BindingFlags.NonPublic | BindingFlags.Instance);

    // Доля выше половины не поддерживается: формула веса при D → 1 расходится.
    private const float MaxShare = 0.5f;

    public static float CurrentShare => LumenliskMod.Settings.wildSpawnShare;

    // Все биомы сразу — при загрузке мода и при смене настройки.
    public static void ApplyAll()
    {
        Apply(null);
    }

    // Для биома карты: из суммы исключаются звери, которых игра не пускает на эту карту по температуре.
    public static void Apply(Map? map)
    {
        ThingDef race = Lumenlisk_DefOf.Lumenlisk;
        List<AnimalBiomeRecord> records = race.race.wildBiomes;
        for (int i = 0; i < records.Count; i++)
        {
            AnimalBiomeRecord record = records[i];
            if (map == null || map.Biome == record.biome)
            {
                record.commonality = WeightFor(CurrentShare, OthersWeight(record.biome, race, map));
                CommonalityCache?.SetValue(record.biome, null);
            }
        }
    }

    public static float WeightFor(float share, float others)
    {
        share = Mathf.Clamp(share, 0f, MaxShare);
        return share <= 0f ? 0f : share / (1f - share) * others;
    }

    private static float OthersWeight(BiomeDef biome, ThingDef race, Map? map)
    {
        float sum = 0f;
        foreach (PawnKindDef kind in biome.AllWildAnimals)
        {
            if (kind.race == race || (map != null && !map.mapTemperature.SeasonAcceptableFor(kind.race)))
            {
                continue;
            }
            // У чужого вида средний размер группы не бывает меньше единицы — от нуля в делителе страховка.
            sum += biome.CommonalityOfAnimal(kind) / Mathf.Max(1f, kind.wildGroupSize.Average);
        }
        return sum;
    }
}

[StaticConstructorOnStartup]
public static class LumenliskStartup
{
    static LumenliskStartup()
    {
        WildSpawnShare.ApplyAll();
    }
}
