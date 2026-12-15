using UnityEngine;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Mod entry point: настройки мода.
/// </summary>
public class LumenliskMod : Mod
{
    public static LumenliskSettings Settings { get; private set; } = new LumenliskSettings();

    public LumenliskMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<LumenliskSettings>();
    }

    public override string SettingsCategory()
    {
        return "Lumenlisk";
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        Listing_Standard listing = new Listing_Standard();
        listing.Begin(inRect);
        // У каждой кнопки пояснение своего режима в подсказке, под кнопками — пояснение выбранного.
        listing.Label(LumenliskKeys.SettingsFleeTitle.Translate());
        if (listing.RadioButton(LumenliskKeys.SettingsFleeConstant.Translate(), Settings.fleeCheckEveryHalfSecond, 0f, LumenliskKeys.SettingsFleeConstantDesc.Translate()))
        {
            Settings.fleeCheckEveryHalfSecond = true;
        }
        if (listing.RadioButton(LumenliskKeys.SettingsFleeOnDecision.Translate(), !Settings.fleeCheckEveryHalfSecond, 0f, LumenliskKeys.SettingsFleeOnDecisionDesc.Translate()))
        {
            Settings.fleeCheckEveryHalfSecond = false;
        }
        listing.Label((Settings.fleeCheckEveryHalfSecond ? LumenliskKeys.SettingsFleeConstantDesc : LumenliskKeys.SettingsFleeOnDecisionDesc).Translate());
        // Весов в настройках нет: подсказка ведёт к стороннему моду, который задаёт частоту зверей по биомам.
        listing.Gap();
        listing.Label(LumenliskKeys.SettingsWeightsHint.Translate());
        listing.End();
    }
}
