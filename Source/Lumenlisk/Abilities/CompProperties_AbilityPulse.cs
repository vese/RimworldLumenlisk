using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Импульс без цели: врагам в радиусе даёт <see cref="hostileHediff" />, остальным пешкам с фракцией —
/// <see cref="allyHediff" />, а самому зверю — <see cref="casterHediff" /> (аура «Света живучести»).
/// Мехов пропускает. Оформление применения — кольцо, вспышка, искры, пылинки и звук.
/// </summary>
public class CompProperties_AbilityPulse : CompProperties_AbilityEffectWithDuration
{
    public HediffDef? hostileHediff;

    public HediffDef? allyHediff;

    // Хедифф на самом звере; срок — casterHediffTicks, а не длительность импульса.
    public HediffDef? casterHediff;

    public int casterHediffTicks;

    // Кольцо растёт от кастера до радиуса способности; вспышка вспыхивает над кастером.
    public FleckDef? ringFleck;

    public FleckDef? flashFleck;

    // Искры разлетаются от кастера, пылинки поднимаются вокруг него.
    public FleckDef? sparkFleck;

    public FleckDef? moteFleck;

    public SoundDef? castSound;

    public CompProperties_AbilityPulse()
    {
        compClass = typeof(CompAbilityEffect_Pulse);
    }
}
