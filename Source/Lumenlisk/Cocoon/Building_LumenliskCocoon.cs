using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Lumenlisk;

public class Building_LumenliskCocoon : Building
{
    // Развитие длится 3 суток.
    private const int HatchTicks = 180000;

    private const int HatchlingCount = 2;

    // Спрайт растёт ступенями: графика кэшируется по ступени, а не по каждому кокону.
    private const int GrowthSteps = 4;

    private const float MinScale = 0.6f;

    private int hatchTick;

    private int graphicStep = -1;

    private Graphic? stepGraphic;

    public float Progress => hatchTick <= 0 ? 0f : Mathf.Clamp01(1f - (float)(hatchTick - Find.TickManager.TicksGame) / HatchTicks);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref hatchTick, "hatchTick", 0);
    }

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        if (!respawningAfterLoad && hatchTick == 0)
        {
            hatchTick = Find.TickManager.TicksGame + HatchTicks;
        }
    }

    protected override void Tick()
    {
        base.Tick();
        if (hatchTick > 0 && Find.TickManager.TicksGame >= hatchTick)
        {
            Hatch();
        }
    }

    public override string GetInspectString()
    {
        string text = base.GetInspectString() ?? "";
        if (hatchTick > 0)
        {
            if (!text.NullOrEmpty())
            {
                text += "\n";
            }
            text += LumenliskKeys.CocoonHatchesIn.Translate((hatchTick - Find.TickManager.TicksGame).ToStringTicksToPeriod());
        }
        return text;
    }

    // Кокон растёт, поэтому рисуется каждый кадр, а не запекается в сетку карты.
    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        GraphicForGrowth().Draw(drawLoc, Rotation, this);
        Comps_DrawAt(drawLoc, flip);
        Comps_PostDraw();
    }

    public void Hatch()
    {
        try
        {
            FilthMaker.TryMakeFilth(Position, Map, ThingDefOf.Filth_AmnioticFluid);

            PawnGenerationRequest request = new PawnGenerationRequest(Lumenlisk_DefOf.Lumenlisk.race.AnyPawnKind, null, PawnGenerationContext.NonPlayer, Map.Tile, forceGenerateNewPawn: true, developmentalStages: DevelopmentalStage.Newborn);
            Pawn? firstHatchling = null;
            for (int i = 0; i < HatchlingCount; i++)
            {
                Pawn pawn = PawnGenerator.GeneratePawn(request);
                if (!PawnUtility.TrySpawnHatchedOrBornPawn(pawn, this))
                {
                    Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Discard);
                    continue;
                }
                pawn.health.AddHediff(HediffMaker.MakeHediff(Lumenlisk_DefOf.Lumenlisk_Hatchling, pawn));
                firstHatchling ??= pawn;
            }

            Map.flecks.CreateFleck(FleckMaker.GetDataStatic(DrawPos, Map, Lumenlisk_DefOf.Lumenlisk_PulseRing, 1.2f));
            TaggedString text = LumenliskKeys.CocoonHatched.Translate();
            if (firstHatchling != null)
            {
                Messages.Message(text, firstHatchling, MessageTypeDefOf.PositiveEvent);
            }
            else
            {
                Messages.Message(text, MessageTypeDefOf.PositiveEvent);
            }
        }
        finally
        {
            // Разорванный кокон исчезает, ничего не оставляя.
            Destroy(DestroyMode.Vanish);
        }
    }

    private Graphic GraphicForGrowth()
    {
        int step = Mathf.Clamp(Mathf.FloorToInt(Progress * GrowthSteps), 0, GrowthSteps - 1);
        if (step != graphicStep || stepGraphic == null)
        {
            graphicStep = step;
            float scale = MinScale + (1f - MinScale) * (step + 1) / GrowthSteps;
            stepGraphic = DefaultGraphic.GetCopy(DefaultGraphic.drawSize * scale, DefaultGraphic.Shader);
        }
        return stepGraphic;
    }
}
