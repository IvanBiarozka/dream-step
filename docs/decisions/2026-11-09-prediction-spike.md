# T07a: prediction Fish-Net Public на капсуле

Статус: **принято 2026-11-09 как рабочий базовый вариант; запасной вариант не включаем.** Ограничения и неснятые вопросы — ниже.

## Что проверяли

Минимальная сцена `Scenes/Spike.unity`: сервер и два клиента — три отдельных процесса macOS development player (`Tools/run_spike.sh`), localhost, Tugboat, 30 тиков/с. Капсула двигается по команде из `PlayerInputFrame` (`SpikeMotor`: позиция, скорость, yaw, таймеры dash/cooldown), без Rigidbody и без NetworkTransform; состояние — ручной snapshot в `SpikeReconcileData`. Клиенты — боты с детерминированным вводом (круг, прыжок каждые 120 тиков, dash каждые 200). Задержка и потери — встроенный `LatencySimulator` Fish-Net у клиентов. Сырые отчёты: `docs/decisions/spike-reports/`.

## Результаты

| Прогон | RTT (измеренный) | Reconcile | Ошибка предсказания: средняя / максимальная | Выше 0.01 м |
|---|---|---|---|---|
| latency 50 мс, loss 0.5% | 69–77 мс средний, 100 макс | 1184–1186 из ~1190 тиков | 0.0001–0.0002 м / 0.07–0.20 м | 1 на клиента |
| latency 70 мс, loss 1% | 112–123 мс средний, 133 макс | 1486 из ~1490 тиков | 0.0000 м / 0.0000 м | 0 |

Ошибка — расстояние между собственным предсказанным состоянием владельца на тике T и состоянием сервера на тике T (ring-история 128 тиков). Редкие отклонения 0.07–0.20 м в первом прогоне — единичные события на потере пакета; во втором прогоне отклонений не было. Три reconcile на клиента пришлись на тики без истории (старт).

## Порядок событий в кадре (клиент)

Замер сделан `SpikeProbe` плюс временным `ITickable` в spike-scope. Скоуп с `ITickable` удалён из репозитория, потому что проект допускает единственный `ITickable` (AppEntryPoint); повторить замер можно, временно добавив такой probe.

`InputSystem.onAfterUpdate` → `ITickable.Tick` (VContainer) → `TimeManager.OnUpdate` → `OnPreTick` → `OnTick` → `OnPostTick` → `TimeManager.OnLateUpdate`. Тиков в кадре 0 или 1 при высоком FPS (до 3 в одном кадре при просадке).

Следствия:
- Input callbacks всегда срабатывают раньше тика того же кадра, поэтому `InputBuffer.Consume(tick, epoch)` в `OnTick` видит всё нажатое к этому кадру; **лишнего кадра задержки на вводе нет**.
- `AppLoop` (ITickable) выполняется раньше сетевого тика того же кадра: кадровые системы видят состояние предыдущего тика. Новые данные тика они получают в следующем кадре; презентация не должна считать, что состояние текущего тика уже применено.
- До трёх тиков в одном кадре подтверждают: Consume вызывается один раз на тик, а не на кадр, как требует T03.

## Что оказалось обязательным

- На `NetworkObject` должен быть включён **Enable Prediction** (`_enablePrediction`) и state forwarding. Без этого соединение и спавн работают, но replicate/reconcile между процессами не ходят (владелец получал 0 reconcile). Генератор prefab (`SpikeTools.CreateSpikeScene`) выставляет это явно.
- Prediction-методы (`[Replicate]`, `[Reconcile]`) живут в `TickNetworkBehaviour`; `Consume` из `InputBuffer` вызывается в `TimeManager_OnTick` владельца. Логика `MatchTickPipeline` в T07 должна вызываться из этого же сетевого тика, а не из `Update`/`ITickable`.
- `IsOwner` нельзя использовать в `OnStartNetwork` (ошибка компиляции FN0007 от Fish-Net codegen); использовать `Owner.IsLocalClient`.
- Latency simulator работает только в Editor и development builds.

## Не проверено

- **Живая клавиатура/мышь по сети.** Боты обходят `InputBuffer`; путь «PlayerInputComponent → Consume → Replicate» в сетевом процессе проверен только компиляцией и PlayMode тестами без сети. Нужен ручной прогон клиента (Spike.unity без `-spike-bot`).
- **Linux dedicated server.** В установленном Unity нет модулей Linux и Dedicated Server (есть только MacStandaloneSupport, Android, iOS), поэтому сборка не выполнена; `SpikeTools.BuildLinuxServer` готов, но не запускался. Для закрытия остатка T02 нужно поставить модули «Linux Dedicated Server Build Support» в Unity Hub. Серверная роль проверена как headless macOS player (`-batchmode -nographics -spike-role server`).
- **Столкновения, стены, физика.** Мотор — плоская земля. Prediction с коллайдерами и бегом по стенам — предмет T04/T05.
- **Remote-вид другого игрока.** Remote-капсулы симулируются по реплицированным командам; их визуальное расхождение с владельцем и интерполяция не измерялись (T12a/T07b).
- Один хост, localhost: реальные сети и джиттер не проверены; потери и задержка — симулятор.

## Решение

Fish-Net Public prediction подходит для нашей модели (ручной snapshot, ввод `PlayerInputFrame`, один `Consume` на тик). Начинаем T04 на этом стеке. Если на T04 с реальными коллайдерами reconcile перестанет сходиться, пересмотреть по разделу рисков плана (запасной вариант — собственный prediction поверх Fish-Net transport), а не заранее.
