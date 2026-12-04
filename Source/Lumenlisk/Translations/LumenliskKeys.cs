namespace Lumenlisk;

/// <summary>
/// Ключи переводов Lumenlisk. Каждая константа 1:1 соответствует keyed-переводу
/// в Languages/{English,Russian}/Keyed/Lumenlisk.xml. Использовать LumenliskKeys.X.Translate()
/// вместо "Lumenlisk.X".Translate(), чтобы переименования ловились на этапе компиляции.
/// </summary>
public static class LumenliskKeys
{
    public const string CocoonFormed = "Lumenlisk.CocoonFormed";
    public const string CocoonFormedTamed = "Lumenlisk.CocoonFormedTamed";
    public const string CocoonHatchesIn = "Lumenlisk.CocoonHatchesIn";
    public const string CocoonHatched = "Lumenlisk.CocoonHatched";
    public const string CocoonDestroyed = "Lumenlisk.CocoonDestroyed";
    public const string CocoonCountdown = "Lumenlisk.CocoonCountdown";
    public const string CocoonCountdownMany = "Lumenlisk.CocoonCountdownMany";
    public const string CommandFormCocoon = "Lumenlisk.CommandFormCocoon";
    public const string CommandFormCocoonDesc = "Lumenlisk.CommandFormCocoonDesc";
    public const string CommandFormCocoonConfirm = "Lumenlisk.CommandFormCocoonConfirm";
    public const string CommandFormCocoonNotAdult = "Lumenlisk.CommandFormCocoonNotAdult";
    public const string CommandFormCocoonHungry = "Lumenlisk.CommandFormCocoonHungry";
    public const string CommandFormCocoonCellBlocked = "Lumenlisk.CommandFormCocoonCellBlocked";
}
