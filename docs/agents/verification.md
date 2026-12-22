# Проверка изменений

## Текущая доступная проверка

Из корня dream-duel-arena: `python3 Tools/check_project.py`.

Проверяет существование основных документов/папок, локальные Markdown-ссылки, JSON manifest, наличие версии Unity и простые правила исходников. Source guards эвристические, не C# parser. Есть собственный bootstrap/runtime-код, сцены и тесты. Инструмент проверяет владение C# через asmdef, ссылки и отсутствие циклов; Unity execution проверяется отдельно.

## При появлении реализации

- Docs/папки: базовая проверка и соответствие фактической структуре.
- Runtime/пакеты: импорт и компиляция в версии из ProjectVersion.txt; фиксированные версии/lock-файл. Выборочная проверка изменённых сцен/prefabs в редакторе.
- Movement/combat: EditMode правила и snapshot round-trip, PlayMode physics, затем два клиента + dedicated server для reconciliation. Изменение tick wiring требует проверки фактического порядка ввода, движения всех игроков, боя и replay.
- UI/Addressables/DI: войти/выйти из сессии и повторить; отменить загрузку; проверить освобождение handles, subscriptions и отсутствие второго AppEntryPoint.
- Persistence: migrations, повреждённый локальный файл, повтор/перестановка результатов, сбой до/после DB commit, восстановление outbox. При появлении БД проверить backup/restore.
- Performance: профилирование player/server builds с размеченными сценариями; указать железо и конфигурацию. Не подменять измерение обещанием 0 GC или 120 FPS.

Bootstrap и test assemblies созданы; отдельного build entry пока нет. Результаты Editor Test Runner и batch execution различать.

Известное ограничение среды: предыдущий batch запуск 6000.5.0f1 остановился на EPERM сокета Package Manager. При повторении указать фактическую ошибку и какие проверки всё же выполнены.

## Проверки T01/T02 без запуска Unity

Из корня: `python3 Tools/verify_t01_t02.py`. Требуются .NET SDK с net9 targeting pack и установленный Unity 6000.5.0f1; путь можно передать `--unity-contents`. Restore использует пустой локальный source (NuGet-зависимостей нет), компилятор запускается без build-server IPC.

Асинхронные тесты пишутся на UniTask: `[UnityTest] IEnumerator X() => UniTask.ToCoroutine(async () => ...)`, без `System.Threading.Tasks.Task` (для portable runner `Tools/PortableTests/UnityTestShim.cs` подставляет `UnityTest` и `ToCoroutine`). Portable runner исполняет те же NUnit EditMode тесты lifecycle/loop с исходниками UniTask по правилам его NetCore-сборки. Он не запускает Unity callbacks, сценовые тесты или PlayerLoop. Проверочная UnityCompile сборка компилирует C# против настоящих Unity DLL и исходников VContainer/UniTask/DOTween.Modules; это API/type check, не Unity build pipeline и не отдельная компиляция каждого asmdef. Vendor warnings отмечены в dependencies.md.

PlayMode BootstrapTests проверяют повторную загрузку Bootstrap и реальную иерархию DI/scopes. Unity import выполнен; EditMode и PlayMode запускать через Test Runner с Export Results в XML или batch команду из плана. SampleScene проверяется отдельно визуально. Актуальный результат ниже; standalone/server build проверяется отдельно.


## Реальная проверка 2026-10-31

Unity 6000.5.0f1 открыт через Hub, зависимости разрешены UPM. После обновления несовместимых пакетов C# compilation завершилась; исправлен повторный RegisterInstance(this) в AppLifetimeScope, поскольку LifetimeScope регистрирует себя сам.

- **EditMode: 9 passed, 0 failed** — `Logs/EditMode-results.xml`.
- **PlayMode: 4 passed, 0 failed** — `Logs/PlayMode-results.xml`: один root после двух загрузок Bootstrap, отмена и unregister session/match, серверная ветка AppEntryPoint без Menu, освобождение Menu при отмене незавершённой загрузки.
- `python3 Tools/verify_t01_t02.py`: portable tests и type-check проверяются дополнительно; это не замена двух Unity XML.
- DOTween Utility Setup/Apply и Create ASMDEF выполнены. После генерации восстановлены явная UI ссылка и autoReferenced=false.
- SampleScene открыта визуально: стандартное небо URP, Console без ошибок. Сцена содержит камеру/свет/volume без игровых mesh, поэтому это ограниченный render smoke, не проверка будущих игровых материалов.
- Play из SampleScene действительно переключается на Bootstrap и загружает Menu; выход возвращает исходную сцену. Menu пока пустая и не содержит камеры/UI: «No cameras rendering» при таком запуске ожидаем до T16.

