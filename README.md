# The Last Watch

## Как скачать и играть

**[Скачать для Windows x64](https://github.com/noz1m/The-Last-Watch/releases/latest/download/TheLastWatch-Windows.zip)** · [Скачать для Mac с чипом Apple M1 или новее](https://github.com/noz1m/The-Last-Watch/releases/latest/download/TheLastWatch-macOS.zip)

На странице проекта нажмите [**Releases**](https://github.com/noz1m/The-Last-Watch/releases) справа. Откройте последний выпуск и выберите архив в разделе **Assets**. Файлы **Source code** для игры не нужны.

- **Windows** — скачайте `TheLastWatch-Windows.zip`. Щёлкните по архиву правой кнопкой → **Извлечь всё** → **Извлечь**. В открывшейся папке дважды нажмите на значок **The Last Watch.exe**. Оставьте соседние файлы и папки на месте.
- **Mac** — скачайте `TheLastWatch-macOS.zip`, дважды нажмите на архив, перетащите **The Last Watch** в **Программы** и откройте двойным щелчком. Требуется macOS 12 или новее и чип Apple. Mac с Intel в этом выпуске не поддерживается.

**Если система не узнаёт издателя**, продолжайте только для файла из этого репозитория, если доверяете автору. В Windows нажмите **Подробнее → Выполнить в любом случае**. На Mac после первой попытки запуска откройте **Системные настройки → Конфиденциальность и безопасность → Всё равно открыть** и подтвердите запуск. Если система сообщает о вредоносном ПО, остановитесь. Отключать защиту не нужно.

[Справка Microsoft](https://learn.microsoft.com/en-ie/windows/apps/package-and-deploy/publish-first-app) · [Справка Apple](https://support.apple.com/ru-ru/102445)

---

## Для разработчиков — запуск в Unity

Установите Git и через Unity Hub установите **Unity 6000.6.9f1**. Проверьте, что команда `git --version` работает, затем перезапустите Hub. Для первой загрузки пакетов нужен интернет и доступ к GitHub.

```sh
git clone https://github.com/noz1m/The-Last-Watch.git
cd The-Last-Watch
```

1. В Unity Hub выберите **Add → Add project from disk** и укажите папку `The-Last-Watch`, где лежат `Assets`, `Packages` и `ProjectSettings`.
2. Откройте проект в указанной версии редактора. Дождитесь установки зависимостей из `Packages/manifest.json`, импорта ресурсов и завершения компиляции.
3. В окне Project откройте `Assets/Scenes/ReserveStartup.unity` и нажмите **Play**. Стартовая сцена выглядит пустой до запуска. Она создаёт экран загрузки и открывает `LastWatchPrototype`.

Если Unity не может получить Git-пакеты, проверьте доступ к GitHub и наличие Git в PATH. Если при клонировании GitHub сообщает `Repository not found`, проверьте, что у вашей учётной записи есть доступ к репозиторию.

Для запуска в редакторе не нужны готовая сборка, папка Library или дополнительные скрипты установки инструментов.

## Сборка Windows x64

1. Установите Git for Windows и активируйте Unity 6000.6.9f1 через Hub. Для сборки нужен модуль Windows Standalone с Mono. На Windows он входит в редактор. На Mac добавьте Windows Build Support (Mono). Пакеты UPM загружаются по manifest.json и packages-lock.json.
2. Закройте редактор с этим проектом. В PowerShell из корня проекта выполните команду сборки. Параметр `-SmokeTest` можно убрать для сборки без запуска. Для нестандартной установки добавьте `-Unity 'D:\Unity\Editor\Unity.exe'`.

   ```powershell
   .\Tools\Build-Windows.ps1 -SmokeTest
   ```

3. Запустите игру из PowerShell или двойным щелчком.

   ```powershell
   & '.\Builds\Windows\The Last Watch.exe'
   ```

В редакторе можно выбрать **Tools → The Last Watch → Build Windows x64**. Для распространения скопируйте содержимое `Builds/Windows` за исключением служебной папки `*_BackUpThisFolder_ButDontShipItWithYourGame`. Сохраните `D3D12`, `The Last Watch_Data`, `MonoBleedingEdge`, `UnityPlayer.dll`, остальные DLL и обработчик сбоев. Игроку Unity и Git не нужны.

Сценарий записывает отчёт сборки в `Builds/Win64.log`. Тест запуска требует графического рабочего стола, запускает игровую сцену, проверяет этап woodland и завершает процесс через пять минут при зависании. Журнал теста лежит в `Builds/Win64-player-*.log`. Вручную проверьте звук, ввод, смену языка, сохранение после перезапуска, изменение размеров окна, переключение полноэкранного режима и масштаб Windows 100% и 150%.

## Сборка из терминала macOS

Закройте проект в редакторе. Из корня проекта запустите нужную команду. Обе используют сцены ReserveStartup и LastWatchPrototype.

```sh
unity=/Applications/Unity/Hub/Editor/6000.6.9f1/Unity.app/Contents/MacOS/Unity
"$unity" -batchmode -quit -projectPath "$PWD" -buildTarget Win64 -executeMethod TheLastWatcher.MapGen.DesktopBuild.Windows -logFile "$PWD/Win64.log"
"$unity" -batchmode -quit -projectPath "$PWD" -buildTarget OSXUniversal -executeMethod TheLastWatcher.MapGen.AutonomousBuildMac.BuildStaging -logFile "$PWD/macOS.log"
open "Builds/macOS/The Last Watch.app"
```

## Данные пользователя

Unity выбирает графический API автоматически. Для диагностики на Windows можно добавить `-force-d3d11` при запуске. Звук и управление используют Unity Audio и Input System. Настройки записываются через PlayerPrefs, сохранения через Application.persistentDataPath. Для существующих установок macOS Unity может выбрать прежний каталог.

| ОС | Сохранения | Журнал обычного запуска |
| --- | --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\DefaultCompany\The Last Watch` | `Player.log` в том же каталоге |
| macOS | `~/Library/Application Support/DefaultCompany/The Last Watch` | `~/Library/Logs/DefaultCompany/The Last Watch/Player.log` |

## Публикация следующей версии

Для автоматической сборки в **Settings → Secrets and variables → Actions** добавьте секреты `UNITY_LICENSE`, `UNITY_EMAIL` и `UNITY_PASSWORD` по [инструкции GameCI](https://game.ci/docs/github/activation/). Храните их только в секретах GitHub. Ограничьте создание тегов релизов доверенными разработчиками.

После отправки изменений в main создайте и отправьте новый тег, например `git tag v1.0.1` и `git push origin v1.0.1`. Вкладка **Actions** покажет ход сборок. После проверок workflow публикует оба ZIP и SHA256SUMS.txt. Уже существующие релизы пропускаются.

Для ручного выпуска соберите обе версии на Mac по инструкции выше. Выполните `bash Tools/package-release.sh` и приложите три файла из `Builds/Release` к черновику в **Releases → Draft a new release**. В тексте из `.github/player-notes.md` замените `RELEASE_TAG` на тег выпуска. Проверьте вложения перед **Publish release**.
