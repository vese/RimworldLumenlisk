using System.Collections.Generic;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Раны на частях чужого тела — из сейвов сборки, где зверь имел тело змеи. Игра хранит часть раны
/// как «тело и номер» и после загрузки держит её, даже когда такого тела у зверя больше нет: вне тела
/// рана не снижает прочность нынешних частей, а инфекция такой раны пишет ошибку
/// «Tried to add health diff to missing part». Раны перевешиваются на одноимённые части нынешнего тела.
/// </summary>
public static class LumenliskBodyWounds
{
    // Части тела змеи, у которых в четвероногом теле нет одноимённого дефа.
    private static readonly Dictionary<string, string> RenamedParts = new()
    {
        { "SnakeBody", "Body" },
        { "SnakeHead", "Head" },
        { "SnakeMouth", "AnimalJaw" },
    };

    // Вызывается после второго прохода чтения набора хедиффов: хедиффы уже привязаны к пешке.
    // Часть без соответствия — рана снимается; таких частей в Core нет, запас на случай другого прежнего тела.
    public static void Adopt(HediffSet hediffSet)
    {
        Pawn pawn = hediffSet.pawn;
        List<Hediff> hediffs = hediffSet.hediffs;
        if (pawn == null || hediffs.Count == 0 || !CompLumenlisk.IsLumenlisk(pawn.def))
        {
            return;
        }
        BodyDef body = pawn.RaceProps.body;
        bool changed = false;
        for (int i = hediffs.Count - 1; i >= 0; i--)
        {
            Hediff hediff = hediffs[i];
            BodyPartRecord? old = hediff.Part;
            if (old == null || old.body == body)
            {
                continue;
            }
            BodyPartRecord? part = FindEquivalent(body, old);
            if (part == null)
            {
                hediffs.RemoveAt(i);
            }
            else
            {
                hediff.Part = part;
            }
            changed = true;
        }
        if (changed)
        {
            hediffSet.DirtyCache();
        }
    }

    // Органы, глаза и нос совпадают по дефу и подписи («left eye», «right lung»); парные части различает подпись.
    private static BodyPartRecord? FindEquivalent(BodyDef body, BodyPartRecord old)
    {
        if (!RenamedParts.TryGetValue(old.def.defName, out string? defName))
        {
            defName = old.def.defName;
        }
        foreach (BodyPartRecord part in body.AllParts)
        {
            if (part.def.defName == defName && part.customLabel == old.customLabel)
            {
                return part;
            }
        }
        return null;
    }
}
