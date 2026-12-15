using RimWorld.Planet;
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

    // Клик — камера к ближайшему кокону; письмо остаётся, пока идёт отсчёт. Карты с коконами может уже
    // не быть: поселение бросили, а запись письма осталась в архиве — тогда камера никуда не едет.
    public override void OpenLetter()
    {
        GlobalTargetInfo target = lookTargets.PrimaryTarget;
        if (CameraJumper.CanJump(target))
        {
            CameraJumper.TryJumpAndSelect(target);
        }
    }

    // Письмо с таймаутом игра сама открывает в последний тик перед истечением — то есть камера сама
    // прыгала бы к кокону в момент вылупления. Отсчёт — уведомление, а не новость: открывается только кликом.
    public override bool ShouldAutomaticallyOpenLetter => false;

    protected override string GetMouseoverText()
    {
        return text;
    }
}
