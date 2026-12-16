using RimWorld;
using Verse;

namespace Lumenlisk;

[DefOf]
public static class Lumenlisk_DefOf
{
    public static ThingDef Lumenlisk = null!;
    public static ThingDef Lumenlisk_Domestic = null!;
    public static ThingDef Lumenlisk_Leather = null!;
    public static ThingDef Lumenlisk_Cocoon = null!;
    public static ThingDef Filth_LumenliskFluid = null!;
    public static AbilityDef Lumenlisk_Disorientation = null!;
    public static HediffDef Lumenlisk_Disoriented = null!;
    public static HediffDef Lumenlisk_Illuminated = null!;
    public static HediffDef Lumenlisk_VitalityGlow = null!;
    public static HediffDef Lumenlisk_Hatchling = null!;
    // Флеки кокона: читает LumenliskEffects (CocoonHatched, CocoonDestroyed) — зелёные кольцо, вспышка и пылинки
    // при вылуплении и гибели кокона, кляксы жидкости при гибели. Флеки способностей (Lumenlisk_PulseRing,
    // Lumenlisk_RingWarm, Lumenlisk_FlashCyan, Lumenlisk_FlashWarm, Lumenlisk_SparkCyan, Lumenlisk_MoteWarm) полей
    // DefOf не имеют: код берёт их из полей CompProperties_AbilityPulse и HediffCompProperties_VitalityAura, заполненных
    // из XML способностей (ringFleck, flashFleck, sparkFleck, moteFleck — Defs/Lumenlisk_Abilities.xml).
    public static FleckDef Lumenlisk_RingGreen = null!;
    public static FleckDef Lumenlisk_FlashGreen = null!;
    public static FleckDef Lumenlisk_MoteGreen = null!;
    public static FleckDef Lumenlisk_CocoonSlime = null!;
}
