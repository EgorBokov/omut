# ОМУТ · 1.0.2

Хоррор от первого лица для macOS и Windows x64. В игре есть сюжетный режим и полигон с дробовиком. В репозитории лежит готовый к сборке проект Unity со сценой, звуками, видео, моделями, шейдерами и анимациями.

## Подготовка

1. Установите [Unity Hub](https://unity.com/download), войдите в аккаунт и активируйте лицензию редактора.
2. Установите **Unity 6000.7.0f1**. Версия зафиксирована в [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt). Если её нет в списке Hub, откройте [архив редакторов Unity](https://unity.com/releases/editor/archive). Для сборки под другую ОС понадобится модуль целевой платформы с поддержкой Mono.
3. Скачайте проект одним из способов ниже. Для клонирования понадобится Git. Все игровые ресурсы уже включены, поэтому Git LFS, Python, Node.js и отдельная веб-версия для сборки не требуются.
4. Перед сборкой из терминала закройте этот проект в редакторе Unity. При первом запуске Unity создаёт локальную библиотеку ресурсов, это может занять несколько минут.

## macOS

Откройте Terminal в папке, где хотите сохранить проект. Если проект уже скачан архивом, распакуйте его и откройте терминал в папке с этим README. В этом случае пропустите клонирование.

**Клонирование** — скопируйте HTTPS- или SSH-адрес этого репозитория и вставьте по запросу.

```bash
printf 'URL репозитория Git > '
read -r repo
git clone "$repo" Omut && cd Omut
```

**Сборка и запуск** из корня проекта

```bash
bash Tools/Build.command && bash Tools/Play.command
```

Результат — `Builds/macOS/Omut.app` для Apple Silicon и Intel. Скрипт запуска открывает новый экземпляр, даже если предыдущая сборка ещё работает. Чтобы запустить игру повторно без сборки, выполните `bash Tools/Play.command`. Журнал сборки находится в `Builds/Mac.log`.

Если Unity установлена в другую папку, задайте путь к исполняемому файлу редактора и повторите сборку. Пример для стандартного пути

```bash
export UNITY_EDITOR="/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity"
bash Tools/Build.command && bash Tools/Play.command
```

## Windows x64

Откройте PowerShell в папке, где хотите сохранить проект. Если скачали ZIP, распакуйте его, откройте PowerShell в папке с этим README и пропустите клонирование.

**Клонирование**

```powershell
$repo = Read-Host 'URL репозитория Git'
git clone $repo Omut
if ($LASTEXITCODE -eq 0) { Set-Location Omut }
```

**Сборка и запуск** из корня проекта

```powershell
.\Tools\Build.cmd
if ($LASTEXITCODE -eq 0) { Start-Process '.\Builds\Windows\Omut.exe' }
```

Для повторного запуска выполните `.\Builds\Windows\Omut.exe`. При переносе готовой игры сохраните всю папку `Builds\Windows` вместе с библиотеками и `Omut_Data`. Журнал сборки находится в `Builds\Windows.log`.

Если редактор установлен в другую папку, исправьте путь в первой строке и выполните

```powershell
$env:UNITY_EDITOR = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe'
.\Tools\Build.cmd
if ($LASTEXITCODE -eq 0) { Start-Process '.\Builds\Windows\Omut.exe' }
```

## Запуск в редакторе

Добавьте в Unity Hub папку с `Assets`, `Packages` и `ProjectSettings`. Откройте [сцену Omut](Assets/Scenes/Omut.unity) и нажмите **Play**. Мир загружается во время игры. Для сборки из меню редактора используйте **Omut → Build macOS** или **Omut → Build Windows**.

## Управление

| Действие | Клавиши |
| --- | --- |
| Пропустить заставку | Пробел или Esc |
| Войти в лес | Enter или щелчок мышью |
| Движение, обзор, бег | WASD, мышь, Shift |
| Взаимодействие в комнате | E |
| Начать текущий уровень заново в лесу | R |
| Отключить или включить звук | M |
| Открыть полигон, сменить локацию | Tab или F1 |
| Выстрел на полигоне | Левая кнопка мыши |
| Зарядить, осмотреть, убрать или достать дробовик | R, F, Q |
| Полный экран | F в сюжете, F11 на полигоне |

<details>
<summary>Как попасть на второй уровень (спойлеры)</summary>

После первого пробуждения подойдите к кассете на столе и нажмите **E**. На втором уровне подойдите к находке на берегу. Герой сам поднимет нож. Когда управление вернётся, войдите в озеро. После второго пробуждения выйти можно через дверь.

</details>

## Проверка готовой игры

После сборки можно автоматически проверить оба уровня, переход через кассету, финал и полигон. Запустится окно игры без звука. После проверки оно закроется, кадры останутся в `Builds/check`. Успешный прогон завершается строкой `OMUT CHECK COMPLETE` в журнале.

**macOS**

```bash
Builds/macOS/Omut.app/Contents/MacOS/Omut -screen-fullscreen 0 -screen-width 1152 -screen-height 720 -logFile "$PWD/Builds/check.log" -omutCheck "$PWD/Builds/check"
grep -F 'OMUT CHECK COMPLETE' Builds/check.log
```

**Windows PowerShell**

```powershell
$p = Start-Process '.\Builds\Windows\Omut.exe' -WorkingDirectory $PWD.Path -ArgumentList '-screen-fullscreen 0 -screen-width 1152 -screen-height 720 -logFile Builds/check.log -omutCheck Builds/check' -Wait -PassThru
if ($p.ExitCode -ne 0) { throw 'Проверка завершилась с ошибкой' }
Select-String -Path .\Builds\check.log -SimpleMatch 'OMUT CHECK COMPLETE'
```

## Если сборка не удалась

- Проверьте версию Unity, путь к редактору и состояние лицензии в Hub. При первом запуске можно открыть проект в редакторе, дождаться импорта и закрыть его.
- При сообщении о недоступной целевой платформе проверьте модули установленной версии Unity. Для сборки Windows с Mac нужен модуль Windows Build Support (Mono). После установки выполните `bash Tools/Build.command win`.
- При ошибке загрузки ресурсов проверьте, что каталог `Assets/StreamingAssets` и все файлы `.meta` скачаны целиком. Сборка не требует повторного экспорта моделей.
- Изучите журнал в `Builds`. При запуске двух сборок одновременно каждая должна использовать свою копию проекта.

## Для разработчиков

- Сценарии игры находятся в [Assets/Scripts](Assets/Scripts), шейдеры в [Assets/Resources](Assets/Resources), ресурсы в [Assets/StreamingAssets](Assets/StreamingAssets). Сборкой управляет [OmutBuild.cs](Assets/Editor/OmutBuild.cs).
- Перед коммитом сохраняйте файлы Unity вместе с их `.meta`. Локальные настройки, кэш, результаты сборки и журналы исключены через `.gitignore`.
- Дополнительный тест [Tests/check_grip.py](Tests/check_grip.py) проверяет хват ножа и дробовика. Для него нужны Python 3, NumPy и SciPy.

## Сторонние материалы

- Дробовик — [PSX Shotgun](https://sketchfab.com/3d-models/psx-shotgun-a8e0189d226a4d53ac82cbb8be4d90d9), MoonLight, Sketchfab Standard. В проект включены преобразованные игровые данные.
- Звуки — [Keyboard Soundpack #1](https://opengameart.org/content/keyboard-soundpack-1-typing-and-single-keystrokes) от unicaegames и [Breathing Tired](https://opengameart.org/content/breathing-tired) от mikeask, CC0.
- Шрифт — Liberation Sans, [SIL Open Font License 1.1](Assets/StreamingAssets/LICENSE_LIBERATION.txt).
