# Viking in a Dungeon · техническая документация

## Запуск и данные

Unity [6000.5.8f1](../../ProjectSettings/ProjectVersion.txt), URP 2D, uGUI, TMP, DOTween, UniTask, Newtonsoft.Json. [Пакеты](../../Packages/manifest.json), [порядок сцен](../../ProjectSettings/EditorBuildSettings.asset). Точка входа — [Menu](../../Assets/Scenes/Menu.unity). Прямой запуск других сцен обходит инициализацию.

[BootStrap](../../Assets/Resources/Scripts/BootStrap.cs) переживает смену сцены, создаёт GameInfoManager, EventBus и ObjectsPool, инициализирует [MusicManager](../../Assets/Resources/Scripts/Music/MusicManager.cs) с громкостью SoundVolume из PlayerPrefs. При загрузке сцены очищает пул и переносит панель достижений на новый Canvas. [MenuManager](../../Assets/Resources/Scripts/Menu/MenuManager.cs) выбирает класс, направляет новый профиль в TutorScene (2), возвращающегося игрока в SampleScene (1), отдельный переход ведёт в [Tavern](../../Assets/Resources/Scripts/Tavern/TavernManager.cs) (3).

[GameInfoManager](../../Assets/Resources/Scripts/Menu/GameInfoManager.cs) владеет gameInfo.json и текущим классом. [AchievementsManager](../../Assets/Resources/Scripts/MainScene/GameMechanics/Achievements/AchievementManager.cs) читает [достижения и ключи наград](../../Assets/Resources/Assets/Achivements), сохраняет progress, isOpen, rewards в achievements.json, achievementsOpen.json и rewards.json в persistentDataPath. Проверять на отдельном профиле, в том числе повторным запуском.

## Обучение и бой

[TutorManager](../../Assets/Resources/Scripts/Tutor/TutorManager.cs) наследует MSManager, ставит топор на (3,3), запускает подсказки StepMenager, обрабатывает появление и смерть учебного врага. Завершение выставляет Training и снимает newGame. Для проверки пройти от меню до лестницы и отдельно пропустить обучение.

[MSManager](../../Assets/Resources/Scripts/MainScene/MSManager.cs) создаёт поле и героя, порождает врагов, обрабатывает поражение, награды и переход. [Map](../../Assets/Resources/Scripts/MainScene/Map/Map.cs) соединяет SimpleMapModel (занятость клеток, список существ, позиция игрока и лестницы), SimpleMapPresenter (перемещение, выбор цели) и HexagonFlatMapView или HexagonPointMapView. Размеры задают [префаб](../../Assets/Resources/Prefubs/MainScene/Map.prefab) и переопределения [сцены](../../Assets/Scenes/SampleScene.unity). Проверять границы, достижимость при безднах, отсутствие наложений и появление лестницы после последнего врага.

[Player](../../Assets/Resources/Scripts/MainScene/Entitys/Player/Player.cs) связывает модель, кнопки, режимы и шкалу здоровья. Действие или пропуск с учётом скорости инициирует NextIter. [MainGameLoopMechanic](../../Assets/Resources/Scripts/MainScene/GameMechanics/MainGameLoopMechanic.cs) ожидает действия [врагов](../../Assets/Resources/Scripts/MainScene/Entitys/Enemys), затем возвращает управление. Проверять смену действий, получение урона, возврат оружия и повторный вход из меню.

## Прогресс забега

[ScoreManager](../../Assets/Resources/Scripts/MainScene/Entitys/Player/Mechanics/ScoreManager.cs) отображает этаж и учитывает убийства. После зачистки [Stair](../../Assets/Resources/Scripts/MainScene/Entitys/Buildings/Stair.cs) вызывает GiveRewards, [панель наград](../../Assets/Resources/Scripts/MainScene/GameMechanics/Rewards/Managers) использует RewardCard и PlayerChouseReward. Следующий этаж перестраивает карту и сохраняет героя. Босс [DungeonBoss](../../Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/DungeonBoss.cs) сменяет фазы через StagesManager. Проверять выбор карточки ровно один раз, сброс бонусов при новой игре и завершение боя с боссом.
