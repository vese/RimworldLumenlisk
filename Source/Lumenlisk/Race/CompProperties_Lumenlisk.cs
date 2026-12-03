using Verse;

namespace Lumenlisk;

/// <summary>
/// Автоматика люменлиска: «Дезориентация» при уроне и рядом с врагом, коконирование сытого дикого зверя.
/// </summary>
public class CompProperties_Lumenlisk : CompProperties
{
    // Промежуток между проверками, тиков.
    public int checkIntervalTicks = 250;

    // Расстояние, с которого замеченный враг вызывает «Дезориентацию».
    public float threatRadius = 10f;

    // Среднее время до коконирования при выполненных условиях, тиков (3 игровых часа).
    public float cocoonMtbTicks = 7500f;

    // Минимальная сытость для коконирования.
    public float cocoonMinFoodLevel = 0.8f;

    public CompProperties_Lumenlisk()
    {
        compClass = typeof(CompLumenlisk);
    }
}
