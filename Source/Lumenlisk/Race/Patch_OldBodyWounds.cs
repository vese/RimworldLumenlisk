using HarmonyLib;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Раны из сейвов сборки с телом змеи: игра хранит часть раны как «тело и номер» и после загрузки держит
/// её, даже когда такого тела у зверя больше нет. Постфикс чтения набора хедиффов перевешивает такие раны
/// на одноимённые части нынешнего тела — иначе рана не снижает прочность нынешних частей, а инфекция
/// такой раны пишет ошибку «Tried to add health diff to missing part». Сам перенос — LumenliskBodyWounds.
/// </summary>
[HarmonyPatch(typeof(HediffSet), nameof(HediffSet.ExposeData))]
public static class Patch_OldBodyWounds
{
    public static void Postfix(HediffSet __instance)
    {
        // Набор читается дважды. В первом проходе (LoadingVars) у хедиффов ещё нет пешки — игра привязывает
        // их к пешке и чистит список только во втором (ResolvingCrossRefs), поэтому перенос идёт после него.
        // Сохранение и обратные вызовы после загрузки постфикс не трогает.
        if (Scribe.mode == LoadSaveMode.ResolvingCrossRefs)
        {
            LumenliskBodyWounds.Adopt(__instance);
        }
    }
}
