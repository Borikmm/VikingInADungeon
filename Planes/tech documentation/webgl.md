# WebGL и Яндекс Игры

[К указателю](README.md)

## Сборка и артефакты

В закрытом проекте Unity 6000.5.8f1 с установленным WebGL Build Support запустить из корня проекта в PowerShell.

```powershell
unity build "$PWD" --target WebGL --execute-method YandexBuild.Build --output "$PWD\Builds\Yandex" --log-file "$PWD\Logs\WebGL.log" --allow-dirty-build --no-tail --timeout 1500 --format json --non-interactive
```

[Метод сборки](../../Assets/Editor/YandexBuild.cs) берёт активные сцены из [EditorBuildSettings](../../ProjectSettings/EditorBuildSettings.asset), требует Menu первой, временно выбирает шаблон PROJECT:Yandex, Gzip и встроенную распаковку. После сборки возвращает исходные настройки. При обычной сборке из редактора без этого метода следует явно выбрать тот же шаблон.

В Builds/Yandex находятся игровые файлы. Соседний Builds/Yandex.zip содержит index.html, platform.js и четыре файла из Build, ссылки на которые найдены в index.html. В текущем проекте нет StreamingAssets. При их появлении потребуется дополнить набор архива. Проверяется верхняя граница 100 МБ до упаковки. Сборка не публикует игру. [Требования Яндекса к архиву](https://yandex.ru/dev/games/doc/ru/console/add-new-game).

## Локальный запуск

Для локальной проверки после сборки запустить `node Tests/WebGL/preview.cjs` из корня проекта и открыть [игру](http://127.0.0.1:8147/). Для повторной проверки обучения без сброса основного профиля запустить второй процесс `node Tests/WebGL/preview.cjs 8150` и открыть [отдельный профиль](http://127.0.0.1:8150/). Хранилище разделяется по портам, и каждый адрес сохраняет свой прогресс. [Сервер](../../Tests/WebGL/preview.cjs) слушает только 127.0.0.1, возвращает шесть разрешённых файлов без кэширования и выставляет Content-Encoding для Gzip. После новой сборки с другими именами файлов сервер нужно перезапустить.

Для проверки событий в реальном браузере запустить второй процесс `node Tests/WebGL/preview.cjs 8148 --test-sdk` и открыть [отдельный тестовый профиль](http://127.0.0.1:8148/?sdk=1). Только на этом сервере /sdk.js отдаёт [имитацию платформы](../../Tests/WebGL/test-sdk.js). «Тест · пауза» становится доступной после вызова LoadingAPI.ready. Нажатие передаёт game_api_pause, повторное — game_api_resume. Для проверки рекламы получить урон, пройти этаж и выбрать дополнительное сердце. Сначала закрыть окно досрочно, затем повторить и завершить с наградой. После этого получить урон ещё раз и убедиться, что следующая награда не предлагает второе видео. В ZIP тестовый SDK отсутствует.

## Старт и сохранения

[Веб-шаблон](../../Assets/WebGLTemplates/Yandex/index.html) вписывает холст 16∶9 без обрезки, ограничивает плотность пикселей коэффициентом 2, отключает прокрутку, выделение и контекстное меню. Игра рассчитана на горизонтальный экран. [Скрипт платформы](../../Assets/WebGLTemplates/Yandex/platform.js) загружает [официальный SDK](https://yandex.ru/dev/games/doc/ru/sdk/sdk-about) по /sdk.js, подписывается на события и при инициализации читает [язык](https://yandex.ru/dev/games/doc/ru/requirements/2/14) через environment.i18n.lang. Поддерживаемая и резервная локаль — русский. Локально на localhost и 127.0.0.1 SDK не запрашивается. Для сервера с прокси /sdk.js добавляют ?sdk=1 к адресу тестового запуска.

В WebGL [BootStrap](../../Assets/Resources/Scripts/BootStrap.cs) создаёт [YandexGameBridge](../../Assets/Resources/Scripts/WebGL/YandexGameBridge.cs). Через [плагин WebGL](../../Assets/Plugins/WebGL/YandexGame.jslib) компонент передаёт имя объекта для обратных вызовов и сигнал о первом отрисованном кадре Menu. Экран загрузки исчезает после этого сигнала. Вызов [LoadingAPI.ready()](https://yandex.ru/dev/games/doc/ru/requirements/1/19) происходит ровно один раз после сигнала и успешной инициализации SDK. Разметка GameplayAPI не используется.

Кнопки в Menu, TutorScene и SampleScene используют InputSystemUIInputModule с привязками Touchscreen из DefaultInputActions. Для клеток поля включён [перевод касаний в нажатия кнопок мыши](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Input-simulateMouseWithTouches.html), [MapCell](../../Assets/Resources/Scripts/MainScene/Map/MapCell.cs) фильтрует касания поверх интерфейса и во время паузы. В [настройках проекта](../../ProjectSettings/ProjectSettings.asset) активны обе системы ввода. Проверить на горизонтальном экране касание края поля, первый шаг после возврата фокуса и совпадение коллайдеров с плитками после смены ориентации.

Опция autoSyncPersistentDataPath у createUnityInstance включает встроенную синхронизацию Unity 6.5 после изменения файлов. Она распространяется на gameInfo.json из [GameInfoManager](../../Assets/Resources/Scripts/Menu/GameInfoManager.cs) и три JSON из [AchievementsManager](../../Assets/Resources/Scripts/MainScene/GameMechanics/Achievements/AchievementManager.cs). Запись в IndexedDB асинхронна. Сохранения привязаны к хранилищу браузера и адресу размещения. Очистка данных сайта, ограничение доступа к хранилищу или другой браузер могут сделать сохранения недоступными. Облачной синхронизации аккаунта нет.

## Пауза и добровольное видео

[События платформы](https://yandex.ru/dev/games/doc/ru/sdk/sdk-events), скрытие страницы, потеря фокуса и активное видео учитываются независимо. Пока хотя бы одна причина действует, время приостановлено, звук отключён и ввод заблокирован. После снятия последней причины восстанавливаются прежние значения Time.timeScale, AudioListener.pause, AudioListener.volume и состояние EventSystem. Игровая настройка громкости не меняется.

Панель наград проверяет YandexGameBridge.CanOfferHeal и вызывает OfferHeal(Action<bool>) только по выбору игрока. При недоступном SDK, в редакторе и десктопном плеере возможность выключена. Мост предотвращает одновременные запросы. Успешный результат требует [onRewarded с последующим onClose](https://yandex.ru/dev/games/doc/ru/sdk/sdk-adv). При раннем закрытии или ошибке успех не засчитывается. Лимит раз за забег и начисление одного сердца при ранении принадлежат панели наград.

## Проверки

- `node --test Tests/WebGL/platform.test.cjs` — [пять сценариев](../../Tests/WebGL/platform.test.cjs) выполняют реальные platform.js и .jslib с подставными DOM, SDK и SendMessage. Проверяют локальный старт, гонку инициализации с меню, вложенные паузы, повторные события, отказ от видео и ошибку. Все пять пройдены.
- Проверена структура ZIP, все шесть записей побайтно совпали с файлами сборки. После распаковки Gzip проверены заголовок UnityWebData, синтаксис JavaScript и WebAssembly.validate.
- Локально по HTTP проверены загрузка игры, ввод, изменение размеров, повторное открытие после обучения и пауза по событию тестового SDK. История первой проверки приведена в [отчёте YG-01](../YG-01.md). Проверки нового интерфейса и контрольная сумма актуального архива записаны в [YG-05](../YG-05.md). Возврат из фона на телефоне нужно проверить отдельно.
- Перед публикацией в черновике Яндекс Игр проверить загрузчик, Game Ready, язык и паузу с [debug-mode=16](https://yandex.ru/dev/games/doc/ru/console/debug-panel), а на панели наград — выдачу ровно одного сердца за досмотр и отсутствие награды при закрытии. Настоящие рекламные callbacks не воспроизводятся автономными тестами.
