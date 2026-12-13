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

    private int hatchTick;

    // Кого выпустить: вид и черты родителя (для Animal Traits System). Фракции у детёнышей нет
    // никогда — их нужно приручить, а вид «одомашненный» приручается легко.
    private PawnKindDef? hatchlingKind;

    private List<HediffDef> parentTraits = new List<HediffDef>();

    private int graphicStep = -1;

    private Graphic? stepGraphic;

    public float Progress => hatchTick <= 0 ? 0f : Mathf.Clamp01(1f - (float)(hatchTick - Find.TickManager.TicksGame) / HatchTicks);

    // Тик вылупления и сколько до него осталось — по ним работает письмо-отсчёт (LumenliskCocoonTracker).
    public int HatchTick => hatchTick;

    public int TicksLeft => hatchTick - Find.TickManager.TicksGame;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref hatchTick, "hatchTick", 0);
        Scribe_Defs.Look(ref hatchlingKind, "hatchlingKind");
        Scribe_Collections.Look(ref parentTraits, "parentTraits", LookMode.Def);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            // Кокон из старого сейва не помнит черт родителя: у отсутствующего в сейве узла загрузчик оставляет
            // список пустой ссылкой.
            parentTraits ??= new List<HediffDef>();
        }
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
                // Из кокона выходят сытыми и выспавшимися — иначе новорождённый бросается к еде в первый же час.
                pawn.needs.food.CurLevelPercentage = 1f;
                pawn.needs.rest.CurLevelPercentage = 1f;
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
        Map map = Map;
        if (mode == DestroyMode.KillFinalize && Spawned)
        {
            LumenliskEffects.CocoonDestroyed(this);
            Messages.Message(LumenliskKeys.CocoonDestroyed.Translate().CapitalizeFirst(), new TargetInfo(Position, Map), MessageTypeDefOf.NegativeEvent);
        }
        base.Destroy(mode);
        // Письмо-отсчёт пересчитать сразу: его срок — срок ближайшего кокона, и без этого при вылуплении
        // первого из нескольких коконов письмо на четверть секунды исчезало и приходило заново.
        if (map != null && Find.Maps.Contains(map))
        {
            map.GetComponent<LumenliskCocoonTracker>()?.Refresh();
        }
    }

    // Сдвигает срок вылупления — для гизмо режима бога.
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
