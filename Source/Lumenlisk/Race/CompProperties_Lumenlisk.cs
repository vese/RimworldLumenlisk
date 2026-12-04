using Verse;

namespace Lumenlisk;

/// <summary>
/// Автоматика люменлиска: «Дезориентация» при уроне и рядом с врагом, коконирование дикого зверя
/// и гизмо кокона у приручённого.
/// </summary>
public class CompProperties_Lumenlisk : CompProperties
{
    // Промежуток между проверками, тиков.
    public int checkIntervalTicks = 250;

    // Расстояние, с которого замеченный враг вызывает «Дезориентацию».
    public float threatRadius = 10f;

    // Шанс, что дикий зверь вообще способен свернуться в кокон. Решение принимается один раз.
    public float wildCocoonChance = 0.3f;

    // Среднее время до коконирования готового дикого зверя, тиков (6 игровых часов).
    public float cocoonMtbTicks = 15000f;

    // Минимальная сытость для коконирования.
    public float cocoonMinFoodLevel = 0.8f;

    public CompProperties_Lumenlisk()
    {
        compClass = typeof(CompLumenlisk);
    }
}
