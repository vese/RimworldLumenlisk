using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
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

    // Сроки коконов, о которых игрок уже получил письмо и убрал его: о них не напоминать, пока окно
    // не опустеет. О коконе, который войдёт в окно позже, письмо приходит снова. Сроки, а не ссылки:
    // коконы к этому моменту обычно уже исчезли. Не readonly: загрузчик сейва вправе обнулить список.
    private List<int> dismissedTicks = new List<int>();

    private readonly List<Building_LumenliskCocoon> due = new List<Building_LumenliskCocoon>();

    public LumenliskCocoonTracker(Map map) : base(map)
    {
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref letter, "countdownLetter");
        Scribe_Collections.Look(ref dismissedTicks, "countdownLetterDismissedTicks");
    }

    public override void MapComponentTick()
    {
        if (map.IsHashIntervalTick(RefreshIntervalTicks))
        {
            Refresh();
        }
    }

    // Карта ушла — поселение бросили, закрылась временная карта. Компонент больше не тикает, и письмо
    // само не снялось бы до срока вылупления: висело бы с целями на исчезнувшей карте.
    public override void MapRemoved()
    {
        if (letter != null && Find.LetterStack.LettersListForReading.Contains(letter))
        {
            Find.LetterStack.RemoveLetter(letter);
        }
        letter = null;
    }

    // Вызывается и самим коконом при исчезновении (Building_LumenliskCocoon.Destroy): письмо обновляется
    // сразу, а не в следующий цикл — до 250 тиков письмо висело бы с ушедшим коконом среди целей.
    public void Refresh()
    {
        dismissedTicks ??= new List<int>();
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
        // убрал его правой кнопкой — тогда запомнить, о ком оно было.
        if (letter != null && !Find.LetterStack.LettersListForReading.Contains(letter))
        {
            if (!letter.TimeoutPassed)
            {
                RememberDismissed();
            }
            letter = null;
        }
        if (due.Count == 0)
        {
            if (letter != null)
            {
                Find.LetterStack.RemoveLetter(letter);
                letter = null;
            }
            dismissedTicks.Clear();
            return;
        }
        if (letter == null)
        {
            // Новый в окне — тот, о котором письма ещё не было.
            if (!HasNewCocoon())
            {
                return;
            }
            dismissedTicks.Clear();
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

    // Показанным считается то, что было целями письма: между его появлением и проверкой в окно мог
    // войти кокон, о котором игрок письма ещё не видел. Целей нет (письмо почему-то пустое) — текущее окно.
    private void RememberDismissed()
    {
        RememberTargets(letter!.lookTargets.targets);
        if (dismissedTicks.Count == 0)
        {
            RememberTicks(due);
        }
    }

    private void RememberTargets(List<GlobalTargetInfo> targets)
    {
        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i].Thing is Building_LumenliskCocoon cocoon)
            {
                RememberTick(cocoon.HatchTick);
            }
        }
    }

    private void RememberTicks(List<Building_LumenliskCocoon> cocoons)
    {
        for (int i = 0; i < cocoons.Count; i++)
        {
            RememberTick(cocoons[i].HatchTick);
        }
    }

    private void RememberTick(int tick)
    {
        if (!dismissedTicks.Contains(tick))
        {
            dismissedTicks.Add(tick);
        }
    }

    private bool HasNewCocoon()
    {
        for (int i = 0; i < due.Count; i++)
        {
            if (!dismissedTicks.Contains(due[i].HatchTick))
            {
                return true;
            }
        }
        return false;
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
