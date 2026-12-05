using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Держит письмо-отсчёт последних часов: одно на карту, по ближайшему из коконов, которым осталось
/// 6 часов или меньше.
/// </summary>
public class LumenliskCocoonTracker : MapComponent
{
    // Последние часы перед вылуплением.
    public const int CountdownTicks = 15000;

    private const int RefreshIntervalTicks = 250;

    // Письмо лежит в стеке писем игры (Letter — ILoadReferenceable), здесь только ссылка.
    private LumenliskCocoonLetter? letter;

    // Игрок убрал письмо правой кнопкой: не возвращать, пока окно отсчёта не опустеет.
    private bool dismissed;

    private readonly List<Building_LumenliskCocoon> due = new List<Building_LumenliskCocoon>();

    public LumenliskCocoonTracker(Map map) : base(map)
    {
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref letter, "countdownLetter");
        Scribe_Values.Look(ref dismissed, "countdownLetterDismissed", false);
    }

    public override void MapComponentTick()
    {
        if (map.IsHashIntervalTick(RefreshIntervalTicks))
        {
            Refresh();
        }
    }

    public void Refresh()
    {
        int earliestTick = int.MaxValue;
        due.Clear();
        List<Thing> cocoons = map.listerThings.ThingsOfDef(Lumenlisk_DefOf.Lumenlisk_Cocoon);
        for (int i = 0; i < cocoons.Count; i++)
        {
            if (cocoons[i] is Building_LumenliskCocoon cocoon && cocoon.TicksLeft <= CountdownTicks)
            {
                due.Add(cocoon);
                if (cocoon.HatchTick < earliestTick)
                {
                    earliestTick = cocoon.HatchTick;
                }
            }
        }
        // Ссылка есть, а письма в стеке нет: либо оно истекло само (вместе с вылуплением), либо игрок
        // убрал его правой кнопкой.
        if (letter != null && !Find.LetterStack.LettersListForReading.Contains(letter))
        {
            dismissed = !letter.TimeoutPassed;
            letter = null;
        }
        if (due.Count == 0)
        {
            if (letter != null)
            {
                Find.LetterStack.RemoveLetter(letter);
                letter = null;
            }
            dismissed = false;
            return;
        }
        if (letter == null)
        {
            if (dismissed)
            {
                return;
            }
            letter = new LumenliskCocoonLetter
            {
                ID = Find.UniqueIDsManager.GetNextLetterID(),
                def = LetterDefOf.NeutralEvent
            };
            Fill(earliestTick);
            Find.LetterStack.ReceiveLetter(letter);
        }
        else
        {
            Fill(earliestTick);
        }
    }

    // Подпись и текст — по числу коконов в окне, срок — ближайший; оставшиеся часы в подпись дописывает игра.
    private void Fill(int earliestTick)
    {
        bool many = due.Count > 1;
        letter!.Label = (many ? LumenliskKeys.CocoonLetterLabelMany : LumenliskKeys.CocoonLetterLabel).Translate();
        letter.text = (many ? LumenliskKeys.CocoonLetterTextMany : LumenliskKeys.CocoonLetterText).Translate();
        letter.lookTargets = new LookTargets(due);
        letter.disappearAtTick = earliestTick;
    }
}
