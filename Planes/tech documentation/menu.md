# Меню и оформление «Резная сага»

[Указатель](README.md) · [Сцена Menu](../../Assets/Scenes/Menu.unity) · [Проверка переходов](../../Assets/Tests/PlayMode/DungeonFlowTests.cs)

[MenuManager.Start](../../Assets/Resources/Scripts/Menu/MenuManager.cs) инициализирует [карточки героев](../../Assets/Resources/Scripts/Menu/PlayerSelect/PlayerClassSelectManager.cs) и применяет [SagaMenu](../../Assets/Resources/Scripts/Menu/SagaMenu.cs) к существующим объектам Canvas. Изменения вёрстки видны при запуске. Имена веток `Buttons`, `SelectPlayerPanel/BG` и их дочерних элементов используются для привязки. Кнопки сохраняют обработчики сцены. Тестовые `Tavern` и `Test` скрыты.

Кнопка «Хаб» доступна после победы над боссом на 20-м этаже. Она открывает [площадь и лавки](hub.md) в текущем Canvas. При переходе в хаб с экрана итогов [MSManager](../../Assets/Resources/Scripts/MainScene/MSManager.cs) устанавливает одноразовый признак MenuManager.ReturnToHub. Меню сбрасывает его в Start и сразу показывает площадь. При продолжении с площади сохраняется герой забега. В новом забеге можно выбрать открытого героя. Названия и подписи кнопок можно менять в [книге текстов](excel.md).

«Играть» запускает [обучение](tutorial.md) или забег за викинга. Если [награда PlayerArcher](../../Assets/Resources/Assets/Achivements/Rewards/NewClassArcher.asset) уже получена за [спасение пленника](companions.md) и начинается новый забег, сначала открывается выбор героя. Стрелки переключают только доступные карточки. «В бой» сохраняет выбор в [GameInfoManager.PlayerClassNow](../../Assets/Resources/Scripts/Menu/GameInfoManager.cs). Названия путей и подсказки сверять с [наградами забега](../../Assets/Resources/Scripts/MainScene/GameMechanics/Rewards/Managers/VikingRewardsManager.cs) и [RunBuild](../../Assets/Resources/Scripts/MainScene/Entitys/Player/RunBuild.cs).

Ветки `Settings/Panel` и `Settings/SurePanel` при запуске переносятся непосредственно под Canvas. Фон не закрывает экран. Выход через «Назад» или «Отмена». «Звук» переключает громкость между 0 и 1 через [MusicManager.SetVolume](../../Assets/Resources/Scripts/Music/MusicManager.cs), состояние хранится в `PlayerPrefs.SoundVolume`. Описание всех эффектов и управления громкостью — в разделе [Звук](sound.md). Сброс требует отдельного подтверждения. Он вызывает [AchievementsManager.ResetProgress](../../Assets/Resources/Scripts/MainScene/GameMechanics/Achievements/AchievementManager.cs), заново выбирает викинга и возвращает обучение.

## Альманах врагов

[Альманах](../../Assets/Resources/Scripts/Menu/EnemyAlmanac.cs) доступен в главном меню и из [паузы забега](../../Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/SagaHud.cs). Кнопка «Назад» возвращает на тот же экран. В бою после этого нужно выбрать «Продолжить». Пока открыт альманах, набор кнопок за ним неактивен. Фон перехватывает нажатия и оставляет экран открытым.

Слева семь карточек в порядке первой встречи. До открытия видны замок и номер этажа. Воин появляется на первом этаже, танк на 4-м, лучник на 5-м, убийца на 7-м, громила на 8-м, маг на 10-м, босс на 20-м. Нажатие на открытую карточку показывает портрет, объяснение приёмов и тактическую подсказку. [Плашки рангов](../../Assets/Resources/Scripts/Menu/EnemyStatPlate.cs) берут здоровье и урон I–III рангов из [боевой таблицы](../../Assets/Resources/Scripts/MainScene/GameMechanics/EnemyRanks.cs). У босса вместо рангов указано начальное здоровье и число фаз.

[RunGuidance.EnteredFloor](../../Assets/Resources/Scripts/Tutor/RunGuidance.cs) передаёт встреченные виды текущей волны в [GameInfoManager](../../Assets/Resources/Scripts/Menu/GameInfoManager.cs). Победа над врагом не требуется. Запись хранится в gameInfo.json под ключом almanac. с именем EnemyType. Файл записывается только при появлении нового вида. Учебный скелет отдельной записи не создаёт. Старый профиль без записей заполняет альманах при встречах в новых забегах. Подтверждённый сброс очищает и эти отметки. Дополнительные префабы и настройки сцены не нужны.

