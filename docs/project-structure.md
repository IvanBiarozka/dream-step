# Структура проекта

Корень проекта — dream-duel-arena. Unity Hub открывает именно эту папку. Документы перенесены в docs внутри корня; прежняя ../docs в общем workspace — совместимая ссылка на этот каталог, не вторая копия документации.

Статус на 2026-11-09: добавлены Bootstrap/Menu, AppEntryPoint/AppLoop, scopes, ввод игрока (T03), asmdef и EditMode/PlayMode тесты; структура упрощена: нет папки Runtime, Core + папка на фичу. Gameplay механики ещё не реализованы. Зависимости импортированы, EditMode/PlayMode прошли в Unity; standalone и server build не проверялись. Существующие .meta сохраняются; новые уникальные .meta создаются один раз при создании assets и затем проверяются в Unity. Ниже карта назначения папок; она не утверждает наличие каждого будущего класса.

```text
dream-duel-arena/
├── AGENTS.md                        # Маршрутизатор для ИИ-агентов
├── README.md                        # О проекте и текущем состоянии
├── Assets/Game/                     # Весь собственный код и assets игры; папка = фича или сборка
│   ├── Core/                        # Каркас приложения
│   │   ├── Bootstrap/               # AppLifetimeScope, AppEntryPoint, scopes, выбор client/server
│   │   ├── Loop/                    # AppLoop, FrameSystemGroup, контракты фаз
│   │   └── Application/             # Контракты запуска, use cases (connect/search/load/profile); Client/: путь клиента меню → арена → меню (ClientFlow, IMenuView, IMatchSession, ServerAddress); Settings/: сохранение настроек (SettingsService, миграция формата)
│   ├── Gameplay/                    # Одна сборка, по папке на фичу; плоско, пока в фиче до ~15 файлов (Player уже разделён на Input, Movement и Actions; Maps — данные карты: MapComponent, каталог, хеш коллизий)
│   │   ├── Player/                  # EntityId, TickContext, PlayerEntity/Registry/Factory, Player.prefab
│   │   │   ├── Input/               # InputBuffer/Buttons/Context/Frame, PlayerInputComponent, InputCollectSystem, InputSanitizer, PlayerControls.inputactions
│   │   │   ├── Actions/             # ActionKind/Rules (таблица допустимости), AttackPhase, PlayerAction State/System/Component
│   │   │   └── Movement/            # PlayerMove*/Snapshot, KinematicMotor, MotorSettings, MovementConfig.asset, Dash/Slide/WallRunSystem, LocalSimulationSystem, PlayerCameraSystem
│   │   ├── Combat/                  # Меч, блок, урон, здоровье (T08), сюрикены (T09)
│   │   ├── Match/                   # MatchTickPipeline (один тик игрока); MatchSystem/State/Settings — раунды, счёт, захват (T11); CapturePointComponent
│   │   └── Pickups/                 # Аптечки и точки сюрикенов (T10): PickupSystem/State/Taker/Event, PickupComponent, HealthPickup/AmmoPickup.prefab
│   ├── Network/                     # Fish-Net: PlayerNetworkAdapter, replicate/reconcile data, HandshakeAuthenticator, ServerLifecycleComponent, ClientHeartbeatComponent, ServerCombatComponent, ClientProjectileComponent, PickupSyncComponent, MatchNetworkComponent
│   ├── Server/                      # Чистая серверная логика без Fish-Net: InputValidator, ClientWatchdog, ServerLifecycle, HandshakeChecker; Result collector/outbox позже
│   ├── Infrastructure/              # Addressables, настройки, HTTP-клиент backend; UnityClientScenes грузит меню и арену поверх Bootstrap; ContentLoader — аренда сцены карты вне сети; LocalSettingsStore — settings.json
│   ├── Presentation/                # HUD/меню, камера, эффекты, аудио (Hud/: здоровье своё и соперника, сюрикены и рывок, счёт/время/захват и баннер фаз матча; Projectiles/: вид сюрикенов; Menu/: главное меню, тексты причин возврата; Settings/: экран настроек — чувствительность, FOV, клавиши; Players/: интерполяция тела соперника по серверным снимкам)
│   ├── Diagnostics/                 # Profiler markers, network overlay, метрики
│   ├── Scenes/                      # Bootstrap, Menu, Spike (оболочка арены: сеть, HUD, камера), Maps/ (сцены карт из Addressables и MapCatalog: Кольцо, Каньоны, Тренировочная комната, Полигон для скриптов), Training
│   ├── Editor/                      # Editor-only validators/build tooling
│   └── Tests/{EditMode,PlayMode,Network}/
├── Packages/                        # Embedded packages + manifest + настоящий UPM lock
├── ProjectSettings/                 # Версия редактора и Unity project settings
├── Backend/{src,tests,migrations}/  # Целевая реализация API/статистики
├── .github/workflows/               # CI: checks.yml (без Unity), unity.yml (GameCI: тесты, сборки) — docs/operations.md
├── Deployment/                      # Dockerfile.server, compose.yaml, entrypoint (docs/operations.md)
├── Tools/                           # check_project.py, build.sh, run_*.sh (сеть, Docker, задержка), portable/type checks
└── docs/
    ├── GDD.md                       # Единственный источник игровых правил
    ├── architecture.md              # Компоненты/системы, запуск, время, сеть
    ├── project-structure.md         # Этот документ
    ├── persistence.md               # Предложение сохранений и статистики
    ├── QUESTIONNAIRE.md             # История обсуждения, не замена GDD
    ├── agents/{workflow,verification}.md
    └── decisions/                   # Короткие ADR для новых технических решений
```

