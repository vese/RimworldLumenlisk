using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Аура на звере под «Светом живучести» (свой аналог идеологического «приказа», но без DLC):
/// союзникам в радиусе постоянно продлевается <see cref="allyHediff" />, вокруг зверя поднимаются
/// светящиеся пылинки.
/// </summary>
public class HediffCompProperties_VitalityAura : HediffCompProperties
{
    public float radius = 6f;

    public HediffDef? allyHediff;

    // Как часто обходить пешек в радиусе и продлевать им эффект.
    public int refreshTicks = 120;

    // Срок эффекта союзника: с запасом на интервал обновления, чтобы вышедший из света терял эффект быстро.
    public int allyHediffTicks = 240;

    public int moteTicks = 90;

    public FleckDef? moteFleck;

    public HediffCompProperties_VitalityAura()
    {
        compClass = typeof(HediffComp_VitalityAura);
    }
}
