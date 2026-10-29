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

Unity batch commands добавляются после установки пакетов и реальных test assemblies/build entry methods. Сейчас нет собственной Bootstrap-сцены и build entry; не придумывать успешные проверки.

Известное ограничение среды: предыдущий batch запуск 6000.5.0f1 остановился на EPERM сокета Package Manager. При повторении указать фактическую ошибку и какие проверки всё же выполнены.

## Проверки T01/T02 без запуска Unity

Из корня: `python3 Tools/verify_t01_t02.py`. Требуются .NET SDK с net9 targeting pack и установленный Unity 6000.5.0f1; путь можно передать `--unity-contents`. Restore использует пустой локальный source (NuGet-зависимостей нет), компилятор запускается без build-server IPC.

Portable runner исполняет те же обычные NUnit EditMode тесты lifecycle/loop с исходниками UniTask по правилам его NetCore-сборки. Он не запускает Unity callbacks, сценовые тесты или PlayerLoop. Проверочная UnityCompile сборка компилирует C# против настоящих Unity DLL и исходников VContainer/UniTask/DOTween.Modules; это API/type check, не Unity build pipeline и не отдельная компиляция каждого asmdef. Vendor warnings отмечены в dependencies.md.

PlayMode BootstrapTests проверяют повторную загрузку Bootstrap и реальную иерархию DI/scopes. После успешного Unity import выполнить EditMode и PlayMode через Test Runner или batch команду из плана, проверив XML. SampleScene проверяется отдельно визуально. Пока обе PlayMode проверки не выполнены, полный статус T01/T02 остаётся открытым.
