using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Собирает сообщения отсчёта последних часов: коконы, чей срок ушёл в один час, показываются
/// одним сообщением, а не по строке на каждый кокон.
/// </summary>
public class LumenliskCocoonTracker : MapComponent
{
    // Окно, в котором сообщения с одинаковым числом часов склеиваются.
    private const int FlushIntervalTicks = 250;

    private readonly Dictionary<int, List<Thing>> pending = new Dictionary<int, List<Thing>>();

    public LumenliskCocoonTracker(Map map) : base(map)
    {
    }

    public override void MapComponentTick()
    {
        if (pending.Count == 0 || !map.IsHashIntervalTick(FlushIntervalTicks))
        {
            return;
        }
        foreach (KeyValuePair<int, List<Thing>> pair in pending)
        {
            Send(pair.Key, pair.Value);
        }
        pending.Clear();
    }

    public void Announce(Thing cocoon, int hoursLeft)
    {
        if (!pending.TryGetValue(hoursLeft, out List<Thing>? list))
        {
            list = new List<Thing>();
            pending.Add(hoursLeft, list);
        }
        list.Add(cocoon);
    }

    private static void Send(int hoursLeft, List<Thing> cocoons)
    {
        // «1 hour» в ядре — отдельный ключ без числа.
        string period = hoursLeft == 1 ? "Period1Hour".Translate() : "PeriodHours".Translate(hoursLeft);
        string key = cocoons.Count == 1 ? LumenliskKeys.CocoonCountdown : LumenliskKeys.CocoonCountdownMany;
        Messages.Message(key.Translate(period).CapitalizeFirst(), new LookTargets(cocoons), MessageTypeDefOf.NeutralEvent);
    }
}
