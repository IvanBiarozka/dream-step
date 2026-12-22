# Dream Duel Arena — архитектура

Дата: 2026-10-30. Правила игры: [GDD](GDD.md). Расположение файлов: [project-structure.md](project-structure.md). Сохранения: [persistence.md](persistence.md).

Статус: MonoBehaviour-компоненты, единый вход и один прикладной ITickable заданы пользователем. Unity 6, VContainer, UniTask, Addressables, DOTween и Input System утверждены. Fish-Net Public выбран при подготовке проекта; зависимости разрешены UPM, первый импорт и C# compilation подтверждены в Unity 6000.5.0f1; см. [dependencies.md](dependencies.md). R3 необязателен. Только бесплатные ассеты и зависимости.

## 1. Единый подход: сущности, компоненты, системы

Используем ECS-подобную организацию на GameObjects/MonoBehaviour, без Unity Entities/DOTS:

- **Entity:** GameObject игрока с устойчивым EntityId и round epoch.
- **Component:** MonoBehaviour с сериализуемыми параметрами, ссылками и явным runtime-состоянием. Например PlayerInputComponent, PlayerMoveComponent, PlayerActionComponent, PlayerCombatComponent, PlayerViewComponent.
- **System:** обычный C# класс, обрабатывающий зарегистрированные компоненты: InputCollectSystem, PlayerMoveSystem, CombatSystem, PresentationSystem. Зависимости передаются VContainer; система не ищет сущности каждый кадр.
- **World/registry:** ограниченные коллекции сущностей/компонентов на время матча. Фабрика регистрирует объект после DI, при despawn снимает регистрацию. Глобальные изменяемые singleton-реестры не нужны.

Компоненты не содержат собственных Update/FixedUpdate/LateUpdate. Awake/OnEnable допустимы для локальной проверки/Unity binding, но не запускают игру и не определяют порядок систем. Минимальные сетевые оболочки наследуются от NetworkBehaviour по требованиям SDK; они также являются Unity-компонентами, а не вторым слоем gameplay-правил.

PlayerMoveComponent хранит данные; PlayerMoveSystem вызывает motor и меняет явное PlayerMoveState. Snapshot собирает значимые поля из компонентов в value-type PlayerSnapshot; restore выполняет обратное преобразование. Структуры состояния внутри MonoBehaviour не противоречат выбранному подходу и нужны для rewind/replay.

Не создаём самодельный универсальный ECS-фреймворк с reflection queries и archetypes. Для двух игроков достаточно типизированных списков/массивов и прямого доступа к компонентам. Компоненты отвечают за данные и Unity composition, системы — за порядок и поведение.

Для UI сохраняем тот же принцип: компоненты представления и системы/контроллеры обновления, без обязательного отдельного MVP/MVC-фреймворка. FSM используется локально для состояний Ground/Air/WallRun/Slide/Dash и фаз атаки/блока. Data-driven конфигурации ScriptableObject задают числа, а не добавляют второй архитектурный фундамент.

### Assembly Definitions — обязательное правило

Весь собственный код находится в явных asmdef: Loop, Gameplay, Application, Infrastructure, Presentation, Network.FishNet, Server, Diagnostics, Bootstrap, Editor и три test assemblies. Зависимости направленные и ацикличные; autoReferenced выключен у собственных сборок. Runtime не ссылается на Editor/Tests. Точные ссылки находятся в asmdef, карта — в project-structure.md. DLL DOTween подключается через отдельную DOTween.Modules.

## 2. Единственная точка входа

Bootstrap-сцена содержит один AppLifetimeScope. Она первая в клиентской и серверной конфигурациях сборки. AppLifetimeScope регистрирует один AppEntryPoint как entry point VContainer; он реализует IAsyncStartable и ITickable. Server/client mode выбирается параметром запуска, но стартовый путь одинаков.

Ожидаемый сценарий запуска:

1. AppLifetimeScope собирает DI-граф и AppEntryPoint.
2. AppEntryPoint.StartAsync один раз загружает настройки/локальную идентичность и выбирает режим запуска.
3. Клиент загружает меню; сервер — служебную сессию и readiness endpoint.
4. Подключение создаёт SessionScope; загрузка арены — MatchScope.
5. Только после успешной инициализации приложение переходит из Booting в Menu/ServerReady.

AppEntryPoint.Tick остаётся безопасным в Booting: выполняет только разрешённые фазой шаги. Ошибка загрузки переводит приложение в Failed и освобождает частично созданные ресурсы. Вторая Bootstrap-сцена не создаёт второй root. Открытие игровой сцены напрямую в Editor должно явно перенаправлять через Bootstrap, а не скрыто создавать альтернативную точку входа.

