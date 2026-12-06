using Verse;

namespace Lumenlisk;

/// <summary>
/// Письмо-отсчёт последних часов перед вылуплением: уведомление справа, как о заказе с истекающим
/// сроком. Оставшееся время в подпись «(5ч)» дописывает игра — LetterWithTimeout.
/// </summary>
public class LumenliskCocoonLetter : LetterWithTimeout
{
    public TaggedString text;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref text, "text");
    }

    // Клик — камера к ближайшему кокону; письмо остаётся, пока идёт отсчёт.
    public override void OpenLetter()
    {
        CameraJumper.TryJumpAndSelect(lookTargets.PrimaryTarget);
    }

    // Письмо с таймаутом игра сама открывает в последний тик перед истечением — то есть камера сама
    // прыгала бы к кокону в момент вылупления. Отсчёт — уведомление, а не новость: открывается только кликом.
    public override bool ShouldAutomaticallyOpenLetter => false;

    protected override string GetMouseoverText()
    {
        return text;
    }
}
