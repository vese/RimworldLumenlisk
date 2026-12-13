using RimWorld;
using Verse;

namespace Lumenlisk;

public class CompGlower_Moving : CompGlower
{
    // Как часто проверяется, светит ли зверь «Светом живучести».
    private const int BoostCheckIntervalTicks = 60;

    private new CompProperties_MovingGlower Props => (CompProperties_MovingGlower)props;

    // Клетка, на которой источник зарегистрирован в сетке света.
    private IntVec3 registeredCell = IntVec3.Invalid;

    // Зверь сейчас излучает «Свет живучести» и светит дальше обычного.
    private bool boosted;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        registeredCell = parent.Position;
        // Радиус в сейве не хранится (в 1.6 и 1.7 CompGlower сохраняет только признак «горит» и цвет), поэтому
        // после загрузки он выводится из хедиффа заново.
        SetBoosted(HasVitalityGlow());
    }

    public override void PostSwapMap()
    {
        base.PostSwapMap();
        registeredCell = parent.Position;
        SetBoosted(HasVitalityGlow());
    }

    public override void CompTick()
    {
        if (parent.IsHashIntervalTick(BoostCheckIntervalTicks))
        {
            SetBoosted(HasVitalityGlow());
        }
        // Сетка света запоминает клетку при регистрации, поэтому при переезде источник перерегистрируется:
        // помечаются грязными только старая и новая области, без полного пересчёта.
        if (Glows && registeredCell != parent.Position)
        {
            registeredCell = parent.Position;
            parent.Map.glowGrid.DeRegisterGlower(this);
            parent.Map.glowGrid.RegisterGlower(this);
        }
    }

    private bool HasVitalityGlow()
    {
        return ((Pawn)parent).health.hediffSet.HasHediff(Lumenlisk_DefOf.Lumenlisk_VitalityGlow);
    }

    private void SetBoosted(bool value)
    {
        if (value == boosted)
        {
            return;
        }
        boosted = value;
        GlowRadius = value ? Props.vitalityGlowRadius : Props.glowRadius;
        // Радиус источника меняется только с перерегистрацией.
        if (parent.Spawned)
        {
            ForceRegister(parent.Map);
        }
    }
}
