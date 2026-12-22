# Викинг в подземелье · техническая документация

## Где искать

| Система | Реализация и проверка |
| --- | --- |
| [Меню и графика](menu.md) | Выбор героя, настройки, достижения, атласы «Резной саги» |
| [Обучение](tutorial.md) | Подбор топора, первый бой, выход и пропуск |
| [Карта и враги](map.md) | Геометрия, генерация, движение и фазы босса |
| [Бой и прогресс](combat.md) | Очередь хода, ресурсы, пути, награды, сохранение |
| [Сборка для Яндекс Игр](webgl.md) | SDK, пауза, локальный запуск и проверка рекламы |
| [Проверки](checks.md) | Команды, автоматические сценарии и оставшиеся ручные проверки |

[Проект баланса и расчёт стрел](../Balance.md) · [Результаты задачи YG-01](../YG-01.md) · [Дальнейшие проверки](../Roadmap.md)

## Запуск

Unity [6000.5.8f1](../../ProjectSettings/ProjectVersion.txt), URP 2D, uGUI, TMP, DOTween, UniTask, Newtonsoft.Json. [Пакеты](../../Packages/manifest.json), [порядок сцен](../../ProjectSettings/EditorBuildSettings.asset). Точка входа — [Menu](../../Assets/Scenes/Menu.unity). Прямой запуск других сцен обходит инициализацию.

[BootStrap](../../Assets/Resources/Scripts/BootStrap.cs) переживает смену сцены, создаёт GameInfoManager, EventBus и ObjectsPool, инициализирует [MusicManager](../../Assets/Resources/Scripts/Music/MusicManager.cs) с громкостью SoundVolume из PlayerPrefs. В веб-сборке добавляет мост Яндекс Игр. При загрузке сцены пересоздаёт шину, сбрасывает флаги хода, ссылку на топор и пул, переносит панель достижений на новый Canvas.

[MenuManager](../../Assets/Resources/Scripts/Menu/MenuManager.cs) направляет новый профиль в [TutorScene](../../Assets/Scenes/TutorScene.unity) (2), возвращающегося игрока в [SampleScene](../../Assets/Scenes/SampleScene.unity) (1). Таверна (3) сохранена для совместимости со старой сценой. В игровом меню её нет. Фоны полноэкранных окон поглощают нажатия. Закрытие предусмотрено явной кнопкой.
