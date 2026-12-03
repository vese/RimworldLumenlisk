using RimWorld;

namespace Lumenlisk;

/// <summary>
/// Источник света, который переезжает вместе с носителем (пешкой).
/// </summary>
public class CompProperties_MovingGlower : CompProperties_Glower
{
    public CompProperties_MovingGlower()
    {
        compClass = typeof(CompGlower_Moving);
    }
}