Scopes сессии и матча регистрируют сервисы, но не новые entry points. Они подключают/отключают группы систем к общему dispatcher. Владение объектами и CancellationToken явно соответствует scope; Dispose отменяет операции и освобождает подписки/handles.

VContainer поддерживает эти entry-point интерфейсы через PlayerLoop; [официальная документация](https://vcontainer.hadashikick.jp/integrations/entrypoint), [composition root](https://vcontainer.hadashikick.jp/getting-started/hello-world).

## 3. Один прикладной Update и сетевое время

**В собственном runtime-коде только AppEntryPoint реализует ITickable.** Он последовательно вызывает обычные методы систем через AppLoop; системы не регистрируются отдельными ITickable. Свои MonoBehaviour Update/FixedUpdate/LateUpdate и другие VContainer tick entry points не добавляем.

Начальная схема кадра:

1. Принять готовые async-команды из ограниченной очереди.
2. Собрать/зафиксировать доступный ввод Input System.
3. Выполнить разрешённую фазой логику приложения.
4. Обновить визуальную интерполяцию, локальную камеру и HUD.
5. Собрать ограниченную диагностику.

**ITickable.Tick — кадровый callback, не фиксированный сетевой тик.** Fish-Net TimeManager остаётся источником network ticks, синхронизации часов и replay. Мостом служит `PlayerNetworkAdapter` (TickNetworkBehaviour, по одному на игрока): его события TimeManager.OnTick и replicate/reconcile вызывают `MatchTickPipeline.StepPlayer`, единственное определение тика игрока (действия, затем мотор); офлайн-цикл вызывает тот же метод. Не запускаем тот же Step дополнительно из Tick/FixedUpdate. Номер тика не вычисляется из Time.deltaTime. Для network prediction время/порядок физики согласуются с TimeManager, а не со вторым автоматическим physics loop.

Это означает один наш frame-update dispatcher и один авторитетный источник simulation ticks. Внутренние callbacks Unity, Fish-Net, Input System, UniTask PlayerLoop и DOTween сохраняются. Требование буквально одного callback на весь движок со сторонними SDK невыполнимо без изменения библиотек; здесь оно применяется к коду игры. Ручное управление внутренним TimeManager не предполагается без документированного API выбранной версии.

Input System callbacks фиксируют edges и held state до network tick; frame-input pass выполняет нормализацию/контекст, но не является единственным способом поймать короткое нажатие. Порядок ITickable и TimeManager нельзя предполагать: проверить интеграционным тестом, чтобы ввод не получал лишний кадр задержки. Mouse delta потребляется один раз. Начальное предложение — 60 Гц симуляции, рендер независимо.

## 4. Сетевая модель и выбор SDK

Dedicated server владеет истинным состоянием: перемещение, HP, блок, боеприпасы, подборы, счёт, исход раунда. Клиент отправляет ввод, локально предсказывает своего игрока, чужого интерполирует.

| SDK | Оценка для проекта |
|---|---|
| Fish-Net Public | Основная рекомендация: встроенный prediction/reconciliation, бесплатное использование в игре; собственная lag compensation при необходимости |
| Photon Fusion | Технически подходит для prediction, но сервисная модель и условия должны соответствовать ограничению бесплатных зависимостей; сейчас не выбираем |
| Netcode for GameObjects | Проверенная документация anticipation не предоставляет полный replay loop; дополнительные расходы на собственный prediction |
| Netcode for Entities | Prediction есть, но DOTS противоречит выбранной GameObject/MonoBehaviour-основе |
| Mirror | Проверенная страница prediction помечает реализацию experimental; дополнительный риск центральной механики |

[Fish-Net features](https://fish-networking.gitbook.io/docs/overview/readme/features), [replicate/reconcile](https://fish-networking.gitbook.io/docs/guides/features/prediction/creating-code/controlling-an-object), [TimeManager](https://fish-networking.gitbook.io/docs/fishnet-building-blocks/components/managers/time-manager), [NGO anticipation](https://docs-multiplayer.unity3d.com/netcode/2.1.1/advanced-topics/client-anticipation/), [Unity netcode overview](https://docs.unity.com/multiplayer/netcode/netcode), [Mirror prediction](https://mirror-networking.gitbook.io/docs/manual/general/client-side-prediction).

Fish-Net имеет собственную лицензию, не MIT: [лицензия](https://github.com/FirstGearGames/FishNet/blob/main/LICENSE.md). Collider rollback входит в Pro и исключён из плана. Нужные возможности бесплатной версии проверяются до фиксации релиза. Не обещаем сравнительного превосходства производительности без измерений.

Начальный транспорт — [Tugboat](https://fish-networking.gitbook.io/docs/fishnet-building-blocks/transports/tugboat). Используем буферы, время и replay SDK; не строим параллельную систему reconciliation и не добавляем второй NetworkTransform, управляющий тем же motor root.

## 5. Состояние, snapshot и безопасный replay

PlayerSnapshot включает позицию, скорость, yaw/pitch, grounded, wall contact/normal, locomotion state, размеры капсулы, dash/slide deadlines, jump buffer/coyote ticks, повторный контакт со стеной, block state, attack phase/ID/cooldown и состояние локально предсказываемых ресурсов. Snapshot компонентов собирается без GetComponents/reflection каждый тик.

MatchState содержит epoch, phase, счёт, deadlines, прогресс точки и остатки предметов. ProjectileState содержит ID, owner, epoch, spawn tick, позицию, скорость и lifetime. Компонентные ссылки и Unity instance IDs не отправляются как сетевой gameplay ID.

При reconcile SDK восстанавливает полный снимок соответствующего тика, затем повторяет непринятый ввод через те же системы. Все влияющие на результат поля восстанавливаются; несериализованное скрытое состояние запрещено. PhysX не гарантирует побитового совпадения между машинами, поэтому измеряем ошибки и сходимость.

FX отделены от replay и дедуплицируются по (epoch, actor, actionSequence, eventType). Предсказанный визуальный снаряд связывается с подтверждённым ID или удаляется при отказе. Финальный урон/смерть/подбор/результат подтверждает сервер. Итоговая статистика записывается только из подтверждённых серверных результатов, не из повторяемых клиентских событий.

Истории и очереди ограничены; ориентир 128 тиков для собственного диагностического буфера, параметры prediction задаются средствами SDK. При выходе за историю — resync. Новый раунд меняет epoch и инвалидирует старые команды/снаряды.

## 6. Явный порядок simulation tick

Один MatchTickPipeline координирует все сущности:

1. Принять и валидировать input по владельцу, tick, sequence, epoch; собрать команды обоих игроков.
2. Обновить action/locomotion state, затем переместить обоих игроков.
3. Рассчитать кандидаты ближнего урона и swept-движение снарядов.
4. Проверить блок и применить урон обоим; определить смерть/взаимную смерть.
5. Для живого раунда разрешить подборы, затем захват выжившими.
6. Определить исход/таймаут; переход фазы выполнить один раз.
7. Сохранить снимок, передать reconcile/state и подтверждённые события.

Порядок движения обоих игроков до боя обеспечивается bridge/coordinator на поддерживаемых фазах SDK и проверяется тестом, а не порядком Unity callbacks. Урон до захвата — GDD. Приоритет урона перед аптечкой и tie-break одновременного подбора — предложенные технические политики, подлежат тестовому закреплению.

Таймеры выражаются тиками, захват/убывание — целочисленным аккумулятором. UniTask.Delay и tween callbacks не определяют исход игры.

Held buttons отделены от edges. При потерянном пакете можно кратко повторять безопасные held значения; edges не повторяются, длительно отсутствующий ввод отпускает движение/блок. Sequence, server rate limits и dedup предотвращают лишние действия. Нельзя ускорять симуляцию исполнением неограниченного числа накопленных input клиента.

## 7. Motor и физические запросы

Рекомендация — кинематический capsule motor с явным состоянием: sweep, slide, ground/wall probes. Поддерживается ручной fixed step и restore/replay; готовый бесплатный KCC допустим после проверки лицензии и восстановления всего состояния.

- Dash и движение проверяют весь путь до следующей позиции; не телепортируются через тонкие стены.
- Подкат уменьшает коллайдер; вставание проверяет свободное пространство.
- Карты статические, без moving platforms/динамических props.
- Queries используют PhysicsScene и collision layers, исключают визуальную интерполированную модель из gameplay-геометрии.
- Результаты запросов переиспользуются; переполнение NonAlloc буфера обрабатывается явно.
- SyncTransforms централизован; не вызывается на каждый probe.
- Начальное предложение: игроки не толкают друг друга физически; это требует проверки ощущений сближения и не считается молча утверждённым правилом.

## 8. Бой и lag compensation

Удар: windup/active/recovery в тиках, ограниченные sweep/overlap queries, World occlusion и один урон на цель на attack ID. Анимация меча отображает фазу, но не назначает попадания. Блок проверяется по горизонтальному направлению ±60°, действует сверху и против сюрикена согласно GDD.

Сюрикены: серверное segment/capsule sweep между позициями тиков, выбор ближайшего препятствия/цели, блок удаляет снаряд без отражения. Spawn origin, ammo, rate, sequence и lifetime валидируются сервером.

Baseline — проверка текущего серверного тика. Затем сравнить с собственной ограниченной историей хитбоксов двух игроков: position/orientation, block/action state, alive и epoch. Ориентир окна 150 мс — эксперимент, не обещание одинаковой картины обоим клиентам. Проверять историческую позицию с текущим случайным блоком некорректно; temporal policy фиксируется отдельно.

Компенсация полёта запоздалого снаряда потребует исторических запросов вдоль догоняющей траектории, а не одного rewind при броске. Завершённый раунд ретроспективно не переоткрывается. Pro-код Fish-Net для этого не используется.

## 9. Представление

Simulation root и visual root разделены. Исправление применяется к симуляции сразу, небольшой render offset сглаживается отдельно. Камера/оружие не меняют gameplay root. DOTween используется только для UI/эффектов представления.

Удалённый игрок отображается с ограниченным interpolation buffer: ориентир 2–3 снимка с настройкой под jitter. Экстраполяция ограничена. Камера реагирует на мышь на frame rate, атака использует тиковой взгляд. PresentationSystem вызывается только из общего AppLoop, отдельного LateUpdate у камеры нет; порядок относительно SDK проверяется.

## 10. Сеть и сервисы

Realtime передаётся бинарным протоколом SDK: replicate/reconcile/state, ограниченная избыточность input и дедупликация edges. Reliable сообщения используются для готовности, фаз, загрузки; HP/ammo восстанавливаются из состояния, не только одноразовых RPC. Назначение каналов следует контракту версии SDK.

HTTPS control plane обслуживает комнаты по коду, случайную очередь, выдачу endpoint/admission token, профиль и статистику. Кода комнаты недостаточно для авторизации. Без регистрации пользователя возможна устойчивая anonymous identity, описанная в persistence.md.

Backend атомарно резервирует два слота, использует idempotency IDs/leases, проверяет отмену поиска и повтор запросов. Игровой сервер проверяет token, protocol/content/config hashes и сообщает авторитетный результат. Начально достаточно одного backend и статического пула server processes; стек принят: C# ASP.NET Core и PostgreSQL ([ADR](decisions/2026-11-07-backend-stack.md)).

Проверять числа на NaN/Infinity, диапазон Move/pitch, action rate, входной tick и epoch. Лимиты памяти/CPU обязательны. Авторитетный сервер снижает доверие к клиенту, но не является полной античит-системой.

## 11. Асинхронность и загрузки

UniTask используется для HTTP, ожидания callbacks подключения, загрузок, таймаутов и shutdown, а не для transport или тиков. Каждая операция принадлежит scope и CancellationToken; ошибки наблюдаются, подписки освобождаются. Async-продолжения ставят команды в очередь, не меняют HP/position посреди Step. Ожидание не переносит Unity physics в фон. [UniTask](https://github.com/Cysharp/UniTask).

Addressables: карта/config → scope/physics → прогрев пулов → Ready с hash → старт. Scene lifecycle координируется с network scene manager через один адаптер. Сервер получает collision/config assets, клиент дополнительно visual/audio/UI. Нужные gameplay prefabs регистрируются до спавна. Отмена ожидания не равна отмене underlying load; поздние handles также освобождаются. У каждого handle один владелец; пулы удерживают зависимости до выгрузки. [Addressables](https://docs.unity3d.com/Packages/com.unity.addressables@2.7/manual/MemoryManagement.html).

## 12. Производительность и тестирование

Бюджеты предварительные: 60 Гц симуляции; цель клиента 120 FPS на ещё не выбранном эталонном ПК; server match step p95 до 2 мс при 16,67 мс на тик; 0 B managed allocation в собственной симуляции после прогрева; сеть ориентировочно до 30 KiB/s на клиента в каждом направлении. Это не достигнутые показатели.

Измерять CPU/replay ticks, p95/p99, GC, RTT/jitter/loss, correction distance, input queue depth, missed deadlines, RSS процесса и трафик с overhead. Профилировать player/server builds, а не только Editor. Пулы, кэшированные ссылки, типизированные коллекции и явные capacity; LINQ/reflection/Resolve/GetComponent/строковый лог внутри тика не нужны. Один ITickable сам по себе не гарантирует ускорение.

Тесты: snapshot restore всех полей; запреты action states; edge/damage/FX dedup; block angle/сверху/сюрикен; dash против тонкой стены; подкат под потолком; ресурсы и epoch; одновременная смерть; урон до захвата; конкурентный подбор; идемпотентная запись результата и миграции save schema.

Network matrix: RTT 0/50/100/150 мс, jitter 0/10/30, loss 0/1/3%, burst-loss и обрыв. Не путать RTT с one-way delay. Тестировать с двумя отдельными клиентами и dedicated server. Сходимость после доставки ввода и остановки проверяется в заданном epsilon, без требования точного float equality.

Импорт и компиляция прямых библиотек в 6000.5.0f1 подтверждены. До кода мотора нужно проверить (T07a) нужные tick hooks, порядок ITickable/TimeManager, два клиента и Linux server build. DOTS/Jobs/Burst и сложный interest management добавлять только при доказанном bottleneck. Серверная сборка исключает UI/камеру/звук, но сохраняет physics/collision data.

## 13. Источники и ещё открытые технические решения

[VContainer lifetimes](https://vcontainer.hadashikick.jp/scoping/lifetime-overview), [DOTween](https://dotween.demigiant.com/documentation.php), [Input System](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/manual/index.html). R3 возможен только для UI/лобби и не утверждён; plain C# events достаточны для первого HUD.

Открыты: окончательный SDK/версии, motor implementation, lag-compensation policy, render pipeline, эталонный ПК, hosting и утверждение метрик центральных сохранений (backend стек принят в ADR). Механики GDD изменяются только по отдельному решению.

## 14. Реализация T01/T02 (2026-10-30)

Добавлены asmdef, AppEntryPoint/AppLoop, scopes, Bootstrap и placeholder Menu; build order начинается с Bootstrap. В Editor стартовая сцена назначается Bootstrap, batch test runner не перенастраивается. FrameSystemGroup снимает регистрации на Dispose, ScopeLifetime отменяет работу дочернего scope. SessionScopeHost.EndSession сначала закрывает матч.

Сейчас IAppStartup реализован через обычную additive-загрузку placeholder Menu; сервер переходит в локальный ServerReady, без запуска транспорта/readiness endpoint. Настройки/identity и реальный network readiness остаются T07/T15/T17. Addressables scene lifecycle — T13. Это временная реализация оговорённого startup seam, не завершённые меню/сервер. **Обновлено в T16 (2026-12-22):** клиентский IAppStartup запускает `ClientFlow` — меню грузится additive поверх Bootstrap, «Играть» выгружает меню и грузит арену (сейчас сцена Spike с собственным NetworkManager без DontDestroyOnLoad), конец сессии выгружает арену и возвращает меню с причиной. Арена пока работает на своём Fish-Net цикле, без SessionScope/MatchScope; их подключение — вместе с Addressables (T13).

Логика lifecycle проверяется EditMode-тестами, которые также запускаются portable runner с реальным UniTask без Unity PlayerLoop. PlayMode BootstrapTests выполнены в Unity (см. verification.md). Остаётся отдельный запуск процесса --server и standalone build.

## 15. Реализация T03 (2026-11-07)

InputBuffer (Gameplay/Player/Input) — чистый C# без Unity: callbacks Input System защёлкивают состояние в любой момент, Consume(tick, epoch) один раз за tick выдаёт PlayerInputFrame. Press даёт ограниченную очередь (MaxQueuedPresses = 2, по одному edge на tick), release — защёлку, look delta обнуляется после чтения, non-finite ввод игнорируется, move ограничен единичной длиной. InputContext.Disabled отбрасывает edges и выдаёт нейтральные команды; смена контекста применяется в одной точке кадра (InputCollectSystem.TickFrame или Consume). При возврате в Gameplay удерживаемые клавиши остаются Held без ложного edge: action map включается раньше буфера.

PlayerInputComponent хранит буфер и привязки клона InputActionAsset; Update нет. Удалённые игроки не трогают Input System. PlayerRegistry — ограниченный (2) типизированный список с одним локальным игроком; PlayerEntityFactory спавнит, кеширует ссылки и снимает регистрацию при Dispose. Всё это регистрируется в MatchLifetimeScope, InputCollectSystem добавляется в FrameSystemGroup. Вызов Consume из network tick появится в T07, повторный replay использует сохранённые frames и не вызывает Consume.

В Unity 6.5 есть UnityEngine.EntityId: в файлах, подключающих UnityEngine, наш EntityId задаётся using-алиасом.

