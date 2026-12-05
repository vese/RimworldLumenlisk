using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Lumenlisk;

public class Building_LumenliskCocoon : Building
{
    // Развитие длится 3 суток.
    private const int HatchTicks = 180000;

    private const int HatchlingCount = 2;

    // Спрайт растёт ступенями: графика кэшируется по ступени, а не по каждому кокону.
    private const int GrowthSteps = 4;

    private const float MinScale = 0.6f;

    // Последние часы перед вылуплением отсчитываются сообщениями: 6, 5, 4 … 1.
    private const int CountdownHours = 6;

    private const int TicksPerHour = 2500;

    private const int CountdownCheckIntervalTicks = 60;

    private int hatchTick;

    // Час, о котором уже сообщено; до первого сообщения отсчёта не было.
    private int announcedHour = CountdownHours + 1;

    // Кого выпустить: вид и черты родителя (для Animal Traits System). Фракции у детёнышей нет
    // никогда — их нужно приручить, а вид «одомашненный» приручается легко.
    private PawnKindDef? hatchlingKind;

    private List<HediffDef> parentTraits = new List<HediffDef>();

    private int graphicStep = -1;

    private Graphic? stepGraphic;

    public float Progress => hatchTick <= 0 ? 0f : Mathf.Clamp01(1f - (float)(hatchTick - Find.TickManager.TicksGame) / HatchTicks);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref hatchTick, "hatchTick", 0);
        Scribe_Values.Look(ref announcedHour, "announcedHour", CountdownHours + 1);
        Scribe_Defs.Look(ref hatchlingKind, "hatchlingKind");
        Scribe_Collections.Look(ref parentTraits, "parentTraits", LookMode.Def);
    }

    // Вызывается до спавна — из CompLumenlisk.FormCocoon.
    public void SetupHatchlings(PawnKindDef kind, List<HediffDef> traits)
    {
        hatchlingKind = kind;
        parentTraits = traits;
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
        if (hatchTick <= 0)
        {
            return;
        }
        int ticksGame = Find.TickManager.TicksGame;
        if (ticksGame >= hatchTick)
        {
            Hatch();
            return;
        }
        if (this.IsHashIntervalTick(CountdownCheckIntervalTicks))
        {
            UpdateCountdown(ticksGame);
        }
    }

    private void UpdateCountdown(int ticksGame)
    {
        int hoursLeft = Mathf.CeilToInt((hatchTick - ticksGame) / (float)TicksPerHour);
        if (hoursLeft > CountdownHours)
        {
            // Срок сдвинули назад (режим разработчика) — отсчёт начнётся заново.
            announcedHour = CountdownHours + 1;
            return;
        }
        if (hoursLeft < 1 || hoursLeft >= announcedHour)
        {
            return;
        }
        announcedHour = hoursLeft;
        Map.GetComponent<LumenliskCocoonTracker>().Announce(this, hoursLeft);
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
            // Коконы из старых сейвов не помнят родителя — из них выходят дикие звери, как раньше.
            // Без фракции: детёнышей нужно приручить, а вид «одомашненный» приручается легко.
            PawnGenerationRequest request = new PawnGenerationRequest(hatchlingKind ?? Lumenlisk_DefOf.Lumenlisk.race.AnyPawnKind, null, PawnGenerationContext.NonPlayer, Map.Tile, forceGenerateNewPawn: true, developmentalStages: DevelopmentalStage.Newborn);
            Pawn? firstHatchling = null;
            List<Pawn> hatchlings = new List<Pawn>();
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
                hatchlings.Add(pawn);
            }
            for (int j = 0; j < hatchlings.Count; j++)
            {
                AnimalTraitsCompat.AssignTraits(hatchlings[j], parentTraits);
            }

            FilthMaker.TryMakeFilth(Position, Map, Lumenlisk_DefOf.Filth_LumenliskFluid, 1);
            LumenliskEffects.CocoonHatched(this);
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

    // Убит уроном или огнём: сообщение, эффекты и грязь. Вызывается, пока кокон ещё на карте.
    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        if (mode == DestroyMode.KillFinalize && Spawned)
        {
            LumenliskEffects.CocoonDestroyed(this);
            Messages.Message(LumenliskKeys.CocoonDestroyed.Translate().CapitalizeFirst(), new TargetInfo(Position, Map), MessageTypeDefOf.NegativeEvent);
        }
        base.Destroy(mode);
    }

    // Сдвигает срок вылупления — для действий режима разработчика.
    public void ShiftHatchTick(int deltaTicks)
    {
        hatchTick = Mathf.Max(Find.TickManager.TicksGame + 1, hatchTick + deltaTicks);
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
