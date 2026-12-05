using Verse;

namespace Lumenlisk;

/// <summary>
/// Настройки мода: доля люменлиска среди диких животных, приходящих на карту.
/// </summary>
public sealed class LumenliskSettings : ModSettings
{
    public float wildSpawnShare = 0.01f;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref wildSpawnShare, "wildSpawnShare", 0.01f);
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
    }

    public override void MapComponentTick()
    {
        if (map.IsHashIntervalTick(RefreshIntervalTicks))
        {
            WildSpawnShare.Apply(map);
        }
    }
}
