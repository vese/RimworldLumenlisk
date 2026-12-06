using System.Collections.Generic;
using LudeonTK;
using RimWorld;
using Verse;

namespace Lumenlisk;

/// <summary>
/// Способность люменлиска. В режиме бога кнопка сброса кулдауна подписывается именем способности.
/// Ванильные кнопки двух способностей называются одинаково («DEV: Reset cooldown»), а одинаковые гизмо
/// игра склеивает в одно — одной кнопкой сбрасывались обе способности. Своей кнопки применения мод
/// не добавляет: обычные гизмо способностей в режиме бога работают и без дрессировки.
/// </summary>
public class Ability_Lumenlisk : Ability
{
    // По этому конструктору загрузчик сейва восстанавливает способности: в сейве лежит имя класса,
    // а конструктор игра ищет с одним аргументом — пешкой. Без него после загрузки способности теряются.
    public Ability_Lumenlisk(Pawn pawn) : base(pawn)
    {
    }

    public Ability_Lumenlisk(Pawn pawn, AbilityDef def) : base(pawn, def)
    {
    }

    public override IEnumerable<Command> GetGizmos()
    {
        foreach (Command command in base.GetGizmos())
        {
            // Гизмо самой способности — Command_Ability; остальное действие — ванильный сброс кулдауна.
            if (command is Command_Action && !(command is Command_Ability))
            {
                command.defaultLabel = "DEV: Reset cooldown: " + def.LabelCap;
            }
            yield return command;
        }
    }
}
