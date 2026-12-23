# Dream Duel Arena — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. Выполнять последовательно; подагенты допускаются по отдельному запросу пользователя.

**Goal:** Довести Unity-проект до законченной сетевой дуэли 1v1 с паркуром, боем, двумя картами, поиском соперника и статистикой.

**Architecture:** GameObject — сущность, MonoBehaviour-компоненты — состояние/ссылки, обычные C# системы — обработка. AppLifetimeScope создаёт один AppEntryPoint; один ITickable управляет кадром, network tick и replay SDK поступают через один bridge. Dedicated server авторитетен.

**Tech Stack:** Unity 6000.5.0f1, URP, Unity Input System, VContainer, UniTask, Addressables, бесплатный DOTween, Fish-Net Public. Backend: ASP.NET Core + PostgreSQL + Docker Compose ([решение принято](../../decisions/2026-11-07-backend-stack.md)).

**Spec:** [GDD](../../GDD.md), [architecture](../../architecture.md), [persistence](../../persistence.md), [структура](../../project-structure.md).

## Global Constraints

- Только бесплатные ассеты, фреймворки и плагины; без Fish-Net Pro.
- Только 1v1, ПК, клавиатура/мышь; минимум две визуально разные компактные карты.
- Assembly Definitions обязательны для всего собственного кода; runtime/editor/test сборки разделены, зависимости ацикличны.
- Один AppEntryPoint и один прикладной ITickable; своих Update/FixedUpdate/LateUpdate нет.
- Повторная симуляция не дублирует урон, расход, FX и статистику.
- Блок защищает спереди от меча и сюрикенов, включая атаку сверху; на стене и в рывке блок недоступен.
- 100 HP, меч 20, сюрикен 10; 3 сюрикена на старте/максимум, 2–3 точки по 2; 2 аптечки по 40 HP; без регенерации/восстановления предметов внутри раунда.
- Рывок без неуязвимости: один заряд, 3 секунды восстановления после окончания; доступен в воздухе. Бег по стене без таймера — до отскока или конца стены.
- Раунд 90 секунд, затем точка 10 секунд накопления, decay 1 за 2 секунды вне зоны, contest freeze; overtime максимум 60 секунд. Матч до трёх побед.

## Открытые решения (не принимать молча)

- **Бесконечный матч из ничьих.** GDD: ничья раунда без очков, общего лимита матча нет. При серии ничьих матч не завершается. Решено 2026-12-22 (вариант 1): пока оставить как есть, T11 считает и логирует подряд идущие ничьи. Лимит раундов или sudden-death можно добавить позже, если серии ничьих проявятся в игре.
- **Физическое взаимодействие игроков** (толкаются или нет) — архитектура §7 предлагает «нет»; проверить в T07/T08 на ощущениях.
- **Эталонный ПК** для бюджетов — не выбран; нужен до первых измерений T04.
- **Бесплатный онлайн-хостинг после публикации.** Варианты (не проверены в проекте, условия бесплатных лимитов смотреть на момент выбора): (1) игрок-хост (listen server: `ServerManager` + `ClientManager` в одном процессе), но у хоста нулевой пинг, неравно для дуэли; (2) бесплатный релей-транспорт для Fish-Net (FishyEOS/Epic Online Services, Unity Relay; Steam платный) или туннели Tailscale/ZeroTier/playit.gg для тестов с друзьями; (3) бесплатный выделенный сервер: Oracle Cloud Always Free (ARM, нужен Linux ARM64 билд, в Docker на Apple silicon не проверен), Google Cloud e2-micro. Решение отложено; до него T07d делает сервер независимым от транспорта (direct connect host:port), а T07c проверяет Linux билд. Каждый новый транспорт фиксируется в docs/dependencies.md (версия, лицензия).

## Риски и запасной план

| Риск | Сигнал | Запасной вариант |
|---|---|---|
| Fish-Net Public prediction не вмещает kinematic motor с ручным snapshot/restore | T07a: reconcile не сходится или требует NetworkTransform/Rigidbody | Свой tick-based replicate/reconcile поверх Tugboat с теми же PlayerSnapshot/PlayerInputFrame; адаптер Network/FishNet заменяется, gameplay-системы нет |
| Порядок ITickable и TimeManager даёт лишний кадр задержки | T07a: измеренная задержка ввода > 1 tick | Читать ввод только в network tick callback, ITickable — для презентации |
| Расхождение PhysX клиента и сервера | T07b: корректировки > epsilon на ровной поверхности | Ограничить motor собственными sweep/overlap queries, исключить Rigidbody |
| Backend раздувает объём | T15 не закрывается за разумное время | Сначала комнаты по коду, затем очередь; при провале вернуться к варианту B из ADR (SQLite) или оставить комнаты + direct connect |

## Review Focus

- Малый FPS и несколько кликов между ticks: edge не теряется и не выполняется повторно — T03/T07.
- Отмена/выход во время загрузки: нет второго root, утечки handles или позднего старта матча — T02/T13.
- Тонкие стены/низкий потолок: рывок не проходит сквозь геометрию, выход из подката безопасен — T04/T05.
- Смерть, захват и подбор одновременно: исход не зависит от порядка сущностей/callbacks — T08/T10/T11.
- Повтор результата и обрыв HTTP после commit: статистика не удваивается — T18.
- Враждебный ввод (NaN, диапазоны, sequence, rate) и зависший клиент: сервер не падает и не ждёт вечно — T07d.
- Несовместимые версии клиента/сервера не входят в матч — T07d.

## Цвета и статусы

🔴 **P0** — фундамент/риск, блокирует следующие этапы. 🟠 **P1** — обязательный игровой функционал первой версии. 🟡 **P2** — обязательная поставка/удобство после рабочего боя. 🔵 **P3** — отдельные улучшения после первой версии.

Приоритет не заменяет зависимости: P2-настройки могут делаться раньше независимой P1-задачи. Checkbox отмечается только после проверенного результата. Каждый Task заканчивается небольшим отдельным commit после успешной проверки; коммиты/публикация не выполняются самим созданием этого плана.

| Этап | Задачи | Результат | Demo-сценарий («готово» этапа) |
|---|---|---|---|
| 0. Рабочая основа | T01–T03 | Редактор импортирует зависимости; единый запуск и ввод | Play из Editor → Bootstrap → Menu; Jump между ticks не теряется на 30/60/144 FPS |
| 0.5 Сетевой спайк | T07a | Prediction Fish-Net подтверждён на капсуле до написания мотора | Два клиента + сервер, куб двигается, reconcile сходится при RTT 100 мс |
| 1. Движение | T04–T06 | Приятный и восстанавливаемый паркур | Тренировочная площадка проходится связкой wall run → отскок → dash → slide |
| 2. Сетевой каркас | T07, T07b–T07d | Dedicated server, prediction мотора, overlay, CI/Linux build, handshake | Два клиента гоняют мотор по сети при RTT 100 мс/loss 1%; Linux server собирается и стартует |
| 3. Бой и матч | T08–T11 | Полностью играемый матч с ресурсами и точкой | Матч до 3 побед между двумя процессами без backend (direct connect) |
| 4. Сетевое качество | T12a, T12 | Интерполяция, измеренный baseline, политика попаданий при задержке | Таблица измерений по матрице RTT/jitter/loss; docs/decisions/lag-policy.md |
| 5. Контент/подключение | T13–T16, T16a | Две карты, обучение движению, комнаты, очередь, UI, минимальное аудио | Menu → Search/Room → Match → Results → Rematch без вмешательства в Editor |
| 6. Сохранения | T17–T18 | Настройки и серверная карьерная статистика | Перезапуск возвращает настройки; один матч меняет агрегаты ровно один раз |
| 7. Поставка | T19–T20 | Проверенные сборки, сервер и демонстрация | Release builds вне Editor; clean clone запускается по инструкции |

## Как выполнять и проверять

Имена ниже — целевые файлы, если они ещё отсутствуют. До runtime-кода T01 добавляет asmdef/Test assemblies. Для каждой логической задачи: сначала тест ожидаемого поведения, затем минимальная реализация, затем проверка и commit. Визуальная/инфраструктурная задача вместо искусственного unit test имеет явную проверку в Editor/build.

**Сквозное правило:** каждая задача движения/боя/снарядов/подборов вместе с проверкой замеряет GC после прогрева (Profiler/ProfilerRecorder, сценарий записан в коммите) и сверяет с бюджетами architecture §12. Нулевая аллокация проверяется замером, а не декларируется. Бюджеты в T19 подтверждаются на тех же сценариях, а не вводятся заново.

Unity batch-пример после успешного импорта (UNITY_EDITOR — путь к установленному executable, PROJECT_PATH — абсолютный путь клона):

```sh
"$UNITY_EDITOR" -batchmode -projectPath "$PROJECT_PATH" -runTests -testPlatform EditMode -testFilter DreamDuelArena.Tests -testResults /tmp/dream-duel-editmode.xml -logFile /tmp/dream-duel-editmode.log
```

Для PlayMode поменять testPlatform; не добавлять `-quit`, который может прервать test runner. Успех — тестовый XML без failures и отсутствие compile errors; один exit code недостаточен. Для сетевой ручной матрицы запускать отдельные процессы. Документальная проверка: `python3 Tools/check_project.py`.

---

### T01 🔴 P0 — Импорт, зависимости и сборки

**Статус 2026-10-31:** T01 завершён в установленном Editor: UPM resolution/lock, compilation, DOTween setup, test-runner smoke и ограниченный визуальный smoke SampleScene подтверждены. Fresh checkout import и standalone build отдельно не проверялись.

