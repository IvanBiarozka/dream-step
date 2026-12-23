# Dream Duel Arena — эксплуатация выделенного сервера

Дата: 2026-12-23. Состояние: сервер Linux ARM64 работает в Docker на Mac (Apple silicon); CI описан ниже. Публичный хостинг ещё не настроен; шаги для Oracle Cloud ниже — план, на настоящей машине не проверялись.

## Сборка

Все игроки собираются через одну точку входа `Editor/Build/BuildEntry.cs` — из меню (`Tools → Dream Duel Arena → Build`), из `Tools/build.sh` и в CI.

| Цель | Команда | Результат |
|---|---|---|
| Сервер Linux ARM64 (IL2CPP) | `Tools/build.sh server-linux-arm64 [release]` | `Builds/Server/linux-arm64/` |
| Сервер Linux x86_64 (IL2CPP) | `Tools/build.sh server-linux-x64 [release]` | `Builds/Server/linux-x64/` |
| Клиент и сервер для скриптов (macOS) | `Tools/build.sh spike-mac` | `Builds/Spike/mac/spike.app` |
| Игра macOS | `Tools/build.sh game-mac [release]` | `Builds/Game/mac/DreamDuelArena.app` |
| Игра Windows | `Tools/build.sh game-windows [release]` | `Builds/Game/windows/DreamDuelArena.exe` |

`Tools/build.sh` запускает Unity сразу на нужной платформе (`-buildTarget`, `-standaloneBuildSubtarget`): контент Addressables (карты) собирается для активной платформы, а переключить её внутри одного пакетного вызова нельзя. Код выхода — 0 только при успешной сборке; журнал — `Logs/build-<цель>.log`.

Серверы собираются на IL2CPP, игроки — на Mono. `release` — без development-режима: нет симулятора плохой сети и отладочных символов. Сервер ARM64: `GameAssembly.so` 641 МБ в development и 94 МБ в release, Docker-образ 1,2 ГБ и 341 МБ. Для сетевых скриптов (`run_*.sh`) нужна development-сборка.

Для IL2CPP под Linux нужны пакеты Unity: `com.unity.toolchain.macos-arm64-linux` (сборка на Mac), `com.unity.toolchain.linux-x86_64-linux` (сборка на Linux, в CI), `com.unity.sdk.linux-arm64` и `com.unity.sdk.linux-x86_64`. Версии и лицензии — в [dependencies.md](dependencies.md). Для игры под Windows нужен модуль Windows Build Support (Mono) в Unity Hub; в CI он есть в образе GameCI.

## Запуск в Docker

```sh
Tools/build.sh server-linux-arm64
MAP=ring docker compose -f Deployment/compose.yaml up --build -d   # карта: ring, canyons, training, spike
docker compose -f Deployment/compose.yaml logs -f game-server
docker compose -f Deployment/compose.yaml down
```

- Порт `7770/udp`. Клиенты подключаются к адресу машины: в меню игры «Играть» и адрес, или флагом `-connect адрес`.
- Один процесс сервера обслуживает один матч и его реванши. После матча (30 с на экран результатов) процесс завершается (`-exit-on-finish`), а `restart: unless-stopped` поднимает свежий.
- Журнал сервера идёт в stdout контейнера (`-logFile -`).
- Дополнительные флаги — переменная `SERVER_ARGS`, например `SERVER_ARGS="-net-profile rtt100"`.

Образ собирается на ARM-машине (Mac на Apple silicon, Oracle Cloud) или с `docker buildx build --platform linux/arm64`. В образе только собранный сервер и `Deployment/` (`.dockerignore`), процесс работает не от root.

## CI (GitHub Actions)

**Слой 1, `checks.yml`** — на каждый push и pull request, без Unity, несколько минут: `check_project.py` (структура, граф сборок, документация, длина строк), `code_style.py`, `shellcheck` для скриптов, `hadolint` для Dockerfile.

**Слой 2, `unity.yml`** — Unity через [GameCI](https://game.ci) на push в `master`, `main`, `setup/**` и вручную:
- EditMode и PlayMode тесты, отчёт в артефактах и в проверках коммита;
- release-сервер Linux x86_64 на IL2CPP, из него Docker-образ, который должен стартовать и загрузить карту «Кольцо»; сборка — артефакт;
- release-игра Windows — артефакт.

Нужны секреты репозитория (GitHub → Settings → Secrets and variables → Actions); без них Unity-задачи пропускаются с пометкой в журнале. По [инструкции GameCI](https://game.ci/docs/github/activation/) для лицензии Personal:
1. Лучше завести отдельную учётную запись Unity для CI и войти ею в Unity Hub.
2. Unity Hub → Preferences → Licenses → Add → «Get a free personal license». GameCI предупреждает: даже если лицензия видна в Hub, файл может не появиться — этот шаг не пропускать.
3. Файл `/Library/Application Support/Unity/Unity_lic.ulf` (macOS). Его содержимое — секрет `UNITY_LICENSE`.
4. Секреты `UNITY_EMAIL` и `UNITY_PASSWORD` той же учётной записи (GameCI советует пароль без спецсимволов).
5. Выйти из Unity Hub этой учётной записью — так Unity освобождает место лицензии Personal для CI.

На этой машине Unity 6 хранит лицензию в `~/Library/Unity/licenses/UnityEntitlementLicense.xml`, а `.ulf` нет; создаст ли его Hub для Unity 6 — проверится на шаге 2. Если активация в облаке не заработает, Unity-проверки остаются локальными (слой 3: `verify_t01_t02.py`, тесты в Unity, `build.sh`, `run_docker_server.sh`) — сводный скрипт `Tools/ci_local.sh` можно добавить.

Сборка сервера ARM64 в CI не настроена (машины GitHub — x86_64); ARM64 собирается на Mac.

## Проверка

`Tools/run_docker_server.sh spike` — регрессия предсказания: сервер в контейнере, два клиента-бота с Mac, проверка `Tools/check_prediction.py`.
`Tools/run_docker_server.sh duel ring|canyons` — матч ботов до конца.

## Oracle Cloud Always Free (план, не проверено)

1. Создать экземпляр Ampere A1 (ARM, Ubuntu 24.04), открыть входящий UDP 7770 и в security list облака, и в `iptables`/`ufw` машины.
2. Установить Docker Engine и плагин compose.
3. Собрать образ на Mac, отправить его без реестра: `docker save dream-duel-arena-server:dev | gzip | ssh <машина> 'gunzip | docker load'` (или собрать на самой машине из `Builds/` и `Deployment/`).
4. На машине: `MAP=ring docker compose -f Deployment/compose.yaml up -d` (без `--build`, образ уже загружен).
5. Клиенты подключаются к публичному IP машины.

Бесплатные лимиты и условия Oracle проверять в момент настройки. Проверка лицензии и токенов (T15) пока не делается: любой клиент с совпадающей версией может занять место в матче.
