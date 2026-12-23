# Dream Duel Arena — эксплуатация выделенного сервера

Дата: 2026-12-23. Состояние: сервер Linux ARM64 работает в Docker на Mac (Apple silicon). Публичный хостинг ещё не настроен; шаги для Oracle Cloud ниже — план, на настоящей машине не проверялись.

## Сборка

| Что | Команда | Результат |
|---|---|---|
| Сервер Linux ARM64 (IL2CPP) | `Tools/build.sh server-linux-arm64` | `Builds/Spike/linux-arm64-server/` |
| Клиент и сервер для скриптов (macOS) | `Tools/build.sh spike-mac` | `Builds/Spike/mac/spike.app` |
| Игра (macOS) | `Tools/build.sh game-mac` | `Builds/Game/mac/DreamDuelArena.app` |

`Tools/build.sh` запускает Unity сразу на нужной платформе (`-buildTarget`, `-standaloneBuildSubtarget`): контент Addressables (карты) собирается для активной платформы, а переключить её внутри одного пакетного вызова нельзя — перекомпиляция скриптов не успевает до сборки. Журнал — `Logs/build-<цель>.log`.

Для IL2CPP под Linux с Mac нужны пакеты Unity `com.unity.toolchain.macos-arm64-linux` и `com.unity.sdk.linux-arm64` (и `com.unity.sdk.linux-x86_64`: без него Unity считает конфигурацию Linux-сборки неполной; он же понадобится для x86-хостинга). Версии и лицензии — в [dependencies.md](dependencies.md).

Сейчас это development-сборка: работают профили плохой сети и журнал, но `GameAssembly.so` весит 641 МБ, образ — около 1,2 ГБ. Release-сборка сервера — задача T19.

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
