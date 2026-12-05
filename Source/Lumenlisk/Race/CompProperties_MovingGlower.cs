using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Источник света, который переезжает вместе с носителем (пешкой).
/// </summary>
public class CompProperties_MovingGlower : CompProperties_Glower
{
    // Радиус света, пока зверь излучает «Свет живучести»; вне эффекта — обычный glowRadius.
    public float vitalityGlowRadius = 5f;

    public CompProperties_MovingGlower()
    {
        compClass = typeof(CompGlower_Moving);
    }
}