Кнопка «Особые» показывает [вторую страницу](../../Assets/Resources/Scripts/Menu/SpecialEnemies.cs). У неё отдельный счётчик на десять встреч. Под вопросительными знаками закрыты цепной пёс, Роджер, Ледяной ярл, Владыка пламени и шесть видов редких противников. Повторное нажатие «Обычные» возвращает исходный выбор. [Allies](../../Assets/Resources/Scripts/MainScene/Companions/Allies.cs) вызывает GameInfoManager.RecordSpecial при фактической встрече, включая мирный вариант Роджера. Ключи `almanac.special.hound`, `almanac.special.roger`, `almanac.special.frost`, `almanac.special.fire` и `almanac.special.rare.<тип>` сохраняются отдельно от семи основных и очищаются при подтверждённом сбросе. [Тесты встреч](../../Assets/Tests/PlayMode/CompanionFlowTests.cs) проверяют обе страницы, скрытые записи, сохранение и сброс. См. также [помощников и редких врагов](companions.md).

## Достижения

[Панель](../../Assets/Resources/Prefubs/MainScene/Archevements/Archivement.prefab) открывается через `MenuManager.OnnAchivement` или [MSManager.OnnAchivements](../../Assets/Resources/Scripts/MainScene/MSManager.cs). Оба обновляют список перед показом. [BootStrap](../../Assets/Resources/Scripts/BootStrap.cs) при смене сцены переносит панель под новый Canvas. Путь возврата внутри префаба — `Image/Close/Button`. Фон перехватывает нажатия и оставляет экран открытым.

[AchTypeButtonsManager](../../Assets/Resources/Scripts/MainScene/GameMechanics/Achievements/AchTypeButtonsManager.cs) начинает с закрытой панели и вкладки «Общие». Кнопки в `Image/Buttons` сохраняют имена `Common`, `Warrior` и `Archer`. Текущая категория выделяется зелёным. [AchivementUI](../../Assets/Resources/Scripts/MainScene/GameMechanics/Achievements/AchivementUI.cs) фильтрует открытые и видимые цели выбранной категории и выводит невыполненные в начале списка. При переходе между вкладками прокрутка возвращается наверх.

В `Image/Scroll View` используется вертикальный ScrollRect с маской Viewport, полосой прокрутки и перетаскиванием по всей области карточек. Ряды и высота Content рассчитываются через доли размеров видимой области. [AchievementUIItem](../../Assets/Resources/Scripts/MainScene/GameMechanics/Achievements/AchievementUIItem.cs) выводит эмблему, описание цели и шкалу. Карточка создаётся один раз для каждого показанного идентификатора. Для новых целей [описание](../../Assets/Resources/Assets/Achivements) должно содержать способ открытия и полезный эффект награды. При необходимости добавить отдельную эмблему в `Emblem`.

## Графика

Источник стиля — [второй концепт](../Concepts/02-saga.png). Готовые [текстуры](../../Assets/Resources/Saga) использует [SagaArt](../../Assets/Resources/Scripts/SagaArt.cs). Координаты прямоугольников заданы от нижнего левого угла PNG. Чтобы они совпадали с изображением, отключено округление размеров до степени двойки. Для Cast, Paths, Assassin, Landscape, Objects, Portraits, Actions и ActionsArcher используются mipmaps с фильтром Kaiser и смещением уровня −0,65. Для фигур, портретов, предметов и ландшафта отключено блочное сжатие. Атласы Portraits и Lock импортируются с ограничением в 512 пикселей по длинной стороне. Для дужки и корпуса [TreasureLock](../../Assets/Resources/Scripts/MainScene/GameMechanics/Achievements/TreasureLock.cs) использует доли размера импортированной текстуры. `Title.png` загружается как отдельный спрайт. Текст — [Ponomar](../../Assets/Resources/Fonts/Ponomr) с поддержкой кириллицы.

