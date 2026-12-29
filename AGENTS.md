# AGENTS.md — справка для агента

Репозиторий `vese/RimworldLumenlisk`: мод **Lumenlisk** для **RimWorld 1.6 и 1.7** (`namespace Lumenlisk`). Игроку — README.md; здесь — то, что нужно для правок.

```
About/About.xml                — метаданные; версии 1.6 и 1.7, зависимость brrainz.harmony
About/Preview.png              — превью мода в списке модов, 640×360 (как перерисовать — «Типичные правки»)
1.6/Assemblies/Lumenlisk.dll   — DLL для RimWorld 1.6 (коммитится);
                                 в ветку 1.7 приходит вливаниями ветки 1.6, main или release/1.6
1.7/Assemblies/Lumenlisk.dll   — DLL для RimWorld 1.7 (коммитится)
Defs/                          — два вида расы, кожа, грязь, навыки, способности, хедиффы и флеки, кокон,
                                 узел дерева мыслей (бегство в экономном режиме)
Patches/                       — XML-патч: стат-множитель в postProcessStatFactors стата MeleeHitChance
Languages/                     — English (Keyed), Russian (Keyed + DefInjected + WordInfo)
Textures/                      — спрайты зверя, кокон и иконки способностей — готовые файлы; иконка мода, гизмо кокона
                                 и флеки генерируются скриптом; все файлы — Lumenlisk_<имя>_3b7817
Source/Lumenlisk/              — проект мода (в этой ветке — net10.0)
  System/         LumenliskMod (Mod: окно настроек), LumenliskSettings (режим бегства),
                  Lumenlisk_DefOf, Lumenlisk_HarmonyInit (PatchAll сборки),
                  AnimalTraitsCompat (черты Animal Traits System детёнышам из кокона — через reflection)
  Race/           CompProperties_Lumenlisk + CompLumenlisk (авто-импульс, коконирование дикого, гизмо кокона,
                  бегство — TryFlee в режиме по умолчанию); JobGiver_FleeLargePawns (бегство в экономном
                  режиме — узел дерева мыслей); CompProperties_MovingGlower + CompGlower_Moving (свет зверя)
  Abilities/      Ability_Lumenlisk (класс способностей: сброс кулдауна в режиме бога);
                  CompProperties_AbilityPulse + CompAbilityEffect_Pulse (эффект импульса, свет на кастере);
                  HediffComp_VitalityAura (аура света); Patch_ShotReport; LumenliskBuffPart (часть тела для бафов)
  Cocoon/         Building_LumenliskCocoon (рост, вылупление, гибель), LumenliskCocoonTracker (письмо-отсчёт),
                  LumenliskCocoonLetter
  Dev/            LumenliskDevTools + Patch_ThingGizmos — гизмо режима бога
  Leather/        Patch_LeatherGlower (свет вещей из люмчешуи)
  LumenliskEffects.cs — вспышки, кольца, искры, брызги и звуки (общие для способностей и кокона)
  Translations/   LumenliskKeys — ключи сообщений (1:1 с Languages/*/Keyed/Lumenlisk.xml)
Tools/                         — png.mjs (холст → PNG, пиксели с прямой альфой),
                                 generate_textures.mjs (иконка мода, гизмо кокона, флеки),
                                 check_translations.mjs (переводы: ключи, число аргументов Translate, формат DefInjected, полнота)
Lumenlisk.sln                  — папки решения: Source (проект), Common (файлы мода)
Docs/Features.md              — схемы фич, точек входа и патчей (Mermaid)
Docs/Workshop/                — тексты страницы Steam Workshop (RU, EN), постер, скриншоты, превью из чистого кадра
Specs/                        — критерии приёмки по фичам; индекс — Specs/README.md
```

Схемы фич (Mermaid; рёбра — ссылки на типы и вызовы, вычисленные по коду) — `Docs/Features.md`:
проект мода, точки входа и патчи, автоматика зверя, способности, кокон, свет, бегство, зависимости
фич. При переносе типа между фичами, добавлении патча или точки входа — править и схему.
Поведение каждой фичи описано спекой в `Specs/` (правила — в разделе «Спеки и доки»).

## Окружение

Пути, зависящие от машины, лежат только в `.env` в корне (`KEY=VALUE`; файл в `.gitignore`, образец с описанием —
`.env.example`): `DEST` — папка мода в игре для `CopyToGame.bat`, `RIMWORLD_DECOMPILED` — локальная декомпиляция
`Chillu1/RimWorldDecompiled`. Нужен такой путь — прочитать `.env`; файла нет — создать из `.env.example` и спросить
значения. В документах, коде и коммитах — только имена переменных, без значений.

- Дефы игры — `Data/<Core|DLC>/Defs` в папке RimWorld (на этой машине стоит 1.7). Текстуры Core запакованы в
  `resources.assets` — на диске их нет, готовые спрайты взять оттуда нельзя; ванильные спрайты игуаны для сверки
  пропорций взяты с RimWorld Wiki.
- **Harmony** — отдельный мод `brrainz.harmony` (Workshop 2009463077): в игру библиотека не входит ни в 1.6, ни в 1.7.
  В сборке `Lib.Harmony` участвует только на компиляции.
- **Декомпиляция.** `RIMWORLD_DECOMPILED` — исходники 1.6. Для 1.7 полной декомпиляции нет: нужные классы достаются
  ilspycmd 11.x из `Assembly-CSharp.dll` в корне папки игры (`ilspycmd -t <Тип> <путь к DLL>`; ilspycmd 8.x на ней падает).
  В 1.7 те же объявления, что перечислены ниже в «Проверенном API»: закрытые поля для патчей, сетка света, хук дерева
  мыслей, удаление пешки и вылупление сверены по этой декомпиляции, код под 1.7 собирается без правок.

## Сборка

Одна кодовая база, по ветке на версию игры (см. «Ветки версий»). API — NuGet **`Krafs.Rimworld.Ref`**
(reference-only, игра для сборки не нужна) и **`Lib.Harmony`** (только компиляция). Нужен .NET SDK 10.

| Ветка | Цель | `Krafs.Rimworld.Ref` | `Lib.Harmony` | Результат |
|---|---|---|---|---|
| `main`, `release/1.6` | `net472` (RimWorld 1.6 = Unity 2022.3 / Mono) | `1.6.*` | `2.*` | `1.6/Assemblies/Lumenlisk.dll` |
| `release/1.7` | `net10.0` (RimWorld 1.7 = .NET 10) | `1.7.*` | `3.0.0-*` | `1.7/Assemblies/Lumenlisk.dll` |

```bash
dotnet build Lumenlisk.sln -c Release   # DLL в папку своей версии
```

Собранная DLL коммитится. **Перед коммитом — собрать**: сборка идёт без ошибок и без предупреждений (`Nullable`
включён; у ссылок 1.6 nullable-разметки нет, поэтому переопределения ванильных методов, возвращающих null, дают
`CS86xx` — правится в коде (`Job?`, `T?`), а не заглушкой). Ветка поддерживает только свою версию: `1.6/Assemblies`
в `release/1.7` не собираются и не меняются — они приходят вливанием.

## Ветки версий

`release/1.6` и `release/1.7` — по ветке на версию игры, каждая поддерживает только свою: в `release/1.7` проект
собирается только под `net10.0`, в `main` и `release/1.6` — только под `net472`; ветвлений по версиям в коде и сборке
нет — новые возможности могут выходить только для 1.7. В `release/1.7` лежат DLL обеих версий: своя в `1.7/Assemblies`,
а в `1.6/Assemblies` — DLL 1.6, приходящие вливаниями ветки 1.6, `main` или `release/1.6`; в `release/1.6` — только 1.6.

- **Правка для обеих версий** — два PR, в каждую ветку версий. Ветка от `release/1.6` вливается в неё же; для 1.7 —
  своя ветка от `release/1.7`, в которую вливается та же ветка 1.6 (так приходит DLL 1.6), после вливания
  пересобирается `1.7/Assemblies` — и PR открывается в `release/1.7`.
- **Правка только для 1.7** — один PR: ветка от `release/1.7` вливается в неё же.
- **Правка только для 1.6** — один PR: ветка от `release/1.6` вливается в неё же; её DLL попадут в `release/1.7`
  только вместе со слиянием `release/1.6` или ветки 1.6.
- **`main`** — не цель для PR: новые PR открываются только в ветки версий. Попавшие в `main` коммиты переносятся
  вливанием `main` в обе ветки: в `release/1.6` — fast-forward, если ветка не ушла вперёд; в `release/1.7` —
  merge-коммитом, и при изменении кода пересобирается `1.7/Assemblies`.
- При вливании другой ветки конфликты в README и AGENTS.md разрешать в пользу текстов той ветки, в которую льём,
  добавляя новые строки из вливаемой.

`CopyToGame.bat` копирует `About`, `1.6/Assemblies`, `1.7/Assemblies`, `Defs`, `Patches`, `Languages`, `Textures` в `DEST` из `.env` и
запускает игру; `BuildAndCopyToGame.bat` — то же после сборки. **Оба сначала удаляют `DEST`** — только если это папка мода (в ней лежит
`About\About.xml` мода) или её ещё нет; `DEST` читается только из `.env`, другое существующее значение (корень `Mods`, папка игры,
репозиторий) останавливает скрипт с ошибкой; репозиторий узнаётся и по содержимому — в папке лежит `CopyToGame.bat` или `.git`, —
потому что то же место, записанное иначе (короткое имя 8.3, символьная ссылка), со строкой не совпадает. `.env` — в UTF-8 без BOM (BOM отклоняется: разбор файла склеил бы его с первой строкой):
`CopyToGame.bat` переводит консоль в UTF-8, чтобы прочесть его, и возвращает прежнюю кодировку консоли на каждом выходе. Перед удалением
и копированием скрипт вызывает Windows PowerShell — единственная зависимость сверх `cmd`: тот читает байты `.env` и значение `DEST`,
и файл не в UTF-8, символ замены в `DEST` или не запустившаяся сама проверка останавливают скрипт с кодом выхода 1. Не скопировавшийся в репозиторий
`About\PublishedFileId.txt` (файл только для чтения или занят) тоже останавливает его с кодом выхода 1 — до удаления
папки мода, иначе идентификатор предмета Workshop пропал бы вместе с ней. Этот батник держат
**только в ASCII** (комментарии — по-английски): после
`chcp` `cmd` продолжает читать файл по байтовым смещениям, взятым из текста в прежней кодировке, и любой не-ASCII байт
ломает разбор остальных строк. Путь к папке мода в нём раскрывается только через `!DEST!` — во всех обращениях к ней, включая
`xcopy`: при включённом отложенном раскрытии `%DEST%` съедает «!» в пути, и `if exist` проверяет несуществующую папку.
`About.xml` папки назначения читается через `type | findstr`: сам `findstr` не открывает
файлы, путь к которым не укладывается в ANSI-кодировку системы. Сборку в папку игры кладут **только перед запуском игры для проверки**: после
каждого коммита копировать не нужно — мод проверяется на другом компьютере.

