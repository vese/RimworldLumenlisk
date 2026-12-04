# Схемы фич

Какие фичи есть в моде и как они связаны. Фича — папка в `Source/Lumenlisk/`; в скобках у узлов —
пути к типам. Рёбра — ссылки на типы и вызовы, вычисленные по коду; подписи поясняют отношение.
Поведение — в `Specs/`, приёмы и проверенный API — в `AGENTS.md`.

Условные обозначения:

- сплошная стрелка — прямая ссылка на тип или вызов;
- пунктирная — Harmony-патч или связь через дефы;
- зелёным — точки входа мода, жёлтым — RimWorld, синим — способности и их эффекты.

Оглавление: [Проект мода](#проект-мода) · [Точки входа и патчи](#точки-входа-и-патчи) ·
[Зверь: автоматика и урон](#зверь-автоматика-и-урон) · [Способности](#способности) ·
[Кокон](#кокон) · [Свет](#свет) · [Бегство](#бегство) · [Зависимости фич](#зависимости-фич)

## Проект мода

На выходе одна DLL — `Lumenlisk.dll`, по сборке на версию игры (`1.6/Assemblies` и `1.7/Assemblies`).
Harmony нужен только на компиляции: в игру его ставит отдельный мод.

```mermaid
flowchart LR
    MOD["Lumenlisk.dll<br/>Source/Lumenlisk<br/>раса и автоматика · способности · кокон · свет · бегство"]
    HARM["Harmony<br/>мод brrainz.harmony"]
    RW["RimWorld 1.6 и 1.7<br/>животные · способности · сетка света · ShotReport"]:::vanilla

    MOD -->|"только на компиляции:<br/>атрибуты патчей"| HARM
    MOD -.->|"два Harmony-постфикса"| RW
    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```

## Точки входа и патчи

Все Harmony-патчи лежат в сборке мода; применяет их один статический конструктор —
`System/Lumenlisk_HarmonyInit`. Класс мода `LumenliskMod` пуст: настроек у мода нет.

```mermaid
flowchart LR
    INIT["System/Lumenlisk_HarmonyInit<br/>[StaticConstructorOnStartup]"]:::entry
    DEFOF["System/Lumenlisk_DefOf<br/>[DefOf]: имена дефов мода"]:::entry

    INIT -->|"PatchAll(сборка мода)"| P

    subgraph P["Патчи мода"]
        PL["Leather/Patch_LeatherGlower<br/>постфикс ThingWithComps.InitializeComps"]
        PS["Abilities/Patch_ShotReport<br/>постфикс ShotReport.HitReportFor"]
    end

    subgraph RW["RimWorld"]
        TWC["ThingWithComps.InitializeComps"]:::vanilla
        SR["ShotReport.HitReportFor"]:::vanilla
    end

    PL -->|"добавляет CompGlower вещам из люмчешуи"| TWC
    PS -->|"эхолокация: множители погоды и дыма = 1"| SR
    DEFOF -.->|"Lumenlisk_Leather · Lumenlisk_Echolocation"| P

    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```

## Зверь: автоматика и урон

`Race/CompLumenlisk` — компонент на `ThingDef Lumenlisk`. Тик ведёт две проверки раз в
250 тиков; урон обрабатывается отдельно, в момент ранения.

```mermaid
flowchart LR
    subgraph C["Race/CompLumenlisk"]
        T["CompTick<br/>только бодрый, живой, не лежачий, без психоза"]
        D["PostPostApplyDamage"]
        MEM["lastAttacker · lastAttackerTick<br/>память 600 тиков"]
        TREAT["TreatsAsEnemy(thing)<br/>кто враг дикой особи"]
    end

    T -->|"навык «Дезориентация» выучен,<br/>враг в радиусе 10"| CAST["Ability.QueueCastingJob(зверь)"]:::ability
    T -->|"дикий, взрослый, сытость > 80 %,<br/>клетка свободна, MTB 7500"| COCOON["FormCocoon"]
    D -->|"урон > 0 и зверь выжил"| CAST
    D -->|"запоминает Instigator"| MEM
    MEM --> TREAT
    COCOON -->|"Destroy(Vanish) → WorldPawns.RemovePawn → Discard"| PAWN["Pawn"]:::vanilla
    COCOON -->|"GenSpawn.Spawn"| CO["ThingDef Lumenlisk_Cocoon"]
    COCOON -->|"сообщение CocoonFormed"| MSG["Messages.Message"]:::vanilla

    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
    classDef ability fill:#e8f0fe,stroke:#4285f4,color:#174ea6;
```

## Способности

Обе способности — один класс эффекта `CompAbilityEffect_Pulse`; различаются дефами: радиусом,
кулдауном и хедиффами. Цели отбирает сама игра по радиусу `Ability_EffectRadius`.

```mermaid
flowchart LR
    K["PawnKindDef Lumenlisk<br/>abilities: Disorientation · VitalityLight"]
    TR["TrainableDef ×2<br/>CompAbilityEffect_RequiresTrainable<br/>гизмо только после обучения"]
    AB["Ability"]:::vanilla
    V["Verb_CastAbility<br/>nonInterruptingSelfCast"]:::vanilla
    E["Abilities/CompAbilityEffect_Pulse<br/>HediffFor(pawn)"]:::ability
    H["HediffDef<br/>Lumenlisk_Disoriented · Lumenlisk_Echolocation · Lumenlisk_Vitality"]:::ability
    F["FleckDef Lumenlisk_PulseRing"]

    K -->|"выдаёт обе способности пешке"| AB
    TR -.->|"ShouldHideGizmo"| AB
    AB --> V
    V -->|"Activate: вещи в радиусе 8 / 6"| E
    E -->|"врагам — HostileTo"| H
    E -->|"союзникам — есть фракция"| H
    E -->|"PostApplied: кольцо"| F
    E -->|"дикая особь: кто враг — решает"| CL["Race/CompLumenlisk.TreatsAsEnemy"]
    PS["Abilities/Patch_ShotReport"] -.->|"эхолокация игнорирует погоду и дым"| SR["ShotReport"]:::vanilla

    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
    classDef ability fill:#e8f0fe,stroke:#4285f4,color:#174ea6;
```

## Кокон

`Cocoon/Building_LumenliskCocoon` — не здание в грунте, растёт и лопается по своему тику.

```mermaid
flowchart LR
    B["Cocoon/Building_LumenliskCocoon<br/>hatchTick · Progress · DrawAt (4 ступени роста)"]
    HAT["Hatch"]
    SP["PawnUtility.TrySpawnHatchedOrBornPawn"]:::vanilla
    HED["Hediff Lumenlisk_Hatchling<br/>120 000 тиков"]:::ability

    B -->|"Tick: TicksGame ≥ hatchTick (180 000)"| HAT
    B -->|"GetInspectString: CocoonHatchesIn"| KEYS["Translations/LumenliskKeys"]
    HAT -->|"Filth_AmnioticFluid + кольцо"| MAP["Map"]:::vanilla
    HAT -->|"PawnGenerator ×2, Newborn, без фракции"| SP
    SP -->|"AddHediff"| HED
    HAT -->|"сообщение CocoonHatched"| MSG["Messages.Message"]:::vanilla
    HAT -->|"finally: Destroy(Vanish)"| B

    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
    classDef ability fill:#e8f0fe,stroke:#4285f4,color:#174ea6;
```

## Свет

Три источника, одна сетка света. Зверь — единственная пешка с `CompGlower` (в ванили таких нет),
поэтому при переезде источник перерегистрируется вручную.

```mermaid
flowchart LR
    G1["Race/CompGlower_Moving : CompGlower<br/>CompTick: смена клетки"]
    G2["CompGlower кокона<br/>в ThingDef Lumenlisk_Cocoon"]:::vanilla
    PL["Leather/Patch_LeatherGlower"]
    TWC["ThingWithComps.InitializeComps"]:::vanilla
    GG["GlowGrid<br/>RegisterGlower · DeRegisterGlower"]:::vanilla

    G1 -->|"радиус 2"| GG
    G2 -->|"радиус 2"| GG
    PL -.->|"CompGlower радиус 1 вещам из люмчешуи"| TWC
    TWC --> GG
    GG -->|"GroundGlowAt: max(r, g, b) / 255 × 3,6, не выше 0,5"| G["Освещённость клетки"]

    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```

## Бегство

Вставка в ванильные деревья животных по тегу; хук общий, поэтому узел сам проверяет расу.

```mermaid
flowchart LR
    TT["ThinkTreeDef Lumenlisk_FleeLargePawns<br/>insertTag Animal_PreMain"]
    TREE["ThinkTree Animal<br/>ThinkNode_SubtreesByTag"]:::vanilla
    JG["Race/JobGiver_FleeLargePawns"]
    F["FindThreat<br/>BodySize ≥ 1 или хищник, способный охотиться на зверя<br/>радиус 14, прямая видимость"]
    FU["FleeUtility.FleeJob(зверь, угроза, 24)"]:::vanilla
    HED["Hediff Lumenlisk_Hatchling<br/>детёныш не боится колонистов"]:::ability

    TT -->|"вставляет thinkRoot во все деревья Animal"| TREE
    TREE --> JG
    JG -->|"только раса Lumenlisk; не в строю, не за хозяином, бодрый"| F
    F -->|"есть угроза"| FU
    HED -.-> F

    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
    classDef ability fill:#e8f0fe,stroke:#4285f4,color:#174ea6;
```

## Зависимости фич

```mermaid
flowchart LR
    SYS["System/<br/>LumenliskMod · Lumenlisk_DefOf · Lumenlisk_HarmonyInit"]:::entry
    RACE["Race/<br/>CompLumenlisk · JobGiver_FleeLargePawns<br/>CompGlower_Moving · CompProperties_*"]
    ABIL["Abilities/<br/>CompAbilityEffect_Pulse · Patch_ShotReport<br/>CompProperties_AbilityPulse"]
    COC["Cocoon/<br/>Building_LumenliskCocoon"]
    LEA["Leather/<br/>Patch_LeatherGlower"]
    KEYS["Translations/LumenliskKeys"]

    SYS -->|"PatchAll"| ABIL
    SYS -->|"PatchAll"| LEA
    RACE -->|"каст Lumenlisk_Disorientation"| ABIL
    ABIL -->|"Pulse спрашивает CompLumenlisk.TreatsAsEnemy"| RACE
    RACE -->|"GenSpawn.Spawn(Lumenlisk_Cocoon)"| COC
    COC -.->|"дефы Lumenlisk_Hatchling · Lumenlisk_PulseRing<br/>из Lumenlisk_Abilities.xml"| ABIL
    RACE -->|"CocoonFormed"| KEYS
    COC -->|"CocoonHatchesIn · CocoonHatched"| KEYS
    RACE & ABIL & COC & LEA -.->|"имена дефов"| SYS

    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
```

Единственный цикл — `Race/` ↔ `Abilities/`: автоматика зверя кастует способность, а эффект
способности спрашивает у зверя, кто для него враг. Разрывать его ради структуры не нужно —
обе стороны меняются вместе (спека `disorientation.md`).
