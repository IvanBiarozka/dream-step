# Dream Duel Arena — зависимости и статус установки

Дата: 2026-10-30. Только бесплатные библиотеки и ассеты. **Файлы прямых зависимостей установлены в проект; успешный Unity import/compile пока не подтверждён.** Эти статусы различаются намеренно.

## Редактор и создание проекта

- На устройстве установлены 2022.3.62f1 и **6000.5.0f1**; выбран Unity 6 **6000.5.0f1**.
- Настройки/сцена/URP assets взяты из официального встроенного шаблона `com.unity.template.3d-cross-platform-17.0.14.tgz` этого редактора. Ссылки rendering assets сохранены.
- `productName: Dream Duel Arena`, `companyName: IvanBiarozka`, `activeInputHandler: 1` (New Input System).
- Собственная Bootstrap-сцена ещё не создана; есть официальная `Assets/Scenes/SampleScene.unity`. Это стартовый Unity-проект, не реализованный игровой прототип.

## Установленные embedded packages и vendor files

| Библиотека | Версия | Путь | Файлы | Import/compile |
|---|---|---|---|---|
| VContainer | 1.19.0 | Packages/jp.hadashikick.vcontainer | 🟢 Добавлены | 🟠 Не подтверждён |
| UniTask | 2.5.11 | Packages/com.cysharp.unitask | 🟢 Добавлены | 🟠 Не подтверждён |
| Fish-Net Public | 4.7.2 | Packages/com.firstgeargames.fishnet | 🟢 Добавлены | 🟠 Не подтверждён |
| Addressables | 2.7.6 | Packages/com.unity.addressables | 🟢 Добавлены | 🟠 Не подтверждён |
| Input System | 1.14.2 | Packages/com.unity.inputsystem | 🟢 Добавлены | 🟠 Не подтверждён |
| Scriptable Build Pipeline | 2.5.0 | Packages/com.unity.scriptablebuildpipeline | 🟢 Добавлены | 🟠 Не подтверждён |
| Profiling Core | 1.0.2 | Packages/com.unity.profiling.core | 🟢 Добавлены | 🟠 Не подтверждён |
| Newtonsoft JSON | 3.2.1 | Packages/com.unity.nuget.newtonsoft-json | 🟢 Добавлены | 🟠 Не подтверждён |
| DOTween free | 1.3.045 | Assets/Plugins/Demigiant/DOTween | 🟢 Добавлены | 🟠 Setup/compile не проверен |

Embedded packages распознаются UPM по package.json, отдельная Git dependency в manifest для них не нужна. Их исходники/лицензионные файлы хранятся в репозитории. Выбрано, чтобы загрузка git-пакетов не была скрытой зависимостью первого открытия. Это компромисс: репозиторий больше; обновления vendor делаются явно заменой версии, а не gameplay-правками.

Происхождение, версии и контрольные суммы содержимого: `Tools/dependency-provenance.json`. VContainer/UniTask/Fish-Net/DOTween скачаны с официальных сайтов/репозиториев через браузер. Addressables/Input System/SBP — из Unity Registry; Profiling Core/Newtonsoft — из существующего локального кеша Unity. Версия каждого package.json проверена.

Источники релизов: [VContainer](https://github.com/hadashiA/VContainer/releases/tag/1.19.0), [UniTask](https://github.com/Cysharp/UniTask/releases/tag/2.5.11), [Fish-Net](https://github.com/FirstGearGames/FishNet/tree/4.7.2), [DOTween](https://dotween.demigiant.com/download.php). Fish-Net имеет собственную [лицензию](https://github.com/FirstGearGames/FishNet/blob/main/LICENSE.md), не MIT; Pro исключён.

## Пакеты редактора и транзитивные зависимости

Manifest закрепляет URP **17.5.0**, uGUI **2.5.0**, Unity Test Framework **1.7.0** и необходимые Unity modules. Эти версии найдены в BuiltInPackages установленного редактора. Все транзитивные зависимости должен окончательно разрешить UPM; наличие BuiltInPackages/локального кеша не доказывает успешное разрешение.

В частности, render/test dependency graph включает Burst, Mono.Cecil, Searcher и Performance Testing. Они не являются выбранным ECS/gameplay стеком: приходят с инфраструктурой Unity. Не копировать platform-specific binaries из чужого проекта в исходники ради фиктивного offline success.

`Packages/packages-lock.json` ещё не создан успешно работающим UPM. Его не подменяем вручную. После разрешения зависимостей он должен быть сохранён в git вместе с правильными .meta.

## Фактические блокеры

1. Shell DNS не разрешает github.com; прямой `git clone` с GitHub завершился ошибкой. Новый `dream-duel-arena` клонирован из чистого локального `dream-step` на commit `58df1ac`, origin переключён на исходный `https://github.com/IvanBiarozka/dream-step.git`. Актуальность относительно текущего remote HEAD не проверена.
2. Batch-запуск 6000.5.0f1 для импорта остановился на `listen EPERM: operation not permitted /tmp/Unity-Upm-8435.sock`, затем timeout соединения с UPM. Процесс завершён без подтверждения импорта. Это ограничение исполнения, а не установленная ошибка игрового кода.
3. Unity Hub UI через доступное управление не позволил добавить проект (coordinate action вернул noWindowsAvailable). Изменения настроек безопасности системы не выполнялись.

## Завершение проверки установки

1. Через Unity Hub Add project from disk выбрать корень dream-duel-arena и открыть 6000.5.0f1 вне ограниченной batch-среды.
2. Дождаться UPM/asset import; проверить Packages и Console, сохранить lock-файл и сгенерированные .meta.
3. Выполнить официальный DOTween Utility Panel setup. До UniTask/DOTween интеграции проверить нужны ли asmdef/define выбранной интеграции; сам UI tween не требует её автоматически.
4. Открыть SampleScene, проверить отсутствие compile errors и розовых материалов; затем выполнить T01 плана.
5. При необходимости исправить конкретный конфликт версии по фактическому сообщению UPM, не объявляя весь стек совместимым заранее.

R3, ProBuilder, KCC, backend frameworks и БД пока не добавлены: это необязательные/неутверждённые инструменты, не необходимые зависимости текущего scaffold.

## T01/T02: assembly configuration (2026-10-30)

Созданы 13 собственных asmdef с autoReferenced=false: Loop, Gameplay, Application, Infrastructure, Presentation, Network.FishNet, Server, Diagnostics, Bootstrap, Editor и EditMode/PlayMode/Network Tests. DOTween.Modules ссылается на UnityEngine.UI; DLL DOTween остаётся исходной.

В embedded VContainer.asmdef убрана опциональная ссылка/define Unity.Entities: DOTS не используется. Unity.Collections 6.5.0 добавлена явно в manifest, поскольку FreeList использует её Unsafe API в Unity. Version define com.cysharp.unitask → VCONTAINER_UNITASK_INTEGRATION сохранён. Patch и исходный/текущий hashes записаны в dependency-provenance.json.

Проверены C# типы против DLL установленного 6000.5.0f1, исполнены 9 portable behavior tests с реальным исходным UniTask и NUnit. Type-check компилирует объединённую проверочную сборку, поэтому не заменяет Unity asmdef compilation; связи asmdef дополнительно проверяются инструментом. В проверочной сборке есть 6 warnings в vendor UniTask/VContainer, без ошибок и без предупреждений собственного кода.

Unity import, DOTween Utility setup, внешний вид сцен, PlayMode и фактический UPM lock остаются непроверенными: повторный batch запуск 2026-10-30 воспроизвёл EPERM локального сокета. Не отмечать эти проверки как пройденные.
