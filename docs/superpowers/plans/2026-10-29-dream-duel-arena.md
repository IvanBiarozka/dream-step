# Dream Duel Arena — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. Выполнять последовательно; подагенты допускаются по отдельному запросу пользователя.

**Goal:** Довести Unity-проект до законченной сетевой дуэли 1v1 с паркуром, боем, двумя картами, поиском соперника и статистикой.

**Architecture:** GameObject — сущность, MonoBehaviour-компоненты — состояние/ссылки, обычные C# системы — обработка. AppLifetimeScope создаёт один AppEntryPoint; один ITickable управляет кадром, network tick и replay SDK поступают через один bridge. Dedicated server авторитетен.

**Tech Stack:** Unity 6000.5.0f1, URP, Unity Input System, VContainer, UniTask, Addressables, бесплатный DOTween, Fish-Net Public. Для онлайн-статистики предложены ASP.NET Core + PostgreSQL + Docker Compose; backend стек ещё требует утверждения.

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

## Review Focus

- Малый FPS и несколько кликов между ticks: edge не теряется и не выполняется повторно — T03/T07.
- Отмена/выход во время загрузки: нет второго root, утечки handles или позднего старта матча — T02/T13.
- Тонкие стены/низкий потолок: рывок не проходит сквозь геометрию, выход из подката безопасен — T04/T05.
- Смерть, захват и подбор одновременно: исход не зависит от порядка сущностей/callbacks — T08/T10/T11.
- Повтор результата и обрыв HTTP после commit: статистика не удваивается — T18.

## Цвета и статусы

🔴 **P0** — фундамент/риск, блокирует следующие этапы. 🟠 **P1** — обязательный игровой функционал первой версии. 🟡 **P2** — обязательная поставка/удобство после рабочего боя. 🔵 **P3** — отдельные улучшения после первой версии.

Приоритет не заменяет зависимости: P2-настройки могут делаться раньше независимой P1-задачи. Checkbox отмечается только после проверенного результата. Каждый Task заканчивается небольшим отдельным commit после успешной проверки; коммиты/публикация не выполняются самим созданием этого плана.

| Этап | Задачи | Результат |
|---|---|---|
| 0. Рабочая основа | T01–T03 | Редактор импортирует зависимости; единый запуск и ввод |
| 1. Движение | T04–T06 | Приятный и восстанавливаемый паркур |
| 2. Сетевой каркас | T07 | Два клиента + dedicated server, prediction |
| 3. Бой и матч | T08–T11 | Полностью играемый матч с ресурсами и точкой |
| 4. Сетевое качество | T12 | Проверенная политика попаданий/защиты при задержке |
| 5. Контент/подключение | T13–T16 | Две карты, обучение движению, комнаты, очередь и UI |
| 6. Сохранения | T17–T18 | Настройки и серверная карьерная статистика |
| 7. Поставка | T19–T20 | Проверенные сборки, сервер и демонстрация |

## Как выполнять и проверять

Имена ниже — целевые файлы, если они ещё отсутствуют. До runtime-кода T01 добавляет asmdef/Test assemblies. Для каждой логической задачи: сначала тест ожидаемого поведения, затем минимальная реализация, затем проверка и commit. Визуальная/инфраструктурная задача вместо искусственного unit test имеет явную проверку в Editor/build.

Unity batch-пример после успешного импорта (UNITY_EDITOR — путь к установленному executable, PROJECT_PATH — абсолютный путь клона):

```sh
"$UNITY_EDITOR" -batchmode -projectPath "$PROJECT_PATH" -runTests -testPlatform EditMode -testFilter DreamDuelArena.Tests -testResults /tmp/dream-duel-editmode.xml -logFile /tmp/dream-duel-editmode.log
```

Для PlayMode поменять testPlatform; не добавлять `-quit`, который может прервать test runner. Успех — тестовый XML без failures и отсутствие compile errors; один exit code недостаточен. Для сетевой ручной матрицы запускать отдельные процессы. Документальная проверка: `python3 Tools/check_project.py`.

---

### T01 🔴 P0 — Импорт, зависимости и сборки

