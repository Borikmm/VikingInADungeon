# Помощники и редкие враги

[Указатель](README.md) · [Карта](map.md) · [Бой](combat.md) · [Хаб](hub.md) · [Награды](rewards.md) · [Книги Excel](excel.md)

После [сотого этажа](endless.md) готовность спутника хранится по фактическому номеру этажа без прежнего ограничения. Возобновление хода сохраняет срок ожидания.

## Кто за что отвечает

[MSManager.SpawnEnemys](../../Assets/Resources/Scripts/MainScene/MSManager.cs) вызывает [Allies.Enter](../../Assets/Resources/Scripts/MainScene/Companions/Allies.cs) после выбора игрока и провалов, до волны врагов. У закрытого хаба встречи и призыв отсутствуют. После открытия взять одного спасённого героя можно даже на первый этаж нового забега. На аренах боссов работают призывы, встречи там не разыгрываются.

Хаб и профиль используют [Fellowship](../../Assets/Resources/Scripts/Fellowship.cs) и [CampaignRecord](../../Assets/Resources/Scripts/Campaign.cs). Номера помощников 0, 1, 2 соответствуют Бьёрну, лучнику, Роджеру. Уровень 0 означает, что герой ещё не спасён. Каждый уровень с первого по пятый задаёт характеристики вызова. В хабе тратятся золото и камни. Отдельно запоминается ближайший этаж следующего призыва для каждого героя. На новом забеге задержки сбрасываются. Уровни, выбор, камни и кость босса сохраняются в профиле. При спуске по лестнице призыв заканчивается. При выходе в меню и продолжении того же этажа восстанавливаются расположение участников, оглушение пленника, прицел пса и жизни призванного бойца.

[PartyHud](../../Assets/Resources/Scripts/MainScene/Companions/PartyHud.cs) создаёт справа внизу кнопку «Позвать». В бою она превращается в счётчик здоровья или номер этажа следующего вызова. Кнопка «Сводка» с вопросительным знаком слева от номера этажа открывает сведения о текущем событии и особых способностях всех редких противников волны. Эти сведения привязаны к текущей обстановке. Диалог и справка блокируют поле и закрываются явной кнопкой. Указатель, отпущенный на фоне, не продолжает разговор.

## Сводка в верхнем ряду

