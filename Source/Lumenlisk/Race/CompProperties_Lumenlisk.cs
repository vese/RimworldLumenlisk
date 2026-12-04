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

    // Минимальная сытость дикого зверя для коконирования. После еды она чуть выше 80 %, а есть зверь
    // начинает ниже 45 %; порог 80 % давал окно готовности меньше часа в день.
    public float cocoonMinFoodLevel = 0.6f;

    // Минимальная сытость приручённого зверя для гизмо кокона. Приручённый ест сам и редко
    // бывает сытым на 80 % — с общим порогом кнопка почти всегда погашена.
    public float tamedCocoonMinFoodLevel = 0.3f;

    public CompProperties_Lumenlisk()
    {
        compClass = typeof(CompLumenlisk);
    }
}