## Работа с репозиторием

- Новые PR — только в ветки версий (см. «Ветки версий»), в `main` — нет; после каждого коммита — `git pull --rebase` и пуш.
  После merge-коммита в ветке 1.7 `git pull --rebase` не делать: он распрямляет слияние и падает на конфликте —
  там только `git fetch` и проверка `git rev-list --left-right --count HEAD...@{u}` (должно быть `0 0`).
- **Задачи** — замечания ревью и проверок, новые дела: по issue на задачу, ключ в заголовке: `LL-0001`, `LL-0002`, …
  (следующий номер — по списку issues); «добавь в todo» — новая issue, в README списка дел нет. Ветка задачи —
  `feature/LL-0001` от конца `release/1.6`, привязана к issue; при начале правок текущий аккаунт — исполнитель.
  Связи между задачами — «blocked by» в issue; ветка другой задачи входит в PR только по такой связи, когда новой
  задаче нужен её код. Для обеих версий — пара PR по разделу «Ветки версий», ветка 1.7 — `feature/LL-0001-17`;
  PR — со ссылкой на issue. Issue закрывают после слияния.
- Коммиттер Ilya, сообщения на русском, без соавторов.
- Концы строк: `.bat` всегда с CRLF — правило в `.gitattributes` (`*.bat text eol=crlf`), независимо от
  `core.autocrlf`; `cmd` надёжно разбирает только CRLF.
- Доступ к GitHub — учётными данными хранилища системы (`gh auth login`, `gh auth setup-git`): обычные `git fetch`/`git push` и `gh pr …`. В сессиях и командах токены не упоминают; в файлах репозитория, remote-URL, документации и коммитах их не записывают.
- **Спеки и доки.** Спека — критерий приёмки: меняется поведение — сначала меняется спека, затем код;
  новая фича начинается со спеки. После любой правки пройти по докам и актуализировать то, что она
  задела: спеки (`Specs/`), схемы (`Docs/Features.md`), README (числа, статус, «Чего нет и что не
  проверено»), этот файл (структура, «Устройство мода», «Проверенный API»). В спеках держать актуальным
  раздел «Проверка» — чем подтверждено поведение. Правка ничего не задела — ничего не править.
- Проверка в игре — через RimBridge/GABS по разделу «Проверка через мост» или вручную (сценарий в README).

## Проверка через мост (RimBridgeServer + GABS)

