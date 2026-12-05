using RimWorld;
using UnityEngine;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Mod entry point: настройки мода.
/// </summary>
public class LumenliskMod : Mod
{
    // Доля люменлиска среди диких животных: ползунок от 0 до 5 % с шагом 0,1 %, по умолчанию 1 %.
    public const float MinWildSpawnShare = 0f;

    public const float MaxWildSpawnShare = 0.05f;

    public static LumenliskSettings Settings { get; private set; } = new LumenliskSettings();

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
        // Ползунок непрерывный, поэтому доля округляется до десятой доли процента.
        float percent = Mathf.Round(listing.Slider(Settings.wildSpawnShare * 100f, MinWildSpawnShare * 100f, MaxWildSpawnShare * 100f) * 10f) / 10f;
        if (!Mathf.Approximately(percent, Settings.wildSpawnShare * 100f))
        {
            Settings.wildSpawnShare = percent / 100f;
            // Применяется сразу: пересчёт для всех биомов и, если карта открыта, с её сезонным списком зверей.
            WildSpawnShare.ApplyAll();
            Map? currentMap = Find.CurrentMap;
            if (currentMap != null)
            {
                WildSpawnShare.Apply(currentMap);
            }
        }
        listing.Label(LumenliskKeys.SettingsSpawnChance.Translate(percent.ToString("0.0")));
        listing.Gap();
        listing.Label(LumenliskKeys.SettingsSpawnChanceDesc.Translate());
        listing.End();
    }
}