**Files:** Packages/manifest.json; Packages/*/package.json; Assets/Plugins/Demigiant/DOTween; ProjectSettings/ProjectSettings.asset; Assets/Game/Tests/{EditMode,PlayMode}; docs/dependencies.md.
**Depends:** нет. **Interface:** закреплённые package identities/версии, тестовые сборки DreamDuelArena.Tests; gameplay API пока нет.

- [x] Открыть 6000.5.0f1, завершить UPM resolution, импорт URP/Input System и DOTween setup; сохранить .meta.
- [x] Создать ацикличные runtime/test asmdef по карте проекта; включить UniTask-интеграцию VContainer, проверить ссылки на DOTween modules.
- [x] Выполнить минимальный test-runner smoke test, проверить SampleScene без розовых материалов и Console compile errors.
- [x] Зафиксировать реальный packages-lock.json; записать resolved versions/лицензии. **Готово:** clean import и smoke test проходят, а не только существует manifest.

### T02 🔴 P0 — Единый вход, scopes и один frame dispatcher

**Статус 2026-10-31:** реализация проверена в Unity: 9 EditMode + 4 PlayMode passed. Исправлены duplicate registration root и конфликт Bootstrap start scene с Test Runner. Остаётся отдельный smoke запуска процесса --server; серверная ветка AppEntryPoint уже проверена PlayMode-тестом.

**Files:** Core/Bootstrap/{AppLifetimeScope,AppEntryPoint}.cs; Core/Loop/{AppLoop,IFrameSystem}.cs; Scenes/Bootstrap.unity; Tests/PlayMode/BootstrapTests.cs.
**Depends:** T01. **Interfaces:** AppEntryPoint : IAsyncStartable, ITickable; AppLoop.Tick(float deltaTime); IFrameSystem.TickFrame(float deltaTime); EntityId и TickContext в Gameplay/Player (значения tick/delta/epoch).

- [x] Тест BootstrapTests: повторная загрузка bootstrap не создаёт второй entry point; Tick в Booting безопасен; cancel не запускает Menu позднее.
- [x] Реализовать AppScope → SessionScope → MatchScope; один dispatcher без регистрации дополнительных ITickable.
- [ ] Проверить старт client/server mode из одной Bootstrap; ошибку boot отобразить/залогировать и очистить partial resources.
- [x] Запустить тесты и `Tools/check_project.py`. **Готово:** счётчик активных AppEntryPoint равен 1, циклы компонентов отсутствуют.

### T03 🔴 P0 — Ввод и компонентная регистрация

**Статус 2026-11-07:** код написан, проходят 10 portable-тестов InputBuffer и type-check против Unity DLL. Тесты в Unity (EditMode PlayerRegistryTests, PlayMode PlayerInputComponentTests + wiring в BootstrapTests) ещё не запускались; чекбоксы отмечены только там, где есть проверка. Раскладка по умолчанию — стартовая: WASD, мышь, Space (прыжок), LCtrl (подкат), LShift (рывок), ЛКМ (меч), Q (сюрикен), ПКМ (блок); меняется rebinding в T16.

**Files:** Gameplay/Player/Input/PlayerInputComponent.cs; Gameplay/Player/Input/InputCollectSystem.cs; Gameplay/Player/Input/PlayerInputFrame.cs; Gameplay/Player/Input/PlayerControls.inputactions; Tests/EditMode/InputBufferTests.cs.
**Depends:** T02. **Interfaces:** PlayerInputFrame (tick, epoch, sequence, move, look, held, edges); InputCollectSystem.Consume(uint tick, uint epoch) → PlayerInputFrame. Фабрика PlayerEntityFactory регистрирует/снимает набор компонентов в типизированном PlayerRegistry.

- [x] Тест: короткий Jump между ticks попадает ровно в одну команду; Block release сохраняется; mouse delta не повторяется; очередь кликов ограничена. (InputBufferTests, portable runner: 10 passed; в Unity ещё не запускался.)
- [x] Создать Move/Look/Jump/Slide/Dash/Attack/Throw/Block, UI context и отключение ввода при отсчёте/смерти. (PlayerControls.inputactions: карты Player и UI; InputContext.Disabled гасит ввод; вызов из отсчёта/смерти подключит T11.)
- [x] Подключить сбор к AppLoop и callbacks Input System, без Update у PlayerInputComponent; cache references при регистрации. (InputCollectSystem в FrameSystemGroup MatchScope; Consume(tick, epoch) вызовет MatchTickPipeline в T07; Unity PlayMode-проверка не запускалась.)
- [x] Проверить 30/60/144 FPS и многократный spawn/despawn. Симуляция 30/60/144 FPS (InputBufferTests), спавн ×100 (PlayerRegistryTests) и привязка к настоящему Input System (PlayerInputComponentTests) прошли в Unity 2026-11-09: EditMode 25/25, PlayMode 10/10. **Готово:** нет потерянных edges и дублирующихся registrations.

### T07a 🔴 P0 — Сетевой спайк: prediction на капсуле до мотора

**Files:** Network/{NetworkTickBridge,SpikePlayerAdapter}.cs (черновые, могут быть заменены в T07); Scenes/Spike.unity; Tests/Network/SpikeNotes.md → docs/decisions/2026-11-09-prediction-spike.md.
**Depends:** T02, T03. **Interfaces:** NetworkTickBridge вызывает MatchTickPipeline.Step(in TickContext) по событию TimeManager; PlayerInputFrame уже из T03.

- [x] Минимальная сцена: сервер + два клиента (отдельные процессы), капсула движется по PlayerInputFrame через Fish-Net replicate/reconcile без NetworkTransform на том же root. Сделано 2026-11-09 на macOS (`Tools/run_spike.sh`); клиенты — боты, живой ввод по сети не проверен.
- [x] Измерить фактический порядок ITickable.Tick, input callbacks и tick events TimeManager; зафиксировать лишний кадр задержки, если есть. Лишнего кадра на вводе нет, подробности в записи решения.
- [x] Проверить восстановление ручного snapshot (позиция/скорость/таймеры) и сходимость в epsilon при RTT 100 мс, loss 1% (встроенный/внешний симулятор задержки). RTT 112–123 мс, loss 1%: 0 отклонений выше 0.01 м на 1486 reconcile.
- [x] Собрать Linux dedicated server (Mono или IL2CPP) и запустить его с `--server`; закрыть остаток T02. **Сделано 2026-12-23:** сервер Linux ARM64 на IL2CPP (`Tools/build.sh server-linux-arm64`, пакеты toolchain/sysroot в dependencies.md) работает в Docker нативно на Apple silicon (`Deployment/{Dockerfile.server,compose.yaml}`, [operations.md](../../operations.md)); тот же образ подходит для ARM-хостинга вроде Oracle Cloud Always Free (не проверено). Вживую против контейнера: регрессия предсказания PASS (те же 1–4 отклонения на ~3500 reconcile, что и с сервером на Mac), полные матчи ботов на «Полигоне», «Кольце» и «Каньонах», клиент сборки игры через `-connect`, хеш коллизий карт на Linux совпадает с macOS, `docker compose` перезапускает процесс после матча. Запускается как роль сервера сцены арены (`-spike-role server`), не через Bootstrap `--server`; x86_64-сборка на нативном Linux так и не запускалась.
- [x] **Готово:** написана короткая запись решения: работает ли prediction Fish-Net Public с нашей моделью, или включается запасной вариант из раздела рисков. Только после этого начинать T04.

### T04 🔴 P0 — Capsule motor и snapshot

**Files:** Gameplay/Player/Movement/PlayerMoveComponent.cs; Gameplay/Player/Movement/{PlayerMoveSystem,KinematicMotor}.cs; Gameplay/Player/Movement/{PlayerMoveState,PlayerSnapshot}.cs; Tests/PlayMode/MotorTests.cs.
**Depends:** T03. **Interfaces:** PlayerMoveSystem.Step(ref PlayerMoveState state, in PlayerInputFrame input, in TickContext tick); PlayerSnapshot Capture(); Restore(in PlayerSnapshot state) на наборе компонентов.

- [x] Тесты: ground/wall sweep, скольжение вдоль стены, движение за секунду не зависит от render FPS; Restore/Capture возвращает все поля.
- [x] Реализовать ускорение/скорость/гравитацию, обычный прыжок и безопасный collision adapter для PhysicsScene.
- [x] Создать Player.prefab и площадку с тонкой стеной, ступенькой и наклонной плоскостью.
- [x] **Готово:** предсказуемый motor без динамических AddForce и без скрытого состояния; измерен GC после прогрева.

Реализовано 2026-11-10: PlayMode 23/23 (13 тестов мотора, в т.ч. 0 B аллокаций за 300 шагов после прогрева). Площадка `Scenes/Playground.unity` создаётся `Tools > Dream Duel Arena > Create Player Prefab and Playground`, запускается `Tools > Dream Duel Arena > Play Playground` (Bootstrap + Playground поверх). Офлайн-драйвер: `LocalSimulationSystem` (60 Гц accumulator, кадры приложения → тики) и `PlayerCameraSystem` (вид от первого лица, интерполяция позиции); `PlaygroundLauncher` поднимает сессию. Сетевой матч использует tick bridge T07, а не эти системы. Ступенька, подъём/спуск по рампе, step-up через ray-нормаль (капсула на ребре даёт наклонную нормаль), coyote/jump buffer — в `PlayerMoveState`.

### T05 🔴 P0 — Wall run, отскок, подкат и dash

**Files:** Gameplay/Player/Movement/{WallRunSystem,SlideSystem,DashSystem}.cs; Gameplay/Player/Movement/PlayerMoveState.cs; Gameplay/Player/Movement/MovementConfig.asset; Tests/PlayMode/ParkourTests.cs.
**Depends:** T04. **Interfaces:** системы изменяют PlayerMoveState внутри PlayerMoveSystem.Step; новые cooldown/contact/shape поля входят в PlayerSnapshot.

- [x] Тесты wall run до конца стены/добровольного отскока, повторный вход после разделения; нет лимита в 2 секунды.
- [x] Тесты подката около 0,8 секунды и невозможности встать под потолком; нет разгона повторными нажатиями.
- [x] Реализовать горизонтальный dash по input/вперёд без input, в воздухе после прыжка; sweep препятствия, заряд возвращается через 180 ticks после конца при 60 Гц.
- [x] Проверить, что dash не даёт invulnerability. **Готово:** маршрут можно пройти связкой движений, все состояния восстанавливаются snapshot.

Реализовано 2026-11-16: PlayMode 65/65 (31 тест паркура, 3 на наклон тела, 3 на наклон камеры), EditMode 25/25. Системы `DashSystem`, `SlideSystem`, `WallRunSystem` вызываются из `PlayerMoveSystem.Step` в фиксированном порядке (dash → slide → wall run → прыжок/отскок → скорость → движение); их метод называется `Evaluate`, а не `Update`, чтобы не путаться с кадровыми колбэками. Числа лежат в `MovementConfig.asset` (поле Settings), ориентиры GDD: подкат 48 тиков (0,8 с), перезарядка рывка 180 тиков после конца, бег по стене без таймера. Решения, принятые прототипом: после подката игрок остаётся пригнувшимся (скорость ×0,5), пока над головой нет места; подкат стартует только по нажатию, нужна скорость ≥ 6 м/с и конец кулдауна 30 тиков, скорость подкат не увеличивает; бег по стене держит высоту входа (вертикальная скорость 0, без набора и без падения) и скорость, с которой игрок коснулся стены (минимум `WallRunMinSpeed` = 7, чуть ниже беговых 8, для прыжка с места; верхнего предела нет, скорость берётся из состояния `WallRunSpeed`), требует движения вперёд вдоль стены, выходит при потере ввода вперёд, конце стены, приземлении или отскоке; рывок во время бега по стене запрещён (сначала нужно сойти со стены); на стене взгляд заперт в секторе от линии бега: 15° в сторону стены и 40° от неё, вверх и вниз по 30° (`WallRunLookTowardWallDegrees`, `WallRunLookAwayDegrees`, `WallRunLookPitchDegrees`); если игрок вошёл в стену с взглядом вне сектора, взгляд возвращается со скоростью 720°/с; сектор считается от направления бега, а не от взгляда, поэтому поиск стены от камеры не зависит; тело наклоняется на 30° от стены (`WallRunTiltDegrees`, `PlayerBodyTiltSystem`), плоскость обзора камеры наклонена так же, а сам крен камеры в 2,5 раза меньше (`CameraTiltFactor` = 0,4); при выходе из стены наклон плавно исчезает; при беге нормаль стены фиксируется на входе, чтобы край стены не загибал бег вокруг угла; отскок (Space на стене) возможен и без бега, добавляет к скорости вдоль стены `WallJumpSpeedBonus` = 1,5 м/с до предела `WallJumpSpeedCap` = 13; в воздухе скорость выше беговой не обрывается, а медленно затухает (`AirExcessSpeedDrag` = 3 м/с²), чтобы дожить до следующей стены; после отскока вход блокируется, пока игрок не отделится от стены. В `PlayerMoveState` нет поля неуязвимости (тест `DashGrantsNoInvulnerability`): T08 не должен читать состояние рывка при расчёте урона. Площадка получила стены для бега/отскока, низкий потолок и тонкий барьер для рывка. Ощущения (скорости, дистанции, углы) подбираются руками на площадке.

### T06 🔴 P0 — Матрица допустимости действий

**Files:** Gameplay/Player/Actions/ (ActionKind, AttackPhase, PlayerActionState, ActionRules, PlayerActionSystem, PlayerActionComponent); Tests/EditMode/ActionRulesTests.cs; Tests/PlayMode/ActionTests.cs.
**Depends:** T05. **Interfaces:** CanStart(ActionKind action, in PlayerMoveState move, in PlayerActionState actionState) → bool; фазы/actions в PlayerSnapshot.

- [x] Табличные тесты: Block на стене/dash запрещён, Block прерывает slide/замедляет ground move; Attack/Throw разрешены в воздухе/slide/wall, запрещены в dash.
- [x] Реализовать состояния windup/active/recovery и запрет отмены начатого меча блоком/dash.
- [x] **Готово:** клиентский preview и сервер вызывают одну таблицу правил; все комбинации GDD покрыты.

Реализовано 2026-11-17: EditMode 58/58 (33 строки таблицы `ActionRules`), PlayMode 81/81 (16 тестов `ActionTests`). Таблица `ActionRules.CanStart` — единственное место правил; движок спрашивает её для рывка, подката и бега по стене, `PlayerActionSystem` — для удара и блока. Решения: порядок тика — действия, затем мотор; удар: замах 6, активная фаза 6, восстановление 18 тиков, интервал между началами 30 (0,5 с), в течение всех фаз блок и рывок запрещены; блок держится, пока нажата кнопка, начинается только вне рывка, бега по стене и удара; на земле замедляет бег в 2 раза (`BlockSpeedFactor`), в воздухе скорость сохраняется; блок прерывает подкат, игрок остаётся пригнувшимся, пока над головой нет места; бросок сюрикена запрещён в рывке, при блоке и до попадания удара (замах и активная фаза), разрешён в фазе восстановления; блок можно начать сразу после восстановления удара; бег по стене нельзя начать при поднятом блоке. Сам удар (попадание в активной фазе) — T08, запас и снаряды сюрикена — T09. `PlayerSnapshot` получил `Actions`, `PlayerEntity.Capture/Restore` собирают игрока целиком.

### T07 🔴 P0 — Dedicated server и prediction/reconciliation

**Files:** Network/{PlayerNetworkAdapter,PlayerReplicateData,PlayerReconcileData,PlayerBotInput}.cs; Gameplay/Match/MatchTickPipeline.cs; Gameplay/Player/Input/InputSanitizer.cs; Tools/check_prediction.py (вместо Tests/Network/PredictionTests.cs: нужны процессы). Server/ServerSession.cs перенесён в T07d (жизненный цикл сервера).
**Depends:** T06. **Interfaces:** adapter переводит PlayerInputFrame/PlayerSnapshot в Fish-Net replicate/reconcile; MatchTickPipeline.Step(in TickContext tick) вызывает правила только через SDK lifecycle.

- [x] Тест-сценарий: два клиента и сервер, ввод с RTT 100 мс; после доставки команд и остановки ошибка укладывается в выбранный epsilon. `Tools/run_spike.sh 50 0.01 60` и `Tools/check_prediction.py`: RTT 73–75 мс, 60 Гц, реальные мотор и действия, препятствия и стена бега; 3000 reconcile на клиента, не больше 3 выше 0,01 м, максимум 0,17 м (потеря пакета), финальные позиции клиента и сервера после остановки ботов совпадают в 0,01 м; бег по стене, рывок, подкат, блок и удар прошли через сеть.
- [ ] Настроить TimeManager/physics на 60 Гц, input validation/epoch/sequence, ограниченные histories и resync при их исчерпании. Сделано: 60 Гц (`_tickRate` в сцене, подтверждено отчётом), `InputSanitizer` на каждом replicate (NaN, диапазоны, неизвестные кнопки; 4 теста), история ошибок владельца 128 тиков. Проверка epoch/sequence/tick на сервере сделана в T07d (`InputValidator`); epoch пока константа 1. Собственный resync не сделан: полагаемся на встроенные истории Fish-Net.
- [x] Проверить фактический порядок frame-input/network ticks, движение обоих до combat, replay без повторного consume mouse/edges. Порядок кадра на настоящем адаптере прежний (InputSystem.onAfterUpdate → TimeManager.OnUpdate → PreTick → Tick → PostTick), до 3 тиков в кадре при просадке; `InputBuffer.Consume` вызывается только из `BuildData` владельца на живом тике, replay берёт сохранённые replicate-данные.
- [ ] **Готово (частично):** network Step не вызывается ещё раз из ITickable, slow render не меняет скорость, клиенты не назначают себе позицию/ресурсы. Выполнено: network Step вызывается только из событий TimeManager (в сетевом коде нет ITickable), позицию задаёт сервер (точки спавна), тик не зависит от кадра. Не проверено: живой ввод владельца по сети (клавиатура и мышь, боты обходят InputBuffer) и медленный рендер при полном клиенте.

### T07b 🔴 P0 — Сетевой оверлей и симуляция плохой сети

**Files:** Diagnostics/{NetworkOverlay,NetworkMetrics}.cs; Network/LatencySimulatorSettings.cs; Tests/Network/MetricsTests.cs. **Факт:** Diagnostics/Network/{NetworkMetrics,NetworkMetricsSnapshot,NetworkProfile,NetworkProfileSet,NetworkOverlayComponent}.cs; Network/{NetworkMetricsComponent,NetworkProfileComponent}.cs, Network/NetworkProfiles.asset; Editor/NetworkProfileTools.cs; Tests/EditMode/NetworkMetricsTests.cs.
**Depends:** T07. **Interfaces:** NetworkMetrics (RTT, jitter, loss, correction distance, reconcile count/s, input queue depth, tick backlog) только read-only для UI; профиль задержки задаётся конфигом, не кодом gameplay.

- [x] Метрики собираются без аллокаций в тике; оверлей включается клавишей/настройкой и отсутствует на сервере. Сделано 2026-12-22: `NetworkMetrics` — RTT и разброс (сглаживание как в RFC 3550), потери по пропускам тиков reconcile, поправки предсказания (среднее, максимум, сколько больше 1 см), reconcile в секунду, тиков за кадр, «ввод → ответ сервера» в тиках; окно 5 с по секундным корзинам, запись без аллокаций (тест `RecordingDoesNotAllocate`). Оверлей — F3, только у клиента (`NetworkOverlayComponent` в HUD). Очереди ввода на сервере Fish-Net Public наружу не отдаёт; её видно через «ввод → ответ сервера».
- [x] Профили плохой сети (RTT 0/50/100/150, jitter 0/10/30, loss 0/1/3%, burst-loss) переключаются без пересборки; применяются только в Editor/Development build. Ассет `Network/NetworkProfiles.asset`: вся сетка как `rtt{R}-j{J}-l{L}`, имена профилей T12a и `rtt50-burst`/`rtt100-burst` (300 мс полной потери каждые 5 с). Выбор — флаг `-net-profile ИМЯ` для каждого процесса (Fish-Net задерживает только исходящее), работает и в сборке игры через меню; в release-сборке игнорируется с предупреждением.
- [x] Записать числа correction distance в CSV/лог для сравнений в T12a. Клиент пишет строку `[NetStats]` в журнал каждые 5 с, с `-net-stats ФАЙЛ` — CSV по секундам; `run_lag_baseline.sh` сохраняет его для каждого профиля.
- [x] **Готово:** по оверлею и логу видно, когда клиент расходится с сервером; вся матрица T12a воспроизводится одной настройкой. `Tools/run_lag_baseline.sh` принимает имена профилей. Вживую: rtt100 — RTT по Fish-Net около 150 мс (включает обработку тиков), потери 0,4–1,9%; rtt100-burst — потери 7–9% (ожидаемо около 7%); поправки в среднем 0,02 см, максимум 5–7 см; «ввод → ответ сервера» 9 тиков без задержки и 15 тиков при rtt100 — очередь ввода на сервере около 8 тиков (см. lag-policy). Глазами оверлей не проверялся.

### T07c 🔴 P0 — CI и воспроизводимые сборки

**Files:** .github/workflows/ci.yml (или Tools/ci.sh); Editor/Build/BuildEntry.cs (BuildClient/BuildServer, ранний вариант); docs/agents/verification.md. **Факт (2026-12-23):** `.github/workflows/{checks,unity}.yml`, `Editor/Build/BuildEntry.cs`, `Tools/build.sh`, раздел CI в [operations.md](../../operations.md).
**Depends:** T07a. **Interfaces:** команды `check_project.py`, portable-тесты, Unity EditMode (при наличии лицензии/раннера), Linux server build.

- [x] Автоматически запускать `python3 Tools/check_project.py` и `Tools/verify_t01_t02.py` на каждый push. Слой 1 (`checks.yml`, без Unity): `check_project.py`, `code_style.py`, `shellcheck`, `hadolint`. `verify_t01_t02.py` берёт NUnit и библиотеки из установленной Unity, поэтому в облаке без Unity не запускается; его роль там выполняет настоящая компиляция и тесты в Unity (слой 2), локально он снова проходит (ссылки на Addressables и модуль Linux добавлены, 19/19). Workflow проверены `actionlint`, проверки — локально в тех же Docker-образах; на GitHub ещё не запускались (ветка не отправлена).
- [ ] Unity EditMode/PlayMode в CI только если доступен бесплатный путь активации; иначе явно документировать «локально перед commit» вместо притворной проверки. `unity.yml` через GameCI (образы `unityci/editor` 6000.5.0f1, версия образов 3.2.2): тесты, release-сервер Linux x64 IL2CPP + Docker-проверка запуска, release-игра Windows. Нужны секреты лицензии Personal (`UNITY_LICENSE`/`UNITY_EMAIL`/`UNITY_PASSWORD`); без них задачи пропускаются с пометкой. Не запускался: нет секретов и ветка не отправлена. Если активация Unity 6 Personal в облаке не заработает — Unity-проверки остаются локальными (operations.md).
- [x] Скрипт сборки Linux server и Windows/macOS client; артефакты вне git. `BuildEntry` + `Tools/build.sh`: серверы Linux ARM64 и x86_64 (IL2CPP), игра macOS и Windows, spike-клиент; `release` без development-режима (сервер ARM64: 94 МБ кода вместо 641, образ 341 МБ вместо 1,2 ГБ). Сборки — в `Builds/` (вне git) и артефакты CI. Игра Windows локально не собирается, пока не установлен модуль Windows Build Support (Unity Hub больше не ставит модули из командной строки).
- [ ] **Готово:** проблемы IL2CPP/stripping и Fish-Net codegen выявляются в первых этапах, а не в T19.

### T07d 🔴 P0 — Handshake, lifecycle сервера и дисконнект

**Files (факт):** Server/{HandshakeInfo,HandshakeResult,HandshakeChecker,StableHash,InputValidator,ConnectionState,InputRejection,ClientWatchdog,ServerLifecycle}.cs (чистая логика без Fish-Net); Network/{HandshakeAuthenticator,HandshakeBroadcast,HandshakeInfoProvider,ServerLifecycleComponent,ClientHeartbeatComponent,ClientHeartbeatBroadcast}.cs; Tests/EditMode/{HandshakeTests,InputValidatorTests,ClientWatchdogTests,ServerLifecycleTests}.cs (чистые тесты в EditMode, а не в Tests/Network: сборке Tests/Network нужен Fish-Net); Tools/run_t07d.sh.
**Depends:** T07. **Interfaces:** ProtocolVersion/ContentHash/ConfigHash сравниваются до допуска в матч; InputValidator.TryAccept(in PlayerInputFrame, in ConnectionState) → bool.

- [x] Тесты: несовместимые protocol/content/config hash отклоняются; третий клиент отклоняется; повтор handshake безопасен. 8 EditMode тестов; вживую `Tools/run_t07d.sh third-client`: третий клиент получает `handshake rejected: ServerFull`, матч двух не затронут. ContentHash сейчас = хеш `Application.version` (станет хешем каталога Addressables в T13), ConfigHash = хеш JSON настроек мотора (в Spike-префабе конфиг не задан, берутся значения по умолчанию).
- [x] InputValidator: NaN/Infinity, диапазоны Move/look, неизвестные кнопки, epoch, sequence назад/дубликат, дрейф tick от первого кадра (±120), не больше 40 нажатий за 60 тиков; 120 отклонённых подряд = disconnect. 16 EditMode тестов; вживую `run_t07d.sh hostile`: NaN отклонён, клиент отключён. Тик в данных реплики — счётчик клиента (`LocalTick`) со своим смещением от тика сервера, поэтому окно считается от смещения первого принятого кадра, а не от тика сервера; после паузы клиента смещение измеряется заново.
- [x] ClientWatchdog: нет признаков жизни 55 тиков (30 + 25 запаса на heartbeat) → ввод заменяется нейтральным, 300 тиков → `ServerLifecycle.ReportTimeout` (технический проигрыш; в T11 связывается с MatchSystem). Признак жизни — ввод или heartbeat (`ClientHeartbeatComponent`, раз в 10 тиков): Fish-Net не шлёт пустой ввод, и тишина в потоке реплик означает «стоит», а не «пропал». Вживую `run_t07d.sh freeze-short` (клиент заморожен 3 с: 128 тиков нейтрально, матч идёт) и `freeze-long` (9 с: `Finished reason=TechnicalLoss`).
- [x] ServerLifecycle: Idle → WaitingPlayers → InMatch → Finished (5 с; с T16 — 30 с на экран результатов и реванш) → Exited, выход процесса при `-exit-on-finish`; direct connect остаётся `-spike-address`. Возврат в пул не делался (пула нет до T15).
- [x] **Готово:** сервер переживает мусорный ввод, заморозку и обрыв клиента; процесс завершает матч и выходит предсказуемо (EditMode 105/105, PlayMode 81/81, `check_prediction.py` PASS с включёнными валидатором, watchdog и handshake: 0 отклонённых кадров, 0 нейтральных тиков).

### T08 🟠 P1 — Меч, блок и серверный урон

**Files (факт):** Gameplay/Combat/{PlayerCombatComponent,Combatant,MeleeGeometry,MeleeSystem,BlockSystem,DamageSystem,DamageEvent}.cs; Network/ServerCombatComponent.cs (серверная обвязка на post-tick); Tests/EditMode/CombatRulesTests.cs, Tests/PlayMode/CombatTests.cs; `Tools/run_t07d.sh duel`.
**Depends:** T07. **Interfaces:** MeleeSystem собирает DamageEvent; DamageSystem.ResolveTick(...) применяет набор одновременно; BlockSystem.IsBlocked(...) проверяет горизонтальный угол.

- [x] Тесты: пять ударов по 20 убивают 100 HP; одна цель получает урон один раз/attack ID; ±60° блок, сверху блокирует, сзади нет. 34 EditMode теста (`CombatRulesTests`) и 4 PlayMode (`CombatTests`: стена, низкое препятствие, скользящая цель).
- [x] Реализовать active sweeps/occlusion, interval 0,5 секунды как начальный баланс. Удар: сфера радиуса `MeleeRadius` вдоль прицела на `MeleeRange` от глаз (1,6 м) против капсулы цели (в подкате низкой), ближайшая цель без стены между ними; каждый тик active-фазы; результат (попадание или блок) закрывает взмах (`AttackId`). Дальность 2,5 м, радиус 0,3 м, урон 20, здоровье 100, полуугол блока 60° — поля `MotorSettings` в `MovementConfig` (подсказки в инспекторе), геймдизайнер меняет без кода. Дальность и радиус — стартовые значения (GDD: «уточняются прототипом»). Независимая анимация меча не делалась (нет анимаций).
- [x] Проверить взаимную смерть и отсутствие stun/knockback. **Готово:** порядок обхода игроков не меняет урон (тесты на перестановку игроков и событий, взаимная смерть в одном тике); базовый удерживаемый блок без пробития. Вживую `run_t07d.sh duel` (RTT ~60 мс): 9 заблокированных ударов, затем 5 попаданий по 20, `death owner=1`, мёртвый игрок получает нейтральный ввод, клиенты видят здоровье (SyncVar). Ограничения: попадание считается по текущим позициям сервера без отката (lag compensation — T12); здоровье не в reconcile-снимке, клиент не предсказывает ни урон, ни смерть; смерть пока только останавливает игрока (раунд и сброс — T11); смерть мёртвого от падения/границы нет.

### T09 🟠 P1 — Сюрикены и визуальное предсказание

**Files (факт):** Gameplay/Combat/{ProjectileSystem,ProjectileState,ProjectileEnd,ProjectileEndReason,DamageKind}.cs; Presentation/Projectiles/{ProjectileViewPool.cs,Shuriken.prefab} (вид — Presentation, а не Gameplay: у него нет правил и коллайдеров); Network/ClientProjectileComponent.cs; Editor/ProjectileTools.cs; Tests/PlayMode/ProjectileTests.cs, Tests/EditMode/{ShurikenStockTests,ProjectileViewPoolTests}.cs.
**Depends:** T08. **Interfaces (факт):** запас и номер броска — в `PlayerActionState` (`Shurikens`, `ThrowId`, `ThrowCooldownTicks`), бросок решает `PlayerActionSystem` по таблице `ActionRules`; сервер в post-tick видит новый `ThrowId` (`PlayerCombatComponent.TakeNewThrow`) и вызывает `ProjectileSystem.TrySpawn`; вид связывается с серверным снарядом по паре (owner, ThrowId).

- [x] Тесты: старт 3/max 3, урон 10, blocked projectile исчезает, nearest World препятствует попаданию сквозь стену. 8 EditMode (`ShurikenStockTests`) и 8 PlayMode (`ProjectileTests`: попадание 10, блок, блок спиной, стена, прямой полёт, время жизни, свой сюрикен не ранит, лимит).
- [x] Реализовать постоянную скорость без гравитации/рикошета, swept collision и ограниченный lifetime/число снарядов. Каждый тик сфера проходит отрезок шага; ближайшее из противника (капсула) и стены (`SphereCast` по `CollisionMask`) останавливает сюрикен. Настраиваемые параметры в `MotorSettings` (блок Shurikens): старт 3, максимум 3, урон 10, скорость 20 м/с, радиус 0,15 м, жизнь 120 тиков (2 с, 40 м), интервал бросков 20 тиков; жёсткий лимит 32 снаряда на сервер. Блок проверяется по направлению, откуда летит сюрикен (точка в 1 м позади по траектории), тем же сектором ±60°, что и меч.
- [x] Проверить, что replay не списывает ammo/не создаёт FX повторно; rejected throw убирает visual preview. Запас в reconcile-снимке: повтор тика начинается с восстановленного запаса (тест `AReplayedThrowSpendsTheShurikenOnlyOnce`); предпросмотр показывается только на живом тике (`Ticked` без `Replayed`) и не дублируется по ключу (owner, ThrowId); неподтверждённый сервером за 1 с предпросмотр исчезает (7 EditMode `ProjectileViewPoolTests`).
- [ ] **Готово (частично):** можно уклониться от видимого снаряда; попадание окончательно решает сервер. Сделано: попадание решает только сервер; вживую `run_t07d.sh duel` — 3 броска (запас 2→1→0), два сюрикена в поднятый блок без урона, третий снял 10 (40→30), клиенты получили здоровье, исключений нет; `run_spike.sh 37 0.01 60` PASS. Не проверено глазами: полёт вида и возможность уклониться (окно клиента в этой среде не запускается; смотреть в Editor, сцена Spike). Чужой сюрикен на клиенте догоняет время полёта по номеру тика сервера (не больше 0,5 с); без lag compensation (T12) уклонение оценивается по серверному времени. Запас на HUD не выводится (T16).

### T10 🟠 P1 — Конечные pickups

**Files (факт):** Gameplay/Pickups/{PickupComponent,PickupSystem,PickupState,PickupTaker,PickupEvent,PickupKind}.cs; Gameplay/Pickups/{HealthPickup,AmmoPickup}.prefab; Network/{PickupSyncComponent,PickupStateBroadcast}.cs; Editor/PickupTools.cs; Tests/EditMode/PickupTests.cs.
**Depends:** T09. **Interfaces (факт):** `PickupSystem.Resolve(pickups, takers, taken)` — чистая логика без Fish-Net; `ServerCombatComponent` вызывает её в post-tick после урона и применяет события (`PlayerCombatComponent.Heal`, `PlayerActionComponent.AddShurikens`); `PickupSystem.ResetRound(pickups)` возвращает все предметы (epoch и вызов из раунда — T11).

- [x] Тесты: +40 с cap100, full HP не забирает аптечку; ammo partial pickup оставляет второй при одном свободном слоте; full ammo не забирает. 14 EditMode (`PickupTests`), в том числе касание по высоте, мёртвый не подбирает, пустой запас берёт оба.
- [x] Разместить 2 аптечки и 2–3 точки по 2 сюрикена; без восстановления внутри раунда. В сцене Spike: 2 аптечки и 3 точки по 2 (`PickupTools.PlaceSpikePickups`, вне спавнов и стен); подобранное возвращается только через `ResetRound`. Подбор — касание: горизонтально ближе `Radius + PickupRadius` (0,4 + 0,5 м), по высоте предмет в пределах капсулы ±0,5 м. Сколько лечит аптечка, задаётся в самой аптечке (`PickupComponent.healAmount`, по умолчанию 40; у каждой точки на карте можно своё), радиус касания `PickupRadius` — в `MotorSettings` (блок Pickups); число сюрикенов на точке = число видимых предметов в префабе.
- [x] Определить стабильный tie-break двух одновременных подборов; закрепить смерть до подбора тестом. Правило: точки по порядку, к точке первым ближний по горизонтали, при равенстве — меньший id; остаток точки достаётся следующему (два игрока с одним свободным местом делят точку). Порядок тика сервера: сюрикены, меч, урон, затем подбор живыми (тест `APlayerKilledThisTickDoesNotReachTheMedkit` проверяет правило на `DamageSystem` + `PickupSystem`; сам порядок вызовов в `ServerCombatComponent` тестом не закреплён — он в сетевой сборке, проверен прогоном).
- [x] **Готово:** клиентские запросы не дублируют предметы, ресурс сбрасывается только на новом раунде. Клиент не может запросить подбор: его решает только сервер по позициям; клиенты получают остатки всех точек broadcast-сообщением (при изменении и новому игроку при входе), точки сортируются по позиции и виду одинаково во всех процессах. Запас сюрикенов — предсказываемое состояние: сервер меняет его, и следующий reconcile приносит владельцу новое значение (сам владелец подбор не предсказывает). Вживую `run_t07d.sh duel` дважды: частичный подбор 2→1→0 на точке под метателем, две аптечки по +20 до потолка 100, оба клиента получили ту же последовательность остатков, что и сервер; исключений нет; `run_spike.sh 37 0.01 60` PASS. Глазами предметы не проверялись. Сброс на новом раунде есть только как метод: раундов ещё нет (T11).

### T11 🟠 P1 — Полный матч, точка и reset

**Files (факт):** Gameplay/Match/{MatchSystem,MatchState,MatchSettings,MatchPhase,MatchEvent,MatchContestant,RoundResult,RoundEndReason,CapturePointComponent}.cs (захват — часть `MatchSystem`, зона — `CapturePointComponent`; сброс раунда — серверная связка, а не отдельная система); Network/{MatchNetworkComponent,MatchStateBroadcast}.cs; Tests/EditMode/MatchRulesTests.cs.
**Depends:** T10. **Interfaces (факт):** `MatchSystem.Begin/Step(state, first, second)/Forfeit` → `MatchEvent`; `MatchState.Epoch` растёт каждый раунд; `RoundResult` — неизменяемый (для T18). `ServerCombatComponent` в конце post-tick (после урона и подбора) вызывает `MatchNetworkComponent.Step`.

- [x] Тесты 90 секунд → overtime, 10 секунд capture, contest freeze, decay 1/2, overtime60 → ничья без очков, матч до3 побед. 19 EditMode (`MatchRulesTests`), включая «короткий уход с точки не обнуляет прогресс» и «ничьи не завершают матч». Прогресс захвата в полутиках: тик один на точке +2, вне точки −1 (секунда за две).
- [x] Реализовать отсчёт3 секунды, чередование spawn, полный reset здоровья/ресурсов/actions/pickups/point и отмену старых epoch events. Отсчёт и пауза результата (3 с) — ввод заморожен: клиент не шлёт ввод по последнему полученному состоянию, сервер в эти фазы подменяет ввод нейтральным. Новый раунд: игроки на спавнах с обменом сторон (`MatchState.SpawnIndex`), `PlayerMoveComponent.Teleport` (рывок и всё движение заново), полные действия и сюрикены, здоровье 100, сброс записей попаданий и бросков, предметы на место, летящие сюрикены прошлого раунда исчезают (с сообщением клиентам), прогресс точки 0. Старые события отсекаются так: снаряды и запись попаданий очищаются при сбросе, клиент принимает состояние матча только с большим `Revision`. Настройки правил (`MatchSettings`) и граница карты — в `MatchNetworkComponent` сцены, зона — `CapturePointComponent` (радиус 2,5 м, высота 3 м).
- [x] Тесты damage/death до capture, simultaneous death → ничья; disconnect → technical defeat (watchdog из T07d); выход за техническую границу → поражение в раунде. Тесты `DeathComesBeforeACaptureInTheSameTick`, `DyingTogetherIsADrawWithoutPoints`, `ALeaverLosesTheMatchAtOnce`, `LeavingTheMapLosesTheRound`; вживую `run_t07d.sh freeze-long`: `TechnicalLoss` → `[Match] finished reason=Forfeit`, и там же бот за краем карты проиграл раунд `OutOfBounds`.
- [x] Счётчик подряд идущих ничьих раунда в MatchState и лог; поведение при серии ничьих — по решению из «Открытые решения». Решение владельца 2026-12-22: вариант 1 — оставить как есть (матч не ограничен), только считать и логировать (`draws=` в `[Match] round … over`, `ConsecutiveDraws` в сообщении клиентам); правило можно добавить позже в `MatchSystem.StepRoundOver`.
- [ ] **Готово (частично):** отдельные процессы проходят матч до экрана результата, повторные сетевые сообщения не завершают раунд второй раз. Сделано: `run_t07d.sh duel` — три процесса проходят матч до 3 побед (5 раундов, 3:2), lifecycle `Finished reason=Completed`, оба клиента получают ту же последовательность фаз и итог; между раундами здоровье и предметы восстанавливаются; исключений нет. Раунд завершается только серверной машиной состояний (тест `AnEndedRoundCannotEndAgain`). Экрана результата нет (T16/T17): итог пока виден только в журналах. Захват точки по сети не прогонялся (боты не доживают до overtime), проверен тестами. Для `run_spike.sh` сервер запускается с `-spike-free-play` (матч выключен), потому что боты теста предсказания привязаны к своим спавнам.

### T12a 🔴 P0 — Интерполяция и измеренный baseline

**Files:** Network/RemotePlayerInterpolation.cs; Tests/Network/BaselineTests.cs; docs/decisions/lag-baseline.md. **Факт:** Presentation/Players/{SnapshotInterpolation,RemoteSnapshot,RemoteVisualSystem}.cs; Network/{RemoteInterpolationComponent,LagProbeComponent}.cs; Tests/EditMode/SnapshotInterpolationTests.cs; Tools/{run_lag_baseline.sh,lag_baseline.py}.
**Depends:** T07b (интерполяция); бой для baseline-измерений — после T09.

- [x] Реализовать interpolation buffer 2–3 снимка с ограниченной экстраполяцией и smoothing только visual root; камера и оружие не трогают gameplay root. Сделано 2026-12-22: `Presentation/Players/SnapshotInterpolation` (буфер серверных снимков, показ на 3 тика позади свежего, экстраполяция не дальше 2 тиков, телепорт не размазывается) и `Network/RemoteInterpolationComponent` (снимки из reconcile соперника, двигает только дочерний `Visual` на поздней кадровой фазе Fish-Net). 9 EditMode тестов, в том числе «состояние мотора и корень не меняются». Глазами не проверялось.
- [x] После T09 измерить baseline current-tick melee/projectiles по матрице RTT/jitter/loss (профили T07b) и записать таблицу. Таблица и выводы — [lag-baseline](../../decisions/lag-baseline.md): 7 профилей (RTT 0/50/100/150, jitter 0/10/30, loss 0/1/3%), стрейф-дуэль ботов; удар мечом совпадает на экране и на сервере в 53% при RTT 0 и в 15–30% при RTT 100–150. Профили — флаги запуска (`-spike-latency/-spike-jitter/-spike-loss`), прогон `Tools/run_lag_baseline.sh`, разбор `Tools/lag_baseline.py`.
- [x] **Готово:** в docs есть таблица измерений; интерполяция не меняет simulation state.

### T12 🟠 P1 — Историческая политика задержки

**Files:** Server/CombatHistory.cs; Gameplay/Combat/HistoricalHitQuery.cs; Tests/Network/LagPolicyTests.cs; docs/decisions/lag-policy.md. **Факт:** + Gameplay/Combat/CombatPose.cs, Network/OpponentViewComponent.cs, тесты — Tests/EditMode/LagPolicyTests.cs.
**Depends:** T11, T12a. Без T12a и этой политики боевая часть остаётся неподтверждённой при задержке. **Interfaces:** bounded CombatHistory.Record(tick, epoch, hitbox, blockState); Query для выбранного допустимого исторического момента; presentation читает snapshots отдельно от simulation root.

- [x] Зафиксировать attacker/defender policy до исторических запросов. Ограничить историю/входной tick; позиция и блок берутся из согласованного времени. Pro-кода нет. Решение — [lag-policy](../../decisions/lag-policy.md): меч проверяется по позе цели в тик, который рисовал клиент атакующего (тик зрения приходит с вводом), зажатый в [сейчас − 400 мс, сейчас]; позиция, поворот, присед и блок — из этого тика, жив/мёртв — из настоящего, не через границу раунда; история — 64 тика на игрока. Собственный код на Fish-Net Public. 11 EditMode тестов (`LagPolicyTests`).
- [x] Добавлять projectile catch-up только при доказанной необходимости и с проверками исторической траектории; исходный baseline остаётся тестируемым. Сюрикен оставлен по текущему тику (уклонение от видимого снаряда — правило GDD; догон необходимость не доказал), обоснование в записи решения. Базовая линия меча — флаг сервера `-lag-policy current`.
- [x] **Готово:** нет дублирующего урона/reopened rounds, известны измеренные ограничения ping; политика документирована, а не объявлена решённой одной галочкой. Стрейф-дуэль: совпадение удара на экране и на сервере 97–100% на RTT 0–150 (без политики 15–53%); полная компенсация примерно до RTT 120–130 мс. Дуэль с раундами (`run_t07d.sh duel`): ни одного повторного события удара и ни одного удара в паузе между раундами. Глазами и с живым человеком не проверялось.

### T13 🟠 P1 — Addressables, readiness и сетевые сцены

**Files:** Infrastructure/{ContentLoader,MapLoadCoordinator}.cs; Core/Application/MatchLoadUseCase.cs; Addressables; Tests/PlayMode/ContentLifecycleTests.cs.
**Depends:** T07, T11. **Interfaces:** LoadMapAsync(MapId id, CancellationToken token) → MapLease : IDisposable; coordinator проверяет content/config hash до Ready. **Факт (2026-12-22):** Infrastructure/{ContentLoader,MapLease}.cs (`LoadMapAsync(sceneAddress, token)` для загрузок вне сети); Network/{AddressableSceneProcessor,MapLoadCoordinatorComponent,MapReadyBroadcast}.cs; Gameplay/Maps/{MapComponent,MapCatalog,MapDefinition,MapHashSystem}.cs; Editor/MapTools.cs; Tests/PlayMode/ContentLifecycleTests.cs, Tests/EditMode/MapTests.cs. Отдельного MatchLoadUseCase нет: порядок «карта → вход игроков → готовность → матч» держат координатор и сцены Fish-Net.

- [x] Тест cancel/error/retry: поздний handle освобождён, пулы не теряют зависимости, scope не запускается после отмены. `ContentLifecycleTests` (PlayMode): аренда карты и её выгрузка; отмена посреди загрузки — поздняя сцена выгружена; неизвестный адрес — ошибка без остатков, повтор грузит карту с тем же хешем. Пулов и отдельного scope у карты пока нет — проверять нечего.
- [x] Один scene adapter согласует Addressables с network scene lifecycle; зарегистрировать gameplay prefabs до spawn. `AddressableSceneProcessor` — процессор сцен Fish-Net: сеть грузит карту по имени сцены, сцена приходит из Addressables (группа «Maps», адрес = имя сцены); единственный владелец хендлов, при выгрузке арены освобождает их (`[Map] released`). Сервер грузит карту глобальной сценой до приёма игроков (`ServerLifecycle` открывается только после неё); Fish-Net заставляет каждого клиента загрузить её и только потом создаёт игрока. Префаб игрока зарегистрирован в DefaultPrefabObjects. Карта приносит спавны, предметы, точку захвата и техническую границу (`MapComponent`). Сцена Spike стала оболочкой: сеть, HUD, камера.
- [x] **Готово:** сервер/оба клиента стартуют раунд только после общей готовности; unload/reload не течёт по памяти. Клиент после загрузки шлёт хеш коллизий карты (`MapReadyBroadcast`); сервер сверяет со своим, чужую геометрию отказывает как несовпадение версии; первый раунд ждёт готовности обоих. Вживую: `run_t07d.sh duel` (spike), сервер с `-map flat`, `run_game.sh` (карта приходит клиентам сборки игры через меню и освобождается при возврате в меню); хеш у клиентов совпал с серверным. Память: 10 циклов загрузки/выгрузки в Editor — число сцен прежнее, рост меньше 8 МБ (`LoadingAndUnloadingAgainAndAgainDoesNotGrow`); в сборке память не мерили. Отказ по чужой геометрии вживую не проверялся (нужна вторая сборка с другой картой). Контент Addressables собирается перед каждой сборкой плеера (`MapTools.BuildContent`).

### T14 🟠 P1 — Две карты и тренировочная площадка

**Files:** Scenes/{Arena01,Arena02}.unity; Scenes/Training.unity; Scenes/MapDefinitions.asset. **Механика сделана в T13 (2026-12-22):** каталог `Scenes/Maps/MapCatalog.asset` (устойчивый id, имя, адрес сцены), сцена карты с корнем `MapComponent` (спавны, граница), предметами и точкой; одинаковость коллизий сервера и клиента проверяется хешем; выбор карты — `-map ID` на сервере, кнопка «Карта: …» перед «Создать игру» в меню. Сейчас две заглушки: `MapSpike` (бывший полигон Spike) и `MapFlat` (закрытая коробка 40×40). Рекомендации для настоящих карт — [исследование](../../research/2026-12-22-duel-map-design.md).
**Depends:** T05, T11, T13. **Interfaces:** устойчивые MapId, spawn/pickup/point definitions; одинаковые collision данные сервера/клиента.

- [x] Создать две компактные симметричные арены с двумя уровнями, центральной точкой и разными визуальными темами. Сделано 2026-12-22 как greybox по [исследованию](../../research/2026-12-22-duel-map-design.md): «Кольцо» (44×44 м, поворотная симметрия 180°: L-балконы +3 м в двух углах, стены для бега в двух других, колонны рвут длинную линию, аптечки на поперечной оси) и «Каньоны» (40×44 м, зеркальная по обеим осям: двор с точкой, балкон над ним с каждой стороны, каньоны 4 м вдоль длинных краёв с аптечкой посередине, третья точка сюрикенов на точке захвата). Симметрия задана построением (половина или четверть + поворот/отражение), палитра — тёплая половина A, холодная B, бирюзовые стены для бега. Визуальных тем пока нет — только greybox. Строитель `Editor/GreyboxBuilder`, раскладки `Editor/DuelMapLayouts`, `Tools → Dream Duel Arena → Maps → Create Map Scenes`.
- [x] Проверить wall routes, попадания через геометрию, равенство доступа к ресурсам; без fall damage/смертельных ям. Маршруты — данные в сцене карты (`MapRouteComponent`), `MapRouteTests` (PlayMode) проходит их настоящим мотором: рампы ведут на балконы, по стенам «Кольца» и «Каньонов» можно бежать, каньон проходим насквозь. `MapLayoutTests` (EditMode): аптечки и сюрикены одинаково далеко от обоих стартов, точка в центре радиусом 3–3,5 м, старты не видны друг из друга и из центра, стены для бега 8–16 м и не ниже 4 м, вся геометрия внутри технической границы, над ареной потолок, удар мечом, который на открытом месте попадает, через экран старта не проходит. Карты закрыты стеной 8 м и невидимым потолком — ям и открытых краёв нет, выйти за границу нельзя.
- [x] Добавить тренировку без ботов и фальшивой online статистики; проверить возврат в меню и повторную загрузку. Кнопка «Тренировка» в меню (и флаг `-train КАРТА`): закрытая своя игра на выбранной карте — сервер слушает только 127.0.0.1 на отдельном порту 7790, матча и статистики нет, выход — пауза → «В меню». Отдельная «Тренировочная комната» — метрики из исследования в виде полос, и её маршруты тоже проверяются мотором. Вживую `-train ring|canyons|training` в сборке игры: карта загружена, управление включается, при выходе сцена освобождается. Выход из тренировки в меню вживую не нажимался (тот же путь, что «В меню» после матча).
- [x] **Готово:** обе карты играются 1v1, опасные края технической границы дают предусмотренное поражение. Боты по сети: на «Кольце» полный матч из 5 раундов (2:3), на «Каньонах» раунд стартует у обоих клиентов с одинаковым хешем карты. Опасных краёв нет по построению (закрытая коробка), граница остаётся страховкой. Попутно исправлены две гонки рукопожатия: клиент, пришедший пока сервер грузит карту, ждёт ответа вместо «сервер занят»; отказ теперь вступает в силу через 10 тиков после ответа, иначе на нагруженном сервере клиент не узнавал причину. Глазами карты не проверялись.

### T15 🟠 P1 — Комнаты и случайный подбор

**Files:** Core/Application/{CreateRoom,JoinRoom,FindMatch,CancelSearch}UseCase.cs; Infrastructure/SessionApiClient.cs; Backend/src/Sessions; Backend/tests/MatchmakingTests.
**Depends:** T07, T07d, T13; стек зафиксирован в [ADR](../../decisions/2026-11-07-backend-stack.md) (ASP.NET Core + PostgreSQL). **Interfaces:** admission allocationId/matchId/playerId/endpoint/expiresAt/token; idempotent request ID.

- [ ] До кода: зафиксировать версии .NET SDK/NuGet/образов в dependencies.md; порядок работы — комнаты по коду, затем очередь; direct connect из T07d остаётся рабочим.
- [ ] Тесты duplicate request, отмена поиска одновременно с allocation, истёкший token и третий игрок в комнате.
- [ ] Реализовать комнаты по коду и общую очередь без рейтинга, atomic reservation двух слотов, heartbeat/lease и готовность.
- [ ] Выдавать token только на назначенный сервер; клиент не может выбрать чужой allocation.
- [ ] **Готово:** два клиента могут встретиться обоими способами, отмена/обрыв не оставляет вечный занятый слот.

### T16 🟡 P2 — HUD, меню, результаты и реванш

**Files:** Presentation/{HudComponent,HudSystem,MenuSystem,ResultsSystem,CameraSystem}.cs; Presentation/*.prefab.
**Depends:** T11, T15. **Interfaces:** read-only presentation snapshot, UI commands в Application; frames через AppLoop.

- [ ] Показать HP/ammo/dash/time/score/capture, Ready, search/cancel, results/rematch и ошибки подключения. Сделано раньше срока: полоса здоровья локального игрока (`Presentation/Hud/HealthHudComponent` + `HealthHudSystem`, перерисовка по событию `PlayerCombatComponent.HealthChanged`, без Update; сборка Canvas — `Editor/HudTools`; привязка из `PlayerNetworkAdapter` для локального владельца; только в сцене Spike, в Playground нет противника). 11 EditMode тестов. Глазами не проверялось: окно клиента в этой среде не запустилось; сеть и события здоровья проверены по журналам. Не сделано: здоровье противника, ammo/dash/время/счёт, экран смерти. **Дополнено 2026-12-22 (игровой HUD):** `Presentation/Hud/` — `MatchHudComponent` (счёт «свои : чужие», время раунда, строка фазы, баннер в центре: отсчёт 3-2-1, итог раунда с причиной, «Победа/Поражение» со счётом, техпоражение), полосы захвата своя/чужая в доп. время, `ActionHudComponent` (сюрикены N/3, полоса перезарядки рывка), полоса здоровья соперника (`HealthHudComponent.isOpponent`). Тексты и правила показа — чистые `MatchHudSystem`/`ActionHudSystem`; сеть передаёт снимки `MatchHudSnapshot` (из `MatchStateBroadcast` с точки зрения локального игрока, по событию) и `ActionHudSnapshot` (живой тик владельца, без повторов). Без Update; текст меняется только при смене чисел. Тексты на русском. 20 EditMode тестов (`MatchHudTests`, `ActionHudTests`). Вживую по журналам `[Hud]` безголовых клиентов: `run_t07d.sh duel` — оба клиента зеркально видят счёт 1:0…3:2, баннеры «Раунд выигран/проигран», «Победа/Поражение»; `freeze-long` — «Поражение / Техническое поражение» у зависшего и «Победа / Соперник покинул матч» у второго. Попутно исправлено мигание запаса после подбора (см. запись решения, дополнение T16). Глазами не проверялось: вёрстка, шрифт (LegacyRuntime с системной кириллицей), захват по сети. Не сделано из T16: меню, поиск/комната, экран результатов с реваншем, ошибки подключения. **Результаты и реванш (2026-12-22):** после матча вместо баннера — экран `ResultsHudComponent` («Победа/Поражение», счёт или причина техпоражения, статус «Ждём ответа соперника…» / «Соперник хочет реванш» / «Соперник покинул матч», кнопки «Реванш» и «В меню»). Реванш решает сервер: клиент шлёт `RematchRequestBroadcast`, голос учитывается на следующем тике (`MatchSystem.VoteRematch`), только пока оба игрока на месте; второй голос сбрасывает матч (epoch продолжает расти) и возвращает `ServerLifecycle` из Finished в InMatch (`TryRematch`). Окно результатов — 30 с (`FinishedLingerSeconds`, было 5 с), потом процесс сервера завершает матч. «В меню» возвращает в главное меню (см. ниже). **Меню и подключение (2026-12-22):** игра собирается из сцен Bootstrap → Menu → арена (сейчас сцена Spike; `MenuTools.BuildMacGame`, в Editor Play идёт тем же путём). Путь клиента — чистый `ClientFlow` (Core/Application): меню, загрузка арены с одной сессией, возврат в меню с причиной; сцены грузит `UnityClientScenes`, подключение — `ClientSessionComponent` в сцене арены (адрес `host` или `host:порт`, кнопка «Создать игру» запускает сервер в этом же процессе). Пока идёт подключение и ожидание соперника, арену закрывает экран «Подключение к …» / «Ожидание соперника…» с кнопкой «Отмена». Причины возврата: неверный адрес, не удалось подключиться, сервер занят, версия не совпадает, связь потеряна, матч завершён. NetworkManager больше не `DontDestroyOnLoad`: он уходит вместе с ареной. **Поиска и комнат нет** — они требуют бэкенд T15; на их месте прямое подключение по адресу. 15 EditMode тестов (`ClientFlowTests`). Вживую `Tools/run_game.sh` (сервер — spike-сборка, клиенты — сборка игры с `-connect`): два бота прошли меню → матч → результаты → «Матч завершён» в меню; третий клиент получил «Сервер занят», четвёртый (закрытый порт) — «Не удалось подключиться»; исключений нет. Глазами меню не проверялось; повторный вход в арену из того же процесса не прогонялся. Тесты: 10 EditMode. Вживую `run_t07d.sh duel` (боты с `-spike-rematch`): после 3:2 оба клиента показали экран результатов, голоса, затем новый матч с раунда 1; `freeze-long` — «Техническая победа» / «Техническое поражение», после ухода соперника кнопка реванша гаснет.
- [x] Экран настроек: rebinding клавиш Input System, FOV, sensitivity; поведение при потере фокуса окна (отпустить held, показать курсор). Сделано 2026-12-22: `Presentation/Settings/SettingsComponent` — один экран в меню и на паузе: ползунки чувствительности (×0,1–5, множитель отсчётов мыши до отправки, единицы протокола и лимит валидатора не меняются) и поля зрения (60–110°), 10 клавиш (WASD по частям composite, прыжок, подкат, рывок, меч, сюрикен, блок; Esc отменяет ожидание клавиши), «Сбросить клавиши». Значения — `ClientSettings` (Core/Application), один объект на процесс у `ClientFlow`; клавиши — JSON переопределений Input System, применяются к копии controls игрока сразу, в том числе посреди матча. Названия клавиш — физические (W, а не «Ц» в русской раскладке). В сетевой арене появились камера от первого лица (`ClientCameraComponent`, кадровый callback Fish-Net, без своего Update) и управление (`ClientControlComponent`): курсор захвачен и ввод идёт, только когда окно в фокусе и нет паузы, подключения, результатов или настроек; потеря фокуса сбрасывает удерживаемые клавиши. Esc — пауза («Продолжить / Настройки / В меню», матч при этом идёт). **Настройки не сохраняются между запусками** — `settings.json` по persistence.md остаётся T17. Тесты: 9 EditMode (`SettingsScreenTests`, `ClientFlowTests`), 2 PlayMode (переназначенный прыжок, чувствительность). Вживую в `run_game.sh` человек-клиент без ботов: `[Control] playing` False при подключении → True с началом матча → False на результатах. Глазами не проверялось.
- [ ] DOTween только на UI; stopping/recycling при закрытии; FOV/sensitivity, отключение shake/tilt. FOV и чувствительность сделаны (см. выше); анимаций DOTween в UI пока нет, переключателя тряски/наклона нет.
- [x] Проверить controller отсутствует в обязательном объёме; камеры без своего LateUpdate; UI после replay не дублирует effects. Геймпада нет, управление — клавиатура и мышь. Сетевая камера и курсор работают от `TimeManager.OnUpdate`, своих Update нет. HUD запаса и рывка обновляется только на живом тике (не на повторе), баннеры и результаты — по сообщениям сервера с `Revision`.
- [ ] **Готово:** можно пройти путь Menu → Search/Room → Match → Results → Rematch/Menu без ручного Editor вмешательства. Без поиска и комнат путь проходит (Menu → подключение по адресу или «Создать игру» → Match → Results → Rematch/Menu, `run_game.sh` и `run_t07d.sh duel`); Search/Room ждут бэкенд T15, поэтому пункт не закрыт.

### T16a 🟡 P2 — Минимальное аудио

**Files:** Presentation/{AudioSystem,AudioCueComponent}.cs; Audio/AudioCues.asset.
**Depends:** T09, T16. **Interfaces:** AudioSystem.Play(AudioCueId, in CueContext) вызывается из подтверждённых/дедуплицированных FX-событий, не из replay.

- [ ] Бесплатные/сгенерированные звуки: удар, блок, бросок/попадание сюрикена, подбор, отсчёт, победа/поражение раунда; лицензии источников в provenance.
- [ ] Серверная сборка не содержит и не загружает аудио; один AudioSource-пул без Update.
- [ ] **Готово:** каждый ключевой игровой момент имеет звук; replay не дублирует звуки.

### T17 🟡 P2 — Локальные сохранения настроек

**Files:** Core/Application/SettingsService.cs; Infrastructure/{LocalSettingsStore,SettingsMigration}.cs; Tests/EditMode/SettingsTests.cs.
**Depends:** T03, T16. **Interfaces:** LoadAsync(CancellationToken) → SettingsData; SaveAsync(SettingsData, CancellationToken); schemaVersion и последовательная очередь записи. **Факт (2026-12-23):** Core/Application/Settings/{SettingsData,SettingsMigration,SettingsService,ISettingsStore,SettingsLoad,SettingsSource}.cs, Infrastructure/LocalSettingsStore.cs, Tests/EditMode/SettingsTests.cs. Чтение и запись синхронные: файл меньше 1 КБ и пишется редко (меню, закрытие экрана настроек, выход), поэтому записи сами идут по одной и асинхронность не нужна.

- [x] Тесты отсутствующего/повреждённого файла, миграции старой schema, диапазонов и прерванной записи. `SettingsTests` (9) и 2 в `ClientFlowTests`: нет файла → умолчания; повреждён основной → резервная копия; повреждены оба → умолчания; прерванная запись (обрезанный временный файл) не трогает старые настройки; после записи не остаётся временного файла; чувствительность 1000 и FOV −5 приводятся к пределам, пустой адрес → 127.0.0.1; файл версии 0 без новых полей сохраняет известные и получает умолчания для остальных.
- [x] Сохранять sensitivity/FOV/audio/graphics/input overrides (rebinding из T16), temp+replace и last-valid backup; не только OnApplicationQuit. Сохраняются чувствительность, FOV, переназначенные клавиши, последний адрес и карта (громкости и графики в игре пока нет — добавятся полями с новой версией формата). `settings.json` в `Application.persistentDataPath`: запись во временный файл и `File.Replace`, прежний исправный файл — `settings.backup.json`. Пишется при закрытии экрана настроек (если что-то менялось), при «Играть»/«Создать игру»/«Тренировка» (адрес, карта) и при выходе — то, что не записано.
- [x] **Готово:** перезапуск возвращает настройки, повреждение восстанавливается безопасно, файл не пишет каждый тик. Вживую в сборке игры: первый запуск `[Settings] loaded from Defaults` и запись выбранной карты, второй — `loaded from File`. Атомарность `File.Replace` проверена только на macOS; на Windows и Linux-клиентах не проверялась. Глазами экран настроек после перезапуска не проверялся.

### T18 🟡 P2 — Серверная карьерная статистика

**Files:** Server/{MatchResultCollector,ResultOutbox}.cs; Backend/src/Statistics; Backend/migrations; Backend/tests/ResultIdempotencyTests; Presentation/StatisticsSystem.cs.
**Depends:** T11, T15, T17; схема БД — по persistence.md. **Interfaces:** MatchResultV1 (matchId/allocationId/playerIds/map/ruleset/rounds/outcome/counters); POST result с server auth и profile GET.

- [ ] Тесты повторного результата, сбоя HTTP после DB commit, outbox после перезапуска, отклонения client-forged result.
- [ ] Ввести устойчивую anonymous identity; явно описать потерю доступа при потере credential без account recovery.
- [ ] Записывать матч/раунды/weapon kills, derived win rate и fastest wins без technical outcomes, в одной idempotent DB transaction.
- [ ] **Готово:** один матч меняет агрегаты ровно один раз, statistics после refresh совпадает с подтверждённым результатом; диск/HTTP не блокирует gameplay tick.

### T19 🔴 P0 — Сборки, сервер и эксплуатационные проверки

**Files:** Editor/Build/BuildEntry.cs; Deployment/{Dockerfile.server,Dockerfile.api,compose.yaml}; Tests/Network; docs/operations.md.
**Depends:** T07c, T12–T18. **Interfaces:** BuildClient/BuildServer (расширение раннего варианта из T07c), согласованные protocol/content versions; health/readiness endpoints.

- [ ] Собрать клиент и Linux dedicated server; запускать контейнеры с постоянной DB volume и секретами вне git.
- [ ] Выполнить backup/restore и миграции БД; оборвать клиента/сервер/API и проверить исход/очередь/outbox.
- [ ] Повторить сценарии замера из задач T04–T11 на release-сборках; измерить player/server CPU p95/p99, replay budget, GC, RSS и трафик на фиксированном железе; сопоставить с architecture budgets.
- [ ] **Готово:** release builds запускаются вне Editor, нет tick backlog/неограниченного роста памяти, ограничения подтверждены измерениями.

### T20 🟡 P2 — Демобилд и документация

**Files:** README.md; docs/operations.md; docs/demo.md; public build artifacts вне git source.
**Depends:** T19. **Interfaces:** воспроизводимые команды/версии и demo сценарий.

- [ ] Записать короткое видео двух клиентов с плохой сетью и overlay, показать обе карты и матч до результата.
- [ ] Обновить README по фактическому состоянию, описать prediction/блок/собственную компенсацию и известные пределы.
- [ ] Проверить clean-clone setup на другом каталоге. Публикация GitHub/itch.io — отдельное явное действие пользователя.
- [ ] **Готово:** другой разработчик запускает проект по инструкции без скрытых локальных зависимостей.

### T21 🔵 P3 — Улучшения после первой версии

**Depends:** T20. **Files:** отдельные новые спецификации в docs/decisions и планы по согласованному объёму. **Interface:** текущие protocol/config versions не меняются молча.

- [ ] По результатам матчей отдельно выбрать улучшение: ограничения блока, новое оружие, controller, console/mobile, reconnect или 2v2.
- [ ] Для выбранного изменения составить короткий дизайн и критерий теста; реализации до выбора нет.
- [ ] **Готово:** новая работа оформлена отдельно и не блокирует завершение согласованной 1v1 версии.

## Контроль покрытия

GDD: движение T03–T06; melee/block T08; сюрикены T09; ресурсы T10; раунд/точка/reset T11; обе карты T14; HUD/camera T16; rooms/random T15; плохая сеть T07/T12; сохранения T17/T18. Архитектура: entry/tick T02/T07a/T07; handshake/lifecycle T07d; диагностика T07b; CI T07c; content T13; performance T04–T11 + T19; release T19. Аудио T16a. Доп.: открытые решения и риски — отдельные разделы выше. Дополнительные платформы/механики остаются T21, не частью первой поставки.

## Текущее выполнение

T01 проверен в Editor; T02 реализован и прошёл EditMode/PlayMode, остаётся отдельный запуск --server (закрывается в T07a). Следующий шаг: T03, затем T07a до начала мотора. Остальные игровые задачи не начаты. Фактический статус зависимостей/блокеров приведён в [dependencies.md](../../dependencies.md), не подменяется checkbox этого плана.