| Текстура | Содержание в порядке чтения |
|---|---|
| Menu, Dungeon | Два полноэкранных фона с местом под элементы интерфейса в центре |
| Portraits | Два крупных портрета в медальонах на панели здоровья |
| [Paths](../../Assets/Resources/Saga/Paths.png) | Берсерк, страж и метатель. Вверху фигурки без оружия, под каждой свой портрет |
| [Landscape](../../Assets/Resources/Saga/Landscape.png) | Ящик, красная руна удара, синяя руна щита и скала. Для редкого лечения используется сердце Objects |
| Lock | Сверху дужка, снизу корпус интерактивного замка. Применяется в [окне открытия](combat.md) |
| Cast | Викинг, лучник, воин, скелет-лучник, маг, босс |
| [Assassin](../../Assets/Resources/Saga/Assassin.png) | Скелет-убийца на поле и в альманахе. SagaArt.Assassin пересчитывает координаты из 1254 × 1254 в размер импорта 512 × 512 |
| Objects | Пол, яма, выход, топор, лук, щит, стрела, свиток, сердце |
| Actions | Шаг, удар, бросок, ожидание |
| ActionsArcher | Удар ножом и выстрел |
| Frames | Зелёная, чёрная, красная и светлая рамки |
| Cards | Карточки справки, достижений и результатов |
| [Tank](../../Assets/Resources/Saga/Tank.png) и [Brute](../../Assets/Resources/Saga/Brute.png) | Синий щит танка, рыжий плащ и дубина громилы. [Задание художнику](../Concepts/SagaPrompts.md) |
| [Tasks](../../Assets/Resources/Saga/Tasks.png) и [Insignia](../../Assets/Resources/Saga/Insignia.png) | Панель задач, три цветных знамени, золотые узлы, замок и медаль |
| [RewardPlates](../../Assets/Resources/Saga/RewardPlates.png) | Четыре цвета знамён для наград и классов. [Генератор](../Concepts/Interface10/reward-plates.cjs) |
| [Symbols](../../Assets/Resources/Saga/Symbols.png), [Plates](../../Assets/Resources/Saga/Plates.png) и [Trim](../../Assets/Resources/Saga/Trim.png) | Значки действий, цветные плашки и заголовки. Исходные элементы в [макетах](../Concepts/Interface10/README.md), растровые листы для Unity собирает [symbols.cjs](../Concepts/Interface10/symbols.cjs) |

[Запросы для генерации графики](../Concepts/SagaPrompts.md)

## Облики викинга

[RunReward](../../Assets/Resources/Scripts/MainScene/GameMechanics/Rewards/RunReward.cs) показывает на трёх карточках выбора пути портреты из `SagaArt.VikingPortrait`. [Player.ChoosePath](../../Assets/Resources/Scripts/MainScene/Entitys/Player/Player.cs) записывает выбор в текущий RunBuild и вызывает [PlayerViking.RefreshPath](../../Assets/Resources/Scripts/MainScene/Entitys/Player/Viking/PlayerViking.cs). Обновляются существующий SpriteRenderer `Saga` и медальон `Health/Hero`, который возвращает [SagaHud.Health](../../Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/SagaHud.cs). В обучении плашка здоровья создаётся прозрачной до соответствующей подсказки. В новом забеге возвращается обычный викинг из Cast и Portraits.

Фигурки выровнены по сапогам. Топор [AxeThrow](../../Assets/Resources/Scripts/MainScene/Entitys/Weapon/Axe/AxeThrow.cs) отрисовывается отдельно. Если при выборе пути оружие осталось на клетке, рука остаётся пустой. При подборе, пропуске хода метателем и спуске `SetAxe` привязывает оружие к герою с поправкой на положение руки `SagaArt.AxeOffset`. Вручную назначать ссылки в сценах не требуется.

Для [карты](map.md) и окон открытий `SagaArt.Landscape(0…3)` использует порядок из таблицы. Paths и Landscape импортируются с лимитом 1024 и 512 пикселей соответственно. Координаты в коде указаны в пикселях исходного PNG и при нарезке пересчитываются отдельно по ширине и высоте импортированной текстуры.

## Карточки героев и путей

В обычном забеге [RunGuidance](../../Assets/Resources/Scripts/Tutor/RunGuidance.cs) делает портрет и подпись под ним кнопками одной подсказки. Впервые при явном выборе героя и при выборе пути карточка появляется сама. Если герой ещё не выбирается, у викинга есть [игровой урок](tutorial.md), а его карточку можно вызвать вручную. После закрытия [GameInfoManager](../../Assets/Resources/Scripts/Menu/GameInfoManager.cs) запоминает просмотр отдельно для каждого героя и каждого пути. Повторный просмотр с портрета или подписи не тратит ход.

[PathGuide](../../Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/PathGuide.cs) формирует заголовок, пример, три коротких строки и кнопку «Понятно». Название героя на поле и на карточке возвращает один метод Title. Кнопка становится активной только после появления карточки. Фон блокирует нажатия и не закрывает подсказку. Во время анимации закрытия повторное нажатие игнорируется. Само поле, клавиатурную навигацию и сохранение контролирует RunGuidance. Анимация идёт в игровом времени и останавливается при [паузе платформы](webgl.md).

