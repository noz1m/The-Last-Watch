# The Last Watch

## Запуск в Unity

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
