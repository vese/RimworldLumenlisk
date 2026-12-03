using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Импульс без цели: врагам в радиусе даёт <see cref="hostileHediff" />, остальным пешкам с фракцией —
/// <see cref="allyHediff" />. Мехов пропускает.
/// </summary>
public class CompProperties_AbilityPulse : CompProperties_AbilityEffectWithDuration
{
    public HediffDef? hostileHediff;

    public HediffDef? allyHediff;

    public CompProperties_AbilityPulse()
    {
        compClass = typeof(CompAbilityEffect_Pulse);
    }
}