Опыт этой машины в 1.7.5028. Данные игры — `%LocalLow%\Ludeon Studios\RimWorld by Ludeon Studios` (`Config\`, `Logs\Player.log`,
`Saves\`). Оба конфига править только на выключенной игре, с резервной копией, и восстановить после теста; контроль —
отпечатки `sha256` исходников до и после. Язык игры лежит в `Prefs.xml` (`langFolderName`) — восстановление `Prefs.xml`
возвращает и его.

1. Скопировать мод в игру так же, как `CopyToGame.bat`, но сам `.bat` не запускать (он удаляет `DEST` и стартует игру).
   Мод в папку игры кладут только ради этого прогона. Прогон правок до слияния (ветка 1.6 ещё не влита): во временную
   папку скопировать `About`, `Defs`, `Languages`, `Patches`, `Textures`, `Source` из дерева 1.6, поверх —
   `Source/Lumenlisk/Lumenlisk.csproj` этой ветки и `<li>1.7</li>` в `supportedVersions` → `dotnet build … -c Release`
   → `1.7/Assemblies` готово к копированию. DLL, которой проверяли, не пересобирать по-другому: после слияния
   пересобранная DLL должна побайтово совпасть с проверенной (`cmp`).
2. `ModsConfig.xml`: `brrainz.harmony`, официальные моды, `brrainz.rimbridgeserver`, `vesilya.lumenlisk`; для проверки
   совместимости — ещё `luved.animaltraits`. `Prefs.xml`: `runInBackground` и `devMode` — `True` (без `devMode` мост не
   выполняет команды разработчика), `autosaveIntervalDays` — `30` (почему — в «Ограничениях»).
3. `games_start {"gameId":"rimworld","timeout":240}` → в `Player.log` ждущая строка `[RimBridge] GABP server connected`
   (около секунды) → `games_connect` (инструменты появляются только у запущенной игры).
4. `start_debug_game_ready {"readiness":"playable","pauseIfNeeded":true}`, затем `pause_game` и сразу
   `set_debug_setting {"path":"Settings\\Enable Storyteller","enabled":false}`.
5. Инструменты главного потока: `spawn_thing {"defName","x","z"}` (раса или вид; пешка, вещь, стопка с `stackCount`;
   вещи в клетке не удаляет), `get_pawn_details {"pawnId"}` (хедиффы, нужды, стадия; у человека ответ большой; имён
   детёнышей много одинаковых — искать по id `Thing_<вид><N>`), `list_pawns`, `list_buildings {"defName"}`,
   `list_messages {"limit"}`, `get_cells_info {"x","z","width","height"}` (до 1024 клеток: грунт, вещи, проходимость —
   проверять клетки перед спавном: в горе зверь появляется внутри камня), `get_ui_state`, `close_window`,
   `select_pawn {"pawnId"}` → `list_selected_gizmos` (кэш на выборке — пересоздавать) →
   `execute_gizmo {"gizmoId"}`, `press_accept` (закрывает подтверждение `Dialog_MessageBox`), `save_game {"saveName"}`
   и `load_game_ready {"saveName","readiness":"playable","pauseIfNeeded":true}` (возвращает игру на ходу — сразу
   `pause_game`), `go_to_main_menu`,
   `switch_language {"language":"Russian"}` (только в главном меню; после — `wait_for_long_event_idle`).
   `click_cell` тоже ждёт кадр, поэтому вещь (кокон, кожу) напрямую не выделить — только через её письмо:
   `open_letter {"letterId"}` вызывает `OpenLetter()` мода и выделяет кокон; выделение переживает `dismiss_letter`
   и нажатия гизмо. Письмо-отсчёт приходит, когда ближайшему кокону осталось 6 часов, — только ходом игры: от
   образования кокона до письма 165 000 тиков. `list_letters` отдаёт `id`, `type` (`Lumenlisk.LumenliskCocoonLetter`),
   `label`, `lookTargets` и `shouldAutomaticallyOpenLetter`; письмо выделяет ближайший кокон и после нажатия
   «+1 day» цели обновляются не сразу, а в следующий цикл трекера (250 тиков). `list_messages` — текст и тик
   сообщения, живёт оно около 16 000 тиков; `get_camera_state` — `mapPosition`, чтобы показать, что камера не ехала.
6. Действия разработчика: `search_debug_actions {"query"}` (подменю ищутся по заголовку, их детей выдаёт
   `list_debug_action_children {"path"}`) → `execute_debug_action {"path", "pawnId" | "x","z"}`. Пути
   инструментов с целями начинаются с «T: »: `Actions\T: Tame Animal`, `Actions\T: Progress life stage` (ставит рост 1 —
   взрослая стадия при возрасте 1 год, несогласованное состояние, только для теста), `Actions\T: Damage To Death`,
   `Actions\T: 10 damage` / `300 damage` (по клетке). Инструменты мода — гизмо режима бога (пунктов в меню
   действий разработчика у мода больше нет): `select_pawn {"pawnId"}` (вещь — только через письмо, п. 5) → `list_selected_gizmos` →
   `execute_gizmo {"gizmoId"}`; названия начинаются с `DEV: `, полный список — `Specs/cocoon.md`, спека 8.
   Ванильные действия
   для этих замеров: `Actions\Equip primary (selected)...\Gun_BoltActionRifle` (оружие выбранной пешке),
   `Actions\Add gas...\Blind smoke` (5 единиц в клетку), `Actions\Clear All Gas`, `Actions\Change weather...\Fog`
   (множитель точности 0,5; переход занимает пару секунд игры), `Actions\Save Translation Report` (только в главном
   меню; пишет `TranslationReport.txt` на рабочий стол — удалить после проверки). Замер живучести —
   `Actions\Show more actions\T: 10 damage until dead`: бьёт цель ударами по 10 до гибели и пишет в лог
   «Took N hits (причина)» — по одной пешке на вызов, среднее считать по десятку пешек. Инструмент с выбором цели кликом
   («T: Melee Attack Target»: сначала пешка, затем клетка) без кадров непригоден — открытый инструмент закрывает
   `press_cancel`. Путь отладочного действия у моста — `Actions\<подпись>` (категория атрибута — только сортировка в меню,
   в путь не входит); успех самого действия — `result.success`, а `success` у вызова моста — лишь успех вызова.
7. Время: `play_for {"durationMs":…, "speed":"Ultrafast", "forceRequestedSpeed":true}` — от 4 000 тиков/с с Animal
   Traits System до 16 000 без него, скорость скачет: когда важен точный тик, идти короткими шагами и смотреть `endTick`.
   Без `forceRequestedSpeed` ванильные `TimeSlower.SignalForceNormalSpeed` (бой, каст со `CausesTimeSlowdown`, жар)
   роняют игру до нормальной скорости. Когда важны секунды, — `step_game_ticks {"ticks":N}`: ровно по тику за кадр
   (30 тиков ≈ 1 с); `play_for 600` успевает прогнать 5000 тиков, и эффект на 10 секунд уже кончился. Критические
   тревоги сами ставят паузу — «paused externally». Диалог переименования
   фракции открывается каждые 1000 тиков, когда у фракции игрока появляется второй человек: `press_accept` его не берёт,
   `close_window` — да. Длинный прогон при таком диалоге — циклом в `run_lua` (см. п. 9): `close_window` →
   `play_for {"durationMs":130,"speed":"Ultrafast","forceRequestedSpeed":true}` (1 400–1 700 тиков) → проверка
   состояния; до 47 итераций на вызов (≈18 с, предел одного вызова — 30 с).
8. Приёмы прогона. Режим бога — `set_god_mode {"enabled":true}` или `set_debug_setting
   {"path":"Settings\\God Mode","enabled":true}`: `DebugSettings.ShowDevGizmos` — свойство «режим разработчика + godMode»,
   отдельного пункта нет; после перезапуска игры сбрасывается, как и выключенный рассказчик. Идентификатор гизмо
   содержит отпечаток выборки и хэш, его не угадать: `execute_gizmo {"gizmoId":"stale"}` в ответ даёт
   `availableGizmoIds` (порядок тот же, что в `list_selected_gizmos`; у дикого зверя пятое — «Form cocoon», у
   выделенного кокона — ванильное «Deconstruct» и четыре `DEV: cocoon …`). Прыжки времени без хода игры —
   `Actions\Increment time...\1 ч` / `6 ч` / `12 ч` / `1 день` / `15 дней` (в английском интерфейсе `1 hour` и т. д.):
   коконы и письмо по ним пересчитываются, пешки не живут и колония не голодает — на прыжках карта остаётся живой.
   Один вызов моста обрывается через 30 с — `play_for` не длиннее 25 с. Много шагов — одним `run_lua`
   (`rb.call("rimworld/<инструмент>", {…})`, `rb.print`, `includeStepResults:false`): списки читаются компактно,
   без многотысячных ответов. Настройки мода без окна: чтение — `get_mod_settings {"modId":"vesilya.lumenlisk"}`,
   смена — `update_mod_settings {"modId":"vesilya.lumenlisk","values":{"wildSpawnShare":0.025},"write":false}`
   (`write:false` — ничего не пишется в `Config`; без него пишется `Mod_Lumenlisk_LumenliskMod.xml` — удалить после
   прогона). Режим бегства `{"fleeCheckEveryHalfSecond":false}` действует сразу, доля — часовой проверкой карты
   в течение 2500 тиков хода игры.
9. Ограничения и приёмы `run_lua` (подмножество v1): параметр исходника — `luaSource`; определений функций нет.
   Вызов отдельным оператором читается в переменную: `local x = rb.call("rimworld/<инструмент>", {…})`, ответ —
   `x.success`, `x.message`, данные — `x.result.<поле>` (полей `x.effects` и `x.state` нет; логи отладочного действия —
   `x.result.effects.logs`). Работают `for i, v in ipairs(…)`, numeric `for`, `while`, `if/elseif/else`, конкатенация
   чисел через `..`, литералы таблиц (`{ {x=150,z=143}, … }`) и поля в аргументах (`c.x`). Не работают `tostring` и
   динамическая индексация `arr[i]`. Сценарий мост проверяет строже, чем подмножество Lua: вызов функции внутри
   выражения (например, `tostring(...)`) отвергается целиком, уже в игре, и запуск уходит впустую — новые конструкции
   в сценарий брать только из уже проверенных. Состояние дефов без кадров читается отладочными таблицами:
   `execute_debug_action {"path":"Outputs\Animal Special Trainables"}` печатает таблицу в лог — текст приходит
   в `effects.logs` ответа. Состояние обучения пешки мост не отдаёт: `save_game`, затем читать `.rws` — это обычный
   XML в UTF-8 с BOM; id пешки в сейве без `Thing_` (`Lumenlisk44118`), обучение — `DefMap` списками `<vals>`
   в порядке `DefDatabase<TrainableDef>` (с Odyssey: 5 навылов Core, 9 Odyssey, дальше моды). «T: Train Animal»
   завершает только уже заказанные навыки — доступность навыка так не проверить.
   До CLR из `run_lua` не достать: `Type.Member` и индексация (`arr[i]`) отклоняются
   компилятором подмножества — только свои переменные и поля ответов (`snap.result.pawns`, `p.kindDef`); работают
   `while` с условием, `numeric for`, `for … in ipairs`, `if` и `rb.call` внутри цикла — так гоняется
   «закрыть окно → играть → проверить письмо». Справка по подмножеству — `get_lua_reference`.
   Бюджет сценария — 60 с, зашит в RimBridgeServer (лимит одного вызова из п. 8 — отдельный). Поля мода в сейве 1.7:
   пешки — `<thing Class="Pawn">`, компы лежат полями прямо в пешке (`<willFormCocoon>`, `<nextCocoonDecisionTick>`;
   `<hatchTick>` у кокона), тик игры — `<ticksGame>`, возраст — `<ageBiologicalTicks>` (3 600 000 тиков в году),
   сытость — `<li Class="Need_Food">` → `<curLevel>`. `Scribe_Values.Look` значение по умолчанию не пишет —
   отсутствие поля значит default. Отладочные таблицы `Outputs\Biome Animals Spawn Chances` и `…Typical Counts`
   открываются окном `Window_DebugTable` и в лог не печатаются — закрыть `close_window`.
10. **Игра сбросила моды.** Если в `Player.log` есть `Could not load type 'HarmonyLib.HarmonyPatch'` и следом
   `Resetting mods config`, в этом запуске не инициализировался Steam API (`SteamAPI.Init() failed` в первых строках
   лога). Workshop-моды игра перечисляет через Steam (`ModLister.RebuildModList` → `WorkshopItems.AllSubscribedItems`),
   поэтому пропадают Harmony и RimBridge, а после сбоя игра перезаписывает `ModsConfig.xml` официальными модами.
   Файлы тут ни при чём: вернуть конфиг из резервной копии и запустить снова; прямой запуск `RimWorld.exe`
   проходит через те же шаги.

**Ограничения этой машины** (RDP без GPU, Vulkan — Mesa lavapipe): движок 1.7 не выводит кадры на экран, поэтому
`take_screenshot`, `get_ui_layout`, `click_ui_target` и `set_text_field` ждут кадр до таймаута — проверять только состояние
игры, всё видимое глазами и слышимое остаётся непроверенным. Сетка света без отрисовки обновляется покадрово и соседние
клетки отдают старые значения — замер сам вызывает `GlowGrid.GlowGridUpdate_First()`. `right_click_cell` ждёт обработки
клика кадром и падает по таймауту (2 с): контекстное меню не открывается, приказы через правую кнопку заменять
действиями разработчика. Любое синхронное «долгое событие»
(автосейв каждые сутки, инциденты рассказчика) ждёт показа своего окна и вешает игру до перезапуска — отсюда выключенный
рассказчик и автосейв раз в 30 суток; «Increment time» тики карты не считает. В конфиге GABS `stopProcessName` —
`RimWorldWin64.exe`, но запуск и остановка 1.7 работают и с ним.

**Attention.** Каждая ошибка в `Player.log` становится у моста «вниманием», и до подтверждения инструменты не выполняются:
`games_get_attention` → `games_ack_attention` (прямые инструменты `mcp__gabs__…`, не `games_call_tool`). В игре на паузе
ошибок почти нет, а на ходу они могут сыпаться сотнями за секунды.

**Русский язык.** Официальный русский перевод в 1.7 с ошибками, к моду отношения не имеющими: `Translation data for
language Russian has N errors` — 9, все в самом переводе по отчёту переводов (подписи деревьев рендера существ Anomaly,
`Filth_RevenantBlood`, предмет одежды), и ошибки грамматики при генерации мира и имён
(`Bad string pass when reading rule…`, `Failed to resolve text`). Второе переключение языка за сеанс ломает декодирование
звука — все ванильные `.ogg` падают с `miniaudio could not decode the sound (-1)`, и каждое воспроизведение звука даёт
ошибку и внимание: для проверки русского — свежий запуск или одно переключение.

**Свёрнутое окно.** Движок 1.7 не рендерит, пока окно игры свёрнуто, — в `Player.log` это видно по строке
`[Vulkan] Rendering resumed after N s minimized`: перед инструментами, которым нужен кадр, окно стоит развернуть и дождаться
`Rendering resumed` в логе.

**Игра общая.** Ей пользуются несколько сессий GABS и сам пользователь, поэтому перед `games_start` убедиться у пользователя,
что игра свободна, — и всё равно посмотреть `games_status` и список процессов (в 1.7 процесс называется `RimWorld.exe`,
а не `RimWorldWin64.exe`). Запущенную игру не трогать, `ModsConfig.xml` и `Prefs.xml` не менять: они читаются при старте,
переключать их можно только на выключенной игре. Тестовые сейвы удалять после проверки.

## Устройство мода

- **Расшивка по дефам, не по патчам.** Три Harmony-патча, все постфиксы: `ThingWithComps.InitializeComps`
  (комп света вещам из люмчешуи), `ShotReport.HitReportFor` («озарение» снимает со стрелка штрафы погоды и слепящего
  дыма) и `Thing.GetGizmos` («проходной» постфикс итератора — гизмо режима бога у любой вещи);
  плюс один XML-патч `Patches/Lumenlisk_Patches.xml` — стат `Lumenlisk_MeleeHitChanceFactor` в
  `postProcessStatFactors` стата `MeleeHitChance`, чтобы множители хедиффов умножали готовый шанс в ближнем бою.
- **`CompLumenlisk`** (на ThingDef обоих видов; список видов — `IsLumenlisk`). В режиме по умолчанию каждые
  `fleeCheckIntervalTicks` (30) — бегство `TryFlee` (см. ниже); раз в `checkIntervalTicks` — авто-импульс «Дезориентации»,
  если навык выучен (признак — `ability.GizmosVisible()`) и в радиусе `threatRadius` есть враг; коконирование — только
  дикий (`Faction == null`) и взрослый (последняя стадия жизни вида). Дикий взрослый раз в игровые сутки решает
  (`DecideAboutCocoon`: срок хранится в `nextCocoonDecisionTick`, отказ не запоминается), с шансом
  `wildCocoonDailyChance` (0,03) становится готовым — `willFormCocoon`, хранится в сейве до конца жизни. Готовый ждёт
  условий: сытость выше `cocoonMinFoodLevel`, свободная клетка, `Rand.MTBEventOccurs(cocoonMtbTicks, 1f, checkIntervalTicks)`.
  Приручённому зверю фракции игрока — гизмо в
  `CompGetGizmosExtra`: взрослый, сытость выше `tamedCocoonMinFoodLevel` (0,6 — как у дикого), есть свободная
  клетка; клик по погашенному гизмо показывает причину (`disabledReason`) сообщением — ваниль. Подтверждение —
  `Dialog_MessageBox.CreateConfirmation(…, destructive: true)`; в режиме бога (`DebugSettings.ShowDevGizmos`)
  гизмо есть и у дикого зверя и всегда доступно, дикого сворачивает без подтверждения. `FormCocoon()` ставит кокон
  в ближайшую свободную клетку (радиус 4), из приручённого любого вида выходят одомашненные детёныши **без фракции**
  (их нужно приручить,
  а этот вид приручается легко), и передаёт кокону черты родителя.
  `PostPostApplyDamage` — импульс в ответ на урон как инстинкт, без требования навыка; там же запоминается
  `dinfo.Instigator` (`lastAttacker`, 600 тиков) — `TreatsAsEnemy(thing)` считает врагом его или текущего охотника
  (`JobDriver_Hunt`). Каст — `ability.QueueCastingJob(pawn, LocalTargetInfo.Invalid)`.
  Спеки — `Specs/animal.md`, `Specs/disorientation.md`, `Specs/cocoon.md`.
- **`CompAbilityEffect_Pulse`** — один класс на обе способности: `hostileHediff` / `allyHediff`, механоиды
  пропускаются, уже наложенный хедифф заменяется; `casterHediff` с собственным сроком (`casterHediffTicks`) — так
  «Свет живучести» вешает на зверя `Lumenlisk_VitalityGlow`. Враги и союзники — по `HostileTo`; у кастера без фракции
  импульс затрагивает только тех, кого `CompLumenlisk.TreatsAsEnemy` назвал врагами. Видимая часть —
  `LumenliskEffects.CastPulse` (флеки и звук заданы в `CompProperties_AbilityPulse`). Аура света —
  `HediffComp_VitalityAura` на хедиффе зверя: каждые 120 тиков освежает `allyHediff` союзникам в радиусе.
  Полезные хедиффы вешаются на часть тела — `LumenliskBuffPart.For` (глаз → мозг → туловище); вредный
  «дезориентирован» — на всё тело. Шанс попадания оба эффекта умножают множителями готового шанса
  (`ShootingAccuracyFactor_*`, `Lumenlisk_MeleeHitChanceFactor`) — почему не самими статами точности, в «Кривых статов».
  Спеки — `Specs/disorientation.md`, `Specs/vitality-light.md`.
- **`Building_LumenliskCocoon`** — 180 000 тиков до `hatchTick`; помнит `hatchlingKind`, `parentTraits`
  (оба в `ExposeData`; кокон из старого сейва лопается дикими). Фракции у детёнышей нет никогда. Отсчёт последних 6 часов —
  письмо `LumenliskCocoonLetter` (`LetterWithTimeout`): одно на карту, `LumenliskCocoonTracker` (MapComponent)
  держит на него ссылку (`Scribe_References`); подпись «Кокон люменлиска» / «Коконы люменлисков», оставшиеся
  часы в подпись дописывает игра, клик — камера к кокону, пока кокон на одной из карт игры (`CameraJumper.CanJump`), с удалением карты
  трекер снимает письмо (`MapRemoved`), само письмо не открывается
  (`ShouldAutomaticallyOpenLetter => false` — почему, в «Письмах»); убранное правой кнопкой не возвращается, пока окно
  отсчёта не опустеет (помнятся сроки оповещённых коконов, `countdownLetterDismissedTicks`), о вошедшем
  в окно позже — приходит снова; кокон при исчезновении сам вызывает `Refresh()`, письмо обновляется тем же тиком. Вылупление — два новорождённых с `Lumenlisk_Hatchling`, черты через `AnimalTraitsCompat.AssignTraits`.
  Гибель — `Destroy(DestroyMode.KillFinalize)`: эффекты и сообщение до `base.Destroy`, пока известна карта.
  Спека — `Specs/cocoon.md`.
- **`AnimalTraitsCompat`** — только reflection по именам классов и членов мода `luved.animaltraits`; наследование —
  через пустую пешку-«носителя» с чертами родителя, переданную как мать. Любая ошибка глушится с одним
  предупреждением, вылупление продолжается. Спека — `Specs/cocoon.md`, спека 9.
- **Бегство — два режима, одна проверка угрозы** (`CompLumenlisk.FindThreat(pawn, props)`, `internal static`; числа
  читаются из `CompProperties_Lumenlisk` — общие для обоих режимов). Режим задаёт настройка мода
  `LumenliskSettings.fleeCheckEveryHalfSecond`. **Режим по умолчанию — тиком компа**, `CompLumenlisk.TryFlee`:
  каждые `fleeCheckIntervalTicks` (30 тиков — полсекунды) зверь ищет угрозу в радиусе `fleeThreatRadius` (14)
  по прямой видимости и, найдя, бросает любую работу (`JobCondition.InterruptForced`) и бежит на `fleeDistance` (24)
  клеток — `FleeUtility.FleeJob` с `LocomotionUrgency.Sprint`. Дерево мыслей опрашивается, только когда кончается
  текущая работа, а блуждание до цели не прерывается — зверь выходил прямо к колонисту и срывался на бег лишь изредка;
  поэтому узел дерева — не режим по умолчанию. **Экономный режим — узел дерева мыслей** `JobGiver_FleeLargePawns`
  (`Defs/Lumenlisk_ThinkTree.xml`, `insertTag Animal_PreMain`): тот же поиск угрозы, работа от `FleeJob` без спринта,
  выдаётся только когда зверь выбирает новое занятие; при включённой проверке тиком узел возвращает `null`.
  Не убегает: от своей фракции, пока следует за хозяином или в строю, по приказу игрока (в узле — хозяин и строй);
  детёныш с `Lumenlisk_Hatchling` не боится колонистов. Угроза — пешка размером не меньше `fleeMinThreatBodySize` либо
  хищник, чей `maxPreyBodySize` не меньше `BodySize` зверя: в Core кошка — `predator`, но её добыча не больше
  0,25, поэтому от неё зверь не убегает. Цена проверки тиком — один проход по `mapPawns.AllPawnsSpawned` на зверя
  за полсекунды, прямая видимость — только для пешек в радиусе. Спека — `Specs/fleeing.md`.
- **`CompGlower_Moving`** — перерегистрирует источник в сетке света при смене клетки; следит за
  `Lumenlisk_VitalityGlow` (раз в 60 тиков) и на время эффекта меняет радиус 3 → 5. Свет зверя, кокона и вещей
  (постфикс `Patch_LeatherGlower`) — спека `Specs/glow.md`, с расчётом яркости.
- **`Dev/LumenliskDevTools`** — инструменты режима бога, гизмо на самих объектах (добавляет постфикс
  `Thing.GetGizmos` — `Patch_ThingGizmos`); пунктов в меню действий разработчика у мода нет. Их немного, по
  просьбе владельца мода: у кокона — срок −1 день / −6 часов / +1 день и вылупление сразу (по одному кокону);
  у пешки с дальнобойной атакой — замер шанса попадания без эффектов импульса и с каждым из них
  («DEV: Lumenlisk: shot report»). Замеров света, атак и статов, доли спавна, случайной черты и кнопок «все коконы»
  нет — обратно не добавлять. Способности — `Ability_Lumenlisk` (`AbilityDef.abilityClass`): «DEV: Reset cooldown:
  <способность>» (ванильные подписи одинаковы, а `Command.GroupsWith` склеивает одинаковые гизмо в одну кнопку на обе).
  Своей кнопки применения нет: обычные гизмо способностей в режиме бога работают и без дрессировки.
  Полный список — `Specs/cocoon.md`, спека 8.
- **`LumenliskMod` + `LumenliskSettings`** — окно настроек мода: один блок — переключатель «Как люменлиск замечает
  угрозы» — две radio-кнопки с пояснением в подсказке и пояснение выбранного под ними (`fleeCheckEveryHalfSecond`).
  Применяется сразу и хранится в настройках игры; под блоком — подсказка (`SettingsWeightsHint`), что частоту по биомам
  меняют модом Choose Wild Animal Spawns или XML-патчем. Настройки весов в моде нет и обратно её не добавлять (решение
  пользователя, 15.12.2026): вес вида в биомах лежит только в `Defs/Lumenlisk_Race.xml` (`race/wildBiomes`; записи — сначала ванильные биомы по алфавиту, затем DLC), мод список
  в игре не читает и не меняет — значения XML-патчей и других модов (например, Choose Wild Animal Spawns) действуют
  как есть. Спеки — `Specs/animal.md`, спека 7; `Specs/fleeing.md`, спека 4.
- Числа для настройки — в README («Настройка чисел в XML»); новые параметры добавлять полями `CompProperties_*`
  с значением по умолчанию в C# и явным значением в XML.

## Проверенный RimWorld API (1.6 — по полной декомпиляции; закрытые поля, сетка света, хук дерева мыслей, удаление пешки и вылупление сверены и в 1.7)

- **XML `Class="..."`** для типов с namespace — только полное имя (`Lumenlisk.CompProperties_Lumenlisk`): короткие
  имена разрешаются лишь для `IgnoredNamespaceNames` (Verse, RimWorld, …).
- **`[DefOf]`**: поле обязательно должно совпадать с `defName` существующего дефа, иначе ошибка при загрузке.
  `AbilityDef` и `TrainableDef` с одинаковым `defName` в один DefOf-класс не положить. Поле заводится только под
  то, что читает код: дефы, связанные в XML (`<ringFleck>`, `<casterHediff>`…), проверяет сама ссылка в XML.
- **Способности животных**: `PawnKindDef.abilities` → `pawn.abilities.GainAbility`. Гизмо животного требуют
  `displayGizmoWhileUndrafted=true` + `disableGizmoWhileUndrafted=false`, показываются только животному колонии.
  `CompProperties_AbilityRequiresTrainable` лишь прячет гизмо до обучения (`ShouldHideGizmo`) — `QueueCastingJob`
  обучённость не проверяет, так что ИИ-каст доступен и без навыка. `Ability.GizmosVisible()` отдаёт «навык выучен».
- **Враждебность** — `thing.HostileTo(other)` (`GenHostility`): пешка без фракции не враждебна никому, кроме
  ментальных состояний и хищников, а `map.attackTargetsCache.GetPotentialTargetsFor` для неё почти пуст.
  «Кто ранил» — `DamageInfo.Instigator` в `PostPostApplyDamage`.
- **`Ability.QueueCastingJob(target, dest)`**: при `verb.verbProps.nonInterruptingSelfCast=true` →
  `verb.TryStartCastOn(verb.Caster)` без job; с `warmupTime` 0 каст мгновенный. Предусловия — `CanQueueCast`
  (компоненты, кулдаун, заряды) и `CanApplyOn`. Площадь: `def.HasAreaOfEffect && def.canUseAoeToGetTargets`.
- **Обучение без патчей**: `race.trainableTags` (элемент равен `defName` навыка), `race.untrainableTags`
  (`Combat`, `Help`, `Work` прячут «Атаковать», «Спасать», «Перевозить»), `race.trainability`.
  Особая дрессировка — тоже без патчей: `TrainableDef.specialTrainable` убирает у навыка колонку таблицы
  животных (`PawnColumnDefGenerator` обходит такие навыки), а `race.specialTrainables` перечисляет, какие
  особые навыки разрешены виду. Столбец «Особая дрессировка» и галочка в нём — ванильные, только с Odyssey;
  галочка одна на зверя и заказывает все перечисленные навыки сразу. Без Odyssey столбца нет, навыки
  обучаются из карточки зверя (`TrainingCardUtility` рисует строку каждому видимому навыку).
- **Хедиффы**: только `HediffStage.hungerRateFactor`; `HediffCompProperties_Disappears.ticksToDisappear` — public.
  Скорость и усталость — статы `MoveSpeed`, `RestFallRateFactor`, множителями: `statFactors` — множители,
  `statOffsets` — слагаемые (`StatWorker.cs`: `num *= GetStatFactorForSeverity`, `num += GetStatOffsetForSeverity`).
  «Скорость 20 %» — `statFactors/MoveSpeed 0,2`; смещение −0,8 дало бы 4,4 из 5,2. Это работает только для
  статов без кривой — см. следующий пункт.
- **Кривые статов**: `ShootingAccuracyPawn` и `MeleeHitChance` — «очки» (базовое значение, навык, органы),
  прогоняемые через `postProcessCurve`; `statOffsets` и `statFactors` хедиффа прибавляют к очкам и умножают
  очки *до* кривой. Замер в игре: ×1,15 на очках стрельбы — 46,5 % → 47,5 % шанса вместо +15 %. Множитель
  готового шанса: стрельба — `ShootingAccuracyFactor_Touch/Short/Medium/Long` (умножают множитель стрелка
  на каждой дистанции; так сделан ген `Nearsighted`), ближний бой — свой стат в `postProcessStatFactors`
  (ванильный пример — `ShootingAccuracyChildFactor`). Без кривой: `MoveSpeed`, `RestFallRateFactor`.
- **XML-патч дефа**: `PatchOperationConditional` с дочерними `match`/`nomatch` (1.6 и 1.7) добавляет поле,
  только если его ещё нет: два одноимённых поля в дефе — ошибка загрузки. Папка `Patches` лежит в корне мода,
  её копируют `CopyToGame.bat` и скрипты сборки.
- **Возраст животных**: `Pawn_AgeTracker.Adult` смотрит только на возраст (`TicksToAdulthood`, от
  `lifeStageAges.Last().minAge`), а стадия — `CurLifeStageIndex` — считается от роста и совпадает с внешним видом.
  «Взрослый зверь» — `CurLifeStageIndex >= MaxRaceLifeStageIndex`. Флаг Adult у стадии не годится: у ванильных
  `AnimalJuvenile` и `AnimalBaby` он стоит по умолчанию. У `LifeStageDef` нет полей `def` и `adult`.
- **Атака без частей тела**: `Pawn_MeleeVerbs.ChooseMeleeVerb` пишет ошибку «has no available melee attack», когда
  ни один глагол не проходит `IsStillUsableBy` — например, единственная группа частей (пасть — `Teeth` у тела
  игуаны; раньше `Mouth` у тела змеи) разрушена и `GetDamageFactorFor` равен 0. Лечится вторым инструментом с
  `ensureLinkedBodyPartsGroupAlwaysUsable` (как у кобры — удар головой).
- **Тело и атаки расы**: атаки задаёт `tools` дефа вида, тело — только перечень частей и их `coverage`; связь
  между ними — `linkedBodyPartsGroup` инструмента и `groups` части в теле. Группы у тел разные: у змеи нет ни
  `Teeth`, ни групп когтей (`FrontLeftClaws`, `FrontRightClaws`), у четвероногих нет `Mouth`. `Verb.IsStillUsableBy` —
  это `GetDamageFactorFor != 0`: средняя эффективность непотерянных частей группы (у инструмента с
  `ensureLinkedBodyPartsGroupAlwaysUsable` — минимум 0,4). Из доступных глаголов игра выбирает по весу
  `VerbUtility.InitialVerbWeight` = `DPS × tool.chanceFactor` (`DPS` — урон × (1 + пробитие) / полный цикл;
  пробитие инструмента без своего `armorPenetration` — 1,5 % урона), делит их на категории относительно лучшего
  (`VerbUtility.SelectionCategoryForWeight`, в 1.6 — `GetSelectionCategory` с теми же порогами: Best — от 0,95 лучшего,
  Mid — от 0,25, Worst — ниже 0,25 не выбирается никогда) и раздаёт 75 % лучшим и 25 % средним поровну
  (`FinalSelectionWeightFor`, в 1.6 — `FinalSelectionWeight`). Выбор обновляет
  `Pawn_MeleeVerbs.TryGetMeleeVerb` → `ChooseMeleeVerb` при каждой попытке удара, если с прошлого выбора прошло
  60 тиков, сменилась цель или глагол стал недоступен; памяти о прошлом инструменте нет. `chanceFactor` поэтому —
  вес, а не вероятность: у люменлиска (взрослый, целые части; 0,4 / 0,2 / 0,2 / 0,2 — укус, две лапы, голова)
  когти 0,90 — Best, укус 0,63 — Mid, голова 0,21 — Worst, то есть 37,5 / 37,5 / 25 / 0 %; голова становится Mid,
  как только вес лучшей лапы упал ниже 0,82 (средняя прочность её когтей около 92 %). Урон инструмента —
  `power × эффективность группы частей × meleeDamageFactor стадии` (1.6 и 1.7).
- **Прочность частей**: `BodyPartDef.GetMaxHealth` = `ceil(hitPoints × HealthScale)`, `HealthScale` =
  `healthScaleFactor стадии × baseHealthScale` (у молодых животных 0,6, у детёнышей 0,25). Часть под попадание
  выбирается по `coverageAbs` среди непотерянных частей (`HediffSet.GetRandomNotMissingPart`, фильтры высоты и
  глубины), порог смертельных травм — `150 × HealthScale`. Встроенный замер живучести — отладочное действие
  «T: 10 damage until dead»: пишет в лог «Took N hits (причина)», попадания идут и по внутренним органам.
- **Ссылка на часть в сейве** — `Scribe_BodyParts`: `<part body="ИмяBodyDef" index="N" />`; при загрузке
  восстанавливается из сохранённого `BodyDef`, а не из тела пешки — после смены тела расы старые раны остаются
  на частях прежнего тела. Вне тела рана не снижает прочность нынешних частей, а `HediffSet.AddDirect` пишет
  ошибку «Tried to add health diff to missing part» на любой новый хедифф такой части (например, инфекцию).
  Сейвы сборки с телом змеи не поддерживаются — мод не опубликован; перенос ран был сделан (постфикс
  `HediffSet.ExposeData`), проверен и убран за ненадобностью. `HediffSet.ExposeData` при загрузке зовётся дважды:
  в `LoadingVars` хедиффы прочитаны, но `hediff.pawn` ещё не присвоен (сеттер `Hediff.Part` требует пешку), а в
  `ResolvingCrossRefs` ванильный код сам привязывает хедиффы к пешке, убирает хедиффы без дефа и зовёт
  `DirtyCache()` — постфикс ставится после этого прохода. В постфиксе на `Pawn_HealthTracker.ExposeData`
  поле `pawn.health` ещё пустое: его игра присваивает после чтения трекера. Закрытое поле патчуемого класса
  подставляется аргументом `___имяПоля` (`Pawn ___pawn`).
- **Гизмо у животного**: `ThingComp.CompGetGizmosExtra` + `Command_Action` с `Disabled` и `disabledReason`
  из `AcceptanceReport`; подтверждение — `Dialog_MessageBox.CreateConfirmation(text, action, destructive: true)`.
- **Сохранение дефов**: `Scribe_Defs.Look(ref PawnKindDef?, "…")`, `Scribe_Collections.Look(ref List<HediffDef>, "…",
  LookMode.Def)`. Убранное поле (так было с `hatchlingFaction`) из старого сейва никто не читает —
  загрузчик такое пропускает; загрузка старого сейва в игре не проверялась.
- **Карточка здоровья**: подпись «Всё тело» рисуется красным для любого хедиффа с `Part == null`
  (`HealthCardUtility.DrawHediffRow`) — независимо от `isBad`; так выглядит и го-сок. Цвет подписи самого эффекта —
  `HediffDef.defaultLabelColor` (розовый у эйфорических эффектов, голубой у психосвязи). Чтобы баф не выглядел
  болезнью, его вешают на часть: `pawn.health.AddHediff(hediff, part)`.
- **Части тела**: у `BodyPartDefOf` в 1.6 и 1.7 только Leg, Eye, Shoulder, Arm, Hand, Head, Lung, Torso, Heart, Neck —
  поля `Brain` нет. Мозг — `pawn.health.hediffSet.GetBrain()`: первая имеющаяся часть с тегом
  `ConsciousnessSource` (у животных и насекомых своя). Отсутствие части — `hediffSet.PartIsMissing(part)`.
  `HediffDef.defaultInstallPart` сажает хедифф без части на случайную часть этого типа, но для рас без такой части
  список пуст — надёжнее выбирать часть в коде.
- **Шанс попадания** — `ShotReport.HitReportFor(caster, verb, target)`: множители стрелка с дистанцией, оружия,
  слепящего дыма на линии огня (0,7), погоды (`CurWeatherAccuracyMultiplier`, если стрелок или цель не под крышей)
  и размера цели; темнота — отдельными смещениями точности. Уникальное оружие с
  `CompUniqueWeapon.IgnoreAccuracyMaluses` уже не получает штрафы дыма и погоды. Поля множителей — private,
  читаются `AccessTools.StructFieldRefAccess`. Числа для проверки — «DEV: Lumenlisk: shot report».
- **Гибель здания уроном** — `Destroy(DestroyMode.KillFinalize)`: по режиму отличают «убит» от «удалён режимом
  разработчика» (`Vanish`) и «лопнул сам». Эффекты и сообщение — до `base.Destroy`, пока известна карта.
- **«N часов» в сообщениях** — ванильные ключи `Period1Hour` (без аргумента) и `PeriodHours` (с числом):
  формы слова в русском правильные.
- **Сетка света** пересчитывается покадрово: `GlowGrid.GlowGridUpdate_First()` публична и без параметров
  (1.6 и 1.7); без отрисовки соседние клетки отдают старые значения.
- **FleckDef с вариантами**: `graphicData` без `graphicClass` (и пустой `<graphicData Inherit="False" />`)
  даёт ошибку «Fleck graphic class is not derived from Graphic_Fleck!»; для `randomGraphics` нужна база вообще
  без `graphicData`. Скорость роста кольца (`growthRate`) общая для всех экземпляров флека — на каждый радиус
  свой `FleckDef`.
- **`RaceProperties.gestationPeriodDays`** — обязательное поле: без него ошибка конфигурации, ноль прячет строку
  «Срок беременности» в карточке.
- **`RaceProperties.useMeatFrom`**: `meatDef = useMeatFrom.race.meatDef` (`ResolveReferencesSpecial`); генератор
  `ThingDefGenerator_Meat` создаёт `Meat_<вид>` только видам без `useMeatFrom` и `specificMeatDef`; разделка —
  `Pawn.ButcherProducts` → `ThingMaker.MakeThing(RaceProps.meatDef)`. Ванильный автотест `Make colony (animals)`
  кладёт на карту по зверю, туше, стопке `race.leatherDef` и стопке `race.meatDef` на каждый `PawnKindDef` —
  по ним сценарий читает мясо вида без окна счетов. Сверено по декомпиляции 1.7; в 1.6 — только члены
  справочной сборки (`Krafs.Rimworld.Ref`), тел методов в ней нет.
- **Тики**: `CompTick` у пешки — каждый тик (`ThingWithComps.Tick`); для проверок без состояния —
  `parent.IsHashIntervalTick(interval)`. `Rand.MTBEventOccurs(mtb, mtbUnit, checkDuration)` — три аргумента.
- **Удаление пешки без следов**: `Destroy(DestroyMode.Vanish)` сам уводит пешку в `WorldPawns`; `Discard` на world
  pawn отказывается работать, поэтому между ними — `Find.WorldPawns.RemovePawn(pawn)`.
- **Вылупление**: `new PawnGenerationRequest(kind, faction, PawnGenerationContext.NonPlayer, PlanetTile? tile,
  forceGenerateNewPawn: true, developmentalStages: DevelopmentalStage.Newborn)` + `PawnUtility.TrySpawnHatchedOrBornPawn`;
  неудача — `Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Discard)` (`RimWorld.Planet`).
  `race.AnyPawnKind` отдаёт `PawnKindDef` расы.
- **`ThingWithComps.InitializeComps`** — public; при `!def.comps.Any()` выходит рано, и `comps` остаётся `null`.
  `comps` и `compsByType` — private. `GetComp<T>` идёт линейно, пока `comps.Count < 3` или `compsByType == null`.
  `ThingMaker.MakeThing` вызывает `SetStuffDirect` до `PostMake` — `Stuff` в `InitializeComps` уже известен;
  при загрузке `InitializeComps` вызывается из `ExposeData` (`LoadingVars`), затем `PostSpawnSetup` по всем компам.
- **Растущая на карте вещь**: `drawerType RealtimeOnly`, иначе `Print` запечёт спрайт в сетку карты. Масштаб —
  `Graphic.GetCopy(Vector2, Shader)` (перегрузка с одним аргументом `[Obsolete]`); `Graphic.MeshAt` строит меш по
  `drawSize`. `ThingWithComps.DrawAt` переопределяется вместе с `Comps_DrawAt` / `Comps_PostDraw`.
- **Природные объекты** — `ParentName BuildingNaturalBase` (даёт `drawerType MapMeshOnly` и `filthLeaving RubbleRock` —
  переопределить). `GenSpawn.CanSpawnAt` для зданий требует проходимость грунта — для природных объектов не годится.
- **Сетка света (Burst)**: `GlowGrid.RegisterGlower` / `DeRegisterGlower` публичны. `GlowLight` фиксирует клетку при
  создании, пересчёт идёт только по dirty-источникам и их клеткам. `CompGlower.ForceRegister(map)` дополнительно
  пачкает сетку карты. В ванили нет ни одной пешки с `CompGlower`. `GroundGlowAt` = `max(r, g, b) / 255 * 3.6`
  с потолком 0,5 для не-overlit клеток. Яркость клетки — `glowColor × Lerp(1 − d / radius, 1 / d², 0,4)` с отбрасыванием
  дробной части; d = 1 для клетки источника (множитель 0,7 при радиусе 2 и 0,4 при радиусе 1), 2 — для соседней по прямой,
  а по диагонали при радиусе 2 света нет. Поэтому «30 % в центре» — это канал 30 при радиусе 2, а «20 %» — канал 35
  при радиусе 1 (расчёт — в `Specs/glow.md`).
- **Дерево мыслей** (экономный режим бегства): `ThinkTreeDef` с `insertTag` вставляет свой `thinkRoot` во все
  деревья, где есть `ThinkNode_SubtreesByTag` с тем же тегом (порядок — по `insertPriority`; тег `Animal_PreMain`
  есть в дереве `Animal` и в 1.6, и в 1.7). Хук общий для всех животных — внутри проверять расу. По приоритету он ниже
  `Downed`, `BurningResponse`, `MentalState*`, `JobGiver_ReactToCloseMeleeThreat`, `QueuedJob`, `LordDuty` и выше
  кормёжки, блуждания и следования за хозяином. Узел опрашивается, только когда пешка выбирает новую работу.
- **Бегство**: `FleeUtility.FleeJob(pawn, danger, int fleeDistance)` (может вернуть `null`), `pawn.Awake()`,
  `ThinkNode_ConditionalShouldFollowMaster.ShouldFollowMaster(pawn)`, `map.mapPawns.AllPawnsSpawned` (`IReadOnlyList<Pawn>`),
  `GenSight.LineOfSight(a, b, map)`. Работа `JobDefOf.Flee` без `locomotionUrgency` — задать `LocomotionUrgency.Sprint`;
  прерывание — `pawn.jobs.StartJob(job, JobCondition.InterruptForced, null, resumeCurJobAfterwards: false,
  cancelBusyStances: true)`; `PawnUtility.PlayerForcedJobNowOrSoon(pawn)` — приказ игрока не перебивать.
- **`ShotReport.HitReportFor(caster, verb, target)`** возвращает struct; шансы попадания — ленивые свойства, поэтому
  постфикс с `ref __result` успевает до их чтения. `factorFromWeather`, `factorFromCoveringGas` — private `float`.
- **Harmony 2.4**: `FieldRef<T, F>` вложен в `AccessTools`. Для поля struct —
  `AccessTools.StructFieldRefAccess<T, F>(name)` и присваивание `fieldRef(ref __result) = value`.
- **Склейка гизмо** — `Command.GroupsWith`: совпадают подпись, иконка, клавиша и `groupKey` — гизмо сливаются
  в одну кнопку. Ванильные «DEV: Reset cooldown» двух способностей становились одной кнопкой на обе; свой
  `AbilityDef.abilityClass` с переопределением `GetGizmos` даёт разные подписи.
- **Клик по погашенному гизмо** (`Disabled`, `disabledReason`) показывает причину сообщением
  (`Command.GizmoOnGUIInt`; 1.6 и 1.7) — отдельная обработка не нужна.
- **Итератор без `MethodType.Enumerator`**: для метода, возвращающего `IEnumerable<T>` (например,
  `Thing.GetGizmos`), Harmony поддерживает «проходной» постфикс — обычный `[HarmonyPatch(typeof(Thing),
  nameof(Thing.GetGizmos))]` и `static IEnumerable<T> Postfix(IEnumerable<T> values, Thing __instance)`: параметр
  того же типа получает перечисление игры, возвращённое перечисление его заменяет, `__instance` — сам объект.
  С `MethodType.Enumerator` такой постфикс падает `InvalidProgramException` на `PatchAll` (проверено на Harmony 2.4.2:
  патчится `MoveNext` с возвратом `bool`, а `__instance` — машина состояний) — и мод остаётся без всех патчей.
  Обёртка-итератор постфикса создаётся на каждый вызов `GetGizmos` (у выделенной вещи — каждый кадр), поэтому
  добавка мода вне режима бога — общая пустая последовательность, а не новый итератор (`LumenliskDevTools.GetGizmosFor`).
- **Письма**: `Letter` абстрактный и `ILoadReferenceable` — ссылку на письмо можно хранить `Scribe_References.Look`.
  `LetterWithTimeout` (поле `disappearAtTick`, свойство `TimeoutPassed`) дописывает в подпись оставшиеся часы
  («LetterHour», в русском «ч») и сам уходит из стека по истечении; `Find.LetterStack.ReceiveLetter(letter)` /
  `RemoveLetter(letter)`, `LettersListForReading`. `Letter.lookTargets` — `LookTargets`, клик — `OpenLetter()`,
  правая кнопка убирает письмо из стека. `LookTargets.targets` — `List<GlobalTargetInfo>` (`RimWorld.Planet`).
  `LetterStack.OpenAutomaticLetters` каждый тик зовёт `OpenLetter()` у письма с `ShouldAutomaticallyOpenLetter`:
  у `Letter` оно `false`, а у `LetterWithTimeout` — `LastTickBeforeTimeout`, то есть за тик до срока игра сама
  открывает письмо (1.6 и 1.7). Для уведомления, чей `OpenLetter` переносит камеру, это лишнее — переопределить
  в `false`.
- **Наследник `Ability`** обязан иметь конструктор `(Pawn)`: способности лежат в сейве как объекты с именем
  класса, и `Scribe_Collections.Look(..., LookMode.Deep, pawn)` ищет конструктор по нему. Без конструктора
  после загрузки способности теряются, а пешка бросает исключение на каждом тике (сортировка по `def` в
  `Pawn_AbilityTracker.AllAbilitiesForReading`). Так же устроены ванильные `Psycast` и `Ability_RandomEffect`.
- **Запись, зависимая от DLC, в дефе мода** — атрибут `MayRequire="Ludeon.RimWorld.Odyssey"` на элементе
  списка (так же в ванили сделаны погода и растения биомов). Для списков объектов — `wildBiomes` с его
  `AnimalBiomeRecord` — загрузчик пропускает элемент, когда мод не активен: без Odyssey ссылок на несуществующие
  биомы нет. Для списков ссылок на дефы — например, `race/specialTrainables` — условие только глушит ошибку
  отсутствующего дефа (`DirectXmlCrossRefLoader.WantedRefForList`: `FailMode.Silent`), а существующий деф попадает
  в список в любой конфигурации: у трумбо `ThrumboRoar` без Odyssey просто нет, а свои дефы мода есть всегда.
- **Возраст пешки без явного диапазона** — `Rand.ByCurve(DefaultAgeGenerationCurve) × lifeExpectancy`, кривая
  идёт до 1,25 продолжительности жизни; `PawnKindDef.maxGenerationAge` ограничивает сверху
  (`PawnGenerator.GenerateRandomAge`). Смерти от старости у животных в ванили нет.
- **Вес вида при случайном спавне** — `WildAnimalSpawner.CommonalityOfAnimalNow`:
  `BiomeDef.CommonalityOfAnimal(kind) / kind.wildGroupSize.Average`; ванильные звери перечислены в
  `BiomeDef.wildAnimals`, моды — в `RaceProperties.wildBiomes` (`AnimalBiomeRecord.biome`, `.commonality`).
  `CommonalityOfAnimal` отвечает из приватного кэша `cachedAnimalCommonalities`, построенного при первом
  обращении. Спавнер проверяет каждые 1213 тиков; сезонный фильтр — `map.mapTemperature.SeasonAcceptableFor(race)`.
- **Настройки мода**: `Mod.GetSettings<T>()`, `SettingsCategory()`, `DoSettingsWindowContents(Rect)`,
  `Listing_Standard.Slider`; `Listing_Standard.RadioButton(label, active, tabIn = 0, tooltip = null, …)` возвращает
  `true` при клике и сам рисует подсказку (1.6 и 1.7); `Scribe_Values.Look` не записывает значение по умолчанию —
  в файле настроек только отличные от него поля. Число в аргумент перевода — `ToString("0.0",
  CultureInfo.InvariantCulture)`: в русской локали `ToString("0.0")` даёт запятую. `MapComponent` без `ExposeData`
  в сейв ничего не пишет; конструктор компонента вызывается при создании и загрузке карты.
- **Настройка-словарь**: `Scribe_Collections.Look(ref Dictionary<string, float>, "label", LookMode.Value,
  LookMode.Value)` пишется и читается двумя списками (`<keys><li>…</li></keys><values>…</values>`). Пустой словарь
  игра не записывает, а при загрузке пропущенного узла поле остаётся null — после `Look` нужно `??= new`.
  Формат `<li><key>…</key><value>…</value></li>` игра молча не читает.
- **Таблица в окне настроек** (собрано на 1.6 и 1.7 в таблице весов, убранной 15.12.2026; сверено по декомпиляции 1.6): своя строка —
  `Listing_Standard.GetRect(h)`; `Widgets.TextField`, `Widgets.ButtonText(rect, label, active: false)`,
  `Widgets.TextFieldNumeric(rect, ref float, ref string buffer, min, max)` (буфер — свой на поле; null — покажет
  значение), `Widgets.ButtonImage(rect, TexButton.Delete, true, tooltip)`, `Widgets.DrawHighlightIfMouseover(rect)`,
  `TooltipHandler.TipRegion(rect, new TipSignal(text))`, `Find.WindowStack.Add(new FloatMenu(List<FloatMenuOption>))`
  (длинное меню прокручивается само), прокрутка — `GUI.BeginScrollView(outRect, scroll, viewRect)` / `GUI.EndScrollView()`;
  `Dialog_ModSettings` — 900×700, своей прокрутки нет.
- **Стартовые звери новой карты** рассыпает `GenStep_Animals` тем же `WildAnimalSpawner.SpawnRandomWildAnimalAt` —
  до заполнения экосистемы карты; вес вида берётся из дефа, как у всех зверей.
- **Имя файла настроек мода**: `Config\Mod_<имя папки мода>_<класс Mod>.xml` — в имени класс мода, а не настроек (у Lumenlisk
  `Mod_Lumenlisk_LumenliskMod.xml`; у мода из мастерской папка названа его номером). Запись файла через мост —
  `update_mod_settings {modId, values = {поле = значение}, write = true}`.
- **Choose Wild Animal Spawns 1.7.0** (`Mlie.ChooseWildAnimalSpawns`, сверено по декомпиляции 1.7): статический конструктор
  `Main` сохраняет кэш `cachedAnimalCommonalities` всех биомов как исходные веса, обнуляет `RaceProps.wildBiomes` у всех
  `PawnKindDef`, пишет в `BiomeDef.wildAnimals` полный список видов (своя частота из `Settings.CustomSpawnRates`, иначе
  исходная, иначе 0) и сбрасывает кэш. Моду, который меняет `wildBiomes` зверя в игре, с ним конфликтовать, XML-патчу дефа — нет.
- **Прочее**: `Pawn.BodySize` (размер колониста — 1), `RaceProperties.predator`, `RaceProperties.maxPreyBodySize` (верхний
  размер добычи хищника — так ванильные хищники выбирают жертву), `JobDriver_Hunt.Victim`,
  `map.attackTargetsCache.GetPotentialTargetsFor(pawn)` (общий список, не хранить), `GenDate.ToStringTicksToPeriod()`
  (`RimWorld`), `Messages.Message(text, LookTargets, def, historical)`.

## Типичные правки / грабли

- Новый `CompProperties_*` — не забыть `compClass = typeof(…)` в конструкторе и полное имя класса в XML.
- Имя класса в XML (`Class="Lumenlisk.X"`) и в C# должно совпадать до последней буквы: компилятор этого не видит,
  ошибка вылупится только при загрузке дефов.
- Новый ключ сообщения — константа в `LumenliskKeys` + строка в обоих `Languages/*/Keyed/Lumenlisk.xml`; без строки в
  файле в интерфейсе появится сырой ключ.
- Новая строка дефа (`label`, `description`, подписи стадий) — перевод в `Languages/Russian/DefInjected/<Тип дефа>/`;
  элемент — `<defName>.<поле>`, для стадий — `<defName>.lifeStages.<N>.label`. Подписи инструментов —
  `<defName>.tools.<подпись с подчёркиваниями вместо пробелов>.<поле>` (`Tool.PostLoad` копирует `label` в
  дескриптор `untranslatedLabel`, `TranslationHandleUtility` заменяет пробелы подчёркиваниями; в Core —
  `Iguana.tools.left_claw.label`); инструменты лежат в абстрактной базе, перевод пишется каждому виду. Форма материала
  в названии вещи из него — `<defName>.stuffProps.stuffAdjective>` у дефа-материала, родительный падеж (шаблон Core
  «{1} из {0}»: `Leather_Lumenlisk.stuffProps.stuffAdjective` = «люмчешуи» → «кресло из люмчешуи»; в Core —
  `Leather_Bear.stuffProps.stuffAdjective` = «медвежьей шкуры»); в английском дефе строка может быть не задана —
  тогда перевод необязателен. Тип задаёт только папка: **без префикса
  типа** в имени элемента. `<PawnKindDef.Lumenlisk.label>` — формат 1.0: игра ищет деф «PawnKindDef», перевод не применяет
  и пишет «Found no … named …» в ошибки языка (`Translation data for language Russian has N errors`). В английской игре
  этого не видно — ключи сообщений работают, а названия дефов остаются английскими только в русской. Грязь лежит в
  папке `ThingDef` (её деф объявлен как `<ThingDef ParentName="BaseFilth">`, поиск идёт по `DefDatabase<ThingDef>`).
- Строки сообщений с подстановкой названия зверя (`{0}` — именительный падеж) строить так, чтобы падеж не ломался:
  «{0} растворится в коконе», а не «позволить {0} раствориться».
- Баф без части тела выглядит в карточке здоровья болезнью (красное «Всё тело»): полезные хедиффы мода вешать
  через `AddHediff(hediff, LumenliskBuffPart.For(pawn))` и давать им `defaultLabelColor`.
- Множитель хедиффа на стат с `postProcessCurve` (`ShootingAccuracyPawn`, `MeleeHitChance`) почти не действует.
  Шанс умножают `ShootingAccuracyFactor_*` и `Lumenlisk_MeleeHitChanceFactor`; проверка в игре — «DEV: Lumenlisk: shot
  report» (отдельный замер статов убран — те же множители видно в отчёте по стрельбе).
- Тело в `bodyGraphicData/texPath` задаётся без суффикса, игра добавляет `_south/_east/_north` (`_west` зеркалится
  с `_east`).
- **Смена тела расы** (`race/body`): атаки заданы в `tools` дефа вида и связаны с телом только группой частей —
  сверить `linkedBodyPartsGroup` каждого инструмента с `groups` частей нового тела (у змеи нет ни `Teeth`,
  ни групп когтей, у четвероногих нет `Mouth`; несуществующая группа молча лишает зверя атаки). Раны в старых сейвах хранят части
  прежнего тела, поэтому после смены тела такие сейвы несовместимы (см. «Проверенный API»); поддержка старых
  сейвов пока не нужна — мод не опубликован. Живучесть мерить отладочным действием «Show more actions → T: 10 damage
  until dead» (число попаданий — в логе): расчёт по одной карте покрытия расходится с игрой, потому что удары
  приходят и по внутренним органам.
- **Имена текстур** — `Lumenlisk_<имя>_3b7817`, суффикс один на мод (константа `SUFFIX` в `Tools/generate_textures.mjs`).
  Игра ищет текстуру по пути во всех загруженных модах, с конца списка к началу, и берёт первую найденную: путь,
  совпавший с чужим модом, отдаст обоим одну картинку — так подменялась иконка мода (`UI/Icons/ModIcon` был и у
  Animal Slaughter Manager). Каталоги при этом можно не менять. Новую текстуру называть по схеме и обновить дефы,
  `About/About.xml`, генератор, `Lumenlisk.sln` и README; ванильные пути (`Things/Mote/MicroSparks`,
  `Things/Filth/Spatter*`) не трогать — это текстуры игры.
- Спрайты зверя — 12 готовых файлов 256×256 в `Textures/Things/Pawn/Lumenlisk`: живой зверь в трёх ракурсах × дикий
  и домашний, скелет в трёх ракурсах (один на оба вида). Кокон — готовый файл 128×128 в
  `Textures/Things/Building/Lumenlisk`, в палитре зверя. Кадры генератора изображений и скрипты обработки в
  репозитории не хранятся. Иконки способностей — тоже готовые файлы:
  `Textures/UI/Commands/Lumenlisk_Disorientation_3b7817.png` и `Lumenlisk_VitalityLight_3b7817.png`, 64×64, кадры
  генератора изображений по референсам ванильных иконок псайкастов. `Tools/generate_textures.mjs` эти файлы не
  перезаписывает — он собирает иконку мода (из бокового спрайта) и гизмо кокона (из текстуры кокона) и рисует флеки.
- Замена рисунка: новый PNG с тем же именем поверх старого. Центр силуэта — в центре текстуры, контур — ванильной
  толщины (3–4 px на текстуру 128 px при drawSize 1; в текстуре 256 px при drawSize 1,7 — 4 px).
- **Иконки способностей — как перерисовать.** Сюжет — из спеки способности, стиль — по референсам: три-четыре
  ванильные иконки псайкастов с RimWorld Wiki (64×64: рисунок 60–62 px по ширине, тёмный контур — нижний квартиль 2 px,
  медиана 3 px). Генератору изображений отдают по одному сюжету на кадр, палитру зверя (ледяной белый, голубой, мятный
  зелёный, тёмно-синий контур) и ровный пурпурный фон (#FF00FF). Пурпурного и розового в рисунке не просить — фон
  вырезается по «пурпурности» пикселя (min(R, B) − G); свет — плотными фигурами с контуром (лучи, искры), не ореолом.
  Дальше без нейросети: вырезать фон, оставить самое крупное пятно (отбрасывает водяной знак), уменьшить силуэт со
  усреднением по площади до 60 px по ширине, поставить в центр 64×64; контур тоньше ванильного — довести. Файл: 64×64,
  RGBA 8 бит, прямая альфа (цвет края — цвет рисунка, а не умноженный на альфу), один связный силуэт. Проверка:
  лист на увеличении ×8 на светлом и тёмном фоне (гизмо и список дрессировки), после `node Tools/generate_textures.mjs`
  эти два файла в `git status` не появляются.
- **Кадры, превью и постер — как сделаны и как перерисовать.** Скриншоты `Docs/Workshop/screenshot-*.jpg` (1600×855,
  крупный план 1600×900) — не снимок экрана, а рендер камеры карты в текстуру без показа кадра на экран: окно игры свёрнуто,
  интерфейса в кадре нет. Делает отладочное действие временного мода-помощника (в репозитории не хранится): центр кадра —
  выделенная вещь; `CameraDriver.SetRootPosAndSize(cell.ToVector3Shifted(), rootSize)` — 6 близкий план, 11 средний, 22 широкий;
  затем `CameraDriver.Update()` (применяет вид к камере) и `Map.MapUpdate()` (очередь рисования карты заново для нового вида),
  дальше `RenderTexture.GetTemporary(w, h, 24)`, `Camera.targetTexture`, `Camera.aspect`, `Camera.Render()`,
  `RenderTexture.active`, `Texture2D.ReadPixels`, `EncodeToPNG`. Ширина 1600 px и пропорции экрана: на программном
  растеризаторе кадр занимает 1–3,5 с, поэтому кадры пишутся по одному, первыми — нужные.
  Что выяснилось: свежесозданные пешки и колонист стоят лицом к камере, боковой ракурс задаёт `pawn.Rotation = Rot4.East`
  (в 1.7 поля `rotation` нет)
  в отладочном действии перед кадром; только что образовавшийся кокон в кадре не виден, пока не пересчитаны свет и слои карты
  (`glowGrid.GlowGridUpdate_First()` и `mapDrawer.MapMeshDrawerUpdate_First()` — по 40 вызовов после
  `mapDrawer.MapMeshDirty(cell, Buildings | Things | GroundGlow)`); при `rootSize` меньше 6 пешки в кадр не попадают —
  причина не найдена (с `CameraZoomRange.Closest` не совпадает: `CurrentZoom` отдаёт `Closest` всем `rootSize` меньше
  `sizeRange.min + 1`, по умолчанию 12), поэтому крупный план — окно кадра с `rootSize` 6, увеличенное в два раза; затемнение
  (`MatBases.LightOverlay`), заданное перед `Render()`, в кадр не попадает: `MapUpdate()` → `SkyManagerUpdate()`
  возвращает цвет неба, а завеса рисуется внутри `MapUpdate()`; путь к ночному кадру — сдвиг часов игры
  (`TickManager.gameStartAbsTick`, в 1.7 открытое поле), не проверен. Постер `Docs/Workshop/poster.jpg`
  (1920×1080, JPEG) и `About/Preview.png` (640×360, PNG) — композиция поверх близкого кадра: затемнение, виньетка, спрайты
  зверя, домашнего зверя и кокона, увеличенные в 2–3 раза, под ними текстура свечения мода (`Things/Fleck/Lumenlisk_SoftGlow`),
  окрашенная в бирюзовый, заголовок (на постере — ещё строка описания мода); `Docs/Workshop/preview-frame.png` — 640×360 чистым кадром,
  без наложений. Игра показывает `About/Preview.png` в списке модов без правок `About.xml`, `CopyToGame.bat` переносит папку
  `About` целиком. Перерисовать: взять новые кадры (на компьютере с видеокартой — обычные скриншоты игры или `take_screenshot`
  моста; ночные — при ночном времени в колонии), композицию собрать в любом редакторе в том же порядке слоёв; превью —
  640×360 PNG до 1 МБ, постер — 16:9 JPEG.
- Положение зверя на клетке задают сами картинки: в `bodyGraphicData` только `texPath` и `drawSize` (у взрослой
  стадии ещё `shadowData`). Смещения головы `headPosPerRotation` заданы в дефе расы в порядке `North, East, South, West`
  (юг — с отрицательным z, как у ванильных животных) и нужны только mote, прикреплённым к голове (`MoteAttached`). Центр силуэта должен совпадать с центром текстуры, как у ванильных
  спрайтов (сверено по игуане с RimWorld Wiki): запад зеркалит восток, и сдвиг даёт прыжок зверя при повороте.
  Старая заглушка была сдвинута на 10 px влево и 23 px вниз — по её границам спрайты не ставить.
- В ванили иссохшее животное — скелет (белые кости с толстым тёмным контуром), отдельный рисунок на каждый ракурс.
  Скелет люменлиска — кадры генератора изображений в том же стиле: череп, блок рёбер, хвост из крупных позвонков.
- Лапы на спрайтах обозначены короткими столбиками без деталей, как у ванильных животных: сбоку — две под телом,
  сверху — четыре по бокам. Полосы на спине — несколько неровных ветвящихся линий, не одна ровная по середине.
  В описании и документах зверя безногим не называть.

## Проверка перед коммитом

1. `dotnet build Lumenlisk.sln -c Release` — 0 ошибок, 0 предупреждений.
2. Все XML well-formed (`About`, `Defs`, `Languages`).
3. Ссылки в дефах разрешаются: `ParentName`, расы, хедиффы, статы, звуки, классы мода — есть в `Data/*/Defs` игры,
   в `Defs` мода или в собранной DLL; текстуры по `texPath` / `iconPath` существуют.
4. `node Tools/check_translations.mjs` — 0 проблем: ключи `LumenliskKeys` совпадают с обоими Keyed-файлами, плейсхолдеры
   `{0}` в EN и RU совпадаются, каждому вызову `Translate` хватает аргументов под подстановки строки, у каждой строки
   дефа есть русский перевод, DefInjected без префикса типа и только
   для существующих дефов. Статика не видит того, что видно в игре: после правки переводов — русский язык в игре
   (`switch_language` в главном меню, затем «Translation data … has N errors» в `Player.log` и названия в сообщениях).
5. Правки поведения — прогнать в игре по разделу «Проверка через мост», смотреть `Player.log`, обновлять раздел «Чего
   нет и что не проверено» в README.
6. Спеки и доки актуальны: изменённое поведение описано в `Specs/`, новые типы и патчи — на схемах
   `Docs/Features.md`.
7. После правки спрайтов: рассмотреть их на увеличении (лапы, полосы, толщина контура); после правки иконок
   способностей — лист на увеличении на светлом и тёмном фоне; после `node Tools/generate_textures.mjs` в `git status`
   нет файлов `Things/Pawn/Lumenlisk`, `Things/Building/Lumenlisk` и иконок способностей (`UI/Commands/Lumenlisk_Disorientation_*`,
   `Lumenlisk_VitalityLight_*`) — генератор их не трогает.
8. После правки `About/Preview.png` и файлов `Docs/Workshop/`: формат и размер (`Preview.png` — 640×360 PNG, постер — JPEG
   16:9, каждый до 1 МБ), игра грузит мод с новым `Preview.png` без ошибок («Could not load» в `Player.log` нет), в README
   обновлены разделы «Файлы для Steam Workshop» и «Чего нет и что не проверено».
