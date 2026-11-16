# Dream Duel Arena

Быстрый сетевой экшен от первого лица для дуэлей 1v1 на Unity 6. Референс движения — Ghostrunner: бег по стенам, подкаты, прыжки/отскоки и рывок без неуязвимости. Бой строится на мече, направленном блоке и ограниченном запасе сюрикенов; ресурсы на карте конечны.

Матч идёт до трёх побед. После 90 секунд раунда активируется точка захвата. Первая версия ориентирована на ПК с клавиатурой/мышью, две компактные карты на примитивах, комнаты по коду и случайный подбор.

## Текущее состояние

Проект находится в клоне `https://github.com/IvanBiarozka/dream-step.git`, локальный каталог — `dream-duel-arena`. Из-за DNS-ограничения создан клон существующего локального checkout (58df1ac), origin сохранён; remote HEAD не сверялся. Предыдущие пути ArenaDuel и workspace docs сохранены совместимыми ссылками.

Выбран установленный **Unity 6000.5.0f1**. Добавлены официальный URP starter (SampleScene/Settings), игровые папки, GDD/архитектура, harness и план. Зависимости закреплены в manifest/UPM lock и embedded packages, DOTween — в Assets/Plugins. **Импорт и C# compilation подтверждены в обычном редакторе.** См. [статус установки](docs/dependencies.md).

Добавлены Bootstrap/Menu, AppEntryPoint, общий AppLoop, App/Session/Match scopes и обязательные asmdef. В Unity проходят 25 EditMode и 55 PlayMode тестов (2026-11-16); portable runner проверяет 19 из них без редактора. Капсульный мотор с прыжком, подкатом, рывком и бегом по стенам (T04–T05) и сетевой prototype prediction (T07a) есть; остальные механики и backend ещё не реализованы. Меню пока пустой placeholder. Отдельный запуск процесса --server и standalone build ещё не проверены.

## Технологии

| Назначение | Выбор |
|---|---|
| Движок / rendering | Unity 6000.5.0f1 / URP 17.5.0 |
| DI и lifecycle | VContainer 1.19.0 |
| Управление | Unity Input System 1.20.1 |
| Асинхронные операции/HTTP | UniTask 2.5.11 |
| Загрузка контента | Addressables 2.9.1 |
| UI-анимации | DOTween 1.3.045, бесплатная версия |
| Multiplayer | Fish-Net Public, upstream ref 4.7.3 (package metadata 4.7.2) |
| Сохранения | Локальный JSON; API (ASP.NET Core) + PostgreSQL + Docker Compose выбраны для серверной статистики (ещё не реализованы) |

Только бесплатные ассеты, фреймворки и плагины. Платные Fish-Net Pro-функции не входят в план. Публичный серверный хостинг — отдельный вопрос расходов.

## Архитектура

ECS-подобная композиция на GameObject/MonoBehaviour: сущность состоит из компонентов данных/ссылок (PlayerInputComponent, PlayerMoveComponent и др.), C# системы обрабатывают их в явном порядке. Unity Entities/DOTS не используется. Снимок состояния собирается из компонентов для восстановления и повторной симуляции.

Каждый модуль, Editor и тесты имеют явный asmdef с ацикличными ссылками. Одна Bootstrap-сцена и AppLifetimeScope создают единственный AppEntryPoint. Только он реализует прикладной VContainer ITickable и вызывает кадровые системы; у компонентов нет своих Update/FixedUpdate/LateUpdate.

Фиксированный network tick (целевые 60 Гц) и prediction/reconciliation принадлежат сетевому SDK и проходят через один bridge. Он не дублируется кадровым Tick. Внутренние циклы Unity/библиотек сохраняются. Сервер авторитетен; локальный клиент предсказывает своё движение, противник интерполируется, UI и эффекты отделены от replay. Предусмотрены ограниченные буферы, пулы и профилирование.

## Документация

- [План реализации с цветными приоритетами](docs/superpowers/plans/2026-10-29-dream-duel-arena.md).
- [Зависимости и статус импорта](docs/dependencies.md).
- [GDD](docs/GDD.md) — актуальные правила.
- [Архитектура](docs/architecture.md) — компоненты/системы, запуск, время и сеть.
- [Структура](docs/project-structure.md) — папки и места будущей реализации.
- [Сохранения](docs/persistence.md) — статистика, идентичность, API/БД и развёртывание.
- [Архив обсуждения](docs/QUESTIONNAIRE.md).
- [AGENTS.md](AGENTS.md) — стартовая точка ИИ-агента.

## Работа с проектом

Добавьте этот каталог через Unity Hub, используйте редактор из ProjectSettings/ProjectVersion.txt. Дождитесь импорта, проверьте Console/UPM и выполните DOTween setup по dependencies.md. Editor Play и первая сцена Build Settings настроены на Bootstrap. Тесты: Tools → Dream Duel Arena → Run EditMode Tests / Run PlayMode Tests; XML сохраняется в Logs. SampleScene остаётся reference шаблона.

Проверка документации/структуры из корня:

```sh
python3 Tools/check_project.py
```

Дополнительно: `python3 Tools/verify_t01_t02.py` запускает portable behavior tests и C# type-check с DLL Unity.

Эти проверки не заменяют Unity compile/import, PlayMode, gameplay/network tests и измерение производительности. Порядок последующей проверки описан в [verification](docs/agents/verification.md).
