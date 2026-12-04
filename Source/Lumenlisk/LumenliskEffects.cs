using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Lumenlisk;

/// <summary>
/// Общие визуальные и звуковые эффекты: применение способностей, вылупление и гибель кокона.
/// Скорость роста кольца задана в дефах (growthRate у fleck — общая для всех экземпляров),
/// поэтому на каждое применение своё кольцо: Lumenlisk_PulseRing — радиус 8, Lumenlisk_RingWarm — 6,
/// Lumenlisk_RingGreen — вылупление и гибель кокона.
/// </summary>
public static class LumenliskEffects
{
    private const int SparkCount = 18;

    private const int MoteCount = 14;

    public static void CastPulse(Pawn caster, float radius, FleckDef? ring, FleckDef? flash, FleckDef? spark, FleckDef? mote, SoundDef? sound)
    {
        Map map = caster.Map;
        Vector3 loc = caster.DrawPos;
        if (sound != null)
        {
            sound.PlayOneShot(SoundInfo.InMap(new TargetInfo(caster)));
        }
        if (flash != null)
        {
            map.flecks.CreateFleck(FleckMaker.GetDataStatic(loc, map, flash, radius * 0.7f));
        }
        if (ring != null)
        {
            map.flecks.CreateFleck(FleckMaker.GetDataStatic(loc, map, ring, 0.05f));
        }
        if (spark != null && loc.ShouldSpawnMotesAt(map))
        {
            for (int i = 0; i < SparkCount; i++)
            {
                FleckCreationData data = FleckMaker.GetDataStatic(loc, map, spark, Rand.Range(0.5f, 0.95f));
                data.velocityAngle = (float)i / SparkCount * 360f + Rand.Range(-9f, 9f);
                data.velocitySpeed = Rand.Range(3f, 7f);
                data.velocity = new Vector3(0f, Rand.Range(1.5f, 3f), 0f);
                data.airTimeLeft = Rand.Range(0.15f, 0.35f);
                data.rotationRate = Rand.Range(-6f, 6f);
                map.flecks.CreateFleck(data);
            }
        }
        if (mote != null && loc.ShouldSpawnMotesAt(map))
        {
            for (int i = 0; i < MoteCount; i++)
            {
                Vector3 at = loc + new Vector3(Rand.Range(-0.8f, 0.8f), 0f, Rand.Range(-0.5f, 0.5f));
                FleckCreationData data = FleckMaker.GetDataStatic(at, map, mote, Rand.Range(0.25f, 0.5f));
                data.velocity = new Vector3(Rand.Range(-0.1f, 0.1f), Rand.Range(0.7f, 1.5f), Rand.Range(-0.1f, 0.1f));
                map.flecks.CreateFleck(data);
            }
        }
    }

    // Кокон лопнул сам: мягкая зелёная вспышка, кольцо и пылинки.
    public static void CocoonHatched(Building cocoon)
    {
        Map map = cocoon.Map;
        Vector3 loc = cocoon.DrawPos;
        map.flecks.CreateFleck(FleckMaker.GetDataStatic(loc, map, Lumenlisk_DefOf.Lumenlisk_FlashGreen, 3f));
        map.flecks.CreateFleck(FleckMaker.GetDataStatic(loc, map, Lumenlisk_DefOf.Lumenlisk_RingGreen, 0.05f));
        if (loc.ShouldSpawnMotesAt(map))
        {
            for (int i = 0; i < 10; i++)
            {
                Vector3 at = loc + new Vector3(Rand.Range(-0.6f, 0.6f), 0f, Rand.Range(-0.4f, 0.4f));
                FleckCreationData data = FleckMaker.GetDataStatic(at, map, Lumenlisk_DefOf.Lumenlisk_MoteGreen, Rand.Range(0.25f, 0.45f));
                data.velocity = new Vector3(Rand.Range(-0.1f, 0.1f), Rand.Range(0.6f, 1.3f), Rand.Range(-0.1f, 0.1f));
                map.flecks.CreateFleck(data);
            }
        }
    }

    // Кокон убит: звук лопнувшего кокона, брызги, застывшие кляксы и грязь вокруг. Вызывается до Destroy.
    public static void CocoonDestroyed(Building cocoon)
    {
        Map map = cocoon.Map;
        IntVec3 cell = cocoon.Position;
        Vector3 loc = cocoon.DrawPos;
        SoundDefOf.CocoonDestroyed.PlayOneShot(SoundInfo.InMap(new TargetInfo(cocoon)));
        map.flecks.CreateFleck(FleckMaker.GetDataStatic(loc, map, Lumenlisk_DefOf.Lumenlisk_FlashGreen, 3.5f));
        map.flecks.CreateFleck(FleckMaker.GetDataStatic(loc, map, Lumenlisk_DefOf.Lumenlisk_RingGreen, 0.05f));
        for (int i = 0; i < 5; i++)
        {
            Vector3 at = loc + new Vector3(Rand.Range(-0.6f, 0.6f), 0f, Rand.Range(-0.6f, 0.6f));
            FleckCreationData data = FleckMaker.GetDataStatic(at, map, Lumenlisk_DefOf.Lumenlisk_CocoonSlime, Rand.Range(0.8f, 1.4f));
            data.rotation = Rand.Range(0f, 360f);
            map.flecks.CreateFleck(data);
        }
        if (loc.ShouldSpawnMotesAt(map))
        {
            for (int i = 0; i < 12; i++)
            {
                FleckCreationData data = FleckMaker.GetDataStatic(loc, map, Lumenlisk_DefOf.Lumenlisk_MoteGreen, Rand.Range(0.3f, 0.55f));
                data.velocityAngle = Rand.Range(0f, 360f);
                data.velocitySpeed = Rand.Range(2f, 5f);
                data.velocity = new Vector3(0f, Rand.Range(1.5f, 3f), 0f);
                data.airTimeLeft = Rand.Range(0.2f, 0.4f);
                map.flecks.CreateFleck(data);
            }
        }
        List<IntVec3> cells = new List<IntVec3> { cell };
        for (int j = 0; j < 3; j++)
        {
            IntVec3 c = cell + new IntVec3(Rand.RangeInclusive(-1, 1), 0, Rand.RangeInclusive(-1, 1));
            if (c.InBounds(map) && !cells.Contains(c) && !c.Filled(map))
            {
                cells.Add(c);
            }
        }
        for (int k = 0; k < cells.Count; k++)
        {
            FilthMaker.TryMakeFilth(cells[k], map, Lumenlisk_DefOf.Filth_LumenliskFluid, k == 0 ? 2 : 1);
        }
    }
}
