# Обучение

[Указатель](README.md) · [Сцена](../../Assets/Scenes/TutorScene.unity) · [Проверка переходов](../../Assets/Tests/PlayMode/DungeonFlowTests.cs)

[MenuManager](../../Assets/Resources/Scripts/Menu/MenuManager.cs) открывает сцену 2 для профиля с `newGame = true`. [TutorManager](../../Assets/Resources/Scripts/Tutor/TutorManager.cs) наследует создание карты от [MSManager](../../Assets/Resources/Scripts/MainScene/MSManager.cs), запускает викинга на (3, 0), кладёт топор на (3, 3) и передаёт героя в [игровой цикл](../../Assets/Resources/Scripts/MainScene/GameMechanics/MainGameLoopMechanic.cs). Координаты относятся к учебной карте 7 × 6, нумерация с нуля.

В PlayMode проверяется, что после победы бывшая клетка врага получает тот же контур с точкой, что и остальные доступные для шага клетки.

## Когда меняется подсказка

[StepMenager](../../Assets/Resources/Scripts/Tutor/StepMenager.cs) показывает одну постоянную надпись в верхней части экрана. Панель не перехватывает нажатия. Фон и шрифт берутся из [SagaHud](../../Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/SagaHud.cs), рамки из [SagaArt](../../Assets/Resources/Scripts/SagaArt.cs). Обучение начинается сразу, продолжительность каждой подсказки зависит от действий игрока.

| Событие | Изменение |
|---|---|
| Старт | Можно выбрать викинга и шагнуть. Временно скрыты атака и бросок. |
| Первый `NextIter` | Цель — встать на клетку с топором. |
| `TutorGiveAxe` | [Режим движения](../../Assets/Resources/Scripts/MainScene/Entitys/Player/Viking/Mods/PlayerVikingMoveMode.cs) сообщает о подборе. На (5, 5) появляется учебный воин. Игрок узнаёт, что враг отвечает на ход. |
| `TutorEnemyClosest` | [Воин](../../Assets/Resources/Scripts/MainScene/Entitys/Enemys/TutorWarrior.cs) оказывается рядом и останавливается без удара. [PlayerViking.OnnMellieButton](../../Assets/Resources/Scripts/MainScene/Entitys/Player/Viking/PlayerViking.cs) открывает кнопку удара. |
| `EnemyDead` | [SimpleMapPresenter](../../Assets/Resources/Scripts/MainScene/Map/Realizations/SimpleMapPresenter.cs) размещает лестницу. При следующем `CanAction` управление возвращается в режим шага. |

В обучении нужно дойти до лестницы. На обычном этаже после зачистки достаточно выбрать выход. И вход на лестницу, и нажатие «Пропустить» отмечают `Training`, снимают `newGame` и открывают сцену 1. Во время анимации запрос на пропуск запоминается до возврата управления. Повторный пропуск во время загрузки игнорируется.

## Проверка

В PlayMode сценарий `NewVikingClearsTutorialAndFirstFloorThenSelectsArcher` прошёл на изолированном профиле от меню до первого этажа с подбором топора, включением удара, победой и выходом через лестницу. [SkipThenDescendThroughAllRewardsAndRecoverThrownAxe](../../Assets/Tests/PlayMode/CampaignTests.cs) проверил пропуск до первого шага. На снимке 1280 × 720 начальная подсказка помещается между орнаментами. Локальные источники `lightCanvas` и `lightSkin` выключены, жёлтый круг у ног убран.

При изменении анимаций проверить пропуск во время движения и боя. Сводка запусков и ограничений находится в [указателе](README.md).
