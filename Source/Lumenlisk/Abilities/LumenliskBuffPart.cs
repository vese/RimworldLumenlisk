using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Часть тела, на которую вешаются полезные эффекты мода. Карточка здоровья подписывает красным
/// «Всё тело» любой хедифф без части — вредный или полезный; так выглядит и го-сок. Эффект
/// союзника — про зрение, поэтому берётся глаз; без глаза — мозг, без него — туловище.
/// Действие эффекта задано статами стадии и от части не зависит.
/// </summary>
public static class LumenliskBuffPart
{
    public static BodyPartRecord? For(Pawn pawn)
    {
        // GetBrain — первый имеющийся источник сознания расы: у животных и насекомых он свой.
        return FirstPresent(pawn, BodyPartDefOf.Eye) ?? pawn.health.hediffSet.GetBrain() ?? CorePart(pawn);
    }

    private static BodyPartRecord? FirstPresent(Pawn pawn, BodyPartDef def)
    {
        foreach (BodyPartRecord part in pawn.RaceProps.body.GetPartsWithDef(def))
        {
            if (!pawn.health.hediffSet.PartIsMissing(part))
            {
                return part;
            }
        }
        return null;
    }

    private static BodyPartRecord? CorePart(Pawn pawn)
    {
        BodyPartRecord core = pawn.RaceProps.body.corePart;
        return pawn.health.hediffSet.PartIsMissing(core) ? null : core;
    }
}
