# Схемы фич

Какие фичи есть в моде и как они связаны. Фича — папка в `Source/Lumenlisk/` (общие эффекты —
`LumenliskEffects.cs` в корне проекта); в скобках у узлов — пути к типам. Рёбра — ссылки на типы
и вызовы, вычисленные по коду; подписи поясняют отношение. Поведение — в `Specs/`, приёмы и
проверенный API — в `AGENTS.md`.

Условные обозначения:

- сплошная стрелка — прямая ссылка на тип или вызов;
- пунктирная — Harmony- или XML-патч, связь через дефы или вызов через reflection;
- зелёным — точки входа мода, жёлтым — RimWorld, синим — способности и их эффекты.

Оглавление: [Проект мода](#проект-мода) · [Точки входа и патчи](#точки-входа-и-патчи) ·
[Зверь: автоматика и урон](#зверь-автоматика-и-урон) · [Способности](#способности) ·
[Кокон](#кокон) · [Свет](#свет) · [Бегство](#бегство) · [Зависимости фич](#зависимости-фич)

## Проект мода

На выходе одна DLL — `Lumenlisk.dll`, по сборке на версию игры (`1.6/Assemblies` и `1.7/Assemblies`).
Harmony нужен только на компиляции: в игру его ставит отдельный мод. С Animal Traits System
мод не связан сборкой — только вызовами через reflection (`System/AnimalTraitsCompat`).

```mermaid
flowchart LR
    MOD["Lumenlisk.dll<br/>Source/Lumenlisk<br/>раса и автоматика · способности · кокон · свет · бегство"]
    HARM["Harmony<br/>мод brrainz.harmony"]
    ATS["Animal Traits System<br/>мод luved.animaltraits (необязателен)"]
    RW["RimWorld 1.6 и 1.7<br/>животные · способности · сетка света · ShotReport · чтение хедиффов"]:::vanilla

    MOD -->|"только на компиляции:<br/>атрибуты патчей"| HARM
    MOD -.->|"четыре Harmony-постфикса и один XML-патч"| RW
    MOD -.->|"назначение черт детёнышам из кокона"| ATS
    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```

## Точки входа и патчи

Все Harmony-патчи лежат в сборке мода; применяет их один статический конструктор —
`System/Lumenlisk_HarmonyInit`. Класс мода `LumenliskMod` — окно настроек (`System/LumenliskSettings`:
доля люменлисков среди диких животных и режим бегства); `System/LumenliskStartup` — статический конструктор, который
пересчитывает вес зверя в биомах под эту настройку (`System/WildSpawnShare`). Компонент карты
`System/LumenliskWildlifeTracker` повторяет пересчёт для новой карты и раз в игровой час.
Один XML-патч — `Patches/Lumenlisk_Patches.xml`: добавляет стату `MeleeHitChance` поле
`postProcessStatFactors`, чтобы множители хедиффов умножали готовый шанс попадания в ближнем бою.
Остальные точки входа — компоненты, узел дерева мыслей (экономный режим бегства) и гизмо режима бога.
Патч `Race/Patch_OldBodyWounds` отвечает за совместимость сейвов: раны из сборки с прежним телом зверя
(тело змеи) при загрузке перевешиваются на одноимённые части нынешнего тела (`Race/LumenliskBodyWounds`).

```mermaid
flowchart LR
    INIT["System/Lumenlisk_HarmonyInit<br/>[StaticConstructorOnStartup]"]:::entry
    DEFOF["System/Lumenlisk_DefOf<br/>[DefOf]: имена дефов мода"]:::entry
    COMP["Race/CompLumenlisk<br/>ThingComp на ThingDef двух видов"]:::entry
    STARTUP["System/LumenliskStartup<br/>[StaticConstructorOnStartup]: веса зверя в биомах"]:::entry
    DEV["Dev/LumenliskDevTools<br/>гизмо режима бога"]:::entry

    INIT -->|"PatchAll(сборка мода)"| P

    subgraph P["Патчи мода"]
        PL["Leather/Patch_LeatherGlower<br/>постфикс ThingWithComps.InitializeComps"]
        PS["Abilities/Patch_ShotReport<br/>постфикс ShotReport.HitReportFor"]
        PG["Dev/Patch_ThingGizmos<br/>проходной постфикс Thing.GetGizmos"]
        PW["Race/Patch_OldBodyWounds<br/>постфикс HediffSet.ExposeData"]
        BW["Race/LumenliskBodyWounds<br/>раны с частей прежнего тела — на одноимённые части нынешнего"]
    end

    subgraph RW["RimWorld"]
        TWC["ThingWithComps.InitializeComps"]:::vanilla
        SR["ShotReport.HitReportFor"]:::vanilla
        MHC["StatDef MeleeHitChance"]:::vanilla
        TG["Thing.GetGizmos"]:::vanilla
        HS["HediffSet.ExposeData"]:::vanilla
    end

    PX["Patches/Lumenlisk_Patches.xml<br/>PatchOperationConditional"]:::entry

    PL -->|"добавляет CompGlower вещам из люмчешуи"| TWC
    PS -->|"озарение: множители погоды и дыма = 1"| SR
    DEFOF -.->|"Lumenlisk_Leather · Lumenlisk_Illuminated"| P
    PX -.->|"postProcessStatFactors:<br/>Lumenlisk_MeleeHitChanceFactor"| MHC
    PG -->|"добавляет гизмо мода к гизмо игры"| TG
    PW -->|"патчит: перенос после второго прохода чтения (ResolvingCrossRefs)"| HS
    PW -->|"вызывает Adopt — только при загрузке и только у люменлисков"| BW
    BW -.->|"CompLumenlisk.IsLumenlisk"| COMP
    DEV -.-> PG
    DEFOF -.-> COMP
    STARTUP -.->|"WildSpawnShare.ApplyAll"| COMP
    TRACKER["System/LumenliskWildlifeTracker<br/>MapComponent: веса для карты — при создании и раз в час"]:::entry
    THINK["Defs/Lumenlisk_ThinkTree.xml<br/>ThinkTreeDef Lumenlisk_FleeLargePawns<br/>insertTag Animal_PreMain"]:::entry

    TRACKER -.->|"WildSpawnShare.Apply"| COMP
    THINK -.->|"thinkRoot: JobGiver_FleeLargePawns"| COMP

    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```

## Зверь: автоматика и урон

`Race/CompLumenlisk` — компонент на `ThingDef Lumenlisk` и `Lumenlisk_Domestic`. Тик ведёт
две проверки раз в 250 тиков и бегство — каждые 30 тиков в режиме по умолчанию; урон обрабатывается
отдельно, в момент ранения; кокон приручённому зверю приказывает игрок через гизмо.

```mermaid
flowchart LR
    subgraph C["Race/CompLumenlisk"]
        T["CompTick<br/>только бодрый, живой, не лежачий, без психоза"]
        D["PostPostApplyDamage"]
        G["CompGetGizmosExtra<br/>гизмо «Свернуться в кокон» — зверь фракции игрока,<br/>в режиме бога любой и всегда доступное"]
        FLEE["TryFlee<br/>режим по умолчанию, раз в 30 тиков: угроза в радиусе 14 — бросить работу"]
        MEM["lastAttacker · lastAttackerTick<br/>память 600 тиков"]
        TREAT["TreatsAsEnemy(thing)<br/>кто враг дикой особи"]
        DECIDE["DecideAboutCocoon<br/>willFormCocoon · nextCocoonDecisionTick"]
        COCOON["FormCocoon<br/>клетка — ближайшая свободная в радиусе 4"]
    end
    SET["System/LumenliskSettings<br/>fleeCheckEveryHalfSecond"]:::entry

    T -->|"навык «Дезориентация» выучен,<br/>враг в радиусе 10"| CAST["Ability.QueueCastingJob(зверь)"]:::ability
    T -->|"дикий и взрослый: раз в игровые сутки решение с шансом 3 %"| DECIDE
    DECIDE -->|"готов: сытость выше 60 %, свободная клетка,<br/>MTB 15000"| COCOON
    G -->|"взрослый, сытость выше 60 %, рядом есть свободная клетка<br/>→ подтверждение игрока"| COCOON
    FLEE -->|"FleeUtility.FleeJob(зверь, угроза, 24), бегом,<br/>JobCondition.InterruptForced"| FLEEJOB["JobDriver_Flee"]:::vanilla
    SET -.->|"включено — проверка тиком"| FLEE
    D -->|"урон больше 0 и зверь выжил"| CAST
    D -->|"запоминает Instigator"| MEM
    MEM --> TREAT
    COCOON -->|"Destroy(Vanish) → WorldPawns.RemovePawn → Discard"| PAWN["Pawn"]:::vanilla
    COCOON -->|"SetupHatchlings(вид, черты) → GenSpawn.Spawn"| CO["Cocoon/Building_LumenliskCocoon"]
    COCOON -->|"сообщение CocoonFormed / CocoonFormedTamed"| MSG["Messages.Message"]:::vanilla
    COCOON -.->|"GetTraitDefs родителя"| ATS["System/AnimalTraitsCompat"]

    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
    classDef ability fill:#e8f0fe,stroke:#4285f4,color:#174ea6;
```

## Способности

Обе способности — один класс эффекта `CompAbilityEffect_Pulse`; различаются дефами: радиусом,
кулдауном и хедиффами. Цели отбирает сама игра по радиусу `Ability_EffectRadius`. «Свет живучести»
кладёт эффект только на зверя, а союзников вокруг освежает компонент этого хедиффа. Полезные
эффекты вешаются на часть тела (`LumenliskBuffPart`), чтобы в карточке здоровья они не выглядели
болезнью. Шанс попадания эффекты умножают множителями готового шанса: статы точности игра считает
из «очков» навыка через кривую, и множитель на самих статах почти ничего не меняет.

```mermaid
flowchart LR
    K["PawnKindDef Lumenlisk · Lumenlisk_Domestic<br/>abilities: Disorientation · VitalityLight"]
    TR["TrainableDef ×2 — особая дрессировка<br/>CompProperties_AbilityRequiresTrainable<br/>гизмо только после обучения"]
    AB["Ability"]:::vanilla
    AL["Abilities/Ability_Lumenlisk : Ability<br/>в режиме бога: сброс кулдауна — по кнопке на каждую способность"]
    V["Verb_CastAbility<br/>nonInterruptingSelfCast"]:::vanilla
    E["Abilities/CompAbilityEffect_Pulse<br/>Apply · HediffFor(pawn)"]:::ability
    H["HediffDef<br/>Lumenlisk_Disoriented · Lumenlisk_Illuminated · Lumenlisk_Vitality"]:::ability
    GLOW["HediffDef Lumenlisk_VitalityGlow<br/>на звере, 24 часа"]:::ability
    AURA["Abilities/HediffComp_VitalityAura<br/>каждые 120 тиков освежает союзников в радиусе 6"]
    FX["LumenliskEffects.CastPulse<br/>вспышка, кольцо, искры, пылинки, звук"]
    F["FleckDef Lumenlisk_PulseRing · Lumenlisk_RingWarm<br/>Lumenlisk_FlashCyan · Lumenlisk_FlashWarm<br/>Lumenlisk_SparkCyan · Lumenlisk_MoteWarm"]

    K -->|"abilityClass: выдаёт обе способности пешке"| AL
    AL -->|"GetGizmos"| AB
    TR -.->|"ShouldHideGizmo"| AB
    AB --> V
    V -->|"Activate: вещи в радиусе 8 / 6"| E
    E -->|"«Дезориентация»: врагам и союзникам — HostileTo"| H
    E -->|"«Свет живучести»: хедифф на зверя"| GLOW
    E -->|"PostApplied"| FX
    FX -->|"CreateFleck"| F
    GLOW -->|"компонент хедиффа"| AURA
    AURA -->|"AddHediff союзникам — IsAllyOf из CompAbilityEffect_Pulse"| H
    E -->|"дикая особь: кто враг — решает"| CL["Race/CompLumenlisk.TreatsAsEnemy"]
    BP["Abilities/LumenliskBuffPart<br/>глаз → мозг → туловище: часть тела для бафов"]
    FACT["StatDef ShootingAccuracyFactor_<br/>Touch · Short · Medium · Long"]:::vanilla
    MFACT["StatDef Lumenlisk_MeleeHitChanceFactor<br/>базовое значение 1"]
    MHC["StatDef MeleeHitChance"]:::vanilla
    PS["Abilities/Patch_ShotReport"] -.->|"озарение игнорирует погоду и дым"| SR["ShotReport"]:::vanilla
    E -.->|"AddHediff(баф, часть)"| BP
    AURA -.->|"AddHediff(баф, часть)"| BP
    H -.->|"statFactors: множители шанса попадания"| FACT
    H -.->|"statFactors"| MFACT
    MFACT -.->|"postProcessStatFactors"| MHC

    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
    classDef ability fill:#e8f0fe,stroke:#4285f4,color:#174ea6;
```

## Кокон

`Cocoon/Building_LumenliskCocoon` — не здание в грунте, растёт и лопается по своему тику.
Кокон помнит, кого выпустить: вид и черты родителя — они хранятся в сейве. Детёныши всегда
выходят без фракции: из кокона приручённого — вид «одомашненный», который легко приручить.

```mermaid
flowchart LR
    B["Cocoon/Building_LumenliskCocoon<br/>hatchTick · HatchTick · TicksLeft<br/>hatchlingKind · parentTraits<br/>Progress · DrawAt (4 ступени роста)"]
    TRK["Cocoon/LumenliskCocoonTracker<br/>MapComponent: письмо-отсчёт по ближайшему кокону<br/>сроки оповещённых коконов"]
    LTR["Cocoon/LumenliskCocoonLetter : LetterWithTimeout<br/>срок в подписи дописывает игра; сама не открывается"]:::entry
    LS["LetterStack<br/>ReceiveLetter · RemoveLetter"]:::vanilla
    HAT["Hatch"]
    SP["PawnUtility.TrySpawnHatchedOrBornPawn"]:::vanilla
    HED["Hediff Lumenlisk_Hatchling<br/>120 000 тиков"]:::ability
    ATS["System/AnimalTraitsCompat.AssignTraits"]
    FX["LumenliskEffects<br/>CocoonHatched · CocoonDestroyed"]
    KEYS["Translations/LumenliskKeys"]
    FILTH["Filth_LumenliskFluid"]
    DEV["Dev/LumenliskDevTools<br/>−1 день · −6 часов · +1 день · вылупление сейчас"]:::entry

    B -->|"Tick: TicksGame не меньше hatchTick (180 000)"| HAT
    TRK -->|"раз в 250 тиков: осталось не больше 6 часов"| B
    B -->|"Destroy: пересчёт письма сразу"| TRK
    TRK -->|"Label · lookTargets · disappearAtTick"| LTR
    TRK --> LS
    TRK -.->|"CocoonLetterLabel · CocoonLetterText"| KEYS
    B -->|"GetInspectString: CocoonHatchesIn"| KEYS
    B -->|"Destroy(KillFinalize): звук, брызги, кляксы, грязь"| FX
    B -->|"CocoonDestroyed → NegativeEvent"| MSG["Messages.Message"]:::vanilla
    HAT -->|"PawnGenerator ×2: вид родителя (приручённый → одомашненный),<br/>без фракции, Newborn"| SP
    SP -->|"AddHediff; сытость и сон 100 %"| HED
    HAT -->|"черты родителя — детёнышам"| ATS
    HAT -->|"TryMakeFilth"| FILTH
    HAT -->|"CocoonHatched"| FX
    HAT -->|"сообщение CocoonHatched"| MSG
    HAT -->|"finally: Destroy(Vanish)"| B
    DEV -.->|"ShiftHatchTick · Hatch"| B

    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
    classDef ability fill:#e8f0fe,stroke:#4285f4,color:#174ea6;
```

## Свет

Три источника, одна сетка света. Зверь — единственная пешка с `CompGlower` (в ванили таких нет),
поэтому при переезде источник перерегистрируется вручную.

```mermaid
flowchart LR
    G1["Race/CompGlower_Moving : CompGlower<br/>CompTick: смена клетки; хедифф Lumenlisk_VitalityGlow → радиус 5"]
    G2["CompGlower кокона<br/>в ThingDef Lumenlisk_Cocoon"]:::vanilla
    PL["Leather/Patch_LeatherGlower"]
    TWC["ThingWithComps.InitializeComps"]:::vanilla
    GG["GlowGrid<br/>RegisterGlower · DeRegisterGlower"]:::vanilla

    G1 -->|"радиус 3"| GG
    G2 -->|"радиус 3"| GG
    PL -.->|"CompGlower радиус 3 вещам из люмчешуи"| TWC
    TWC --> GG
    GG -->|"GroundGlowAt: max(r, g, b) / 255 × 3,6, не выше 0,5"| G["Освещённость клетки"]

    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
```

## Бегство

Два режима, одна проверка угроз (`CompLumenlisk.FindThreat`). По умолчанию зверь сам оглядывается
тиком компонента и бросает любую работу. В экономном режиме (настройка мода) проверка тиком
отключена, и угрозу замечает узел дерева мыслей — когда зверь выбирает следующую работу.

```mermaid
flowchart LR
    SET["System/LumenliskSettings<br/>fleeCheckEveryHalfSecond"]:::entry
    JG["Race/CompLumenlisk.TryFlee<br/>режим по умолчанию, раз в 30 тиков"]
    TREE["Race/JobGiver_FleeLargePawns : ThinkNode_JobGiver<br/>экономный режим — из ThinkTreeDef Lumenlisk_FleeLargePawns"]:::entry
    F["CompLumenlisk.FindThreat<br/>BodySize не меньше 1 или хищник, способный охотиться на зверя<br/>радиус 14, прямая видимость"]
    FU["FleeUtility.FleeJob(зверь, угроза, 24)"]:::vanilla
    JOBS["Pawn_JobsTracker.StartJob"]:::vanilla
    HED["Hediff Lumenlisk_Hatchling<br/>детёныш не боится колонистов"]:::ability

    SET -.->|"включено"| JG
    SET -.->|"выключено"| TREE
    JG --> F
    TREE -->|"CompLumenlisk.IsLumenlisk — оба вида;<br/>бодрый, не в строю, не за хозяином"| F
    F -->|"есть угроза"| FU
    FU -->|"обычная работа"| JOBS
    FU -->|"от TryFlee: locomotionUrgency Sprint, JobCondition.InterruptForced"| JOBS
    HED -.-> F

    classDef vanilla fill:#fef7e0,stroke:#f9ab00,color:#b06000;
    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
    classDef ability fill:#e8f0fe,stroke:#4285f4,color:#174ea6;
```

## Зависимости фич

```mermaid
flowchart LR
    SYS["System/<br/>LumenliskMod · LumenliskSettings · LumenliskStartup · LumenliskWildlifeTracker · WildSpawnShare<br/>Lumenlisk_DefOf · Lumenlisk_HarmonyInit<br/>AnimalTraitsCompat"]:::entry
    RACE["Race/<br/>CompLumenlisk · CompGlower_Moving<br/>JobGiver_FleeLargePawns<br/>LumenliskBodyWounds · Patch_OldBodyWounds<br/>CompProperties_*"]
    ABIL["Abilities/<br/>Ability_Lumenlisk · CompAbilityEffect_Pulse<br/>HediffComp_VitalityAura · Patch_ShotReport<br/>LumenliskBuffPart"]
    COC["Cocoon/<br/>Building_LumenliskCocoon · LumenliskCocoonTracker<br/>LumenliskCocoonLetter"]
    LEA["Leather/<br/>Patch_LeatherGlower"]
    DEV["Dev/<br/>LumenliskDevTools · Patch_ThingGizmos"]:::entry
    FX["LumenliskEffects.cs"]
    KEYS["Translations/LumenliskKeys"]

    SYS -->|"PatchAll"| ABIL
    SYS -->|"PatchAll"| LEA
    SYS -->|"PatchAll"| DEV
    SYS -->|"PatchAll"| RACE
    SYS -.->|"веса вида в биомах под настройку"| RACE
    SYS -.->|"fleeCheckEveryHalfSecond: какой режим бегства действует"| RACE
    RACE -->|"каст Lumenlisk_Disorientation"| ABIL
    RACE -.->|"CompGlower_Moving следит за хедиффом<br/>Lumenlisk_VitalityGlow из Lumenlisk_Abilities.xml"| ABIL
    ABIL -->|"Pulse спрашивает CompLumenlisk.TreatsAsEnemy"| RACE
    RACE -->|"GenSpawn.Spawn(Lumenlisk_Cocoon)"| COC
    COC -.->|"AssignTraits через reflection"| SYS
    COC -.->|"дефы Lumenlisk_Hatchling · флеки<br/>из Lumenlisk_Abilities.xml"| ABIL
    RACE -->|"CastPulse"| FX
    ABIL -->|"CastPulse"| FX
    COC -->|"CocoonHatched · CocoonDestroyed"| FX
    DEV -.->|"гизмо режима бога: FormCocoon"| RACE
    DEV -.->|"ShiftHatchTick · Hatch"| COC
    RACE -->|"CocoonFormed · CommandFormCocoon"| KEYS
    COC -->|"CocoonHatchesIn · CocoonLetter* · CocoonHatched · CocoonDestroyed"| KEYS
    SYS -->|"SettingsSpawnChance* · SettingsFlee*"| KEYS
    RACE & ABIL & COC & LEA & FX -.->|"имена дефов"| SYS

    classDef entry fill:#e6f4ea,stroke:#34a853,color:#137333;
```

Единственный цикл — `Race/` ↔ `Abilities/`: автоматика зверя кастует способность, а эффект
способности спрашивает у зверя, кто для него враг. Разрывать его ради структуры не нужно —
обе стороны меняются вместе (спека `disorientation.md`).
