# Dream Duel Arena — зависимости и статус установки

Дата: 2026-10-31. Только бесплатные библиотеки и ассеты. Проект открыт в Unity **6000.5.0f1** (88b47c5e7076); UPM разрешил зависимости и создал настоящий `Packages/packages-lock.json`. Runtime и test assemblies скомпилированы редактором. Итоги сценовых проверок — в [verification.md](agents/verification.md).

## Редактор и проект

- Установлены 2022.3.62f1 и 6000.5.0f1; используем второй.
- URP settings и SampleScene взяты из официального шаблона `com.unity.template.3d-cross-platform-17.0.14.tgz` установленного редактора.
- `productName: Dream Duel Arena`, `companyName: IvanBiarozka`, `activeInputHandler: 1` (New Input System).
- Собственные Bootstrap и Menu находятся в `Assets/Game/Scenes`; Bootstrap первый в Build Settings. Menu пока пустая сцена, игрового прототипа нет.

## Закреплённые зависимости

| Библиотека | Версия / ref | Размещение | Лицензия |
|---|---|---|---|
| VContainer | 1.19.0 | embedded `Packages/jp.hadashikick.vcontainer` | MIT |
| UniTask | 2.5.11 | embedded `Packages/com.cysharp.unitask` | MIT |
| Fish-Net Public | upstream ref **4.7.3**; package.json всё ещё **4.7.2** | embedded `Packages/com.firstgeargames.fishnet` | собственная бесплатная лицензия Fish-Net; Pro исключён |
| Addressables | 2.9.1 | Unity Registry, manifest + lock | Unity Companion License |
| Input System | 1.20.1 | Unity Registry, manifest + lock | Unity Companion License |
| Scriptable Build Pipeline | 2.6.2 | Unity Registry, manifest + lock | Unity Companion License |
| Profiling Core | 1.0.2 | Unity Registry, manifest + lock | Unity Companion License |
| Newtonsoft JSON | 3.2.1 | embedded `Packages/com.unity.nuget.newtonsoft-json` | лицензии Unity wrapper / Newtonsoft MIT в пакете |
| DOTween Free | 1.3.045 | `Assets/Plugins/Demigiant/DOTween` | собственная бесплатная лицензия Demigiant |
| Linux toolchain для macOS arm64 (`com.unity.toolchain.macos-arm64-linux`) | 1.1.1 | Unity Registry, manifest + lock | Unity Companion License (код) / Unity Package Runtime Distribution License (библиотеки) |
| Linux sysroot ARM64 (`com.unity.sdk.linux-arm64`) | 1.1.1 | Unity Registry, manifest + lock | то же; внутри — сторонние библиотеки со своими лицензиями (Third Party Notices в пакете) |
| Linux sysroot x86_64 (`com.unity.sdk.linux-x86_64`) | 1.1.1 | Unity Registry, manifest + lock | то же |
| Linux toolchain для Linux x86_64 (`com.unity.toolchain.linux-x86_64-linux`) | 1.1.1 | Unity Registry, manifest + lock | то же; нужен для IL2CPP-сборки сервера на Linux-машине CI |

Четыре Linux-пакета нужны только для сборки сервера IL2CPP под Linux (с Mac и в CI) ([operations.md](operations.md)); в игру они не попадают. `com.unity.sysroot.base` 1.1.1 приходит с ними транзитивно. Без `sdk.linux-x86_64` Unity считает конфигурацию Linux-сборки неполной даже для ARM64 и сам добавляет его в manifest.

URP **17.5.0**, uGUI **2.5.0**, Test Framework **1.7.0**, Collections **6.5.0** закреплены в manifest. Точный транзитивный граф — в lock. Burst, Mono.Cecil и Performance Testing приходят с инструментами Unity и не означают использование DOTS в gameplay.

Unity-owned пакеты устанавливает UPM из официального реестра. Исходники сторонних embedded пакетов и их лицензии хранятся в git. Версии/источники и контрольные суммы — `Tools/dependency-provenance.json`. Не копировать в Packages каталог локального cache, содержащий только package.json: это descriptor, а не полный пакет. `Tools/check_project.py` теперь выявляет такой случай.

## Исправления первого реального импорта

Input System 1.14.2, Addressables 2.7.6 и SBP 2.5.0 обращались к удалённым API Unity 6.5 (GetInstanceID, GUID и BuildUsageTagGlobal). Они заменены официальными версиями, указанными для Unity 6000.5: [Input System](https://docs.unity3d.com/6000.5/Documentation/Manual/com.unity.inputsystem.html), [Addressables](https://docs.unity3d.com/6000.5/Documentation/Manual/com.unity.addressables.html), [SBP](https://docs.unity3d.com/6000.5/Documentation/Manual/com.unity.scriptablebuildpipeline.html).

Fish-Net обновлён с ref 4.7.2 до [4.7.3](https://github.com/FirstGearGames/FishNet/tree/4.7.3), содержащего UnityCompatibility и исправления EntityId/SceneHandle. Несоответствие версии package.json сохранено как upstream metadata, а не скрыто локальным переименованием. Контекст: [issue #1032](https://github.com/FirstGearGames/FishNet/issues/1032). Сетевая работа и prediction пока не проверялись: это T07.

Profiling Core и Newtonsoft первоначально содержали только manifest. Первый восстановлен реестром, второй — из полного официального cached package.tgz 3.2.1, включая DLL и лицензии. Старые embedded пакеты перед заменой сохранены в игнорируемой `Temp/SetupBackups/2026-10-31`.

DOTween Utility Panel → Setup → Apply выполнен в редакторе, затем Create ASMDEF. Генератор создаёт минимальный DOTween.Modules.asmdef; добавлены явная ссылка `UnityEngine.UI` и `autoReferenced: false`. После повторного Setup проверять эти поля: инструмент может пересоздать файл. Удаление upgrade manager при setup — штатное действие пакета.

В VContainer.asmdef отключены неиспользуемая optional ссылка и define Unity.Entities. Unity.Collections добавлена явно для FreeList Unsafe API. Интеграция UniTask сохранена. Patch и upstream hash записаны в provenance.

## Проверка и ограничения

Созданы 13 собственных asmdef, все `autoReferenced: false`, runtime не зависит от Editor/Tests. Конкретные API и сборки проверяет Unity; portable runner служит дополнительной быстрой проверкой.

Shell DNS и batch UPM socket в агентской среде по-прежнему ограничены; успешный импорт выполнен обычным редактором. Репозиторий создан из локального чистого dream-step на `58df1ac`, origin — `https://github.com/IvanBiarozka/dream-step.git`; remote HEAD не проверялся, push не выполнялся.

R3, ProBuilder, KCC, backend frameworks и БД не добавлены. Лицензионные тексты установленных пакетов являются первичным источником условий использования.