**Статус 2026-10-30:** сборки/интеграционные ссылки подготовлены и статически проверены; импорт/lock/визуальный smoke заблокированы UPM EPERM. Задача целиком не закрыта.

**Files:** Packages/manifest.json; Packages/*/package.json; Assets/Plugins/Demigiant/DOTween; ProjectSettings/ProjectSettings.asset; Assets/Game/Tests/{EditMode,PlayMode}; docs/dependencies.md.
**Depends:** нет. **Interface:** закреплённые package identities/версии, тестовые сборки DreamDuelArena.Tests; gameplay API пока нет.

- [ ] Открыть 6000.5.0f1, завершить UPM resolution, импорт URP/Input System и DOTween setup; сохранить .meta.
- [x] Создать ацикличные runtime/test asmdef по карте проекта; включить UniTask-интеграцию VContainer, проверить ссылки на DOTween modules.
- [ ] Выполнить минимальный test-runner smoke test, проверить SampleScene без розовых материалов и Console compile errors.
- [ ] Зафиксировать реальный packages-lock.json; записать resolved versions/лицензии. **Готово:** clean import и smoke test проходят, а не только существует manifest.

### T02 🔴 P0 — Единый вход, scopes и один frame dispatcher

**Статус 2026-10-30:** код и сцены реализованы; 9 portable lifecycle/dispatch tests проходят, C# type-check против DLL Unity 6.5 проходит. PlayMode-тесты duplicate root и disposal DI-scopes добавлены, но не запускались. Задача целиком не закрыта.

**Files:** Runtime/Bootstrap/{AppLifetimeScope,AppEntryPoint}.cs; Runtime/Loop/{AppLoop,IFrameSystem}.cs; Content/Scenes/Bootstrap/Bootstrap.unity; Tests/PlayMode/BootstrapTests.cs.
**Depends:** T01. **Interfaces:** AppEntryPoint : IAsyncStartable, ITickable; AppLoop.Tick(float deltaTime); IFrameSystem.TickFrame(float deltaTime); EntityId и TickContext в Gameplay/Player/State (значения tick/delta/epoch).

- [ ] Тест BootstrapTests: повторная загрузка bootstrap не создаёт второй entry point; Tick в Booting безопасен; cancel не запускает Menu позднее.
- [x] Реализовать AppScope → SessionScope → MatchScope; один dispatcher без регистрации дополнительных ITickable.
- [ ] Проверить старт client/server mode из одной Bootstrap; ошибку boot отобразить/залогировать и очистить partial resources.
- [ ] Запустить тесты и `Tools/check_project.py`. **Готово:** счётчик активных AppEntryPoint равен 1, циклы компонентов отсутствуют.

### T03 🔴 P0 — Ввод и компонентная регистрация

**Files:** Gameplay/Player/Components/PlayerInputComponent.cs; Gameplay/Player/Systems/InputCollectSystem.cs; Gameplay/Player/State/PlayerInputFrame.cs; Content/Input/PlayerControls.inputactions; Tests/EditMode/InputBufferTests.cs.
**Depends:** T02. **Interfaces:** PlayerInputFrame (tick, epoch, sequence, move, look, held, edges); InputCollectSystem.Consume(uint tick, uint epoch) → PlayerInputFrame. Фабрика PlayerEntityFactory регистрирует/снимает набор компонентов в типизированном PlayerRegistry.

- [ ] Тест: короткий Jump между ticks попадает ровно в одну команду; Block release сохраняется; mouse delta не повторяется; очередь кликов ограничена.
- [ ] Создать Move/Look/Jump/Slide/Dash/Attack/Throw/Block, UI context и отключение ввода при отсчёте/смерти.
- [ ] Подключить сбор к AppLoop и callbacks Input System, без Update у PlayerInputComponent; cache references при регистрации.
- [ ] Проверить 30/60/144 FPS и многократный spawn/despawn. **Готово:** нет потерянных edges и дублирующихся registrations.

### T04 🔴 P0 — Capsule motor и snapshot

**Files:** Player/Components/PlayerMoveComponent.cs; Player/Systems/{PlayerMoveSystem,KinematicMotor}.cs; Player/State/{PlayerMoveState,PlayerSnapshot}.cs; Tests/PlayMode/MotorTests.cs.
**Depends:** T03. **Interfaces:** PlayerMoveSystem.Step(ref PlayerMoveState state, in PlayerInputFrame input, in TickContext tick); PlayerSnapshot Capture(); Restore(in PlayerSnapshot state) на наборе компонентов.

- [ ] Тесты: ground/wall sweep, скольжение вдоль стены, движение за секунду не зависит от render FPS; Restore/Capture возвращает все поля.
- [ ] Реализовать ускорение/скорость/гравитацию, обычный прыжок и безопасный collision adapter для PhysicsScene.
- [ ] Создать Player.prefab и площадку с тонкой стеной, ступенькой и наклонной плоскостью.
- [ ] **Готово:** предсказуемый motor без динамических AddForce и без скрытого состояния; измерен GC после прогрева.

### T05 🔴 P0 — Wall run, отскок, подкат и dash

**Files:** Player/Systems/{WallRunSystem,SlideSystem,DashSystem}.cs; Player/State/PlayerMoveState.cs; Content/Configurations/MovementConfig.asset; Tests/PlayMode/ParkourTests.cs.
**Depends:** T04. **Interfaces:** системы изменяют PlayerMoveState внутри PlayerMoveSystem.Step; новые cooldown/contact/shape поля входят в PlayerSnapshot.

- [ ] Тесты wall run до конца стены/добровольного отскока, повторный вход после разделения; нет лимита в 2 секунды.
- [ ] Тесты подката около 0,8 секунды и невозможности встать под потолком; нет разгона повторными нажатиями.
- [ ] Реализовать горизонтальный dash по input/вперёд без input, в воздухе после прыжка; sweep препятствия, заряд возвращается через 180 ticks после конца при 60 Гц.
- [ ] Проверить, что dash не даёт invulnerability. **Готово:** маршрут можно пройти связкой движений, все состояния восстанавливаются snapshot.

### T06 🔴 P0 — Матрица допустимости действий

**Files:** Player/Components/PlayerActionComponent.cs; Player/Systems/PlayerActionSystem.cs; Player/State/PlayerActionState.cs; Tests/EditMode/ActionRulesTests.cs.
**Depends:** T05. **Interfaces:** CanStart(ActionKind action, in PlayerMoveState move, in PlayerActionState actionState) → bool; фазы/actions в PlayerSnapshot.

- [ ] Табличные тесты: Block на стене/dash запрещён, Block прерывает slide/замедляет ground move; Attack/Throw разрешены в воздухе/slide/wall, запрещены в dash.
- [ ] Реализовать состояния windup/active/recovery и запрет отмены начатого меча блоком/dash.
- [ ] **Готово:** клиентский preview и сервер вызывают одну таблицу правил; все комбинации GDD покрыты.

### T07 🔴 P0 — Dedicated server и prediction/reconciliation

**Files:** Network/FishNet/{NetworkTickBridge,PlayerNetworkAdapter,PlayerReplicateData,PlayerReconcileData}.cs; Loop/MatchTickPipeline.cs; Server/ServerSession.cs; Tests/Network/PredictionTests.cs.
**Depends:** T06. **Interfaces:** adapter переводит PlayerInputFrame/PlayerSnapshot в Fish-Net replicate/reconcile; MatchTickPipeline.Step(in TickContext tick) вызывает правила только через SDK lifecycle.

- [ ] Тест-сценарий: два клиента и сервер, ввод с RTT 100 мс; после доставки команд и остановки ошибка укладывается в выбранный epsilon.
- [ ] Настроить TimeManager/physics на 60 Гц, input validation/epoch/sequence, ограниченные histories и resync при их исчерпании.
- [ ] Проверить фактический порядок frame-input/network ticks, движение обоих до combat, replay без повторного consume mouse/edges.
- [ ] **Готово:** network Step не вызывается ещё раз из ITickable, slow render не меняет скорость, клиенты не назначают себе позицию/ресурсы.

### T08 🟠 P1 — Меч, блок и серверный урон

**Files:** Combat/Components/PlayerCombatComponent.cs; Combat/Systems/{MeleeSystem,BlockSystem,DamageSystem}.cs; Combat/State/DamageEvent.cs; Tests/EditMode/CombatRulesTests.cs.
**Depends:** T07. **Interfaces:** MeleeSystem собирает DamageEvent; DamageSystem.ResolveTick(...) применяет набор одновременно; BlockSystem.IsBlocked(...) проверяет горизонтальный угол.

- [ ] Тесты: пять ударов по 20 убивают 100 HP; одна цель получает урон один раз/attack ID; ±60° блок, сверху блокирует, сзади нет.
- [ ] Реализовать active sweeps/occlusion, interval 0,5 секунды как начальный баланс и независимую анимацию меча.
- [ ] Проверить взаимную смерть и отсутствие stun/knockback. **Готово:** порядок обхода игроков не меняет урон; базовый удерживаемый блок остаётся без пробития.

### T09 🟠 P1 — Сюрикены и визуальное предсказание

**Files:** Combat/Systems/ProjectileSystem.cs; Combat/State/ProjectileState.cs; Presentation/Effects/ProjectileViewPool.cs; Content/Prefabs/Combat/Shuriken.prefab; Tests/PlayMode/ProjectileTests.cs.
**Depends:** T08. **Interfaces:** TryThrow(EntityId owner, uint actionSequence, in TickContext tick) создаёт серверный ProjectileState; visual object связывается по owner/sequence с confirmed ID.

- [ ] Тесты: старт 3/max 3, урон 10, blocked projectile исчезает, nearest World препятствует попаданию сквозь стену.
- [ ] Реализовать постоянную скорость без гравитации/рикошета, swept collision и ограниченный lifetime/число снарядов.
- [ ] Проверить, что replay не списывает ammo/не создаёт FX повторно; rejected throw убирает visual preview.
- [ ] **Готово:** можно уклониться от видимого снаряда; попадание окончательно решает сервер.

### T10 🟠 P1 — Конечные pickups

**Files:** Gameplay/Pickups/{PickupComponent,PickupSystem,PickupState}.cs; Content/Prefabs/Combat/{HealthPickup,AmmoPickup}.prefab; Tests/EditMode/PickupTests.cs.
**Depends:** T09. **Interfaces:** PickupSystem.ResolveTick(...) применяет server-only подбора к CombatState/PickupState; ResetRound(uint epoch) восстанавливает карту.

- [ ] Тесты: +40 с cap100, full HP не забирает аптечку; ammo partial pickup оставляет второй при одном свободном слоте; full ammo не забирает.
- [ ] Разместить 2 аптечки и 2–3 точки по 2 сюрикена; без восстановления внутри раунда.
- [ ] Определить стабильный tie-break двух одновременных подборов; закрепить смерть до подбора тестом.
- [ ] **Готово:** клиентские запросы не дублируют предметы, ресурс сбрасывается только на новом раунде.

### T11 🟠 P1 — Полный матч, точка и reset

**Files:** Gameplay/Match/{MatchSystem,MatchState,CapturePointSystem,RoundResetSystem}.cs; Tests/EditMode/MatchRulesTests.cs.
**Depends:** T10. **Interfaces:** MatchSystem.Step(in TickContext tick); MatchOutcome/round epoch; immutable RoundResult для T18.

- [ ] Тесты 90 секунд → overtime, 10 секунд capture, contest freeze, decay 1/2, overtime60 → ничья без очков, матч до3 побед.
- [ ] Реализовать отсчёт3 секунды, чередование spawn, полный reset здоровья/ресурсов/actions/pickups/point и отмену старых epoch events.
- [ ] Тесты damage/death до capture, simultaneous death → ничья; disconnect → technical defeat.
- [ ] **Готово:** отдельные процессы проходят матч до экрана результата, повторные сетевые сообщения не завершают раунд второй раз.

### T12 🔴 P0 — Интерполяция и проверенная политика задержки

**Files:** Network/FishNet/RemotePlayerInterpolation.cs; Server/CombatHistory.cs; Combat/Systems/HistoricalHitQuery.cs; Tests/Network/LagPolicyTests.cs; docs/decisions/lag-policy.md.
**Depends:** T11. **Interfaces:** bounded CombatHistory.Record(tick, epoch, hitbox, blockState); Query для выбранного допустимого исторического момента; presentation читает snapshots отдельно от simulation root.

- [ ] Измерить baseline current-tick melee/projectiles при RTT 0/50/100/150, jitter0/10/30, loss0/1/3%, burst-loss.
- [ ] Реализовать interpolation buffer/ограниченную экстраполяцию и smoothing только visual root.
- [ ] Зафиксировать attacker/defender policy до исторических запросов. Ограничить историю/входной tick; позиция и блок берутся из согласованного времени. Pro-кода нет.
- [ ] Добавлять projectile catch-up только при доказанной необходимости и с проверками исторической траектории; исходный baseline остаётся тестируемым.
- [ ] **Готово:** нет дублирующего урона/reopened rounds, известны измеренные ограничения ping; политика документирована, а не объявлена решённой одной галочкой.

### T13 🟠 P1 — Addressables, readiness и сетевые сцены

**Files:** Infrastructure/Content/{ContentLoader,MapLoadCoordinator}.cs; Application/MatchLoadUseCase.cs; Content/Addressables; Tests/PlayMode/ContentLifecycleTests.cs.
**Depends:** T07, T11. **Interfaces:** LoadMapAsync(MapId id, CancellationToken token) → MapLease : IDisposable; coordinator проверяет content/config hash до Ready.

- [ ] Тест cancel/error/retry: поздний handle освобождён, пулы не теряют зависимости, scope не запускается после отмены.
- [ ] Один scene adapter согласует Addressables с network scene lifecycle; зарегистрировать gameplay prefabs до spawn.
- [ ] **Готово:** сервер/оба клиента стартуют раунд только после общей готовности; unload/reload не течёт по памяти.

### T14 🟠 P1 — Две карты и тренировочная площадка

**Files:** Content/Scenes/Maps/{Arena01,Arena02}.unity; Content/Scenes/Training/Training.unity; Content/Configurations/MapDefinitions.asset.
**Depends:** T05, T11, T13. **Interfaces:** устойчивые MapId, spawn/pickup/point definitions; одинаковые collision данные сервера/клиента.

- [ ] Создать две компактные симметричные арены с двумя уровнями, центральной точкой и разными визуальными темами.
- [ ] Проверить wall routes, попадания через геометрию, равенство доступа к ресурсам; без fall damage/смертельных ям.
- [ ] Добавить тренировку без ботов и фальшивой online статистики; проверить возврат в меню и повторную загрузку.
- [ ] **Готово:** обе карты играются 1v1, опасные края технической границы дают предусмотренное поражение.

### T15 🟠 P1 — Комнаты и случайный подбор

**Files:** Application/{CreateRoom,JoinRoom,FindMatch,CancelSearch}UseCase.cs; Infrastructure/Backend/SessionApiClient.cs; Backend/src/Sessions; Backend/tests/MatchmakingTests.
**Depends:** T07, T13; backend stack подтвердить перед реализацией. **Interfaces:** admission allocationId/matchId/playerId/endpoint/expiresAt/token; idempotent request ID.

- [ ] Тесты duplicate request, отмена поиска одновременно с allocation, истёкший token и третий игрок в комнате.
- [ ] Реализовать комнаты по коду и общую очередь без рейтинга, atomic reservation двух слотов, heartbeat/lease и готовность.
- [ ] Выдавать token только на назначенный сервер; клиент не может выбрать чужой allocation.
- [ ] **Готово:** два клиента могут встретиться обоими способами, отмена/обрыв не оставляет вечный занятый слот.

### T16 🟡 P2 — HUD, меню, результаты и реванш

**Files:** Presentation/UI/{HudComponent,HudSystem,MenuSystem,ResultsSystem}.cs; Content/Prefabs/UI; Presentation/Camera/CameraSystem.cs.
**Depends:** T11, T15. **Interfaces:** read-only presentation snapshot, UI commands в Application; frames через AppLoop.

- [ ] Показать HP/ammo/dash/time/score/capture, Ready, search/cancel, results/rematch и ошибки подключения.
- [ ] DOTween только на UI; stopping/recycling при закрытии; FOV/sensitivity, отключение shake/tilt.
- [ ] Проверить controller отсутствует в обязательном объёме; камеры без своего LateUpdate; UI после replay не дублирует effects.
- [ ] **Готово:** можно пройти путь Menu → Search/Room → Match → Results → Rematch/Menu без ручного Editor вмешательства.

### T17 🟡 P2 — Локальные сохранения настроек

**Files:** Application/SettingsService.cs; Infrastructure/Persistence/{LocalSettingsStore,SettingsMigration}.cs; Tests/EditMode/SettingsTests.cs.
**Depends:** T03, T16. **Interfaces:** LoadAsync(CancellationToken) → SettingsData; SaveAsync(SettingsData, CancellationToken); schemaVersion и последовательная очередь записи.

- [ ] Тесты отсутствующего/повреждённого файла, миграции старой schema, диапазонов и прерванной записи.
- [ ] Сохранять sensitivity/FOV/audio/graphics/input overrides, temp+replace и last-valid backup; не только OnApplicationQuit.
- [ ] **Готово:** перезапуск возвращает настройки, повреждение восстанавливается безопасно, файл не пишет каждый тик.

### T18 🟡 P2 — Серверная карьерная статистика

**Files:** Server/{MatchResultCollector,ResultOutbox}.cs; Backend/src/Statistics; Backend/migrations; Backend/tests/ResultIdempotencyTests; Presentation/UI/StatisticsSystem.cs.
**Depends:** T11, T15, T17; согласовать persistence.md/backend выбор. **Interfaces:** MatchResultV1 (matchId/allocationId/playerIds/map/ruleset/rounds/outcome/counters); POST result с server auth и profile GET.

- [ ] Тесты повторного результата, сбоя HTTP после DB commit, outbox после перезапуска, отклонения client-forged result.
- [ ] Ввести устойчивую anonymous identity; явно описать потерю доступа при потере credential без account recovery.
- [ ] Записывать матч/раунды/weapon kills, derived win rate и fastest wins без technical outcomes, в одной idempotent DB transaction.
- [ ] **Готово:** один матч меняет агрегаты ровно один раз, statistics после refresh совпадает с подтверждённым результатом; диск/HTTP не блокирует gameplay tick.

### T19 🔴 P0 — Сборки, сервер и эксплуатационные проверки

**Files:** Editor/Build/BuildEntry.cs; Deployment/{Dockerfile.server,Dockerfile.api,compose.yaml}; Tests/Network; docs/operations.md.
**Depends:** T12–T18. **Interfaces:** BuildClient/BuildServer, согласованные protocol/content versions; health/readiness endpoints.

- [ ] Собрать клиент и Linux dedicated server; запускать контейнеры с постоянной DB volume и секретами вне git.
- [ ] Выполнить backup/restore и миграции БД; оборвать клиента/сервер/API и проверить исход/очередь/outbox.
- [ ] Измерить player/server CPU p95/p99, replay budget, GC, RSS и трафик на фиксированном железе; сопоставить с architecture budgets.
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

GDD: движение T03–T06; melee/block T08; сюрикены T09; ресурсы T10; раунд/точка/reset T11; обе карты T14; HUD/camera T16; rooms/random T15; плохая сеть T07/T12; сохранения T17/T18. Архитектура: entry/tick T02/T07; content T13; performance и release T19. Дополнительные платформы/механики остаются T21, не частью первой поставки.

## Текущее выполнение

T01/T02 реализуются: отмечены только проверенные шаги. Импорт/PlayMode остаются открытыми; остальные игровые задачи не начаты. Фактический статус зависимостей/блокеров приведён в [dependencies.md](../../dependencies.md), не подменяется checkbox этого плана.