[GuideIllustration](../../Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/GuideIllustration.cs) собирает учебную сценку из тех же плиток и спрайтов, что и [поле](map.md), без создания боевых сущностей или случайной генерации. У Берсерка рядом с героем показаны две цели. У Стража показан [его щит](../../Assets/Resources/Scripts/MainScene/Entitys/Player/GuardianShield.cs) с контуром спрайта и текущим числом блоков относительно максимума. Тот же спрайт отмечает выпавший щит, задачи и запас блока на поле. У Лучника показан выстрел через две клетки, у Снайпера бонус прицела, у Следопыта два шага к новой стреле. При изменении [боевых правил](combat.md) сверять и текст, и расположение героев в примерах. Настройка префабов и сцен не нужна.

Бросок доступен Метателю уже при выборе пути перед четвёртым этажом. В `PlayThrow` герой замахивается и бросает топор по дуге. При попадании вспыхивает искра, скелет рассыпается на кости и роняет лук. Части скелета и искра взяты из [DeathArt](../../Assets/Resources/Scripts/MainScene/Entitys/Enemys/DeathArt.cs). На поле примера остаются топор и косточка. Над героем появляется иллюстрация действия «Ждать», затем топор возвращается в руку. Картинка действия не принимает ввод. Все элементы создаются один раз на открытие карточки и переиспользуются в каждом повторе. Один цикл DOTween останавливается на паузе и завершается при отключении карточки. Оружие на настоящем поле и очередь ходов не меняются.

## Проверка

[AlmanacFlowTests](../../Assets/Tests/PlayMode/AlmanacFlowTests.cs) проверяет закрытые карточки, вызов из паузы и главного меню, нажатие и отпускание на фоне, сохранение каждой встречи, таблицы рангов, тексты и сброс. В тесте переходы между этажами вызываются событием NextLevel. В saga10-Play2 и Play3 проверены семь видов, порядок первых встреч, захват ввода и отсутствие повторов. По результатам сокращена ширина заголовка длинных названий, чтобы их не задевал орнамент.

[EveryGuideShowsItsFighterAndClosesOnlyOnce](../../Assets/Tests/PlayMode/PathGuideTests.cs) прошёл для обоих героев и пяти путей. Тест проверил заголовки, спрайты, отсутствие переполнения текста и одно закрытие при двойном нажатии на «Понятно». Отпускание указателя за краем кнопки и нажатие на затемнение оставили карточку открытой. На семи снимках `guide-*.png` при 1280 × 720 проверены расположение героев, подсветка клеток и читаемость текста. [PathCardIsRememberedAndBothPortraitAndNameReopenIt](../../Assets/Tests/PlayMode/DungeonFlowTests.cs) проверил сохранение просмотра и повторное открытие с портрета и подписи.

Для Метателя тот же тест проверил остановку полёта при паузе, исчезновение цели, разлёт деталей, возврат оружия в руку и повтор без роста числа объектов. На шести кадрах `guide-Thrower*.png` при 1280 × 720 сверены положение топора в руке и в полёте, вспышка при попадании, разлёт костей, подсказка «Ждать» и обратный полёт.

При замене Paths сверить каждую карточку с фигуркой и медальоном после выбора. Проверить бросок, пустую руку до возврата оружия, подбор шагом, возврат метателю при ожидании и спуск с оставленным топором. Проверить масштаб скалы и видимость обеих рун на поле. Результаты запусков см. в [проверках проекта](checks.md).

В PlayMode `NewVikingClearsTutorialAndFirstFloorThenSelectsArcher` проверил открытие меню, вход в настройки и возврат, переход в обучение, выбор героя после открытия лучника и начало забега за него. Просмотрены снимки меню, настроек и обеих карточек при 1280 × 720.

[SkipThenDescendThroughAllRewardsAndRecoverThrownAxe](../../Assets/Tests/PlayMode/CampaignTests.cs) проверил вход в достижения из паузы, прокрутку до конца, переключение трёх вкладок и выход кнопкой «Назад». На снимках 1280 × 720 проверены верхняя и нижняя границы маски, незавершённые и выполненные цели, центровка неполного ряда, тексты наград за 5-й и 10-й этажи. Вертикальная позиция прокрутки в тесте задана программно.

После изменений на отдельном профиле проверить отмену и подтверждение сброса, повторный вход, прокрутку пальцем на телефоне. Результаты запусков указываются в [указателе](README.md).

## YG-13

Локальные настройки содержат [режим разработчика](developer.md). При смене профиля MenuManager повторно собирает доступные классы и показывает отметку тестового профиля в главном меню. Звук общий для обоих профилей.