При входе на этаж и при восстановлении [Allies](../../Assets/Resources/Scripts/MainScene/Companions/Allies.cs) передаёт встречу и список редких противников в PartyHud. По [макету «Кузница»](../../design.md#ui-05) в окне 1920 × 1080 для FieldReport зарезервированы 204 × 95 единиц от точки (601, 12). [ForgeFloor.Report](../../Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/ForgeFloor.cs) привязывает плашку к центру экрана со смещением влево на 257. Без встречи и редких врагов место пустует. На арене [полоса жизни босса](../../Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/DungeonBoss.cs) и название цели занимают этот же участок. Плашка этажа 264 × 95 сохраняет центральную ось независимо от сводки и [индикатора дополнительного хода](../../Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/DoubleTurnBadge.cs).

В сводке виден портрет встреченного персонажа, кристалл редкого врага или корона хранителя. Когда встреча совпала с редким врагом, на портрете также видна малая метка. «Подойди!» появляется после зачистки у оставшегося на поле героя. Нажатие на всю панель открывает Briefing. [Краткое уведомление](../../Assets/Resources/Scripts/MainScene/GameMechanics/Achievements/Notification.cs) появляется под верхним рядом, не отключая этаж и кнопку сводки.

[Проверка расположения](../../Assets/Tests/PlayMode/DoubleTurnTests.cs) охватывает нумерацию 1–100, появление часов вместе со сводкой и уведомлением, попадание указателя в кнопку. [Проверки встречи](../../Assets/Tests/PlayMode/CompanionFlowTests.cs) охватывают предупреждение о псе и разговор после боя. [Проверка первого босса](../../Assets/Tests/PlayMode/DungeonBossFlowTests.cs) проверяет цель и активность полосы здоровья.

## Как проходит бой

- Вызов не тратит ход. Спутник появляется на свободной клетке на расстоянии двух шагов, при нехватке мест — одного. На забитом поле вызов откладывается без расхода. Живой спутник может поменяться местами с героем. Враги не могут закончить ход на месте помощника. Для этого [MapCell](../../Assets/Resources/Scripts/MainScene/Map/MapCell.cs) хранит отдельную ссылку Helper, а [MapPresenter](../../Assets/Resources/Scripts/MainScene/Map/Abstracts/MapPresenter.cs) согласует перемещение обоих.
- После полного действия игрока [MainGameLoopMechanic](../../Assets/Resources/Scripts/MainScene/GameMechanics/MainGameLoopMechanic.cs) сначала даёт действовать спасаемому Бьёрну и призванному бойцу. Затем оставшиеся враги отвечают вместе. Убийство союзником проходит через существующую обработку смерти, золота и достижений. Бесплатные ходы игрока не ускоряют помощников.
- [AllyUnit](../../Assets/Resources/Scripts/MainScene/Companions/AllyUnit.cs) бьёт ближайшего доступного врага, при равном расстоянии выбирает более слабого. Вне досягаемости продвигается на один шаг по доступному пути. Лучник стреляет в любую сторону в радиусе `rescue.archerRange`. Запас брони Бьёрна уходит раньше здоровья. Соседние враги переключаются на бойца, если им недоступна атака по герою. Боссы и цепной пёс сохраняют свой сценарий атаки героя.
- Потерявший здоровье призванный помощник уходит до следующего доступного вызова. Если бой завершился, выживший уходит тоже. Роджер доступен на каждом этаже. Четвёртая награда усиливает именно его здоровье и урон до конца забега, снаряжение на него не надевается.

## Спасение

По умолчанию с этажа 25 шанс встречи на каждом обычном этаже составляет 16 процентов. Ключи `rescue.first`, `rescue.chance`. [FloorMeeting](../../Assets/Resources/Scripts/MainScene/Companions/FloorMeeting.cs) проверяет этажи, счётчик встреч и вес каждого кандидата. Завербованные исключены. Спасение и кузница взаимоисключающие. Порядок и числа см. в [книге противников](excel.md#события). Нужна свободная клетка в пяти шагах или дальше от героя, минимум четыре свободных соседа и обход всех прилегающих проходов. Если места нет, встреча не блокирует генерацию. [Map.SpawnLandscape](../../Assets/Resources/Scripts/MainScene/Map/Map.cs) учитывает занятое место как преграду при проверке связности.

| Герой | Встреча |
| --- | --- |
| Бьёрн | Четыре случайных воина, убийцы и танка окружают викинга. Здоровье и урон в сцене спасения заданы через `rescue.vikingHealth`, `rescue.vikingDamage`. Бьёрн отбивается на месте. При нуле здоровья остаётся оглушённым, и враги ищут новую цель. |
| Лучник | Связан. Его охраняет [цепной пёс](../../Assets/Resources/Scripts/MainScene/Companions/ChainHound.cs) с 50 здоровья. Пёс обходит пленника, при сближении до трёх клеток фиксирует траекторию до клетки игрока. Красные клетки получают 20 урона, оранжевые соседи цели — 10. Урон применяется в следующий ответ врагов. Положение цели не меняется вместе с героем. Двойной шаг позволяет покинуть зону, убийство пса снимает метки. Настройки `hound.hp`, `hound.range`, `hound.damage`, `hound.splash`. |
| Роджер | Без кости это [враждебный воин](../../Assets/Resources/Scripts/MainScene/Companions/HostileRoger.cs) со своей внешностью. Легендарная кость второго босса даёт мирную встречу. Молчаливый скелет забирает кость только при вступлении. За обычную победу над враждебным Роджером он не присоединяется. |

При мирной встрече [SimpleMapPresenter](../../Assets/Resources/Scripts/MainScene/Map/Realizations/SimpleMapPresenter.cs) фиксирует зачистку, откладывает лестницу и разрешает свободную ходьбу. Появляется указатель над спутником. Подход на соседнюю клетку открывает беседу. После завершения Fellowship.Recruit сохраняет героя и становится доступен выход. Портал хаба и пропуск на следующий этаж используют общий признак Allies.ExitLocked. Враги, включая пса, не входят в команду игрока.

## Редкие противники

Обычный розыгрыш начинается после победы над первым боссом с этажа `rare.first` (21). По умолчанию каждое место обычной волны имеет шанс 7 процентов, максимум два усиления на этаж. Ключи `rare.chance`, `rare.max`. [Enemy.AssignRank](../../Assets/Resources/Scripts/MainScene/Entitys/Enemys/Enemy.cs) прибавляет к характеристикам ранга поправки волны. Редкий противник получает ещё `rare.health` (2) здоровья, синий цвет и знак огранённого камня. [RareDrop](../../Assets/Resources/Scripts/MainScene/Companions/RareDrop.cs) при гибели с вероятностью `rare.stoneChance` (45 процентов) начисляет `rare.stones` (1) прямо в профиль. Анимация отделена от начисления. Повторный удар по побеждённому врагу не даёт вторую награду.

| Враг | Отличие от обычного |
| --- | --- |
| Воин | Один раз бросает кость с обычным уроном на расстоянии от двух до `rare.boneRange` клеток. |
| Танк | Первый удар слабее на `rare.armour`, вплоть до полного поглощения. |
| Убийца | Проходит на `rare.extraStep` клетку больше. |
| Громила | При сближении толкает на одну клетку, в том числе в [бездну](field.md). Следующий удар умножается на `brute.factor` (2). [Заряд](map.md) сохраняется при погоне до удара. |
| Лучник | Первая атака состоит из двух последовательных выстрелов, если оба противника ещё живы. |
| Маг | Первый раз, когда заклинание снимает красные сердца героя, маг получает `rare.leech` здоровья. |

## Хранитель самоцвета

С [храмом IV](hub.md#храм-викингов) на этажах 5, 10, 15, 25 и далее через каждые пять этажей кроме арен [Allies.CrownKeeper](../../Assets/Resources/Scripts/MainScene/Companions/Allies.cs) назначает одного хранителя. Сначала выбирается случайный уже редкий враг. При их отсутствии один из обычных бойцов становится редким даже до `rare.first`. Число бойцов в волне не меняется. Роджер, пёс и боссы исключены. Обучение и восстановление поля пропускают выбор.

Хранитель получает приёмы редкого врага своего типа и [золотую корону](../../Assets/Resources/Saga/TempleMarks.png) вместо обычной метки. Бонус к здоровью действует однократно. [PartyHud](../../Assets/Resources/Scripts/MainScene/Companions/PartyHud.cs) показывает корону и памятку с приёмом противника и гарантированной добычей. [RareDrop.Finish](../../Assets/Resources/Scripts/MainScene/Companions/RareDrop.cs) выдаёт `rare.stones`, минимум один камень, без проверки шанса. В [EnemySnapshot](../../Assets/Resources/Scripts/MainScene/Entitys/Enemys/EnemySnapshot.cs) сохраняются метка Keeper, здоровье и потраченный приём. [Сценарий храма](../../Assets/Tests/PlayMode/TempleFlowTests.cs) после загрузки проверяет прежнюю клетку хранителя и одну выдачу при двух попаданиях.

## Проверки и графика

[CompanionFlowTests](../../Assets/Tests/PlayMode/CompanionFlowTests.cs) инициирует встречи на свободном поле, проверяет бой и оглушение Бьёрна, задержку лестницы, явный переход в диалоге, прицел пса, решение с костью, повторный призыв Роджера, особый бросок и однократное начисление камней. В прогоне saga12-Play5 прошли все пять сценариев Party, включая скрытые записи альманаха и повторную отрисовку текста над пленником после просмотра справки. На снимках проверены метки рывка во время выбора шага, подпись «Связан», портреты и заголовки особых врагов. Общие итоги — в [журнале проверок](checks.md). Отдельно оценить при живой игре стоит читаемость меток на тесных мостах и доступность спасения лучника с разными билдами.

[Атлас помощников и пса](../../Assets/Resources/Saga/Companions.png) содержит три фигуры помощников и одну фигуру пса. Оригинальный прозрачный рисунок создан встроенным ImageGen. [Allies.Portrait](../../Assets/Resources/Scripts/MainScene/Companions/Allies.cs) нарезает его с учётом импортированного размера. Камень рисуется один раз в коде. Изменения сцен, префабов и ручная привязка объектов не требуются.

<details>
<summary>Промпт для Companions.png</summary>

```text
A single square RGBA Unity 2D game sprite atlas, 2 columns x 2 rows, containing four DIFFERENT original units of the same Viking dungeon game. Perfectly transparent background with no tile backgrounds, no floor, no shadow. Each character has a completely isolated silhouette centered in its own exact quadrant with a clear 7 percent transparent margin on each side inside the quadrant. The cross in the middle must be empty. Every unit shown head to toe in side 3/4 view facing the right. Strong tiny-size readability like a cartoon boardgame miniature, oversized head, short stout legs, solid pitch-black ink outlines and simple flat saturated cel shading, warm golden Nordic woodcut illustration. Family friendly, humorous and bold. No labels or numbers.
Top left: huge burly confident dark red bearded Viking warrior in green wool and brown bear fur, enormous crescent battleaxe held upright, two golden braids, bare head with topknot.
Top right: agile smiling young adult Viking archer with golden yellow hair and vivid emerald hooded cloak, holding a big ashwood bow, quiver, arrow.
Bottom left: tiny friendly ivory skeleton swordsman Roger, black eye sockets with bright orange pinpoint eyes. Wears distinctive large purple floppy feathered cap with a sweeping yellow feather, a purple scarf and brown boots, holds a very short wood sword.
Bottom right: powerful angry dark charcoal guard dog on all fours, snarling with orange eyes, huge spiked red iron collar, broken thick silver chain attached and curving beside its feet. Keep chain fully inside quadrant. No gore. All four sprites are equally high. No words, no UI elements.
```

</details>

## YG-13

TrainRoger считает улучшения для [древа](tree.md). [Проверка встреч](developer.md) задаёт одну встречу при входе на этаж. Для редких противников сохраняется предел из таблицы.

## Продолжение в середине этажа

[Allies.Capture и Resume](../../Assets/Resources/Scripts/MainScene/Companions/Allies.cs) хранят текущую встречу, факт призыва, клетку, здоровье и броню участника. Спасаемый и призванный сохраняются раздельно. При загрузке не тратится ещё одна встреча, пленник остаётся на месте, а уже вызванного помощника нельзя призвать повторно. Список редких врагов берётся из восстановленного поля. См. [сохранение хода](campaign.md).
