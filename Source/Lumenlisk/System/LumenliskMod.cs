using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Mod entry point: настройки мода.
/// </summary>
public class LumenliskMod : Mod
{
    // Таблица весов: строка 26 px, видно до девяти строк, дальше прокрутка.
    private const float RowHeight = 26f;
    private const float HeaderHeight = 22f;
    private const int MaxVisibleRows = 9;
    private const float WeightWidth = 72f;
    private const float ShareWidth = 84f;

    // Вес новой строки — низшая из ходовых стартовых ступеней, чтобы добавленный биом не стал самым частым.
    private const float NewBiomeWeight = 0.005f;

    public static LumenliskSettings Settings { get; private set; } = new LumenliskSettings();

    // Состояние окна: прокрутка таблицы, поиск и буферы числовых полей (по defName биома).
    private static Vector2 tableScroll;
    private static string biomeSearch = "";
    private static readonly Dictionary<string, string> WeightBuffers = new Dictionary<string, string>();

    public LumenliskMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<LumenliskSettings>();
    }

    public override string SettingsCategory()
    {
        return "Lumenlisk";
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        Listing_Standard listing = new Listing_Standard();
        listing.Begin(inRect);
        DoBiomeWeights(listing);
        listing.Gap();
        listing.Gap();
        listing.Label(LumenliskKeys.SettingsFleeTitle.Translate());
        // У каждой кнопки пояснение своего режима в подсказке, под кнопками — пояснение выбранного.
        if (listing.RadioButton(LumenliskKeys.SettingsFleeConstant.Translate(), Settings.fleeCheckEveryHalfSecond, 0f, LumenliskKeys.SettingsFleeConstantDesc.Translate()))
        {
            Settings.fleeCheckEveryHalfSecond = true;
        }
        if (listing.RadioButton(LumenliskKeys.SettingsFleeOnDecision.Translate(), !Settings.fleeCheckEveryHalfSecond, 0f, LumenliskKeys.SettingsFleeOnDecisionDesc.Translate()))
        {
            Settings.fleeCheckEveryHalfSecond = false;
        }
        listing.Label((Settings.fleeCheckEveryHalfSecond ? LumenliskKeys.SettingsFleeConstantDesc : LumenliskKeys.SettingsFleeOnDecisionDesc).Translate());
        listing.End();
    }

    private static void DoBiomeWeights(Listing_Standard listing)
    {
        listing.Label(LumenliskKeys.SettingsWeightsTitle.Translate());
        listing.Label(LumenliskKeys.SettingsWeightsDesc.Translate());
        listing.Gap(4f);

        // Поиск и «Добавить» — одна строка; список кандидатов считается здесь же: кнопке нужно знать, пуст ли он.
        List<BiomeDef> candidates = CandidateBiomes(biomeSearch);
        Rect controls = listing.GetRect(28f);
        Rect searchRect = new Rect(controls.x, controls.y + 2f, controls.width * 0.45f, 24f);
        Rect addRect = new Rect(searchRect.xMax + 8f, controls.y, 200f, controls.height);
        biomeSearch = Widgets.TextField(searchRect, biomeSearch);
        TooltipHandler.TipRegion(searchRect, new TipSignal(LumenliskKeys.SettingsWeightsSearchTip.Translate()));
        if (Widgets.ButtonText(addRect, LumenliskKeys.SettingsWeightsAdd.Translate(), active: candidates.Count > 0))
        {
            Find.WindowStack.Add(new FloatMenu(candidates.Select(b => new FloatMenuOption(b.LabelCap, () => AddBiome(b))).ToList()));
        }
        TooltipHandler.TipRegion(addRect, new TipSignal((candidates.Count > 0 ? LumenliskKeys.SettingsWeightsAddTip : LumenliskKeys.SettingsWeightsNothingToAdd).Translate()));

        // Сначала тяжёлые: строка словаря не должна прыгать от того, в каком порядке словарь обходится.
        listing.Gap(6f);
        List<KeyValuePair<string, float>> rows = Settings.wildBiomeWeights.ToList();
        rows.Sort((a, b) => a.Value != b.Value ? b.Value.CompareTo(a.Value) : string.Compare(BiomeLabel(a.Key), BiomeLabel(b.Key), StringComparison.OrdinalIgnoreCase));
        Rect outRect = listing.GetRect(HeaderHeight + Mathf.Clamp(rows.Count, 1, MaxVisibleRows) * RowHeight + 4f);
        DrawTable(outRect, rows);
    }

    // Биомы игры, которых нет в таблице: всё, что есть в DefDatabase, — ванильные и добавленные модами.
    private static List<BiomeDef> CandidateBiomes(string search)
    {
        string query = search.Trim();
        return DefDatabase<BiomeDef>.AllDefs
            .Where(b => !Settings.wildBiomeWeights.ContainsKey(b.defName) && (query.Length == 0 || BiomeLabel(b).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 || b.defName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
            .OrderBy(b => BiomeLabel(b), StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string BiomeLabel(string defName)
    {
        BiomeDef biome = DefDatabase<BiomeDef>.GetNamedSilentFail(defName);
        return biome != null ? BiomeLabel(biome) : defName;
    }

    private static string BiomeLabel(BiomeDef biome)
    {
        return biome.LabelCap.ToString();
    }

    private static void AddBiome(BiomeDef biome)
    {
        Settings.wildBiomeWeights[biome.defName] = NewBiomeWeight;
        TableEdited();
    }

    // Любая правка таблицы применяется сразу — вес лежит в общих дефах биомов.
    private static void TableEdited()
    {
        Settings.wildBiomeWeightsEdited = true;
        WildBiomeWeights.ApplyAll();
    }

    private static void DrawTable(Rect outRect, List<KeyValuePair<string, float>> rows)
    {
        Widgets.DrawBoxSolid(outRect, new Color(1f, 1f, 1f, 0.06f));
        Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, HeaderHeight + Mathf.Max(rows.Count, 1) * RowHeight);
        tableScroll = GUI.BeginScrollView(outRect, tableScroll, viewRect);
        Rect header = new Rect(0f, 0f, viewRect.width, HeaderHeight);
        Columns(header, out Rect biomeHeader, out Rect weightHeader, out Rect shareHeader, out _);
        Widgets.Label(biomeHeader, LumenliskKeys.SettingsWeightsBiome.Translate());
        Widgets.Label(weightHeader, LumenliskKeys.SettingsWeightsWeight.Translate());
        Widgets.Label(shareHeader, LumenliskKeys.SettingsWeightsShare.Translate());
        TooltipHandler.TipRegion(shareHeader, new TipSignal(LumenliskKeys.SettingsWeightsShareTip.Translate()));
        float y = HeaderHeight;
        if (rows.Count == 0)
        {
            Widgets.Label(new Rect(0f, y, viewRect.width, RowHeight), LumenliskKeys.SettingsWeightsNone.Translate());
        }
        foreach (KeyValuePair<string, float> row in rows)
        {
            DrawRow(new Rect(0f, y, viewRect.width, RowHeight), row.Key, row.Value);
            y += RowHeight;
        }
        GUI.EndScrollView();
    }

    // Колонки строки — справа налево: «убрать», доля групп, вес; название — что осталось.
    private static void Columns(Rect row, out Rect biome, out Rect weight, out Rect share, out Rect remove)
    {
        remove = new Rect(row.xMax - 20f, row.y + 3f, 20f, 20f);
        share = new Rect(remove.x - ShareWidth - 8f, row.y, ShareWidth, row.height);
        weight = new Rect(share.x - WeightWidth - 8f, row.y + 1f, WeightWidth, row.height - 2f);
        biome = new Rect(row.x + 4f, row.y, weight.x - 12f - row.x, row.height);
    }

    private static void DrawRow(Rect row, string defName, float setting)
    {
        Columns(row, out Rect biomeRect, out Rect weightRect, out Rect shareRect, out Rect removeRect);
        BiomeDef biome = DefDatabase<BiomeDef>.GetNamedSilentFail(defName);
        Widgets.DrawHighlightIfMouseover(row);

        if (Widgets.ButtonImage(removeRect, TexButton.Delete, true, LumenliskKeys.SettingsWeightsRemove.Translate()))
        {
            Settings.wildBiomeWeights.Remove(defName);
            WeightBuffers.Remove(defName);
            TableEdited();
            return;
        }
        float value = setting;
        // Буфер поля — свой на строку: без него поле показывает вес из настройки, а не то, что в нём печатают.
        string? buffer = null;
        if (WeightBuffers.TryGetValue(defName, out string? saved))
        {
            buffer = saved;
        }
        Widgets.TextFieldNumeric(weightRect, ref value, ref buffer, 0f, 1000f);
        if (buffer != null)
        {
            WeightBuffers[defName] = buffer;
        }
        if (value != setting)
        {
            Settings.wildBiomeWeights[defName] = value;
            TableEdited();
        }

        Widgets.Label(biomeRect, biome != null ? biome.LabelCap : defName + " " + LumenliskKeys.SettingsWeightsMissing.Translate());
        if (biome == null)
        {
            return;
        }
        TooltipHandler.TipRegion(biomeRect, new TipSignal(biome.modContentPack != null ? biome.defName + "\n" + biome.modContentPack.Name : biome.defName));
        Widgets.Label(shareRect, ShareText(biome, value));
        TooltipHandler.TipRegion(shareRect, new TipSignal(LumenliskKeys.SettingsWeightsShareTip.Translate()));
    }

    // Доля люменлисков среди приходящих групп — вес / (вес + сумма весов остальных зверей биома); вес зверя игра
    // делит на средний размер его группы.
    private static string ShareText(BiomeDef biome, float weight)
    {
        float others = 0f;
        foreach (PawnKindDef kind in biome.AllWildAnimals)
        {
            if (kind.race != Lumenlisk_DefOf.Lumenlisk)
            {
                others += biome.CommonalityOfAnimal(kind) / Mathf.Max(1f, kind.wildGroupSize.Average);
            }
        }
        // Число с точкой в любой локали: запятая для игры — разделитель аргументов перевода.
        return LumenliskKeys.SettingsWeightsPercent.Translate((weight / (weight + others) * 100f).ToString("0.00", CultureInfo.InvariantCulture));
    }
}