Результат 2026-12-22 (T12, политика задержки меча): EditMode 272/272, PlayMode 95/95; `run_spike.sh 37 0.01 60` PASS; `run_t07d.sh duel` — без повторного урона и ударов между раундами; `Tools/run_lag_baseline.sh` с политикой — таблица в docs/decisions/lag-policy.md (базовая линия: `LAG_SERVER_ARGS="-lag-policy current"`). Результат 2026-12-22 (T12a, интерполяция и baseline): EditMode 261/261, PlayMode 95/95; `run_spike.sh 37 0.01 60` PASS; `run_t07d.sh duel` с реваншем; `Tools/run_lag_baseline.sh` — таблица в docs/decisions/lag-baseline.md (около 10 минут на 7 профилей). Результат 2026-12-22 (после настроек, паузы и камеры): EditMode 252/252, PlayMode 95/95; `run_game.sh` — меню → матч → результаты → меню, отказы «сервер занят» / «не удалось подключиться», человек-клиент переключает управление; `run_spike.sh 37 0.01 60` PASS; `run_t07d.sh duel` с реваншем. Меню, пауза и настройки глазами не проверялись. Результат 2026-12-22 (после меню и подключения): EditMode 243/243, PlayMode 93/93; `Tools/run_game.sh` (нужны `SpikeTools.BuildMacPlayer` и `MenuTools.BuildMacGame`) — меню → матч → результаты → меню, отказ «сервер занят», «не удалось подключиться»; `run_t07d.sh duel` с реваншем без изменений. Результат 2026-12-22 (после результатов и реванша): EditMode 228/228, PlayMode 93/93; `run_t07d.sh duel` — экран результатов и реванш до нового матча, `freeze-long` — техпобеда/техпоражение на экране результатов. Результат 2026-12-22 (после игрового HUD): EditMode 218/218, PlayMode 93/93; `run_spike.sh 37 0.01 60` PASS дважды (локальные состояния reconcile выключены); `run_t07d.sh duel` и `freeze-long` — журналы `[Hud]` клиентов показывают верные счёт, баннеры и запас; HUD глазами не проверялся. Результат 2026-12-22 (после T11, матч): EditMode 198/198, PlayMode 93/93; `run_spike.sh 37 0.01 60` PASS (сервер с `-spike-free-play`); `run_t07d.sh duel` — матч до 3 побед (3:2, `Finished reason=Completed`), `run_t07d.sh freeze-long` — техпоражение завершает матч (`Forfeit`); экрана результата нет. Результат 2026-12-22 (после T10, подбор): EditMode 179/179, PlayMode 93/93, `run_spike.sh 37 0.01 60` PASS, `run_t07d.sh duel` дважды — частичный подбор сюрикенов, аптечки до потолка, клиенты видят те же остатки, что и сервер; предметы глазами не проверялись. Результат 2026-12-22 (после T09, сюрикены): EditMode 165/165, PlayMode 93/93, `run_spike.sh 37 0.01 60` PASS, `run_t07d.sh duel` — два сюрикена в блок, один попал на 10, исключений нет; полёт вида глазами не проверялся. Результат 2026-12-22 (после HUD здоровья): EditMode 150/150, PlayMode 85/85, `run_spike.sh` PASS и `run_t07d.sh duel` без исключений со сценой, в которой есть Canvas; HUD визуально не проверялся (клиент с окном не запустился). Результат после T08: EditMode 139/139, PlayMode 85/85; `run_spike.sh 37 0.01 60` PASS, `run_t07d.sh duel` — блок, попадания и смерть по сети (см. план T08). Результат после T07d: EditMode 105/105, PlayMode 81/81; сетевой прогон `Tools/run_spike.sh 37 0.01 60` + `Tools/check_prediction.py` — PASS (handshake, валидатор и watchdog включены, 0 отклонённых кадров); отказные сценарии `Tools/run_t07d.sh freeze-short|freeze-long|third-client|hostile` дают ожидаемые журналы (см. план T07d). Предыдущий результат (T07): EditMode 63/63, PlayMode 81/81, `run_spike.sh 50 0.01 60` PASS. После изменения .cs перед запуском тестов выполните команду `refresh` и дождитесь компиляции, иначе файл результатов окажется от прошлой сборки. Повторить тесты: **Tools → Dream Duel Arena → Run EditMode Tests / Run PlayMode Tests** или записать `run-editmode` / `run-playmode` в `Temp/dda-command.txt` (Editor/EditorCommands.cs выполняет только фиксированный список команд). Команды фильтруют собственную тестовую сборку и экспортируют XML в Logs. На время test run принудительная Bootstrap start scene отключена, после завершения восстановлена; SessionState сохраняет это правило через domain reload. Можно пользоваться и стандартным Test Runner.

Ограничение T02: серверная ветка проверена внутри настоящего Unity PlayerLoop, но отдельный процесс со стартовым аргументом --server / dedicated server build ещё не запускался. Сетевая готовность, соединение и prediction сюда не входят (T07). Fresh import из чистого checkout и standalone build ещё не выполнялись.
