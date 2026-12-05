using Verse;

namespace Lumenlisk;

/// <summary>
/// Автоматика люменлиска: «Дезориентация» при уроне и рядом с врагом, коконирование дикого зверя,
/// гизмо кокона у приручённого и бегство от крупных существ.
/// </summary>
public class CompProperties_Lumenlisk : CompProperties
{
    // Промежуток между проверками автоматики, тиков.
    public int checkIntervalTicks = 250;

    // Расстояние, с которого замеченный враг вызывает «Дезориентацию».
    public float threatRadius = 10f;

    // Шанс, что дикий зверь вообще способен свернуться в кокон. Решение принимается один раз.
    public float wildCocoonChance = 0.3f;

    // Среднее время до коконирования готового дикого зверя, тиков (6 игровых часов).
    public float cocoonMtbTicks = 15000f;

    // Минимальная сытость зверя для коконирования — общая для дикого и приручённого. После еды она чуть
    // выше 80 %, а есть зверь начинает ниже 45 %; порог 80 % давал окно готовности меньше часа в день.
    public float cocoonMinFoodLevel = 0.6f;

    // Минимальная сытость приручённого зверя для гизмо кокона.
    public float tamedCocoonMinFoodLevel = 0.6f;

    // Бегство: как часто зверь оглядывается на угрозы, с какого расстояния замечает и насколько убегает.
    public int fleeCheckIntervalTicks = 30;

    public float fleeThreatRadius = 14f;

    public int fleeDistance = 24;

    // Минимальный размер пугающего существа; размер колониста — 1.
    public float fleeMinThreatBodySize = 1f;

    public CompProperties_Lumenlisk()
    {
        compClass = typeof(CompLumenlisk);
    }
}
