# Структура проекта

Корень проекта — dream-duel-arena. Unity Hub открывает именно эту папку. Документы перенесены в docs внутри корня; прежняя ../docs в общем workspace — совместимая ссылка на этот каталог, не вторая копия документации.

Статус на 2026-11-07: добавлены Bootstrap/Menu, AppEntryPoint/AppLoop, scopes, начальные EntityId/TickContext, asmdef и EditMode/PlayMode тесты. Gameplay механики ещё не реализованы. Зависимости импортированы, EditMode/PlayMode прошли в Unity; standalone и server build не проверялись. Существующие .meta сохраняются; новые уникальные .meta создаются один раз при создании assets и затем проверяются в Unity. Ниже карта назначения папок; она не утверждает наличие каждого будущего класса.

```text
dream-duel-arena/
├── AGENTS.md                        # Маршрутизатор для ИИ-агентов
├── README.md                        # О проекте и текущем состоянии
├── Assets/Game/
│   ├── Runtime/
│   │   ├── Bootstrap/               # AppLifetimeScope, AppEntryPoint, выбор client/server
│   │   ├── Loop/                    # AppLoop и фазовый dispatcher
│   │   ├── Gameplay/
│   │   │   ├── Player/
│   │   │   │   ├── Components/      # PlayerInput/Move/Action components : MonoBehaviour
│   │   │   │   ├── Systems/         # InputCollect, PlayerMove, action transitions
│   │   │   │   └── State/           # Input/Move/Action state и PlayerSnapshot
│   │   │   ├── Combat/
│   │   │   │   ├── Components/      # Combat, projectile и hitbox references
│   │   │   │   ├── Systems/         # Melee, block, projectile, damage
│   │   │   │   └── State/           # Attack IDs, damage records, projectile state
│   │   │   ├── Match/              # Round phase, score, capture point, reset
│   │   │   └── Pickups/            # Health/ammo pickup data и обработка
│   │   ├── Network/FishNet/        # NetworkTickBridge, serialization, replicate/reconcile
│   │   ├── Application/            # Connect/search/load/profile use cases и контракты
│   │   ├── Infrastructure/
│   │   │   ├── Content/            # Addressables adapters, handles, загрузка сцен
│   │   │   ├── Persistence/        # Local settings, schema migrations, stats API adapter
│   │   │   └── Backend/            # HTTP, admission tokens, комнаты и очередь
│   │   ├── Presentation/
│   │   │   ├── Camera/             # Frame presentation, без своего LateUpdate
│   │   │   ├── UI/                 # HUD/menu components, UI systems, DOTween
│   │   │   └── Effects/            # Visual pooling, подтверждённые/предсказанные FX
│   │   ├── Server/                 # Result collector/outbox, server lifecycle
│   │   └── Diagnostics/            # Profiler markers, network overlay, метрики
│   ├── Content/
│   │   ├── Scenes/{Bootstrap,Menu,Maps,Training}/
│   │   ├── Prefabs/{Player,Combat,UI}/
│   │   ├── Configurations/         # ScriptableObject authoring assets
│   │   ├── Input/                  # .inputactions и сгенерированные bindings
│   │   ├── Art/                    # Материалы/геометрия/текстуры
│   │   ├── Audio/
│   │   └── Addressables/           # Наши profiles/group authoring; путь Unity-generated
│   │                               # AddressableAssetsData определяется пакетом
│   ├── Editor/                     # Editor-only validators/build tooling
│   └── Tests/{EditMode,PlayMode,Network}/
├── Packages/                       # Embedded packages + manifest + настоящий UPM lock
├── ProjectSettings/                # Версия редактора и Unity project settings
├── Backend/{src,tests,migrations}/ # Целевая реализация API/статистики
├── Deployment/                     # Будущие Dockerfiles/Compose/runbook
├── Tools/                          # check_project.py, verify_t01_t02.py, portable/type checks
└── docs/
    ├── GDD.md                      # Единственный источник игровых правил
    ├── architecture.md             # Компоненты/системы, запуск, время, сеть
    ├── project-structure.md         # Этот документ
    ├── persistence.md              # Предложение сохранений и статистики
    ├── QUESTIONNAIRE.md            # История обсуждения, не замена GDD
    ├── agents/{workflow,verification}.md
    └── decisions/                  # Короткие ADR для новых технических решений
```

## Как выбирать место файла

- Новый PlayerMoveComponent — Gameplay/Player/Components; соответствующая система — соседний Systems. Не складывать все компоненты всей игры в одну глобальную папку.
- PlayerSnapshot — Player/State; Fish-Net ReconcileData — Network/FishNet, где он преобразует snapshot в SDK-контракт.
- Правила урона/блока — Gameplay/Combat; сетевой RPC не должен содержать вторую реализацию этих правил.
- Настройки чувствительности — Infrastructure/Persistence, UI настройки — Presentation/UI, runtime input — Gameplay/Player.
- Новая карта — Content/Scenes/Maps, конфигурация — Content/Configurations; загрузчик карты — Infrastructure/Content.
- Авторитетные счётчики результата — Server; таблицы/миграции центральной БД — Backend/migrations.
- Generated и third-party код держать отдельно от своего. UPM dependencies — Packages; при asset-import зависимости не смешивать с Assets/Game.

## Сборки (asmdef созданы, обязательны для нового кода)

DreamDuelArena.Gameplay — компоненты/системы/state с зависимостью от Unity, без SDK и UI. DreamDuelArena.Network.FishNet зависит от Gameplay и SDK. DreamDuelArena.Application задаёт сценарии/контракты; DreamDuelArena.Infrastructure их реализует. DreamDuelArena.Presentation зависит от Gameplay/Application и UI-библиотек. DreamDuelArena.Server — серверные обязанности. DreamDuelArena.Loop — прикладные контракты фаз и dispatcher; NetworkTickBridge находится в Network/FishNet и реализует контракт Loop, не создавая цикл зависимостей. DreamDuelArena.Bootstrap собирает всё нужное для режима. Editor/Tests — отдельные сборки.

При изменении asmdef диаграмма должна оставаться ацикличной. Все новые C# файлы должны принадлежать явной сборке; autoReferenced выключен у своего кода. Не создавать пустые ссылки на ещё не установленные пакеты. Для структур State не вводить отдельную сборку до реальной необходимости; их ограничения сохраняются организационно.

Дополнительно: Assets/Plugins/Demigiant/DOTween — неизменённый vendor; Assets/Scenes/SampleScene.unity и Assets/Settings — официальный URP starter. Встроенные исходники Packages — third-party, не редактировать ради gameplay. При появлении Bootstrap SampleScene остаётся reference, а build entry заменяется явно.

## Что хранится вне исходников

Library, Temp, Logs, Obj, UserSettings, Builds, реальные credentials и локальные saves не коммитятся. Docker volume не хранится в git. Подходящие .meta, сцены/prefabs, input actions, asmdef и lock-файлы после импорта коммитятся. Текущие Logs/Temp могут остаться от неудачного запуска редактора и игнорируются.
