namespace Lumenlisk;

/// <summary>
/// Ключи переводов Lumenlisk. Каждая константа 1:1 соответствует keyed-переводу
/// в Languages/{English,Russian}/Keyed/Lumenlisk.xml. Использовать LumenliskKeys.X.Translate()
/// вместо "Lumenlisk.X".Translate(), чтобы переименования ловились на этапе компиляции.
/// </summary>
public static class LumenliskKeys
{
    public const string CocoonFormed = "Lumenlisk.CocoonFormed";
    public const string CocoonHatchesIn = "Lumenlisk.CocoonHatchesIn";
    public const string CocoonHatched = "Lumenlisk.CocoonHatched";
}
