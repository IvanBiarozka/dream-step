# Dream Duel Arena — инструкции агенту

Корень этого проекта — каталог с этим файлом. Соседние PetProjects не входят в задачу.

## Контекст по задаче

- Перед runtime-изменениями прочитай [архитектуру](docs/architecture.md): компоненты MonoBehaviour хранят состояние/ссылки, C# системы выполняют поведение.
- Для размещения файла/новой подсистемы используй [карту проекта](docs/project-structure.md).
- Для изменения механик сверяй [GDD](docs/GDD.md); QUESTIONNAIRE — архив, а не текущие правила.
- Для settings, профиля, результатов, БД или Docker прочитай [сохранения](docs/persistence.md).
- Для сборок плеера и сервера, Docker и хостинга — [эксплуатация](docs/operations.md); сборки запускай через `Tools/build.sh`.
- Для начала работы выполни [workflow](docs/agents/workflow.md); до отчёта проверь [verification](docs/agents/verification.md).
- Любой C# пиши и правь по [стилю кода](docs/code-style.md): явные типы без `var`, одна инструкция на строку, тело `if` на новой строке, порядок членов, без лямбд-обработчиков. Эталон — `PlayerInputComponent.cs`.

- Для установки/версий прочитай [dependencies](docs/dependencies.md); для реализации — [поэтапный план](docs/superpowers/plans/2026-10-29-dream-duel-arena.md).

## Обязательные границы

- Весь собственный C# код игры, Editor и тестов принадлежит явному `.asmdef`; используем ацикличные зависимости и `autoReferenced: false`. Runtime не зависит от Editor/Tests. Не оставляй игровые классы в Assembly-CSharp.

- AppLifetimeScope → один AppEntryPoint; только он реализует прикладной ITickable. У своих компонентов нет Update/FixedUpdate/LateUpdate. Сетевой tick/replay приходит через один bridge SDK, не дублируется frame loop.
- Весь влияющий на replay gameplay state явно включён в snapshot. Presentation и запись статистики отделены от повторной симуляции.
- Только бесплатные зависимости; Fish-Net Public выбран для текущей подготовки и добавлен как embedded package. Первый Unity import/compile подтверждён; версии и ограничения — в docs/dependencies.md. Новые библиотеки добавляй лишь в рамках задачи, фиксируй версию/лицензию.
- Сохраняй Unity .meta при перемещении assets. Версии и установленные API проверяй в Packages, состояние реализации — в файлах; документация не доказательство работающего кода.

Базовая проверка из корня: `python3 Tools/check_project.py`. Она проверяет docs/структуру и ограниченные source guards, не заменяет Unity import, compile, тесты или профилирование.
