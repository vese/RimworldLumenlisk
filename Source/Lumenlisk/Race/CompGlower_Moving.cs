using Verse;

namespace Lumenlisk;

public class CompGlower_Moving : CompGlower
{
    // Клетка, на которой источник зарегистрирован в сетке света.
    private IntVec3 registeredCell = IntVec3.Invalid;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        registeredCell = parent.Position;
    }

    public override void PostSwapMap()
    {
        base.PostSwapMap();
        registeredCell = parent.Position;
    }

    public override void CompTick()
    {
        // Сетка света запоминает клетку при регистрации, поэтому при переезде источник перерегистрируется:
        // помечаются грязными только старая и новая области, без полного пересчёта.
        if (Glows && registeredCell != parent.Position)
        {
            registeredCell = parent.Position;
            parent.Map.glowGrid.DeRegisterGlower(this);
            parent.Map.glowGrid.RegisterGlower(this);
        }
    }
}