## Как выбирать место файла

- Правило одно: файл лежит в папке своей фичи, роль видна из суффикса имени (`...Component`, `...System`, `...State`, `...Factory`). Подпапок `Components/Systems/State` нет. Подпапку внутри фичи добавляем, только когда в ней больше ~15 файлов и они делятся по смыслу (например `Player/Input`, `Player/Movement`).
- Assets фичи (prefab, конфиг, `.inputactions`) лежат рядом с её кодом. Общие вещи — в папке по виду: `Scenes`, `Audio`, `Art`, `Addressables`. Папку создаём, когда появляется первый файл; пустых заготовок с `.gitkeep` нет.
- PlayerSnapshot — Gameplay/Player/Movement; Fish-Net ReconcileData — Network, где он преобразует snapshot в SDK-контракт.
- Правила урона/блока — Gameplay/Combat; сетевой RPC не должен содержать вторую реализацию этих правил.
- Настройки чувствительности и их хранение — Infrastructure, UI настроек — Presentation, runtime input — Gameplay/Player/Input.
- Новая карта — Scenes; загрузчик карты — Infrastructure.
- Авторитетные счётчики результата — Server; таблицы/миграции центральной БД — Backend/migrations.
- Generated и third-party код держать отдельно от своего. UPM dependencies — Packages; при asset-import зависимости не смешивать с Assets/Game.

## Сборки (asmdef созданы, обязательны для нового кода)

DreamDuelArena.Gameplay — компоненты/системы/state с зависимостью от Unity, без SDK и UI. DreamDuelArena.Network.FishNet (Network) зависит от Gameplay и SDK. DreamDuelArena.Application (Core/Application) задаёт сценарии/контракты; DreamDuelArena.Infrastructure их реализует. DreamDuelArena.Presentation зависит от Gameplay/Application и UI-библиотек. DreamDuelArena.Server — серверные обязанности. DreamDuelArena.Loop (Core/Loop) — прикладные контракты фаз и dispatcher; NetworkTickBridge находится в Network и реализует контракт Loop, не создавая цикл зависимостей. DreamDuelArena.Bootstrap (Core/Bootstrap) собирает всё нужное для режима. Editor/Tests — отдельные сборки.

При изменении asmdef диаграмма должна оставаться ацикличной. Все новые C# файлы должны принадлежать явной сборке; autoReferenced выключен у своего кода. Не создавать пустые ссылки на ещё не установленные пакеты. Для структур State не вводить отдельную сборку до реальной необходимости; их ограничения сохраняются организационно.

Дополнительно: Assets/Plugins/Demigiant/DOTween — неизменённый vendor; Assets/Scenes/SampleScene.unity и Assets/Settings — официальный URP starter. Встроенные исходники Packages — third-party, не редактировать ради gameplay. При появлении Bootstrap SampleScene остаётся reference, а build entry заменяется явно.

## Что хранится вне исходников

Library, Temp, Logs, Obj, UserSettings, Builds, реальные credentials и локальные saves не коммитятся. Docker volume не хранится в git. Подходящие .meta, сцены/prefabs, input actions, asmdef и lock-файлы после импорта коммитятся. Текущие Logs/Temp могут остаться от неудачного запуска редактора и игнорируются.
