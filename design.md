# Дизайн интерфейса

[О проекте](README.md) · [План выпуска](docs/Roadmap.md) · [Макеты интерфейса](docs/concepts/) · [Механики и баланс](game%20design/README.md)

**[FX-03 · Быстрые анимации боссов](#fx-03)** — обновлены все клипы, подготовлены данные и патч. Перенос в Unity ожидает отдельного поручения.

**[FX-01 · Анимации боссов на 20-м и 50-м этажах](#fx-01)** — спрайты, эффекты и позы подключены в [YG-31](docs/technical/boss-motion.md).

**[FX-02 · Владыка пламени на 100-м этаже](#fx-02)** — арена, предупреждения и анимации обеих частей Владыки подключены в [YG-31](docs/technical/boss-motion.md).

**[UI-08 · Храм викингов](#ui-08)** — «Солнечный чертог» перенесён в Unity вместе с новыми дарами GD-10. В разделе собраны материалы, порядок сборки и проверки.

В [YG-20](docs/history/YG-20.md) внедрены два утверждённых варианта. «Кузница» используется в бою, «Знамёна» — в хабе и справочнике. Главное меню сохраняет прежний вид. В [YG-22](docs/history/YG-22.md) внедрены [панель талантов UI-04](#ui-04) и [боевые панели UI-05](#ui-05).

**[UI-03 · Подсказки в бою](#ui-03) внедрены в [YG-21](docs/history/YG-21.md).** Разбор атаки и взятые таланты оформлены по варианту № 1 «Кузница». На нижней панели наведите на монеты, чтобы увидеть количество самоцветов в малой рамке. Наведение на само оружие показывает его название.

В [YG-23](docs/history/YG-23.md) оформление UI-03 распространяется на [остальные описания](docs/technical/hints.md). Вверху главного меню добавлена кнопка статистики. Над площадью хаба расположен [Храм Легенд](docs/technical/legends.md) с отдельной иллюстрацией.

| Экран | Вариант и статус | Макет в игре | Исходник |
| --- | --- | --- | --- |
| UI-01 · Бой | **№ 3 «Кузница» с ячейкой оружия** | [Бой, 1920 × 1080](docs/concepts/AttackPanel/Battle/03-forge-slot.png) | [Панель по слоям](docs/concepts/AttackPanel/Forge/Forge.psd) · [Примерка в бою](docs/concepts/AttackPanel/Battle/AttackPanel.psd) |
| UI-02 · Хаб и справочник | **№ 2 «Знамёна»** | [Хаб](docs/concepts/HubInventory/02-banners.png) и [справочник](docs/concepts/HubInventory/Guide/02-banners.png), 1600 × 900 | [Hub.psd](docs/concepts/HubInventory/Hub.psd) |
| UI-03 · Подсказки в бою | **№ 1 «Кузница»** · в игре с YG-21 | [Интерактивный макет](docs/concepts/Tooltips/Forge/index.html) · [Самоцветы в бою](docs/concepts/Tooltips/Forge/Wallet.png) | [Спрайты](docs/concepts/Tooltips/Forge/PNG/) · [Атлас](docs/concepts/Tooltips/Forge/Forge.png) · [Разметка](docs/concepts/Tooltips/Forge/Forge.json) |
| [UI-04 · Панель талантов](#ui-04) | **№ 1 «Кузница»** · внедрена в YG-22 | [В бою](docs/concepts/TalentBar/Scenes/01-forge.png) · [Сборка](docs/concepts/TalentBar/Forge/index.html) | [87 деталей](docs/concepts/TalentBar/Forge/Sprites.png) · [PNG](docs/concepts/TalentBar/Forge/PNG/) · [SVG](docs/concepts/TalentBar/Forge/SVG/) · [Атлас](docs/concepts/TalentBar/Forge/TalentBar.png) · [Разметка](docs/concepts/TalentBar/Forge/TalentBar.json) |
| [UI-05 · Двойной ход, путь, справочник и квесты](#ui-05) | **№ 1 «Кузница» с расположением из № 3** · внедрено в YG-22 | [Примерка](docs/concepts/BattleHud/index.html) · [В бою](docs/concepts/BattleHud/Forge/Battle.png) | [Исходный лист деталей](docs/concepts/BattleHud/Forge/Sprites.png) · [Комплект](docs/concepts/BattleHud/Forge/README.md) · [Разметка](docs/concepts/BattleHud/Forge/Layout.json) |
| [UI-06 · Древо умений](#ui-06) | **№ 2 «Иггдрасиль»** · внедрено в YG-27 | [Сборка](docs/concepts/TalentTree/Ash/index.html) · [Состояния](docs/concepts/TalentTree/Ash/States.png) | [219 деталей](docs/concepts/TalentTree/Ash/Sprites.png) · [Комплект](docs/concepts/TalentTree/Ash/README.md) · [Разметка](docs/concepts/TalentTree/Ash/Layout.json) |
| [UI-07 · Награда за этаж](#ui-07) | **№ 3 «Знамёна» · № 1 «Тип сверху»** · внедрено в YG-27. [Эффекты № 1](#ui-07-forge) внедрены в YG-29 | [Сборка](docs/concepts/FloorRewards/Banners/Top/index.html) · [По слоям](docs/concepts/FloorRewards/Banners/Top/Layers.png) · [Состояния](docs/concepts/FloorRewards/Banners/Top/States.png) | [276 деталей](docs/concepts/FloorRewards/Banners/Top/Sprites.png) · [Комплект](docs/concepts/FloorRewards/Banners/Top/README.md) · [Разметка](docs/concepts/FloorRewards/Banners/Top/Layout.json) |
| [UI-08 · Храм викингов](#ui-08) | **№ 1 «Солнечный чертог»** · реализован в Unity вместе с GD-10 | [Интерактивное окно](docs/concepts/VikingTemple/index.html) · [Сборка по слоям](docs/concepts/VikingTemple/Kit/index.html) · [Анимация](docs/concepts/VikingTemple/Kit/Motion/index.html) | [159 спрайтов](docs/concepts/VikingTemple/Kit/README.md) · [Разметка](docs/concepts/VikingTemple/Kit/Layout.json) · [Кривые](docs/concepts/VikingTemple/Kit/Motion/Motion.json) |

В Photoshop открыть «Окно → Композиции слоёв». В файле панели можно переключать снаряжение и значения атаки. В файлах со снимками боя и хаба сохранены варианты оформления для сравнения.

## UI-01 · Панель атаки № 3 «Кузница»

<img src="docs/concepts/AttackPanel/03-forge-slot.png" alt="Топор в отдельной бордовой ячейке, подпись Атака и число на золотом поле" width="510">

**Для сборки брать [отдельные элементы «Кузницы»](docs/concepts/AttackPanel/Forge/).** [03-forge-slot.png](docs/concepts/AttackPanel/03-forge-slot.png) и композиция «03  Кузница · ячейка» в [AttackPanel.psd](docs/concepts/AttackPanel/Battle/AttackPanel.psd) служат образцом внешнего вида. У раннего рисунка `03-forge.png` и зелёного «Драккара» без рамки топор выглядел как украшение. Эти версии отклонены.

- Слева у текущего оружия своя бордовая ячейка с замкнутой золотой рамкой и срезанными углами. По ней должно быть сразу понятно, какой предмет экипирован.
- В центре тёмной шестигранной панели крупная белая надпись «Атака». Справа на золотой вставке контрастное чёрное число. Оно показывает ожидаемый урон до защиты цели.
- Положение в [боевом кадре](docs/concepts/AttackPanel/Battle/03-forge-slot.png) — слева под названием класса. При 1920 × 1080 размер области 309 × 119, центр в точке (171, 284) от верхнего левого угла.

### Как поменять оружие и число в макете

Открыть [Forge.psd](docs/concepts/AttackPanel/Forge/Forge.psd). В группе **«Снаряжение»** включить нужную иконку и скрыть предыдущую. Для броска вместе с уменьшенным топором включить слой «Направление броска». В группе **«Значение»** выбрать один видимый текстовый слой и инструментом «Текст» изменить число. Для одной цифры и двух цифр предусмотрены разные размеры. Можно менять оружие и значение независимо.

<img src="docs/concepts/AttackPanel/Forge/Examples.png" alt="Примеры смены оружия и атаки. Топор 1, Громобой 12, бросок 7, кулак 1, лук с прочерком и нож 88" width="636">

Композиции 01–06 показывают эти шесть состояний слева направо по строкам. Числа подобраны для проверки вёрстки. В 07 остаётся [пустая панель с ячейкой](docs/concepts/AttackPanel/Forge/empty.png). В 08 видны топор, подпись и «1», вырезанные из утверждённого эскиза. Для редактируемых значений в PSD подобран **Verdana Bold** с дополнительным утолщением. У единицы отличается верхний штрих. В игре используется жирное начертание `SagaHud.Readable`, общее с остальной боевой панелью.

### Отдельные элементы панели

Холст 2042 × 770 пикселей. Начало координат в левом верхнем углу. X и Y задают положение верхнего левого угла каждого PNG вместе с прозрачными полями.

| Снизу вверх | Размер, пикс. | X | Y | Назначение |
| --- | --- | --- | --- | --- |
| [Основание](docs/concepts/AttackPanel/Forge/plate.png) | 2042 × 770 | 0 | 0 | Внешняя рамка, тёмный фон и чистое золотое поле справа |
| [Ячейка](docs/concepts/AttackPanel/Forge/socket.png) | 527 × 537 | 178 | 104 | Золотой обод и бордовая подложка без предмета |
| [Топор](docs/concepts/AttackPanel/Forge/axe.png) | 366 × 431 | 271 | 155 | Сменная иконка из исходного эскиза |
| [Атака](docs/concepts/AttackPanel/Forge/label.png) | 688 × 199 | 737 | 270 | Образец начертания подписи |
| [Единица](docs/concepts/AttackPanel/Forge/value-1.png) | 278 × 394 | 1562 | 177 | Образец исходной цифры для сравнения |

Для быстрой сборки [empty.png](docs/concepts/AttackPanel/Forge/empty.png) заменяет первые два слоя. Иконки центрировать в ячейке около (442, 372) с сохранением пропорций. Центр исходной цифры — (1701, 374). В примере с двумя цифрами центр сдвинут вправо до (1713, 374), чтобы оставить отступ от диагонали.

[Увеличенный топор](docs/concepts/AttackPanel/Forge/axe-hd.png) размером 1254 × 1254 подготовлен отдельно через ImageGen. Детали рукояти и бликов слегка отличаются. В основной композиции используется вырезка [axe.png](docs/concepts/AttackPanel/Forge/axe.png) из исходного эскиза.

В примерах можно заменить топор на [«Громобой» из хаба](docs/concepts/HubInventory/Banners/Icons/thunder-axe.png), [кулак](Assets/Resources/Saga/Fist.png), [лук](docs/concepts/AttackPanel/Forge/bow.png) или [нож](docs/concepts/AttackPanel/Forge/knife.png). При броске топор занимает область 266 × 313 около центра (442, 323). Под ним [стрелка направления](docs/concepts/AttackPanel/Forge/arrow.png) занимает 297 × 88 около (442, 537). Лук и стрелка взяты из [Objects](Assets/Resources/Saga/Objects.png), нож из [Symbols](Assets/Resources/Saga/Symbols.png).

**Проверка макета.** В Photoshop повторно открыты все восемь композиций. Проверены размеры цифр 0–9 и пар 00, 11, …, 99. На экспортах с заменами 1 → 8 и 12 → 99 менялось только число, а при замене топора на кулак только содержимое ячейки. Примеры просмотрены при ширине панели 309 пикселей.

**В игре** [ForgePanel.png](Assets/Resources/Saga/ForgePanel.png) повторяет [empty.png](docs/concepts/AttackPanel/Forge/empty.png), а [ForgeAxe.png](Assets/Resources/Saga/ForgeAxe.png) — исходный [топор](docs/concepts/AttackPanel/Forge/axe.png). В `DamageMedallion.Refresh` оружие меняется вместе с экипировкой и режимом атаки. Брошенный топор сменяется кулаком. Во время прицеливания под топором видна стрелка. Белая подпись «Атака» загружается через `DataBook`. Чёрное число или «—» на золотой вставке выводится отдельным текстом. Для двух цифр поле смещается на два пикселя вправо и меняется предельный кегль. Подробный расчёт доступен при наведении на число в бою и во время осмотра поля. [Сценарии проверки](Assets/Tests/PlayMode/DamageMedallionTests.cs) охватывают оружие Викинга и Лучника, однозначное и двузначное значения и пустой колчан.

[Материалы и история вариантов](docs/concepts/AttackPanel/README.md) · [Боевой интерфейс](docs/technical/combat.md) · [DamageMedallion.cs](Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/DamageMedallion.cs)

## UI-02 · Хаб и справочник № 2 «Знамёна»

**Внедрено в Unity в YG-20.** Площадь хаба, верхняя и нижняя панели лавок и справочник используют [отдельные рамки и украшения](Assets/Resources/Saga/Banners.png) из этого варианта. [HubBanners](Assets/Resources/Scripts/Hub/HubBanners.cs) выводит надписи шрифтом Nunito Black. Главный экран игры сохраняет оформление «Резная сага».

![Выбранный макет хаба с четырьмя нижними панелями](docs/concepts/HubInventory/02-banners.png)

В [Hub.psd](docs/concepts/HubInventory/Hub.psd) выбрать «Хаб  02  Знамёна» или «Справочник  02  Знамёна». Для просмотра без Photoshop открыть локально [галерею](docs/concepts/HubInventory/index.html), нажать **2**, затем **?** на макете. «Назад» или Esc возвращает в хаб.

### Нижние панели

Четыре секции идут слева направо. Заголовки на золотых лентах. Название надетой вещи крупнее подписи «Прочность». У облика и оружия отдельные круглые медальоны с золотым ободом. Каждый золотой ромб обозначает единицу прочности.

| Секция | Как выглядит | Пример в макете |
| --- | --- | --- |
| Облик | Синяя панель, слева портрет в медальоне | «Ледяной волк», прочность 6/6, шесть ромбов |
| Оружие | Красная панель, слева экипированный топор в медальоне | «Громобой», прочность 5/5, пять ромбов |
| Рюкзак | Тёмно-бирюзовая панель с тремя отдельными квадратными ячейками | Все три пусты, в каждой крупный золотой «+» |
| Все слоты | Фиолетовая панель с кожаной сумкой и крупным счётчиком | 3/3 означает, что открыты все три ячейки. Они могут быть пустыми |

Предметы, названия, прочность, баланс и число открытых слотов берутся из игры. «Расширить» видно до открытия всех слотов. Закрытые ячейки показывают стоимость. Нажатие на занятый слот снимает предмет. В игре прочность зависит от текущего баланса и износа, поэтому числа могут отличаться от примеров на макете.

### Шрифт, верхняя панель и справочник

- В макете хаба и справочника используется [Nunito Black, 900](https://fonts.google.com/specimen/Nunito) с кириллицей. Для точного отображения редактируемых надписей в SVG нужен этот шрифт. В PNG и PSD текст растровый.
- Вверху отдельные счётчики золота и камней с зелёными круглыми кнопками «+». По центру красное знамя «Хаб» со щитами и карандашом, ниже строка подсказки. Справа синяя круглая кнопка «?» и зелёная «В меню». У зданий цветные вывески.
- **Знак вопроса и справочник должны оставаться чёткими.** Для «?» сохранён [векторный рисунок](docs/concepts/HubInventory/Banners/SVG/help.svg). В игре рисунок «?» хранится в атласе размером 184 × 184 пикселя. Пропорции сохранены, надписи книги отрисовывает TextMeshPro.
- [Макет справочника](docs/concepts/HubInventory/Guide/02-banners.png) показывает открытую вкладку «Уроки». Сверху видны также «Герои», «Враги», «Открытия», «Таланты». Уроки расположены в две колонки, снизу кнопка «Назад». Содержимое остальных вкладок на этом макете не показано.

### Где лежат отдельные элементы «Знамён»

В [папке Banners](docs/concepts/HubInventory/Banners/) собраны элементы выбранного варианта. [Исходный атлас](docs/concepts/HubInventory/Art/02-banners.png) сохранён целиком.

| Элементы | Файлы |
| --- | --- |
| Иллюстрации с прозрачным фоном | [Ледяной волк](docs/concepts/HubInventory/Banners/Icons/ice-wolf.png) · [Громобой](docs/concepts/HubInventory/Banners/Icons/thunder-axe.png) · [Рюкзак](docs/concepts/HubInventory/Banners/Icons/backpack.png) · [Щит со скрещёнными топорами](docs/concepts/HubInventory/Banners/Icons/shield.png) |
| Детали нижних панелей, SVG | [Медальон облика](docs/concepts/HubInventory/Banners/SVG/portrait-frame.svg) · [Медальон оружия](docs/concepts/HubInventory/Banners/SVG/weapon-frame.svg) · [Лента](docs/concepts/HubInventory/Banners/SVG/ribbon.svg) · [Ромб прочности](docs/concepts/HubInventory/Banners/SVG/durability.svg) · [Пустая ячейка с плюсом](docs/concepts/HubInventory/Banners/SVG/slot.svg) |
| Верхняя панель | [Кнопка «?»](docs/concepts/HubInventory/Banners/SVG/help.svg) · [Плюс у валюты](docs/concepts/HubInventory/Banners/SVG/currency-plus.svg) · [Камень](docs/concepts/HubInventory/Banners/SVG/gem.svg) · [Монета](docs/concepts/HubInventory/Banners/Icons/coin.png) |
| Справочник | [Семь иконок уроков из игры](docs/concepts/HubInventory/Banners/Lessons/) · [Монета для «Хаб и покупки»](docs/concepts/HubInventory/Banners/Icons/coin.png) |

В [Layers](docs/concepts/HubInventory/Banners/Layers/) сохранены отдельные слои размером 1600 × 900 с общим началом координат. Их можно накладывать на кадр без ручной подгонки. В SVG с иллюстрациями встроены растровые изображения.

| Слой | PNG | SVG |
| --- | --- | --- |
| Верхняя панель и подсказка | [header.png](docs/concepts/HubInventory/Banners/Layers/header.png) | [header.svg](docs/concepts/HubInventory/Banners/Layers/header.svg) |
| Вывески зданий | [signs.png](docs/concepts/HubInventory/Banners/Layers/signs.png) | [signs.svg](docs/concepts/HubInventory/Banners/Layers/signs.svg) |
| Нижние рамки, медальоны, ячейки и ромбы | [frames.png](docs/concepts/HubInventory/Banners/Layers/frames.png) | [frames.svg](docs/concepts/HubInventory/Banners/Layers/frames.svg) |
| Портрет, оружие и сумка на своих местах | [items.png](docs/concepts/HubInventory/Banners/Layers/items.png) | [Отдельные PNG](docs/concepts/HubInventory/Banners/Icons/) |
| Подписи нижних панелей и числа | [labels.png](docs/concepts/HubInventory/Banners/Layers/labels.png) | [labels.svg](docs/concepts/HubInventory/Banners/Layers/labels.svg) |
| Окно справочника с затемнением | [guide.png](docs/concepts/HubInventory/Banners/Layers/guide.png) | [guide.svg](docs/concepts/HubInventory/Banners/Layers/guide.svg) |

Сборка [атласа](docs/concepts/HubInventory/Banners/atlas.cjs) и поведение экранов описаны в документации [хаба](docs/technical/hub.md) и [справочника](docs/technical/tutorial.md). За разметку отвечают [HubView](Assets/Resources/Scripts/Hub/HubView.cs), [HubBanner](Assets/Resources/Scripts/Hub/HubBanner.cs), [HubShop.Inventory](Assets/Resources/Scripts/Hub/HubShop.cs) и [LessonBook](Assets/Resources/Scripts/Tutor/LessonBook.cs). [Остальные варианты и материалы сравнения](docs/concepts/HubInventory/README.md) оставлены для истории.

<a id="ui-03"></a>

## UI-03 · Подсказки в бою № 1 «Кузница»

Для двух больших окон выбран № 1 из [галереи подсказок](docs/concepts/Tooltips/README.md). Для гемов добавлена малая рамка. Номер № 3 у UI-01 относится к самой панели атаки, её внешний вид и ячейка оружия сохраняются. В Unity [ForgeHint](Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/ForgeHint.cs) собирает подсказки из 84 элементов [атласа](Assets/Resources/Saga/ForgeTips.png). Состав атаки, название оружия и счётчик проверяет [DamageMedallionTests](Assets/Tests/PlayMode/DamageMedallionTests.cs).

[Примерить в бою](docs/concepts/Tooltips/Forge/index.html) · [Каталог деталей](docs/concepts/Tooltips/Forge/Sprites.png) · [Размеры и пошаговая сборка](docs/concepts/Tooltips/Forge/README.md) · [Исходники SVG](docs/concepts/Tooltips/Forge/SVG/)

![Сборка из спрайтов. Разбор атаки 17, взятый талант «Ярость II» и три значения счётчика самоцветов](docs/concepts/Tooltips/Forge/Assembly.png)

### Общая сборка

1. Взять [84 отдельных PNG](docs/concepts/Tooltips/Forge/PNG/) или [Forge.png](docs/concepts/Tooltips/Forge/Forge.png) с [Forge.json](docs/concepts/Tooltips/Forge/Forge.json). В JSON есть ключи, координаты для Unity, границы нарезки и соответствие значков игровым данным. Тексты, числа, ранг и состояние выводить отдельно.
2. Собрать одну масштабируемую рамку для урона и таланта. Снизу вверх идут тень, золотой край, тёмная основа, тонкий контур, шапка со штриховкой, разделитель, уголки и пустая бордовая ячейка. В неё подставлять текущий значок. Указатель, блик и узел рисовать отдельно. Для кошелька брать детали из [wallet](docs/concepts/Tooltips/Forge/PNG/wallet/).
3. Измерять переведённый текст **Nunito 900** в TextMeshPro при заданной ширине. Сначала получить переносы, число строк и высоту, затем расставить детали. Рамку тянуть по девяти участкам, прямые полосы по трём. Уголки и значки оставлять в исходных пропорциях, узоры повторять. Не растягивать снимок готового окна.
4. Ставить окно справа от левого столбца. Двигать указатель по вертикали к источнику при смещении окна. Оставлять видимыми источник, верхнюю панель и кнопки хода. Окно пропускает ввод, закрывается при уходе с источника и его отключении. В браузерном макете последний пример остаётся открытым для сравнения.

### Разбор урона

[Кадр боя](docs/concepts/Tooltips/Scenes/01-forge-damage.png) · [DamageMedallion и DamageHint](Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/DamageMedallion.cs) · [HitPower](Assets/Resources/Scripts/MainScene/Entitys/Player/HitPower.cs)

- Наведение на **число атаки**, в том числе при осмотре наград. Сохранить `DamageHint.Inspect` и обновление уже открытого окна через `Display`. Чтение подсказки не тратит усиления.
- Ширина 488 на холсте 1920 × 1080. В шапке показывать тип удара и соответствующий значок. Для каждого источника выводить значок, название, заполнитель из точек и значение справа. Положительные бонусы мятные со знаком «+». Пустые бонусы пропускать. Порядок всех 13 источников дан в [таблице сборки](docs/concepts/Tooltips/Forge/README.md#damage).
- Итог брать из того же `HitPower.Total`, что и значение на панели. Под ним пояснение «До защиты врага и бонусов по цели». При отсутствии стрел оставить заголовок и `Damage.Empty` («Нет стрел»). В исходном макете базовый урон 1, заточка +8 и Берсерк +1 дают **10**. После ранения Ярость +2, Заряд +3 и Задор +2 дают **17**. Высота меняется с 369 до 498.

### Уже взятый талант

[Кадр боя](docs/concepts/Tooltips/Scenes/01-forge-talent.png) · [TalentBar и TalentBadge](Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/TalentBar.cs) · [TalentLesson](Assets/Resources/Scripts/Tutor/TalentLesson.cs) · [44 значка](docs/concepts/Tooltips/Forge/PNG/talents/)

- Наведение на значок **уже изученного** таланта слева при `RunGuidance.CanReadTalent`. Подсветить только этот значок. Нажатие закрывает подсказку и открывает существующий урок `OpenTalent`. Смена ранга, остатка применений или готовности закрывает устаревшую подсказку.
- Ширина 564. В шапке `Card.Icon()` и `Card.Name` с рангом. Отдельный эффект выделить золотым только там, где он есть. Ниже поместить переносимое описание. Не дублировать эффект из `Details`. Снизу отдельная плашка `Status` с галочкой, ромбом, песочными часами или минусом. Её высота также зависит от текста.
- Пример старого макета **«Ярость II»** имеет высоту 404. Эффект «+2 к урону», объяснение условия и статус «Усиление готово» меняются независимо. Фактические тексты и численные значения брать из текущей игры и локализации.

### Самоцветы при наведении на монеты

[Весь бой](docs/concepts/Tooltips/Forge/Wallet.png) · [ExpeditionBar](Assets/Resources/Scripts/MainScene/ExpeditionBar.cs) · [BattleHint.Wallet](Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/BattleHint.cs) · [Камень](docs/concepts/Tooltips/Forge/PNG/wallet/gem.png)

![Пример при наведении на нижнюю плашку с 10 000 монет. Справа открывается рамка с 30 самоцветами](docs/concepts/Tooltips/Forge/Wallet-close.png)

- Область наведения совпадает с нижней плашкой монет. Слоты под ней, клик по кошельку, подсказки рун и счётчик золота сохраняют своё поведение. Оформление применяется только к `Placement.Wallet`.
- Оставить слева монеты. Справа на той же высоте открывать малую рамку **233 × 88** с указателем влево, синей ячейкой, отдельным самоцветом, разделителем и голубым числом. Сохранить просвет до «Шага». Плашка показывает и нулевой баланс.
- Показывать `Fellowship.Stones`. При изменении баланса во время наведения обновлять число сразу. Длинное значение помещать целиком, расширяя вправо только числовую часть. В [демо](docs/concepts/Tooltips/Forge/index.html?card=wallet) можно ввести до десяти цифр.

<a id="ui-04"></a>

## UI-04 · Левая панель талантов № 1 «Кузница»

**Панель внедрена в Unity.** [Сетка](docs/technical/rewards.md) использует 43 детали оформления и 48 значков талантов и усилений. Здесь описана постоянно видимая панель под атакой. Для всплывающей подсказки при наведении уже используется [UI-03](#ui-03).

[Эталон в бою](docs/concepts/TalentBar/Scenes/01-forge.png) · [Пример сборки из отдельных PNG](docs/concepts/TalentBar/Forge/index.html) · [Лист всех деталей](docs/concepts/TalentBar/Forge/Sprites.png) · [Папка комплекта](docs/concepts/TalentBar/Forge/README.md)

![Один талант, восемь талантов после ранения, проверка плотности для двадцати талантов и примеры жетонов](docs/concepts/TalentBar/Forge/Examples/Assembly.png)

### Из чего собирать

В [PNG](docs/concepts/TalentBar/Forge/PNG/) и [SVG](docs/concepts/TalentBar/Forge/SVG/) лежат одни и те же 87 элементов. Рамки, изображения, основа кружка и символ внутри него меняются независимо.

| Детали | Количество | Назначение |
| --- | ---: | --- |
| [frame](docs/concepts/TalentBar/Forge/PNG/frame/) | 10 | Тень, золотой край, стальная подложка, внутренняя линия, шапка, штриховка, угол, узел, разделитель и нижний ромб |
| [slot](docs/concepts/TalentBar/Forge/PNG/slot/) | 14 | Тень ячейки, обод, углубление и кант для трёх состояний, блики, рамка наведения и звёздочка |
| [talents](docs/concepts/TalentBar/Forge/PNG/talents/) | 44 | Отдельный рисунок каждого таланта без рамки и числа. Исходный размер 192 × 192 |
| [counter](docs/concepts/TalentBar/Forge/PNG/counter/) | 8 | Тень, три обода, три заливки и отдельный плюс |
| [digits](docs/concepts/TalentBar/Forge/PNG/digits/) | 10 | Цифры 0–9 на прозрачном фоне |
| [labels](docs/concepts/TalentBar/Forge/PNG/labels/) | 1 | Образец русской надписи «Таланты» в кривых и PNG |

- Можно использовать отдельные файлы или [атлас 2048 × 2048](docs/concepts/TalentBar/Forge/TalentBar.png) с [разметкой TalentBar.json](docs/concepts/TalentBar/Forge/TalentBar.json). В JSON у каждого элемента есть путь к PNG и SVG. `rect` отсчитывается от левого верхнего угла, `unityRect` от левого нижнего. Оба прямоугольника заданы в пикселях текстуры.
- У деталей интерфейса два пикселя на единицу макета. `size` и `origin` заданы в единицах макета. `border` задан в пикселях текстуры в порядке слева, снизу, справа, сверху. Так, 64 пикселя границы дают 32 единицы макета. При импорте согласовать масштаб спрайта с `Canvas.referencePixelsPerUnit`. Оставить прозрачность, выключить сжатие и mip-уровни, сохранить размер атласа. Не обрезать прозрачные поля и не вращать фрагменты.
- [Готовые кружки с символом](docs/concepts/TalentBar/Forge/Examples/Counters/) пригодятся для сверки. В рабочей ячейке выводить число поверх чистой основы. Название и числовой остаток брать из данных игры, чтобы поддержать локализацию и двузначные значения.

### Размер и место панели

Ориентир — холст 1920 × 1080. Координаты ниже отсчитываются вправо и вниз от верхнего левого угла. Для привязки Unity сверху сменить знак смещения по Y. Пример расчёта есть в [ForgeBar.box и ForgeBar.draw](docs/concepts/TalentBar/Forge/preview.js).

1. Сохранить получение списка через `TalentLesson.Collect(_entries, _hero, false)` в [TalentBar.Refresh](Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/TalentBar.cs). При нуле талантов скрыть панель и вернуть нулевую высоту.
2. [QuestPanel](Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/QuestPanel.cs) задаёт `top`, обычно 350, у Стража 446. Левый верхний угол рисунка `(15, top − 5)`, ширина 312, ось по X равна 171. Сохранить место под эффекты и кошелёк. Доступная высота `A` соответствует входному `maxHeight`.
3. Сохранить порядок чтения текущей сетки. Для индекса `i` в старом списке вычислить `s = floor(√i)` и `p = i − s²`. Старые строка и столбец равны `min(p, s)` и `p < s ? s : p − s`. Пройти позиции по строкам слева направо и разложить их в новую сетку. Хранить ссылку на исходный `TalentLesson` у каждой кнопки. В файле примера значки уже перечислены в порядке чтения.
4. Размер и положение считать по формулам ниже. `n` — число талантов, `k` — число значков в конкретной строке, `r` и `j` — индексы строки и места в ней с нуля. Масштаб применяется ко всей ячейке вместе с кружком. Неполную последнюю строку центрировать.

~~~text
room = 798 − top
A = floor(room − min(0.58 × room, 75 × число видимых эффектов))
cols = ceil(√n)
rows = ceil(n / cols)
dx = min(92, 280 / cols)
dy = min(92, cols == 5 ? 60 : dx, (A − 87) / rows)
scale = min(1, dx / 92, dy / 92)
H = ceil(78 + rows × dy)
x = 156 + (j − (k − 1) / 2) × dx
y = 62 + (r + 0.5) × dy
~~~

В `QuestPanel` резервировать под панель `H + 9` с учётом тени и отступа. Без дополнительных эффектов при одном таланте `H = 170`. Для восьми получается 312 × 354, ряды 3 + 3 + 2. Центры первых двух рядов по X равны 64, 156, 248, последнего — 110 и 202. По Y это 108, 200 и 292. При двадцати талантах сетка 5 × 4 занимает 312 × 318. Двадцать значков служат примером плотности. Минимальный размер касания при множестве эффектов и щитах Стража предстоит оценить на устройстве.

### Порядок отрисовки от фона к тексту

| Слой | Привязка внутри панели |
| --- | --- |
| `frame/shadow` | Левый верхний угол (−3, 2), размер 318 × (H + 6) |
| `frame/rim → body → keyline` | У всех угол (−3, −3), размер 318 × (H + 6). Тень и эти три слоя растягивать по девяти областям с фиксированными углами |
| `frame/head` и `hatch` | Шапка от (12, 12) размером 288 × 43. Сохранять по 17 единиц с каждого края. Штриховку 12 × 12 повторять внутри шапки с отсечением по скошенным углам |
| `frame/corner` | Одна деталь в четырёх углах (0, 0), (312, 0), (0, H), (312, H). Зеркалить к центру по соответствующим осям |
| `frame/rule`, `knot` и `foot` | Разделитель от (13, 53) размером 286 × 8, по 5 единиц с краёв. Центры узлов (43, 34) и (269, 34). Нижний ромб с линиями от (126, H − 19) |
| Заголовок | Центр (156, 33), Nunito 900, размер 34, цвет `#FFFFED`, обводка `#081323`. Для одного таланта выводить `Card.Name` с рангом, как «Ярость II». При нескольких выводить `TalentLesson.Title`. Длинное имя вписывать между узлами, оставляя отступы |

Внутри каждой ячейки собрать слои `slot/shadow → rim-{state} → well-{state} → line-{state} → shine`. Для потраченного таланта использовать `shine-spent`. Размер слоёв 84 × 88. Совместить их точку (42, 42) с центром ячейки. Прозрачный запас внизу оставлен под тень.

- Рисунок брать из `lesson.Card.Icon()`. Соответствие исходной текстуре [Talents.png](Assets/Resources/Saga/Talents.png) хранится в массиве `talents` атласа. Индексы 0–29 идут по [Feat](Assets/Resources/Scripts/MainScene/Entitys/Player/RunSkills.cs), 30–43 по [TalentArt.Get](Assets/Resources/Scripts/MainScene/GameMechanics/Rewards/TalentArt.cs). Сохранять регистр имён.
- При видимом кружке центр рисунка сместить на (−3, −3), его видимая сторона 54. Без кружка оставить по центру и увеличить до 58. У исходных PNG есть поля. Сторону прямоугольника рисунка делить на `contentScale = 0.91`, пропорции сохранять.
- Кружок привязать к центру ячейки со смещением (+26, +25). Собрать `counter/shadow → rim-{state} → face-{state} → символ`. У слоёв 42 × 44 совмещать точку (21, 21). Масштаб всей группы `17.8 / 18`. Плюс размером 22 × 22 по центру. Для числа использовать Nunito 900 с выравниванием по центру, размер 26,5 для одной цифры и 19,5 для двух. Цвет `#3E1609`, для нуля `#081323`.

### Состояния и действия

| Данные [TalentLesson](Assets/Resources/Scripts/Tutor/TalentLesson.cs) в порядке приоритета | Вид |
| --- | --- |
| `Armed` | `ready`, бирюзовый обод и кружок с плюсом. Звёздочка в (−26, −32) относительно центра ячейки, размер около 11 × 14 |
| `!Armed && Left == int.MaxValue` | `normal` с золотым ободом, без кружка |
| `!Armed && Left > 0` | `normal`, золотой кружок с точным остатком применений |
| `!Armed && Left <= 0` | `spent`, стальной обод и серый кружок с нулём. Непрозрачность рисунка 54 %. Ноль и рамка остаются читаемыми |
| Наведение | Подменить только обод ячейки на `rim-hover`, показать `slot/star` размером 20 × 24. Сохранить тип кружка и остаток |

- Цель наведения и клика — вся ячейка. Для декоративных слоёв выключить `raycastTarget`. При разрешённом `RunGuidance.CanReadTalent` открывать текущую [подсказку UI-03](#ui-03) через `ForgeHint.Open` и `Talent(_lesson)`. При клике закрывать её и вызывать `OpenTalent(_lesson)`.
- При выходе указателя, отключении кнопки, смене `Card.Id`, ранга, остатка или готовности закрыть устаревшую подсказку. Сохранить обновление и короткий акцент на значке при изменении его состояния. Изменение размеров панели не должно менять выбранный талант.
- Исходный макет после ранения в порядке чтения — Ярость «+», Стойкость «0», Заряд «+», затем «1», «1», «+», «2» и значок песочных часов без кружка. Точные ключи `fury, guard, Charge, Split, Stock, Grit, Press, speed` и значения обоих кадров есть в `example`. Контрольные проверки и границы макета перечислены в [описании комплекта](docs/concepts/TalentBar/Forge/README.md).

<a id="ui-05"></a>

## UI-05 · Панели боя «Кузница» с этажом по центру

**Панели внедрены в Unity.** Основа взята из варианта № 1 «Кузница», расположение и размеры двух верхних плашек из № 3 «Северное сияние». Этаж всегда стоит на оси экрана. Отсчёт, «Ходи дважды!» и «Ещё ход!» занимают одно и то же место справа от него. Путь под здоровьем меняет цвет.

[Открыть итоговую примерку](docs/concepts/BattleHud/index.html) · [Кадр 1920 × 1080](docs/concepts/BattleHud/Forge/Battle.png) · [Комплект для сборки](docs/concepts/BattleHud/Forge/README.md) · [Лист всех деталей](docs/concepts/BattleHud/Forge/Sprites.png)

![Слева цвет выбранного пути, по центру надпись с номером этажа, справа четыре состояния индикатора](docs/concepts/BattleHud/Forge/States.png)

Строки сравнения показывают независимые признаки. У любого пути возможны любой этаж и любое состояние хода. Кнопки в примерке меняют только оформление поверх одного кадра. Портрет, герои, квесты и таланты в примере сохраняются для сравнения.

### Файлы и сборка

| Материал | Для чего использовать |
| --- | --- |
| [86 PNG](docs/concepts/BattleHud/Forge/PNG/) и [86 SVG](docs/concepts/BattleHud/Forge/SVG/) | В YG-25 у квестов с золотом своя [монета](docs/concepts/HubInventory/Banners/Icons/coin.png) и сумма. У квестов с продолжением показан пергамент с подписью «Квест». Исходные кадры относятся к YG-22. |
| [18 готовых основ](docs/concepts/BattleHud/Forge/Blanks/) | Быстрая сборка без подписи. На основах пути также отсутствует шлем, а у этажа отсутствует число. Для двойного хода уже собраны жетон и знак состояния |
| [BattleHud.png](docs/concepts/BattleHud/Forge/BattleHud.png) и [BattleHud.json](docs/concepts/BattleHud/Forge/BattleHud.json) | Атлас RGBA 2048 × 2048, имена спрайтов, прямоугольники, границы растяжения и цвета путей |
| [Layout.json](docs/concepts/BattleHud/Forge/Layout.json) | Координаты, размеры и очерёдность слоёв. В `groups` общие элементы, в `variants` смена пути, этажа и двойного хода. В `optional` компактная сводка и примеры заполнения шкал |
| [draw.js](docs/concepts/BattleHud/Forge/draw.js) | Воспроизводимый пример сборки. Функция `compose` вычисляет слои, `draw` собирает их из спрайтов. Тексты и значения рисуются отдельно |

1. Для исходных деталей масштаб 2 пикселя на единицу макета. В `BattleHud.json` поле `rect` отсчитывается от левого верхнего угла, `unityRect` от левого нижнего. Границы `border` заданы в пикселях текстуры в порядке слева, снизу, справа, сверху. `size` и `origin` заданы в единицах холста. Для исходного масштаба согласовать Pixels Per Unit с удвоенным `Canvas.referencePixelsPerUnit`.
2. Сохранить альфа-канал и поля вокруг рисунков. При импорте атласа оставить размер 2048, отключить поворот, обрезку, сжатие и mip-уровни. Слоям с `border` задать `Image.Type.Sliced`. Углы, шлем, знаки, жетоны и цифры сохраняют пропорции. Повторять штриховку плиткой 12 × 12 с отсечением по внутреннему контуру.
3. Для прямоугольника `(x, y, w, h)` слои [общей рамки](docs/concepts/BattleHud/Forge/PNG/frame/) занимают `(x − 4, y − 4, w + 8, h + 12)` с полями под тень. Порядок от фона к зрителю — `shadow → rim-gold → цветная вставка → hatch → keyline`. У обычных кнопок добавить `corner` сверху слева и повёрнутый на 180° снизу справа. У двойного хода вместо углов используются блики.
4. Поверх рамки рисовать смысловой знак и текст. В `Layout.json` у текста заданы `centerX`, базовая линия `baseline`, кегль `size`, цвет, обводка и ограничение ширины. Использовать [Nunito 900](Assets/Resources/Fonts/Nunito-900.ttf) и локализованные строки игры. [Надписи в кривых](docs/concepts/BattleHud/Forge/SVG/labels/) и [отдельные цифры 0–9](docs/concepts/BattleHud/Forge/PNG/digits/) приложены для сверки и ручной сборки. Оставить обработку ввода на родительских кнопках. Отключить `raycastTarget` на декоре.

### Где стоят панели

Холст 1920 × 1080. Координаты видимых рамок даны от верхнего левого угла, X направлен вправо, Y вниз. Тени в размер рамок не входят. Для верхней привязки Unity смещение по Y отрицательное.

| Элемент | X, Y | Ширина × высота | Привязка |
| --- | --- | --- | --- |
| Путь `ClassName` | 15, 150 | 228 × 70 | Под портретом, сверху слева |
| Древо | Центр 287, 185 | Круг диаметром 80 | Отдельная кнопка справа от пути |
| **Этаж** `Floor` | **828, 12** | **264 × 95** | Верхний центр, смещение **(0, −59.5)** |
| **Двойной ход** `DoubleTurn` | **1127, 11** | **377 × 104** | Верхний центр, смещение **(+355.5, −63)** |
| Справочник `Help` | 1542, 10 | 108 × 94 | Верхний правый угол, смещение (−324, −57) |
| Меню `Pause` | 1677, 12 | 219 × 91 | Верхний правый угол, смещение (−133.5, −57.5) |
| Квесты `QuestPanel` | 1566, 145 | 335 × 784 | У правого края, отступ 19 |

**Этаж привязать независимо от всех соседей.** Для [SagaHud.Place](Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/SagaHud.cs) у этажа точка привязки `(0.5, 1)`, pivot `(0.5, 0.5)`, смещение по X всегда ноль. Между правым краем этажа и двойным ходом 35 единиц, от двойного хода до справочника 38. При скрытии индикатора его место освобождается. Не перераспределять ширину общей строки. На других размерах холста вычислять центр по фактической ширине.

**Центрировать «Этаж» и номер как одну надпись.** Сохранить получение значения из [ScoreManager.DisplayStage](Assets/Resources/Scripts/MainScene/Entitys/Player/Mechanics/ScoreManager.cs). Измерить видимую ширину слова `a` при кегле 36 и золотого числа `b` при кегле 48. Для середины экрана `C` поместить центр слова в `C − (12 + b) / 2`, центр числа в `C + (a + 12) / 2`. Общая базовая линия по Y равна 74,5. Пересчитывать при смене этажа и языка. В [примерке](docs/concepts/BattleHud/index.html) включить «Ось экрана», проверить 1, 21 и 100, затем скрыть и вернуть индикатор.

### Цвет выбранного пути

При каждом `RefreshClass` в [RunGuidance](Assets/Resources/Scripts/Tutor/RunGuidance.cs) обновлять текст и вставку одной операцией. Ключ — `_player.Build.Path`. Название брать из [PathGuide.Title](Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/PathGuide.cs). Не определять путь по подписи или языку. Сохранять правильную вставку при восстановлении вылазки, выборе пути после старта и сбросе героя.

| Путь | Заливка | Отдельный слой | Готовая основа |
| --- | --- | --- | --- |
| `HeroPath.Berserker` · Берсерк | **Красная** | [path/berserker](docs/concepts/BattleHud/Forge/PNG/path/berserker.png) | [Берсерк](docs/concepts/BattleHud/Forge/Blanks/Path-Berserker.png) |
| `HeroPath.Guardian` · Страж | **Синяя** | [path/guardian](docs/concepts/BattleHud/Forge/PNG/path/guardian.png) | [Страж](docs/concepts/BattleHud/Forge/Blanks/Path-Guardian.png) |
| `HeroPath.Thrower` · Метатель | **Зелёная** | [path/thrower](docs/concepts/BattleHud/Forge/PNG/path/thrower.png) | [Метатель](docs/concepts/BattleHud/Forge/Blanks/Path-Thrower.png) |
| До выбора пути, Лучник, Снайпер, Следопыт | Нейтральная тёмная сталь в макете. Отдельные цвета не согласованы | [frame/enamel](docs/concepts/BattleHud/Forge/PNG/frame/enamel.png) | [Нейтральная](docs/concepts/BattleHud/Forge/Blanks/Path-Neutral.png) |

Золотая рамка и [шлем](docs/concepts/BattleHud/Forge/PNG/path/helmet.png) общие. Центр шлема (55, 185), ширина поля названия 140, центр (152, 185), кегль до 32. Цвет относится только к плашке пути. Кнопка дерева, этаж, здоровье, атака и квесты сохраняют свои цвета. Нажатие на название по-прежнему открывает `OpenClass`, на круглую руну — `OpenTree`. Отдельно сохранить кнопку дерева в режиме осмотра.

### Двойной ход

У [DoubleTurnBadge](Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/DoubleTurnBadge.cs) сохранить условие показа и приоритет проверок. Использовать `Remaining` и `BonusTurn` из [SpeedManager](Assets/Resources/Scripts/MainScene/Entitys/Player/Mechanics/SpeedManager.cs). Ближайшее срабатывание с учётом «Ловкости» уже рассчитано. Новый таймер и обработчик нажатия не нужны.

| Проверка по порядку | Оформление из [turn](docs/concepts/BattleHud/Forge/PNG/turn/) |
| --- | --- |
| `MSManager.MapHollow` или `(!BonusTurn && Remaining <= 0)` | Скрыть индикатор целиком. Этаж остаётся по центру |
| `BonusTurn` | [Бирюзовая основа](docs/concepts/BattleHud/Forge/Blanks/Turn-bonus.png), обод `rim-cyan`, фиолетовый жетон `face-bonus`, знак `plus-one` и «Ещё ход!» |
| `Remaining == 1` | [Золотая основа](docs/concepts/BattleHud/Forge/Blanks/Turn-ready.png), красный жетон `face-ready`, знак `times-two` и «Ходи дважды!» |
| `Remaining > 1` | [Синяя основа](docs/concepts/BattleHud/Forge/Blanks/Turn-waiting.png), `face-waiting` и песочные часы. Надпись «Двойной ход», строка «Осталось ходов» и число в отдельном кружке |

Центр жетона (1183, 62). Слои `shadow → rim → face → gloss → знак`. Справа по X = 1358 центр подписи. В состоянии отсчёта центр кружка с числом (1465, 79). Состояния различаются и знаком, и текстом, и цветом.

### Справочник, меню, здоровье и квесты

- [Вопросительный знак](docs/concepts/BattleHud/Forge/PNG/buttons/question.png) вместе с точкой рисовать отдельным спрайтом поверх синей вставки. Центр (1596, 55). Сохранить `OpenLessons`. [Три полоски меню](docs/concepts/BattleHud/Forge/PNG/buttons/menu.png) и надпись разделены. Текущие действия паузы и содержимое справочника не меняются.
- [Обрамление здоровья](docs/concepts/BattleHud/Forge/PNG/health/) состоит из трёх деталей края и двух колец. Подгонять длину прямого участка под действующую полосу, включая укороченную обучающую версию. Портрет, сердца и числа остаются игровыми.
- В [QuestPanel](Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/QuestPanel.cs) сохранить показ со второго этажа при наличии целей и открытие достижений по всей панели, кроме стрелок сворачивания, с текущими проверками. Собрать [общую рамку и карточки](docs/concepts/BattleHud/Forge/PNG/quest/), затем [кнопку 300 × 78](docs/concepts/BattleHud/Forge/Blanks/Quests.png) со свитком, текстом и стрелками. У карточек размер 302 × 203, начало (1582.5, 266), шаг по Y равен 216. Иконка, цель, прогресс, замок и награда меняются отдельно. Заполнение ограничивать долей прогресса на отрезке 151 × 12. В игре использовать актуальные цели и награды.
- **Сводка и уведомление.** [PartyHud](Assets/Resources/Scripts/MainScene/Companions/PartyHud.cs) размещает `FieldReport` слева от этажа в (601, 12), 204 × 95. Сохранены значок события и вызов `Briefing`. На арене здесь находятся цель и здоровье босса. [Уведомление](Assets/Resources/Scripts/MainScene/GameMechanics/Achievements/Notification.cs) появляется ниже верхнего ряда. При одновременном показе сводки, уведомления и двойного хода этаж остаётся на оси экрана.
- **Сворачивание квестов.** В [игре](docs/technical/combat.md) у стрелок справа отдельная область 77 × 78. По нажатию остаётся шапка со стрелками вниз. Повторное нажатие возвращает актуальные карточки. Заголовок и сами карточки открывают полный список.

[Проверки макета и ограничения](docs/concepts/BattleHud/Forge/README.md) · [Архив пяти исходных эскизов](docs/concepts/BattleHud/variants.html). Для сборки использовать итоговый комплект из `BattleHud/Forge`. У раннего варианта «Кузница» положение этажа и цвет пути устарели.

<a id="ui-06"></a>

## UI-06 · Древо умений «Иггдрасиль»

**Вариант № 2 внедрён в Unity в [YG-27](docs/history/YG-27.md).** Это полноэкранное древо из боя и осмотра наград. Левую панель взятых талантов описывает [UI-04](#ui-04).

[Сборка из спрайтов](docs/concepts/TalentTree/Ash/index.html) · [Кадр 1920 × 1080](docs/concepts/TalentTree/Ash/Assembly.png) · [Состояния](docs/concepts/TalentTree/Ash/States.png) · [Все детали](docs/concepts/TalentTree/Ash/Sprites.png) · [Исходный эскиз № 2](docs/concepts/TalentTree/Scenes/02-ash.png)

### Материалы для переноса

Брать комплект из [TalentTree/Ash](docs/concepts/TalentTree/Ash/README.md). [PNG](docs/concepts/TalentTree/Ash/PNG/) содержат отдельные детали с альфа-каналом, [SVG](docs/concepts/TalentTree/Ash/SVG/) — исходники масштабируемых элементов. Там же лежат [атласы](docs/concepts/TalentTree/Ash/Atlas/) и [описание прямоугольников](docs/concepts/TalentTree/Ash/Atlas.json). Все размеры экрана, ключи талантов, соответствия иконок, кривые и примеры границ текста собраны в [Layout.json](docs/concepts/TalentTree/Ash/Layout.json). Изображения Assembly, States и Sprites служат для сверки. Все надписи, числа, ромбы и шкалу собирать в отдельных слоях.

### Геометрия и порядок слоёв

Система координат 1600 × 900. Начало слева сверху, X вправо, Y вниз. Масштаб для 1920 × 1080 равен 1,2. Вписывать весь экран единым коэффициентом, выравнивать по центру. В Unity для прямоугольника с верхней левой привязкой и таким же pivot использовать (x, −y). Центры медальонов заданы для pivot (0,5, 0,5). При другом соотношении сторон расширять фон, сохраняя пропорции кругов и ширину обводки.

| Слой снизу вверх | Положение и состав |
| --- | --- |
| Фон | [Dungeon](Assets/Resources/Saga/Dungeon.png) на весь экран с сохранением пропорций. Поверх положить полупрозрачную вуаль `field/veil`. |
| Шапка | «Назад» в (36, 22,5), 221 × 73. Заголовок «Древо умений» с центром (800, 59), боковой узор `ornament/title` зеркально с двух сторон. Счётчик в (1233, 18), 331 × 82. |
| Разделы | С (36, 123) полоса 1030 × 74. Слева направо «Таланты пути», «Общие», «Усиления», «В вылазке». Ширины 282,19 / 199,97 / 222,20 / 286,64. Интервал 13. Подпись и значок центрировать вместе. |
| Поле | В (36, 212) прямоугольник 1030 × 550. По порядку `field/surface`, `inset`, `edge`. Край выступает на 4 со всех сторон. Внутреннюю область обрезать по скруглениям 78 / 12 / 78 / 12 с отступом 2. |
| Иллюстрация | На вкладке пути разместить слои [дерева](docs/concepts/TalentTree/Ash/PNG/tree/) в одном прямоугольнике. Сначала ореол и ствол, затем ветви, корни и левая листва. Повторить ветви и корни зеркально по X, добавить правую листву и огоньки. |
| Связи и путь | Поверх рисунка расположить соединения, затем ореол портрета, обод, подложку, портрет 135 × 135 и именную табличку. Центр портрета внутри поля (515, 250). Линии начинаются под ним в (515, 266). |
| Таланты | Поверх линий поместить тени, подложки, рамки, значки, галочки, подписи и ромбы. Отмеченный для чтения узел поднять над остальными. Зону действия дать и значку, и названию. Декор и линии не должны перехватывать нажатия. |
| Пути | В (36, 778) полоса 1030 × 87 с промежутками 13. У Викинга три кнопки шириной около 334,67. У Лучника две по 508,5. |
| Описание | Справа в (1086, 123), 478 × 742. Поля слева и справа 32, сверху 30, снизу 32. Ширина текста 414. |

### Ветви и смена пути

Внутренняя система поля начинается в (38, 214) экрана. В [разметке](docs/concepts/TalentTree/Ash/Layout.json) массив `paths[путь].slots` задаёт порядок по коду таланта. Для N ячеек взять `links[N]`. Каждая запись хранит центр `anchor`, прямоугольник `rect` в формате x, y, ширина, высота и четыре точки кубической кривой `cubic` от портрета к значку.

| Путь | Цвет плашки | Раскладка и порядок центров |
| --- | --- | --- |
| Метатель | Зелёный · green | [8 линий](docs/concepts/TalentTree/Ash/PNG/links/8/) · (109, 141), (327, 84), (703, 84), (921, 141), (121, 344), (337, 408), (693, 408), (909, 344) |
| Берсерк, Страж | Красный · red, синий · blue | [6 линий](docs/concepts/TalentTree/Ash/PNG/links/6/) · (176, 169), (372, 86), (658, 86), (854, 169), (228, 383), (802, 383) |
| Снайпер, Следопыт | Фиолетовый · indigo, бирюзовый · pine | [2 линии](docs/concepts/TalentTree/Ash/PNG/links/2/) · (221, 249), (809, 249) |

Например, для «Пригвоздить» взять [основу 03-wood](docs/concepts/TalentTree/Ash/PNG/links/8/03-wood.png). В тот же прямоугольник поверх неё положить [03-mint](docs/concepts/TalentTree/Ash/PNG/links/8/03-mint.png), если талант действует, иначе [03-amber](docs/concepts/TalentTree/Ash/PNG/links/8/03-amber.png). Аналогично для каждой линии. При смене пути заменять набор целиком. При изменении активности достаточно заменить цветную жилку. Выбор карточки для чтения не меняет цвет линии. Соединения показывают принадлежность к пути, порядок получения наград остаётся игровым.

### Состояния медальона и кнопок

Для медальона пути использовать [orb](docs/concepts/TalentTree/Ash/PNG/orb/) размером 98 × 98. Для ячеек сетки предусмотрены [socket](docs/concepts/TalentTree/Ash/PNG/socket/) 100 × 100 и [small](docs/concepts/TalentTree/Ash/PNG/small/) 70 × 70. Сочетать одноимённые `face-*` и `ring-*` без смещения. Тень ниже на 5. Значок по центру занимает 87% внутреннего диска. Портреты занимают 108% и обрезаются по окружности.

| Состояние | Представление |
| --- | --- |
| Не открыто · locked | Серый обод и [вопрос](docs/concepts/TalentTree/Ash/PNG/glyph/question.png). Имя и эффект скрыты. Подпись «Закрыто», без ромбов. При осмотре дать общую подсказку. Закрытый путь использует sealed. |
| Открыто ранее · known | Стальной обод, обычная иконка и имя. Ромбы показывают текущий ранг вылазки, поэтому могут быть пустыми. |
| В вылазке · active | Мятный обод и линия. Поверх значка справа сверху соединить круг `badge/circle` с `glyph/check-ink`. Размер 34 × 34, в компактной сетке 25 × 25. Выступ вправо 6, вверх 7. |
| Выбрано для чтения · selected | Золотой обод, красная вставка, свечение и два зеркальных указателя. У круглого узла заменить и табличку. Сохранять исходные значок либо вопрос, галочку, цвет линии и число ромбов. |
| Наведение, нажатие, фокус | Яркость группы 116% при наведении и 135% при нажатии, возврат к 100% при отпускании вне зоны. Фокус с клавиатуры — контур 3 с отступом 4. Закрытая кнопка ранга показывает замок, не реагирует на нажатие. |

Текст имени под медальоном с отступом 6. Пустые и заполненные [ромбы](docs/concepts/TalentTree/Ash/PNG/rank/) размещать по центру вторым рядом. Для повторяемых усилений вместо ромбов показывать ×N. Все кнопки собирать из вставки и обода. У верхних вкладок обычная вставка teal и золотой обод, у активной — amber и тёмный значок. У нижней вкладки `idle` или `selected` определяется просматриваемым путём. Галочка остаётся у пути, который реально выбран в вылазке.

### Разделы и правая карточка

- **Таланты пути** показывают выбранную ветвь. Нажатие на портрет открывает её описание. Счётчик в шапке открывает карточку героя. В «Общих» видны 16 общих талантов, в «Усилениях» — Заточка, Закалка, Доспех, Двойной ход и Сила Роджера. Для Заточки выбрать топор или лук по герою.
- **В вылазке** собирает активные способности и усиления без корня и кнопки пути. Повторные выдачи одного улучшения занимают одну ячейку с количеством. При пустом списке показать «Пока нет талантов» и «К путям». Счётчик раздела равен числу видимых сгруппированных ячеек.
- Для трёх списков скрыть рисунок и соединения, оставить поле. Сетка по центру 1016 × 497. До четырёх элементов идут в одну строку, пять или шесть в три колонки, далее в четыре. Последний ряд центрировать. При девяти элементах и более брать small. Когда элементов больше 16, сохранить четыре видимых ряда с шагом 124,25 и включить вертикальную прокрутку только внутри списка. При открытии описания сохранять позицию прокрутки.
- Собрать [панель описания](docs/concepts/TalentTree/Ash/PNG/panel/) из тени, подложки, штриховки, внешней и внутренней линий. Один угол отразить по X и Y для остальных трёх, отступ 6. По вертикали идут категория, [лучи со свечением и медальон](docs/concepts/TalentTree/Ash/PNG/relic/) 150 × 150, название, состояние, кнопки ранга либо разделитель, эффект, пояснение и нижняя строка ограничения или срока. При предупреждении заменить цвет строки и часов.
- **Шрифты** — [Ponomar](Assets/Resources/Fonts/Ponomr/Ponomar-Regular.ttf) 62 в шапке и [Nunito 900](Assets/Resources/Fonts/Nunito-900.ttf) для остального. Пути 30, названия талантов 22, в плотной сетке 19. Название в карточке 43 или 35, эффект 31 или 28, описание 25 или 22, нижняя строка 21 или 19. Выбирать меньшую ступень для длинного текста. Числа и игровые значения выделять золотым.

### Источник данных и ограничения

При будущем переносе получать снимок [TalentTree.For](Assets/Resources/Scripts/MainScene/GameMechanics/Rewards/TalentTree.cs). Ключи и ранги сверять с `unlocks` в Layout.json. Использовать фактические Known, Active, Count, Rank, MaxRank, Name, Icon, Effect, Description, Warning, Duration и данные наград. Макетные профили и числа не переносить в игру.

У исходных талантов пути и «Двойного хода» несколько отдельных открытий объединяются в один медальон. В карточке дать кнопки 64 × 43 с шагом 74, у «Ловкости» четыре ранга, у остальных исходных талантов два. Просмотр разрешён для тех ключей, которые открыты. Взятый ранг и просматриваемый ранг хранить раздельно. Для умений с одним ключом `feat.*` показывать текущий уровень либо знакомый базовый вариант.

Счётчик в шапке считать по открытым ключам до объединения, исключая корень. Всего у Викинга 58, у Лучника 32. Шкала 205 × 9 заполняется слева направо по отношению открытых ключей к общему числу. Подсветка или чтение не открывают талант и не меняют вылазку.

Сохранить [условия входа и возврата](docs/technical/tree.md) и владельца окна [TreeView](Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/TreeView.cs). Во время просмотра поле заблокировано. «Назад» возвращает в бой либо к тому же набору предложенных наград. Фон окно не закрывает. Веб-переключатели профиля и героя нужны только для проверки. В [комплекте](docs/concepts/TalentTree/Ash/README.md) перечислены проверки и границы готовности.

[Архив пяти вариантов](docs/concepts/TalentTree/index.html) · [Лист сравнения](docs/concepts/TalentTree/Comparison.png)

<a id="ui-07"></a>

## UI-07 · Выбор награды после этажа

**Утверждены оформление № 3 «Знамёна» и размещение № 1 «Тип сверху».** Верхняя метка показывает тип награды. Под медальоном всегда видны путь, принадлежность к общим талантам или категория. Внедрено в Unity в [YG-27](docs/history/YG-27.md).

**Для анимации утверждён № 1 «Искры кузни».** [Все эффекты и каждый слой отдельно](docs/concepts/FloorRewards/Banners/Top/Motion/Forge/index.html) · [Ролик](docs/concepts/FloorRewards/Banners/Top/Motion/01-forge.mp4) · [Комплект для переноса](docs/concepts/FloorRewards/Banners/Top/Motion/Forge/README.md) · [Архив трёх вариантов](docs/concepts/FloorRewards/Banners/Top/Motion/README.md). В YG-29 анимация перенесена в [Unity](docs/technical/rewards.md).

[Сборка из PNG](docs/concepts/FloorRewards/Banners/Top/index.html) · [Порядок слоёв](docs/concepts/FloorRewards/Banners/Top/Layers.png) · [Состояния](docs/concepts/FloorRewards/Banners/Top/States.png) · [Комплект и проверки](docs/concepts/FloorRewards/Banners/Top/README.md)

[Два пути](docs/concepts/FloorRewards/Banners/Top/Paths.png) · [Три таланта](docs/concepts/FloorRewards/Banners/Top/Trio.png) · [Четыре награды](docs/concepts/FloorRewards/Banners/Top/Assembly.png) · [Шесть наград](docs/concepts/FloorRewards/Banners/Top/Compact.png)

### Источники и сборка окна

В [папке Top](docs/concepts/FloorRewards/Banners/Top/) лежат [276 отдельных PNG](docs/concepts/FloorRewards/Banners/Top/PNG/), [257 SVG](docs/concepts/FloorRewards/Banners/Top/SVG/), [49 заготовок без текста](docs/concepts/FloorRewards/Banners/Top/Blanks/) и [каталог](docs/concepts/FloorRewards/Banners/Top/Sprites.png). [Layout.json](docs/concepts/FloorRewards/Banners/Top/Layout.json) хранит размеры, порядок деталей, их положение, привязки значков к наградам и геометрию линий. [Atlas.json](docs/concepts/FloorRewards/Banners/Top/Atlas.json) содержит размеры оригиналов, границы нарезки и координаты на [семи листах](docs/concepts/FloorRewards/Banners/Top/Atlas/).

1. Сохранить игровое поле. Поверх него положить отдельное затемнение `window/shade`. В осмотре вернуть видимость поля, кнопку «К наградам» и доступные в игре области просмотра.
2. Собрать заголовок из отражённых хвостов, полотна, узора, обода и двух топоров. Заголовок набрать Ponomar Regular 56, подзаголовок Nunito 900 размером 27, для длинной строки 17. Показать номер пройденного этажа либо подсказку выбора пути Лучника. При выборе пути Викинга оставить только заголовок по центру полотна. Значок галочки отдельный.
3. Разместить «Осмотр» справа, доступный переброс слева. Кнопку лечения показывать внизу только при доступном бонусе. Основа, обод, блик, пиктограмма и подпись разделены. При лечении верхний заголовок уменьшить до 92% и поднять, чтобы метки не задевали его.
4. Размер макета 1600 × 900. Начало координат в левом верхнем углу. При 1920 × 1080 общий масштаб 1,2. Для других размеров вписывать всё окно с сохранением пропорций. Прямоугольники окна и сетки заданы в `window` и `examples`. Не обрезать выступающие верхние крепления, метки и подсветку фокуса.

| Число карт | Размер одной карты | Расположение |
| --- | --- | --- |
| 2 или 3 | 433 × 670 | Один ряд по центру, интервал 28 |
| 4 | 368 × 670 | Один ряд по центру, интервал 16 |
| 5 или 6 | 487 × 320 | Два ряда с интервалом 17 в обеих осях. Внизу две или три карты по центру |

### Порядок отрисовки карточки

Читать `sprites` в Layout.json в пределах указанного `size`. Рисовать элементы `parts` по очереди в прямоугольниках `box`. При `mirror` отражать только указанную деталь по горизонтали. Подстановки `{tone}` берут цвет ткани, `{mat}` — материал метки или кнопки. Координаты внутри карточек приведены в `cards`. Ширина метки пути зависит от содержимого.

1. **Основа.** Для высокой карточки взять `flag`. Снизу вверх идут полотно, узор, кант, пунктирный шов, тёмная вставка, её рамка, фактура, перекладина, петли, заклёпки и нижний ромб. Для короткой брать `compact` с собственным ободом, заливкой и швом.
2. **Иллюстрация.** На высокой карточке разместить `field`, затем эффекты «Искры кузни». В статическом макете и YG-27 слой по номеру позиции содержит для двух верхних редкостей семь искр, для остальных три. В `medal` раздельно лежат отражённые крылья, засветка, золотая рамка, цветной центр, свечение, заклёпки и блик. Внутри центрировать сменный значок без искажения пропорций. В компактном виде медальон слева.
3. **Две метки.** Поместить `kind` по центру перекладины на высоте −3, размер 192 × 44. Ленту `scope` расположить под значком на высоте 227. Её ширина для пути 258, для общих талантов 187, для большинства категорий 197. У компактной карточки тип вверху слева над иконкой, вторая метка над названием справа. Подписи и значки оставлять самостоятельными объектами.
4. **Редкость.** Порядок цветов от первой до пятой — серый, зелёный, синий, фиолетовый, красный. Брать фактическую редкость из данных. Повторять `tier/star` от одного до пяти раз рядом с её названием. При выборе пути использовать цвет пути и орнамент `tier/path` без звёзд.
5. **Название и эффект.** На высокой карте лента имени начинается на высоте 277, эффект на 342, описание на 411, строка ранга и срока на 520, «Выбрать» на 564. На компактной карте под значком и названием идёт разделитель `rule/summary`, затем описание на всю ширину. Снизу слева срок и ранг, справа кнопка. Текст Nunito 900, числа выделены золотым. Предупреждение со знаком опасности заменяет срок, ранг остаётся. На пяти картах путей скрыть часы и срок. Для Берсерка показать «+3 сердца · +1 к урону» с актуальными числами из баланса и оставить предупреждение об удвоенном уроне по игроку. Учитывать переносы и подбирать размер до нижнего предела 15. Не запекать в рисунок название, описание, числа, звёзды и наименование пути.

### Правила меток

| Источник | На перекладине | Под медальоном |
| --- | --- | --- |
| `IsPath` | Флажок и «Путь» | Категория пути. В медальоне портрет |
| `TalentOwner` задан | Книга и «Талант» | При `HeroPath.None` дерево и «Общие», иначе портрет и название пути |
| `dash`, `strike`, `ward`, `heal2`, `heal3`, `heal4`, `gold`, `power` | Молния и «Разовая» | Категория. Внизу отдельно указать момент действия |
| `heart`, `edge`, `armor`, `roger` | Две стрелки и «Усиление» | Здоровье, урон, защита или помощник. Срок до конца вылазки |

Проверять путь и владельца таланта до категории награды. «Двойной ход» остаётся общим талантом. Для «Заточки» выбирать значок топора или лука по герою. Цвет портрета и ленты пути независим от редкости. Берсерк отмечен красным, Страж синим, Метатель зелёным, Снайпер фиолетовым, Следопыт бирюзовым. В `offers` приведены 150 сочетаний. Для повторяющихся кодов умений учитывать ранг. Баланс и игровые тексты брать из текущих данных игры.

### Выбор и связи

Подсвечивать всю карточку при наведении и клавиатурном фокусе. При фокусе добавить светлый контур. При нажатии использовать смещение из раздела «Искры кузни». Выбор доступен по всей карте. При подтверждении блокировать повторный выбор, показать галочку и зелёную кнопку, остальные карты приглушить. В `interaction` сохранены параметры исходного статического макета. Осмотр и возврат сохраняют раздачу. Фон не закрывает окно и не выдаёт награду. Демо-кнопки смены раздачи, слоёв и сброса в игровой экран не переносить.

[Линии между талантами](docs/concepts/FloorRewards/Banners/Top/Links.png) сохранены отдельно в [PNG](docs/concepts/FloorRewards/Banners/Top/PNG/links/) и [SVG](docs/concepts/FloorRewards/Banners/Top/SVG/links/). При открытии [древа UI-06](#ui-06) использовать одну из схем на 2, 6 или 8 узлов. Сначала нарисовать `wood`, затем `amber` для закрытого или знакомого узла либо `mint` для активного. Обе картинки имеют общий `rect`. Медальоны рисовать поверх в точках `anchor`. В окне раздачи карты представляют самостоятельные варианты выбора, поэтому соединения между ними не рисуются.

<a id="ui-07-forge"></a>

### UI-07 · Анимация «Искры кузни» № 1

Основой служат «Знамёна» с типом сверху. Сохранить ткань цвета редкости, две метки, размеры карт, тексты и целую область выбора. Золотой свет обозначает внимание игрока, зелёная кнопка с галочкой подтверждает выбор. Эффекты одинаково доступны для талантов, путей и других наград.

В [Effects.json](docs/concepts/FloorRewards/Banners/Top/Motion/Forge/Effects.json) собраны точки привязки, контуры и ссылки на [38 отдельных описаний](docs/concepts/FloorRewards/Banners/Top/Motion/Forge/Clips/). [15 текстур PNG](docs/concepts/FloorRewards/Banners/Top/Motion/Forge/PNG/) также уложены в [единый атлас](docs/concepts/FloorRewards/Banners/Top/Motion/Forge/Atlas.png). [15 покадровых листов](docs/concepts/FloorRewards/Banners/Top/Motion/Forge/Sheets/) содержат три кольца и шесть пар выбросов искр. [Просмотрщик](docs/concepts/FloorRewards/Banners/Top/Motion/Forge/index.html) воспроизводит слои по отдельности и вместе. В [интерактивном примере](docs/concepts/FloorRewards/Banners/Top/Motion/index.html?variant=1) можно самому навести указатель и выбрать карту.

#### Как собрать слои

1. **Окно.** Над игровым полем положить затемнение. Между ним и картами разместить тёплую засветку, огонь снизу, угольки, веер лучей и следы к секирам. Затем идут карты, заголовок, передние частицы и кнопки окна. Эффекты не перехватывают мышь, касания и клавиатуру.
2. **Подвижные детали.** Брать из [Layout.json](docs/concepts/FloorRewards/Banners/Top/Layout.json) отдельные части `header`, `compact`, `medal` и `select`. Секиры вращаются отдельно от полотна. Каждое крыло состоит из основы и цветной накладки, поворот идёт вокруг внутреннего края. Значок, звёзды и кнопка остаются сменными. У готовой компактной основы YG-27 медальон и кнопка уже нарисованы. Для движения использовать чистую основу из `sprites.compact`, вернуть разделитель и собрать подвижные детали один раз.
3. **Привязки.** Все координаты даны для 1600 × 900 от левого верхнего угла. У высокой карты центр медальона находится на половине ширины при Y = 158. При четырёх предложениях ширина медальона 218 вместо 228. У компактной центр (95, 78,5), ширина 127. Для двух рядов умножить размах перемещения карты и масштаб выбросов у краёв на 0,62, качание медальона на 0,55. Использовать собственный контур короткой карты.
4. **Читаемость.** Исключить верхнюю метку из прохода света. Кольца ограничить зоной иллюстрации, блик кнопки — её формой. На компактной карте оставить текст справа от эффектов. Отключить старое мерцание готового слоя искр и вторую пульсацию иконки при подключении новых эффектов.

#### Появление и ожидание

| Момент от открытия | Что видно |
| --- | --- |
| 0–0,28 с | Фон темнеет. За картами разгораются два нижних угла. Поле остаётся на месте. |
| 0–0,45 с | Заголовок опускается на 148 единиц и пружинит. Секиры разворачиваются зеркально от 72°. В 0,33 с от каждой разлетаются 29 искр. Боковые кнопки входят от краёв, лечение проявляется на месте. |
| 0,18 с + 0,145 с × индекс | Карта входит сверху. Нумерация с нуля, слева направо, затем нижний ряд. Смещение по Y от −288 до 0 за 0,35 с с ускорением. Прозрачность выходит на полную за 0,19 с. |
| 0,53 с + 0,145 с × индекс | Карта пружинит и распрямляется. От двух креплений расходится по 41 искре, по перекладине проходит блик, на медальоне раскрывается кольцо за 0,65 с. Через 0,17 с блик проходит и по кнопке. У коротких карт искры идут от верхних углов, без блика перекладины. |
| После посадки | Текст остаётся на месте. Медальон слегка качается, крылья двигаются симметрично, значок пульсирует с амплитудой 4,8 %. Вокруг него вращаются три дуги. Два огонька обходят шов, один оборот примерно за 4,26 с. |

Звёзды редкости появляются с шагом 0,082 с по мере посадки карты. Для пути оставить орнамент. Вокруг медальона движутся 4 + 2 × редкость световые точки, где редкость берётся из данных. Срок и сила таланта остаются игровыми данными. Эффекты не управляют раздачей.

#### Наведение, фокус и нажатие

- **Вход.** За 0,15 с поднять визуальную группу на 8 единиц, увеличить до 102,1 %, кнопку до 104,5 %. Подсветить контур и углы, дать веер лучей за картой. Один раз запустить кольцо на 0,50 с, по 21 искре с каждой стороны значка, проход света по кнопке и перекладине. Клавиатурный фокус даёт тот же отклик и отчётливую обводку.
- **Удержание фокуса.** Постоянные эффекты усиливаются. У «Двойного хода» часы поворачиваются на 360° за 0,96 с, у «Раскола» значок делает двойной взмах. Щит и остальные значки качаются и возвращаются. Перемещение внутри одной карты не запускает вспышку заново.
- **Нажатие.** От положения при наведении сместить изображение вниз на 4 единицы, вычесть 0,022 из масштаба. Это добавка к текущей позе. Геометрия кнопки ввода остаётся на месте. Для движения «Искры кузни» эти смещения заменяют прежние значения `interaction` из статического макета.
- **Отмена.** Вернуть карту в покой за 0,17 с. При быстром переходе между картами плавно убрать старый фокус. Отпускание вне нажатой карты, перетаскивание на фон и клик по фону ничего не выбирают. На сенсорном экране доступен выбор первым штатным касанием.

#### Выбор и завершение

1. При принятом выборе сразу заблокировать повторный ввод. На выбранной карте показать зелёную кнопку, галочку и «Выбрано», остальные приглушить. Запустить короткую отдачу, яркое кольцо и четыре выброса искр, по 42 сверху и по 62 снизу с каждой стороны.
2. **Ключевой отклик виден в первые 0,16 с.** Сохранить штатную передачу награды через [BaseRewardsManager.ConfirmChoice и CommitChoice](Assets/Resources/Scripts/MainScene/GameMechanics/Rewards/Managers/BaseRewardsManager.cs). Эффекты не вызывают выдачу, не повторяют её и не задерживают переход. В просмотрщике кнопка «+ 0,16 с» показывает соответствующий кадр.
3. Пока окно видно, блик на кнопке длится 0,68 с, кольцо 0,75 с, два световых следа к секирам 0,94 с. Ответные искры у секир стартуют через 0,24 с. Если окно уже закрыто, прекратить остаток эффекта. Полную последовательность показывает семисекундный демонстрационный ролик.
4. При перебросе очистить частицы и старые состояния переиспользуемых карт, затем показать новую раздачу. При осмотре скрыть все слои, при возврате восстановить те же карты без повторной выдачи. При отключении окна сбросить масштаб, поворот, смещение, фокус, прозрачность, частицы и отложенные вспышки. В режиме уменьшения движения сразу показать разложенные карты, выделение и результат выбора.

### Архив сравнения расположения меток

[Три варианта](docs/concepts/FloorRewards/Banners/index.html) · [Один лист](docs/concepts/FloorRewards/Banners/Comparison.png) · [Примеры на четырёх и шести картах](docs/concepts/FloorRewards/Banners/README.md)

### Первоначальное сравнение пяти оформлений

[Все пять вариантов](docs/concepts/FloorRewards/index.html) · [Три таланта](docs/concepts/FloorRewards/Comparison.png) · [Шесть наград с Роджером](docs/concepts/FloorRewards/SixCards.png) · [Сценарии и проверки](docs/concepts/FloorRewards/README.md)

Во всех вариантах на 10-м этаже Стражу предложены «Отпор II», «Дальний сбор» и «Двойной ход I». В макетах заново собраны заголовок, номер этажа, карточки, печати пути, оформление редкости, кнопки выбора, осмотра, возврата, переброса и лечения за рекламу. Есть примеры выбора пути у обоих героев.

| Вариант | Особенность |
| --- | --- |
| [1 · Кузница](docs/concepts/FloorRewards/Scenes/01-forge.png) | Металлические рамки и медальоны в стиле боевых панелей. |
| [2 · Иггдрасиль](docs/concepts/FloorRewards/Scenes/02-ash.png) | Ветви и венки из выбранной темы UI-06, тёмный текст на светлых карточках. |
| [3 · Знамёна](docs/concepts/FloorRewards/Scenes/03-flags.png) | Цвет ткани подчёркивает редкость. Знак владельца и имя вынесены на отдельные ленты. |
| [4 · Книга саг](docs/concepts/FloorRewards/Scenes/04-ledger.png) | Список с выровненными столбцами для сопоставления эффектов и ограничений. |
| [5 · Северное сияние](docs/concepts/FloorRewards/Scenes/05-aurora.png) | Слева краткие эффекты, справа подробная карточка. Строка открывает описание, «Выбрать» подтверждает решение. |

В вариантах 1–3 пять и шесть карт занимают два ряда. Вариант 4 сохраняет строки, в варианте 5 описание сохраняет крупный размер. Исходная игровая раздача остаётся однорядной. В макетах «Осмотр» сохраняет набор карт. На фоне используются кадры YG-24. Переход на следующий этаж, реклама и запись в профиль не выполняются.

При изменении «Знамён» сверять сборку с [правилами наград](docs/technical/rewards.md), [RewardCard](Assets/Resources/Scripts/MainScene/GameMechanics/Rewards/RewardCard.cs) и [BaseRewardsManager](Assets/Resources/Scripts/MainScene/GameMechanics/Rewards/Managers/BaseRewardsManager.cs).

<a id="ui-08"></a>
## UI-08 · Храм викингов № 1 «Солнечный чертог»

**«Солнечный чертог» внедрён в Unity.** Это здание внизу площади, рядом с припасами и спуском. Храм Легенд над картой имеет собственное окно.

[Открыть храм и проверить наведение](docs/concepts/VikingTemple/index.html) · [Включать слои](docs/concepts/VikingTemple/Kit/index.html) · [Просмотреть анимацию](docs/concepts/VikingTemple/Kit/Motion/index.html) · [Как устроен комплект](docs/concepts/VikingTemple/Kit/README.md)

![Окно на III уровне](docs/concepts/VikingTemple/Sun.webp)

### Материалы и данные

1. Открыть [состав окна](docs/concepts/VikingTemple/README.md), [плашки и графику](docs/concepts/VikingTemple/Kit/Reference/Sprites.webp), [кадры 0–V](docs/concepts/VikingTemple/Kit/Reference/) и сверить [текущую реализацию храма](docs/technical/hub.md#храм-викингов).
2. Сверить дары с разделом GD-10 в [game design/README.md](game%20design/README.md). Для изменения эффектов синхронизировать игру, Excel, реестр, карту талантов и симулятор согласно [правилу проекта](README.md#обязательное-правило-для-всех-чатов-проекта).
3. Использовать уже подготовленные детали. [Sprites.json](docs/concepts/VikingTemple/Kit/Sprites.json) содержит пути к 159 PNG, в том числе к 18 собранным рамкам и двум ромбам без текста. Есть [141 SVG](docs/concepts/VikingTemple/Kit/SVG/). [Layout.json](docs/concepts/VikingTemple/Kit/Layout.json) задаёт порядок слоёв, координаты, размеры, шрифт, зоны нажатия и примеры состояний. [Сборщик](docs/concepts/VikingTemple/Kit/Source/assemble.js) рассчитывает эти списки для каждого уровня. Для UI брать готовую пустую рамку или её слои по отдельности. Текст, цифры и стоимость выводить динамически.
4. Для импорта доступны [здания](docs/concepts/VikingTemple/Kit/Atlas/Stages.png), [значки и эффекты](docs/concepts/VikingTemple/Kit/Atlas/Icons.png) и [прямоугольники](docs/concepts/VikingTemple/Kit/Atlas/Atlas.json) в двух системах координат. Оба листа 2048 × 2048. Отдельные [PNG интерфейса](docs/concepts/VikingTemple/Kit/PNG/) и [оригинальные иллюстрации](docs/concepts/VikingTemple/Art/) сохранять раздельно. Снимки площади и окна, ролик, цифры кошелька и цены из демонстрации нужны только для сравнения.

### Раскладка и управление

Холст 1920 × 1080. Координаты отсчитываются вправо и вниз от верхнего левого угла. В `rect` указаны левый верхний угол, ширина и высота. Для [HubUi.Box](Assets/Resources/Scripts/Hub/HubUi.cs) пересчитать координаты в центр относительно родителя. Декор не перехватывает ввод.

| Область | Размещение и сборка |
| --- | --- |
| [Корпус](docs/concepts/VikingTemple/Kit/PNG/window/) и [шапка](docs/concepts/VikingTemple/Kit/PNG/header/) | Внешняя панель (57, 160), 1806 × 870. Слева счётчики, по центру знамя, справа крестик. Не продублировать шапку, кошелёк, помощь и магазин, которые уже создаёт `HubView.Page`. Сохранить их игровые действия |
| [Вид в арке](docs/concepts/VikingTemple/Kit/PNG/view/) | Внутри рамки (117, 217), 659 × 753. Маска, пейзаж, затемнение и звёзды находятся за зданием. Тень под зданием. Дымка закрывает основание, поверх идут окантовка, плашка уровня, ромбы и подпись |
| [Здание](docs/concepts/VikingTemple/Kit/Atlas/Stages.png) | Брать `stages/0…5` по `Journey.TempleLevel`. Одна нижняя точка на всех уровнях. В окне (446,5 по X и 796 по Y), в хабе (960, 775). Высота равна соответственно 466 или 239, умноженным на 0,70 / 0,78 / 0,85 / 0,90 / 0,95 / 1 по уровню. Ширина контейнера равна высоте × 1,18. Вписывать с сохранением пропорций снизу по центру. Участок до постройки по-прежнему показывает леса |
| [Ромбы](docs/concepts/VikingTemple/Kit/PNG/stone/) | Центры по X равны 270, 358, 446, 534, 622. Общая Y равна 851. Активная область 86 × 86. Купленные метки золотые с цифрами I–V. Остальные тёмные с [замком](docs/concepts/VikingTemple/Kit/PNG/mark/lock.png). Для уровня 0 закрыты все пять |
| [Строки](docs/concepts/VikingTemple/Kit/PNG/row/) | X равен 821, ширина 956. Верх строк по Y равен 208, 359, 510, 684 и 835. Высота 139, у III — 162. Полученный дар отмечен зелёной галочкой. Только следующий дар выделен красным и имеет кнопку улучшения. Остальные показывают замок и цену |
| [Значки и подписи](docs/concepts/VikingTemple/Kit/PNG/mark/) | Центр гнезда по X равен 893, заголовок и текст начинаются на 969, цена и действие центрированы на 1638. В образце заголовки Nunito 900, пояснения Segoe UI и римские цифры Georgia. Для TMP сверить кириллицу, переносы, обводку и высоту на реальном игровом шрифте |
| [Кнопки](docs/concepts/VikingTemple/Kit/PNG/button/) и [подтверждение](docs/concepts/VikingTemple/Kit/PNG/dialog/) | Покупка открывает затемнение, отдельную рамку, рисунок дара, описание, цену и действия. Фон блокирует ввод. Отмена и перетаскивание наружу не покупают улучшение. Предупреждения о нехватке средств сохранить |

![Открытые уровни и возврат после наведения](docs/concepts/VikingTemple/Preview.webp)

Хранить купленный уровень отдельно от временного просмотра. Наведение, фокус клавиатуры или удержание пальцем на открытой метке подсвечивает её и сразу подменяет **только фасад в арке и нижнюю подпись**. Верхняя надпись, площадь, кошелёк, цены и доступные дары остаются прежними. Уход курсора, отпускание пальца, отмена касания, потеря фокуса и Escape возвращают купленный облик. Нажатие на ромб ничего не покупает. При III открыты I–III, на IV и V стоят замки без просмотра. После каждой подтверждённой оплаты открывается один новый ромб.

### Дары и подсказка

| Уровень | Рисунок | Что выводить |
| --- | --- | --- |
| I | [Карты](docs/concepts/VikingTemple/Art/i-cards.png) | Дополнительное место при каждом выборе награды |
| II | [Переброс](docs/concepts/VikingTemple/Art/i-reroll.png) | Один переброс всего случайного набора за вылазку |
| III | [Обман смерти](docs/concepts/VikingTemple/Art/i-cheat-death.png) | «Открывает талант „Обман смерти“. Он спасает тебя от гибели. Ищи его среди наград». На III и IV покупка открывает карту для выбора |
| IV | [Гнев Тора](docs/concepts/VikingTemple/Art/i-thunder.png) | Три применения удара молнией за вылазку |
| V | [Корона](docs/concepts/VikingTemple/Art/i-blessings.png) | «Мощь храма» — заголовок макета. В строке и подтверждении только «Усиливает все предыдущие дары храма». Скрытые параметры усилений остаются в GD-10 |

Иконка III и кружок со знаком вопроса образуют одну область (833, 533), 121 × 117, поверх строки. Она показывает [подсказку I ранга](docs/concepts/VikingTemple/Talent.webp) справа, не открывая покупку даже на уровне II. В ней указаны одно красное сердце при спасении, защита до начала следующего хода и перезарядка в пять этажей. Сверить [общие подсказки](docs/technical/hints.md) и [слои подсказки](docs/concepts/VikingTemple/Kit/PNG/hint/). При уходе указателя скрыть её.

### Покупка и анимация

[Плеер пяти переходов](docs/concepts/VikingTemple/Kit/Motion/index.html) · [Пример III → IV](docs/concepts/VikingTemple/Kit/Motion/Upgrade.webp) · [Ключи и кривые](docs/concepts/VikingTemple/Kit/Motion/Motion.json) · [Инструкция](docs/concepts/VikingTemple/Kit/Motion/README.md) · [Вспышка, тень, искра и кольцо](docs/concepts/VikingTemple/Kit/PNG/fx/)

Порядок после успешной оплаты в макете занимает **1,35 с**. Ввести блокировку управления на площади. Вначале над затемнением виден старый храм. Через 250 мс заменить его новым. С 380 мс за зданием загорается свет, с 450 мс перед ним расходятся 12 искр. На 650 мс масштаб достигает 1,56. На 1250 мс размер обычный, на 1350 мс убрать эффекты и снова открыть окно с текущими ценами. При сокращённом движении сразу показать результат. Просмотр ромбов, недостаток валюты, отказ и повторное открытие анимацию не запускают.

### Точки интеграции и проверка

- [HubView](Assets/Resources/Scripts/Hub/HubView.cs) собирает площадь в `PlaceBuilding` и открывает храм в `OpenTemple`. [TempleView](Assets/Resources/Scripts/Hub/TempleView.cs) рисует окно и кошелёк. [TemplePreview](Assets/Resources/Scripts/Hub/TemplePreview.cs) меняет изображение внутри арки и открывает подсказку I ранга. [TempleMotion](Assets/Resources/Scripts/Hub/TempleMotion.cs) использует одну нижнюю точку. В контейнере площади 217 × 194 это 108,5 по X и 160 по Y.
- В [Temple](Assets/Resources/Scripts/Hub/Temple.cs) проверяются доступ к зданию, порядок покупки и обе валюты. `Expedition.Save(Temple.TryRaise(...))` запускает обновление только при успехе. Цены читаются через `Gold/Gems`, локализованные строки через `DataBook`, числа для II и IV — из «Храм и экономика».
- [Сборщик Unity](docs/concepts/VikingTemple/Kit/Source/unity.cjs) упаковывает подготовленные слои в три листа и сохраняет их области в [TempleArt](Assets/Resources/Scripts/Hub/TempleArt.cs). В [фильтрации графики](docs/technical/menu.md#фильтрация-графики) учтены размеры TempleStages 2048 × 1024.
- Запустить [TempleFlowTests](Assets/Tests/PlayMode/TempleFlowTests.cs) и сценарии старых сохранений. Проверить 0–V, заблокированную покупку, нехватку одной и обеих валют, наведение и касание, перетаскивание, отмену, повторный вход и возврат из анимации. Сохранить или осознанно обновить проверяемые имена `VikingTemple/Stall`, `Counter/Temple`, `Gift-N/FocusFrame`, `ConfirmGift`, `RaiseTemple`, `CancelGift`, `TempleUpgrade`, `Wall/ShopBack/Cross`. Сравнить Unity и WebGL на 1920 × 1080 и 1280 × 720 с [эталонами](docs/concepts/VikingTemple/Kit/Reference/).
- Проверка исходного комплекта запускается через [verify.cjs](docs/concepts/VikingTemple/Kit/Source/verify.cjs), пакета игры — `node docs/concepts/VikingTemple/Kit/Source/unity.cjs --check`. Сводка проверок Unity и WebGL находится в [проверках проекта](docs/technical/checks.md).

<a id="fx-01"></a>
## FX-01 · Страж подземелья и Ледяной ярл

**Оба набора подключены в [YG-31](docs/technical/boss-motion.md).** Открыть [18 сцен в плеере](docs/concepts/BossMotion/index.html) и [карточку задачи](docs/concepts/BossMotion/README.md). Демонстрации независимы. В YG-30 работают прежние [боссы кампании](docs/technical/campaign.md). При переносе использовать актуальные GD-13, GD-14 и GD-15 из [геймдизайна](game%20design/README.md). Числа ниже описывают проверочные примеры. Источником урона, состояния и ходов при внедрении остаётся бой с настройками из Excel.

### Из чего собирать

| Материал | Что взять |
|---|---|
| [Обзор 65 деталей](docs/concepts/BossMotion/Kit/Actors/Parts.webp) · [Манифест фигур](docs/concepts/BossMotion/Kit/Actors/manifest.json) · [Сборка](docs/concepts/BossMotion/Kit/Actors/README.md) | [Страж](docs/concepts/BossMotion/Kit/Actors/Warden/) и [Ярл](docs/concepts/BossMotion/Kit/Actors/Jarl/) по 20 PNG. Ещё 19 у [Викинга](docs/concepts/BossMotion/Kit/Actors/Hero/), два у [Метателя](docs/concepts/BossMotion/Kit/Actors/Thrower/) и [четыре отдельные глыбы](docs/concepts/BossMotion/Kit/Actors/Rocks/) |
| [Позы 01–18](docs/concepts/BossMotion/Kit/Actors/Poses/) · [Траектории](docs/concepts/BossMotion/scene.js) · [События и звуки](docs/concepts/BossMotion/moves.js) | 1666 записей с шагом 1/30 с. Номер файла совпадает с номером сцены. Позиции для поля 1920 × 1080 до движения камеры. Пример [полёта и ловли топора](docs/concepts/BossMotion/Kit/Actors/Poses/06.json) |
| [Обзор эффектов](docs/concepts/BossMotion/Kit/Effects/Overview.webp) · [Манифест кадров](docs/concepts/BossMotion/Kit/Effects/manifest.json) · [Слои, размеры и время](docs/concepts/BossMotion/Kit/Effects/README.md) | 44 одиночных PNG и 17 анимационных листов с 311 кадрами. [Общие элементы](docs/concepts/BossMotion/Kit/Effects/Common/), [огонь и щит](docs/concepts/BossMotion/Kit/Effects/Warden/), [лёд, корона и таран](docs/concepts/BossMotion/Kit/Effects/Jarl/) |

1. Сохранить исходные прозрачные поля. Для фигур порядок задаёт `rigs.layers` соответствующего персонажа, точку вращения — `pivotUnity`. Для эффектов применять `unityPivot`, размер, отметки кадров и режим смешивания из манифеста. В листах отсчёт по Y идёт сверху. При нарезке в Unity пересчитать нижнюю границу, отключить автоматическую обрезку и mip-уровни на листах, использовать Clamp и Bilinear. Проверить края при 1920 × 1080 и 1280 × 720.
2. Привязать стопы к центру текущей клетки с отступом из позы. Движение корня пересчитать вдоль реального пути. Локальные матрицы применять в порядке слоёв от задних к передним. Для сегмента с длиной менять только среднюю часть. Поворот оружия идёт вокруг кисти. При смене стороны отражать фигуру и дугу вместе. Текст, направление полосы и игровое поле сохраняют свою ориентацию. Свет глаз и ладони прикрепить к движущимся частям.
3. Снизу вверх идут фон и атмосферные частицы, метки и трещины, глыбы и приманка, тени, след разгона, персонажи, снаряды и всплески, числа и индикаторы. Сохранить контур шага и возможность нажатия. При отключении декора оставить глыбы, предупреждения и игровой результат. Приближение камеры, название клипа и нижняя поясняющая строка нужны только для просмотра.
4. Разделить подготовку, ожидание хода героя, исполнение и возврат. Замереть в подготовленной позе с дыханием и пульсом до окончания хода. Осмотр и бесплатные действия ничего не запускают. Сохранить клетки и силу объявленной атаки, оставить доступный выход. При промахе эффект попадает в прежнюю разметку. Только событие боя сообщает о блоке, уроне, потере защиты или смерти. Ни один повтор, звук, кадр или восстановление сохранения не должен повторно применять результат.
5. На метках показывать силу предстоящего действия, после удара выводить фактическую потерю или блок. Звуки взять из [Saga](Assets/Resources/Music/Saga/) по списку `cues` и привязать к событиям с учётом [громкости игры](docs/technical/sound.md). На гибели, смене сцены и отмене гасить метки, снаряды, следы, отложенные всплески и звуки будущих ударов. После восстановления возвращать только актуальную позу и объявленные клетки.

### Этаж 20 · Зал запертых врат

В скобках указано время от начала примера в плеере. Ожидание ввода в бою занимает полный ход любой длительности. Переход через порог меняет фазу после списания урона и сам по себе не даёт нового ответа.

| Эпизоды | Движение, результат и следующий ответ |
|---|---|
| 01 · Преследование, 55–41 | Если далеко, шагнуть на одну клетку. Вблизи отвести топор, подать корпус, провести дугу `FireArc`, при контакте (0,90 с) вспышка и отдача героя, затем вернуться в стойку. Базовый удар 1. В одном ответе либо шаг, либо удар |
| 02–03 · Защита, 40–16 | Появляются два щита. Один раз за бой поднять щит и отметить клетку героя. После его хода ударить по ней (1,83 с) на 2. Свести удар щита, кольцо, трещину и пыль. Промах разбивает один оставшийся щит. Разлетятся три куска, затем возможен один шаг без дополнительного удара. Дальше преследование как в 01. Каждый щит целиком поглощает одно попадание, включая последнее |
| 04–05 · Ярость, 15–1 | Отметить область, поднять оружие, после хода героя ударить на 2 (1,92 с). Дуга `FuryArc`, растрескивание от центра с разбежкой 0,056 с, урон единовременный. После попадания или уклонения идут два обычных ответа. Для каждого отдельно выбрать 01 или 06, затем новый замах |
| 06 · Возвратный бросок | При расстоянии от двух клеток в ярости отделить единственный топор от кисти (0,66 с). Оставить пустую ладонь, провести топор по дуге с вращением, ударить на 1 (1,04 с), вернуть по нижней дуге в эту же кисть (1,60 с). В момент ловли выключить летящий слой, включить слой в руке и короткую вспышку. Подбора и дополнительного хода нет |

### Этаж 50 · Замёрзший драккар

В [YG-31](docs/technical/map.md) четыре декоративные глыбы заменены препятствиями. Состояние боя хранит глыбы на позициях (2,1), (3,3), (7,5), (8,2). Разбитая глыба исчезает до всплеска и освобождает клетку. Сохранять разрушение при загрузке.

| Эпизоды | Движение, результат и следующий ответ |
|---|---|
| 07–08 · Обычные ответы | Вплотную замах и `IceArc` с контактом на 0,90 с. С двух клеток свободная ладонь загорается, выпускает осколок с ледяным следом (0,67–1,13 с). Секира всегда у Ярла. Обе атаки на 2. После одиночного тарана или пары выполняются два обычных ответа с повторной проверкой дистанции |
| 09–11 · Ледокол, 135–91 | Издали шагать, с трёх клеток и ближе отметить кратчайшую полосу через героя и ещё одну клетку при наличии места и безопасного выхода. Начало исключить. Стрелки идут по ходу движения, над конечной глыбой кольцо и указатель. При невозможной полосе использовать обычную атаку по GD-15. После шага игрока Ярл разгоняется (1,44–2,05 с), тянет ледяной след. Перед героем останавливается и наносит 3. При промахе доходит до конца пустой полосы или останавливается перед глыбой и разбивает её. Без пластин это −20 Ярлу |
| 12–14 · Ледяной панцирь, 90–41 | Однократно надеть четыре пластины, синхронизировать их с индикаторами. Таран наносит 4. Глыба снимает до трёх оставшихся пластин без потери здоровья. Обычное положительное попадание по броне снимает одну пластину с поглощением до 10. Излишек уменьшает здоровье. Полный блок останавливает таран перед героем, глыба за ним цела |
| 15–16 · Особые остановки | При «Пригвоздить» ноги остаются на месте, по сохранённой полосе проходит волна с исходным уроном без разрушения глыб и пластин. Спутник и щит с «Приманкой» II останавливают Ярла до занятой клетки. В примере щит на (6,3), остановка на (6,4) |
| 17–18 · Ледяное бешенство, 40–1 | Осыпать остатки панциря. У каждого из двух таранов своя полоса и сила 5. В точке первой остановки (2,05 с) сразу показать заново рассчитанную вторую полосу. Дать отдельный ход до второго разгона. Если вторая полоса невозможна, обычная атака ждёт следующего ответа. Две глыбы дают 40 → 20 → 0. На смерти отменить продолжение, расколоть корону на пять частей и погасить фигуру |

Если фаза Ярла поменялась после предупреждения, сохранить уже отмеченный путь и урон до разрешения. Затем начать цикл новой фазы. При гибели немедленно убрать угрозу.

### Проверка перед переносом

Сверить позы и кадры по инструкциям выше и запустить `node docs/concepts/BossMotion/verify.cjs`. При изменении анимаций проверить [DungeonBoss](Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/DungeonBoss.cs), [StagesManager](Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/StagesManager.cs), [DungeonDecor](Assets/Resources/Scripts/MainScene/Map/DungeonDecor.cs) и восстановление боя. Синхронно проверить книги, игру и симулятор по [правилам проекта](README.md#как-проверить-результат). Повторить 01–18 в игре, у края, при смене фазы, после загрузки на предупреждении и между двумя таранами. Визуальный комплект не изменяет текущую сборку.

<a id="fx-02"></a>
## FX-02 · Владыка пламени и Сердце Рагнарёка

**Подключено в [YG-31](docs/technical/boss-motion.md).** [Плеер 13 эпизодов](docs/concepts/BossMotion/Fire/index.html) · [Сцены и проверка](docs/concepts/BossMotion/Fire/README.md) · [Вид зала](docs/concepts/BossMotion/Fire/Heart.webp) · [Описание GD-16](https://github.com/Borikmm/VikingInADungeon/blob/86437c5c5ae41260e534a50cfd3f1be8ee7b5805/game%20design/README.md#gd-16--владыка-пламени-на-100-м-этаже).

- [Фон](docs/concepts/BossMotion/Fire/Art/Hall.png), [трон](docs/concepts/BossMotion/Fire/Art/Throne.png), [цепи, лава и плиты](docs/concepts/BossMotion/Fire/arena.js) и [фигура](docs/concepts/BossMotion/Fire/actor.js) отрисовываются отдельно. Вход на 100-й этаж с (3,0), Владыка на (5,4). На 88 матовых плитах нет декоративных трещин и препятствий. Вне поля лава. При 240 HP сломан первый рог, сияет забрало и поднимается лава. При 120 сломан второй, горят доспехи, падает трон. Текущая серия завершается по исходным правилам.
- [Ход событий](docs/concepts/BossMotion/Fire/score.js) задаёт замах, позицию героя при объявлении атаки, шаг героя и контакт. Единственный раскол в I и II фазах, два по разным осям в III. Каждый замах ждёт отдельного хода. Крест предупреждает об ударе, узкая трещина без креста безопасна. Встать на неё можно после последнего раскола. Обычных ударов между приёмами нет.
- [Сигналы на плитах](docs/concepts/BossMotion/Fire/signals.js) идут под фигурами. При приседании кольцо фиксирует прицел, на его краю значок прыжка, а все трещины отмечены крестами. При прямом ударе один результат на 3 до защиты и новый прицел даже при полном блоке. На другой трещине эхо наносит 2. Только реальная посадка на освобождённый тлеющий прицел снимает с босса 25 однократно. Обездвиживание заменяет полёт волной без посадки. Повторное преследование проходит без нового эха.
- [Анимация и шкалы](docs/concepts/BossMotion/Fire/stage.js) следуют фактическому положению фигур. После промаха со II фазы сначала оставить герою ход. Затем показать лучи от Владыки до границ без клетки источника. После первой волны повернуть зубцы на 60° и показать вторую тройку ещё на полный ход. Оба удара на 2. В любой комбинации заранее оставлять доступный выход. Объявленную зону не сдвигать.
- При остатке 1–60 HP остановить старую серию, убрать её предупреждения, отделить тяжёлую Секиру от светлой Короны. В эпизоде 09 удар с 68 до 53 даёт две шкалы 27/30 и 26/30. В общем цикле один замах, удар со следом, одновременная подготовка эха и лучей, общий удар с поворотом лучей и последняя волна. На пересечении один результат от Короны. Гибель части гасит только её разметку и шкалу. Один общий финал после гибели последней цели, цепи падают и лава тускнеет.

Макет использует исходные звуки действий без музыки. Для будущего переноса заново сверить [рабочий GD-16](game%20design/README.md), сохранить тему Siege при разделении и проверить переход на 101-й этаж согласно действующей кампании. Примеры не заменяют проверки ввода, восстановления и всех путей героя.

### Комплект для Unity

[Как открыть и пересобрать](docs/concepts/BossMotion/Fire/Kit/README.md) · [Фигуры и опоры](docs/concepts/BossMotion/Fire/Kit/Actors/README.md) · [Зал и плиты](docs/concepts/BossMotion/Fire/Kit/Arena/README.md) · [Атаки и эффекты](docs/concepts/BossMotion/Fire/Kit/Effects/README.md) · [Шкалы](docs/concepts/BossMotion/Fire/Kit/Hud/manifest.json) · [Все тайминги](docs/concepts/BossMotion/Fire/Kit/Timeline/manifest.json)

**Начать с эпизодов 03, 09 и 13.** Открыть `Builds/BossMotion/FireKit.html` или собрать его из корня проекта командой `node docs/concepts/BossMotion/Fire/Kit/assemble.cjs`. В плеере отключать по отдельности арену, разметку, фигуры, эффекты и интерфейс. Первая сцена для проверки показывает ловушку и поворот лучей, вторая — смену одной фигуры на две, последняя — общий финал. [Сборка по слоям](docs/concepts/BossMotion/Fire/Kit/replay.js) читает только выгруженные PNG и данные движения. [Исходная постановка](docs/concepts/BossMotion/Fire/index.html) остаётся эталоном сравнения.

В `docs/concepts/BossMotion/Fire/Kit` лежат **236 PNG**. Ещё 21 деталь героя берётся из FX-01, фон и целый трон — из `Fire/Art`. Всего 259 PNG по четырём манифестам. В пятом описаны 13 сцен и 2053 кадра поз и движения при 30 Гц. Это исходники для будущей сборки. Готовых Unity-префабов, контроллеров и файлов `.anim` для FX-02 пока нет. Все действия ниже относятся к следующему поручению.

#### 1. Импорт и память

1. Сначала открыть [описание кампании](docs/technical/campaign.md), [боевые правила](docs/technical/combat.md), [звук](docs/technical/sound.md) и действующий GD-16. Сверить версию проекта в [ProjectVersion](ProjectSettings/ProjectVersion.txt). Подготовка рассчитана на текущие Unity 6, URP 2D, uGUI и TextMeshPro. Вход для ручной проверки — [Menu](Assets/Scenes/Menu.unity) → [SampleScene](Assets/Scenes/SampleScene.unity).
2. Прочитать `file` от папки каждого `manifest.json`, разрешая общие файлы до копирования. Для будущего импорта подойдёт отдельная папка `Assets/Resources/Saga/Fire/` с разделением на фигуры, зал, эффекты и интерфейс. Сохранить соответствие ключа и файла, для деталей героя переиспользовать общие ресурсы. Импортировать только выбранные PNG и преобразованные данные. Оставить HTML, JS, обзорные листы и сценарии проверки в документации. Сохранить созданные Unity файлы `.meta`.
3. Для PNG со сквозной альфой использовать Sprite (2D and UI), Full Rect, sRGB, Alpha Is Transparency, Clamp, Bilinear. Начать со сжатия None, без mip-уровней на листах и UI, без обрезки прозрачных краёв и поворота в атласе. Согласовать мировые текстуры с [SagaSampling](Assets/Resources/Scripts/SagaSampling.cs). Для длинной стороны 3712 установить Max Size 4096. Не понижать размер при импорте незаметно для данных нарезки. Не оставлять Read/Write включённым после подготовки.
4. У одиночной картинки режим Single. Для листа выбрать Multiple и создавать только прямоугольники из `frames`. У записи `[x,y,w,h,t]` начало сверху слева. Для Sprite Editor прямоугольник `(x, atlasHeight − y − h, w, h)`. Взять нормированную опору `pivotUnity` у фигур или `unityPivot` у остальных. [SagaArt.Slice](Assets/Resources/Scripts/SagaArt.cs) центрирует спрайт и кэширует его по листу и индексу. Для деталей с суставами использовать уже нарезанные спрайты с собственными опорами. `pixelsPerUnit` в наборе означает пиксели на единицу холста. Умножить на число единиц холста в одной мировой единице. У зала учитывать обе оси `pixelsPerUnitXY` и размер `display`.
5. Все варианты одновременно заняли бы около **367 МиБ** в RGBA32 без mip-уровней, из них 260 МиБ приходятся на эффекты. Загружать по фазам, заранее прогревать ближайший приём, повторно использовать экземпляры частиц и освобождать ненужные листы после окончания эффектов. Выбрать один вид пола и один вариант трона. На WebGL проверить память и первый запуск каждого приёма в профилировщике. После оптимизации сравнить силуэт, тонкие трещины и альфу на реальном телефоне.

#### 2. Зал и координаты

- В [MSManager](Assets/Resources/Scripts/MainScene/MSManager.cs) проследить `PopulateFloor` и `SpawnEnemys` до [DungeonDecor.SetArena](Assets/Resources/Scripts/MainScene/Map/DungeonDecor.cs). Добавить ветку этажа 100 рядом с аренами 20 и 50 до выбора обычного декора. Сообщить о занятой арене через результат `SetArena`. Повторно использовать тот же вход при [загрузке](Assets/Resources/Scripts/MainScene/RunCheckpoint.cs). Снять арену и освободить объекты при выходе, в том числе при продолжении на 101-й этаж.
- Снизу вверх собрать `CanvasBG` с залом, лавой, цепями и троном, затем затемнение фона, плиты, сигналы, фигуры, передние эффекты и интерфейс. В [ArenaLight](Assets/Resources/Scripts/MainScene/Map/ArenaLight.cs) отделить режим огня от `_Ice` в [материале арены](Assets/Resources/Shaders/Arena.shader). Источник состояния — весь бой. Исчезновение прежнего объекта при разделении и нулевая шкала первой части не запускают победное затемнение.
- На поле 11 × 8 герой начинает на (3, 0), Владыка на (5, 4). [Геометрия](docs/concepts/BossMotion/Fire/Kit/Arena/manifest.json) хранит `grid[].xy` и `center`. Для эталона центр берётся из `cellMap[11 × y + x]`, нечётные столбцы подняты на полшага. Для игры использовать центры реальных клеток `Map.GetCellWithXY`. Привязать масштаб к расстояниям между ними, а зал адаптировать к экрану отдельно. Холст 1920 × 1080 имеет ось Y вниз. Перевести его в мир один раз, с инверсией Y и знака углов.
- В `MapCell.Init` заменить только видимый `Stone` на соответствующую плиту `Tile01…Tile88` либо подложить один `Board` и скрыть дублирующий рисунок камня. Сохранить сетку, коллайдеры, исходный контур шага и [CellMarker](Assets/Resources/Scripts/MainScene/Map/CellMarker.cs). Обычный камень имеет порядок 0, пульсация 1 и отметка шага 2. Вывести сигналы атаки над камнем так, чтобы контур доступного шага оставался виден. Декорации и эффекты не перехватывают ввод, не занимают гексы и не расходуют игровую случайность.
- Два потока лавы отражены по центру. В каждой цепи 32 чередующихся звена. До 240 HP светится лезвие, при переходе на 240 сорвать первый рог, зажечь забрало и поднять `heat` до 1 за 1,1 с. На 120 снять второй рог, зажечь броню, поставить `heat = 1,55` и развести половины трона за 0,81 с. Оставить цепи. Только через 0,43 с после гибели последней цели оборвать их и погасить лаву за 1,44 с. [Параметры каждого кадра](docs/concepts/BossMotion/Fire/Kit/Arena/motion.json) и [формулы](docs/concepts/BossMotion/Fire/Kit/Arena/replay.js) позволяют восстановить любое состояние без повтора перехода.

#### 3. Фигуры, позы и воспроизведение

1. В [DungeonBoss.prefab](Assets/Resources/Prefubs/MainScene/Entitys/Enemys/Boss/DungeonBoss.prefab) сохранить игровой корень и компоненты выбора цели. Ветка только для `Campaign.CurrentFloor == 100` должна согласовать [SagaArt.PlaceActor](Assets/Resources/Scripts/SagaArt.cs) с [DungeonBoss.InitEntity](Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/DungeonBoss.cs). Первый создаёт одиночный рисунок босса, второй снова показывает `_axe` и настраивает `_UIPrefub`. При включённой составной фигуре отключить дублирующий рисунок, оружие и старую дублирующую шкалу. Оставить остальных боссов без изменений.
2. Создать под визуальным корнем отдельные группы для теней, тел, отделившихся деталей и света. [Разбор деталей](docs/concepts/BossMotion/Fire/Kit/Actors/Parts.webp) показывает плащ, ноги, шлем, сменные рога, две руки, лезвие и Корону. Исходные ориентиры порядка — босс 40, герой 60, старый топор 65. Внутри фигуры использовать `SortingGroup` с порядком из текущего кадра. Не сортировать по имени PNG. Один рисунок может встречаться несколько раз, например три зубца Короны. В обычной игре сохранить выбранный облик и оружие героя. Общие детали в наборе служат для сверки поз.
3. [Манифест фигур](docs/concepts/BossMotion/Fire/Kit/Actors/manifest.json) связывает `sprites`, `roles` и файлы поз. Рекомендуется один раз в редакторе преобразовать массивы разной длины в типизированные записи клипов с прямыми ссылками на Sprite. Не передавать эти вложенные массивы в `JsonUtility` без преобразования. Для номера `NN` открыть `Actors/Poses/NN.json` и `Timeline/NN.json`. Индекс `n = min(frames − 1, floor(t × 30))` совпадает с `Arena/motion.json → clips[NN − 1].frames[n]`. Для начала сверить покадровое воспроизведение. Между ключами сглаживать только непрерывные параметры одного и того же экземпляра. Роль, знак отражения и порядок слоёв менять дискретно.
4. Строка позы `[sprite,a,b,c,d,x,y,alpha,length,role]` преобразует точку `(u,v)` в пикселях относительно опоры в `(a·u + c·v + x, b·u + d·v + y)`. При обеих локальных осях Y вверх заменить знаки `b` и `c`, а смещение по Y инвертировать. Матрица уже включает масштаб. Учитывать пересчёт из пикселей в мировые единицы только один раз. Если есть сдвиг осей, передать преобразование четырём вершинам квада, чтобы предплечье не расходилось с кистью. У деталей с `span` растягивать до `length` только средние 100 пикселей, оставляя закруглённые края целыми. [Пример отрисовки](docs/concepts/BossMotion/Fire/Kit/Actors/replay.js) сохраняет перекрытие в один пиксель.
5. Для смены клетки вычесть из положения детали эталонную опору её роли и прибавить фактическую опору в игре. Для Владыки и Секиры это центр на земле плюс `bp − b`, для героя — центр плюс `hp − h`. В этих двух полях `hp` означает опору героя. Здоровье лежит в `bars`. Для Короны `twin` до разделения равен `null`, затем использовать интерполяцию между Владыкой и выбранной клеткой Короны по `spawn`. Высота прыжка уже учтена в `bp`. Тень движется по земле. У оторванного рога `flyingHorn` и выпавшей секиры `droppedAxe` сохранить собственную траекторию от исходной точки. На время падения убрать вторую копию оружия из руки.
6. Материал слоя определяется манифестом. Для обычного слоя использовать прозрачность и `alpha`, для `lighter`, `add` и `additive` — сложение света с учётом альфы один раз. Для исходного непреумноженного цвета подходит `SrcAlpha, One`, для уже умноженного — `One, One`. Не умножать цвет на прозрачность повторно. Проверить глаза, кромку секиры и свечение Короны на тёмном фоне.

#### 4. Когда запускать анимацию

В [дорожках](docs/concepts/BossMotion/Fire/Kit/Timeline/) время идёт в секундах от начала **отдельного примера**. В игре запускать фрагменты по событиям боя. Примерная пауза игрока может быть сколь угодно длинной. Камера `view` и `shake` нужны для просмотра. В игре держать видимыми опасные клетки, соседний выход и интерфейс, предусмотреть отключение тряски.

| Сцена | Контрольные секунды | Что сверять |
|---|---|---|
| [01](docs/concepts/BossMotion/Fire/Kit/Timeline/01.json) | 2,96 | Замах, удар по полосе и переход от крестов к безопасным углям |
| [02](docs/concepts/BossMotion/Fire/Kit/Timeline/02.json) | 0,86 | Первый рог, забрало и лава при 241 → 240 |
| [03](docs/concepts/BossMotion/Fire/Kit/Timeline/03.json) | 1,94 · 5,21 · 8,05 · 9,78 | След, приземление на ловушку, две волны. Между ними видны ходы героя |
| [04](docs/concepts/BossMotion/Fire/Kit/Timeline/04.json) | 2,02 · 3,94 · 5,91 | Полный блок, повторные прицелы, промах. Эхо вспыхивает один раз |
| [05](docs/concepts/BossMotion/Fire/Kit/Timeline/05.json) | 2,14 | Герой получает 2 от эха, босс теряет 25 за посадку |
| [06](docs/concepts/BossMotion/Fire/Kit/Timeline/06.json) | 2,16 | Обездвиживание, волна с места и целая плита |
| [07](docs/concepts/BossMotion/Fire/Kit/Timeline/07.json) | 0,86 | Второй рог, огонь доспехов, падение трона при 121 → 120 |
| [08](docs/concepts/BossMotion/Fire/Kit/Timeline/08.json) | 1,70 · 3,22 · 5,97 | Две оси, пять уникальных трещин в примере, один взрыв |
| [09](docs/concepts/BossMotion/Fire/Kit/Timeline/09.json) | 0,87 | Раскол души, отдельное оружие, две фигуры и две шкалы |
| [10](docs/concepts/BossMotion/Fire/Kit/Timeline/10.json) | 1,82 · 4,87 · 6,64 | Удар Секиры, общее попадание от Короны, повёрнутые лучи |
| [11](docs/concepts/BossMotion/Fire/Kit/Timeline/11.json) | 0,94 · 2,03 · 3,89 | Гибель Секиры отменяет эхо, обе волны Короны остаются |
| [12](docs/concepts/BossMotion/Fire/Kit/Timeline/12.json) | 0,81 · 2,65 · 4,81 | Гибель Короны убирает лучи, Секира бьёт и поджигает след |
| [13](docs/concepts/BossMotion/Fire/Kit/Timeline/13.json) | 1,08 | Две смерти от одного взмаха, затухание, обрыв цепей и единственный финал |

У `attacks[].markers` четыре точки. На `warning` показать рассчитанные гексы и начать замах. В `holdFrom` удерживать позу, оставляя живыми пульсацию, угли и огонь. Только после завершения реального хода перейти к `resume`. На `contact` совместить вспышку, звук и результат боевого действия. Если `resume == contact`, показать их сразу. `sample` — первый кадр на контакте или после. При пропуске кадров срабатывать один раз на пересечении времени `предыдущее < метка ≤ текущее`. Обработать начало с нуля явно. Отменять незавершённые эффекты старой серии при разделении, смерти и выгрузке. В сцене 06 монтаж замаха слегка перекрывает шаг героя. В бою всегда дождаться его завершения.

Для каждого `shots[k].events` из [эффектов](docs/concepts/BossMotion/Fire/Kit/Effects/manifest.json) взять `id`, привязку `anchor`, при необходимости `from` и `progress`, затем однократно `offset`. Активность — с `at` до `end` без правой границы. Из листа выбрать ближайшую метку `frames[][4]` в пределах половины `sampleInterval`. Прозрачные пропуски оставлять пустыми. Одиночный спрайт держать до конца события. У огня арены отдельное правило выбора по высоте. Записи `alternativeTo` заменяют основной эффект по выбору, одновременно их не рисовать.

Снизу вверх идут безопасные следы `ash`, затем для каждой атаки `warning`, `beam` и `ground`, тени и фигуры, `over`, `front`, всплывающие значения и Canvas. Порядок конкретного события важнее значения по умолчанию. Под героем использовать уменьшенный крест со смещением вниз. Для луча растянуть только ствол длиной 128, отдельно повернуть два торца. Точные кривые пульса, радиуса прицела и затухания приведены в [инструкции эффектов](docs/concepts/BossMotion/Fire/Kit/Effects/README.md).

#### 5. Связь с боем и разделением

- У [DungeonBoss](Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/DungeonBoss.cs) и [StagesManager](Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/StagesManager.cs) выделить одну очередь ответов для 100-го этажа. Обойти старое поглощение `TankStage` в `GetDamage`, пропуск `_skipMove` при смене фазы, обычные удары и старый бросок. Герой начинает. Осмотр, наведение, бесплатный шаг и дополнительное действие не запускают новый ответ. Одна очередь отправляет события визуальным слоям и один раз применяет результат через штатную обработку попадания.
- Хранить отдельно текущий облик и фазу, в которой началась серия. На 240 и 120 сразу обновлять внешний вид, давать завершить начатую серию по старым правилам. Фаза I — одна полоса и прыжок с эхом. Фаза II добавляет две волны. В III перед прыжком две полосы по разным осям. Новый замах приурочить к следующему положенному ответу. Только разделение или гибель сразу отменяют остаток серии.
- До объявления рассчитать объединение опасностей на один ответ по реальной занятости. Оставить доступного обычным шагом соседа. При необходимости сменить допустимую ось или тройку, затем оставить разрыв на доступной клетке с минимальным `11 × y + x`. Для второй тройки сохранить поворот. Если шагов вообще нет, оставить безопасной клетку героя и не начинать погоню. Сохранить готовый набор с источниками. Из него рисовать и по нему же бить. Устаревший источник убирать адресно. В эпизоде 11 объявленная совместная зона содержит эхо до смерти Секиры.
- У прыжка разрешить положение до полёта. Пустой `DungeonBoss.Move` не перемещает фигуру по карте. Обновить занятость начальной и конечной клеток через карту, не задевать промежуточные. Если на прицеле препятствие, найти допустимого соседа прицела ближе к исходной клетке Владыки, затем по индексу. Если мест нет, остаться. Сохранить спутника и предметы. При сближении выполнить «Перехват». Если он вызвал разделение или смерть, остановить прежний удар. Проверять «Пригвоздить» при исполнении. В этом случае запускать волну без посадки и без потери 25.
- Закончить вызвавшее раскол действие с полным уроном. При `H = 0` сразу победа. При `1 ≤ H ≤ 60` Секире оставить `ceil(H/2)` на исходном гексе, Короне — `floor(H/2)`. При 1 HP создать только Секиру. Для Короны искать свободное место по кольцам, затем по расстоянию до героя и индексу клетки. Сохранить выход и не занимать места героя, спутника, топора и щита. На время замены не допускать ложной зачистки поля. Убрать прошлые следы, погоню и старые лучи. Не повторять урон и не сбрасывать заряды талантов.
- У обеих частей собственные позиции и шкалы с максимумом 30. В [BattleSkills](Assets/Resources/Scripts/MainScene/Entitys/Player/BattleSkills.cs) для «Добивания» и «Пробоя» использовать максимум выбранной части. Сохранить боссовые ограничения и обычные эффекты убийства. Пять ответов пары идут по порядку — замах Секиры, удар и след, объявление эха и лучей, совместный удар и поворот, вторая волна. На пересечении один удар на 2 от Короны, одна защита и одна проверка ответа Стража. Смерть стирает только вклад погибшей цели. У оставшейся пропускать пустые ответы, сохраняя полный ход на уклонение. При отсутствии подготовки начать с предупреждения. После разделения прыжков нет.

#### 6. Интерфейс и звук

[ForgeFloor](Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/ForgeFloor.cs) создаёт `Canvas/BossReport` во время выполнения. Сейчас [ScoreManager.DisplayStage](Assets/Resources/Scripts/MainScene/Entitys/Player/Mechanics/ScoreManager.cs) переиспользует одну панель 204 × 95 со смещением −257 от центра. Для 100-го этажа предлагается один контейнер, который переключается между общей и двумя подписанными шкалами. На широком экране показать их рядом. При нехватке ширины сложить вертикально слева от номера этажа и проверить безопасную область. Оставить этаж строго по центру и «Ходи дважды» справа согласно UI-05. Скрыть вторую копию общей цели. Проверить, что плашка не закрывает доступный гекс.

- [Раздельные элементы](docs/concepts/BossMotion/Fire/Kit/Hud/Overview.webp) нарисованы в тройном разрешении. У логического слота 458 × 90 отступ прозрачного края 3 с каждой стороны. `border` задан в пикселях исходника в порядке L, B, R, T. Для рамок с ненулевой границей выбрать Image Type Sliced. Согласовать PPU с Reference Pixels Per Unit Canvas, чтобы углы имели размер исходника, делённый на три. Для значков использовать Simple с сохранением пропорций.
- Порядок слоёв — основание, гнездо, значок, дорожка, заполнение, текст. `Gold` и `IconLord` до разделения, `Gold` и `IconAxe` для Секиры, `Amber` и `IconCrown` для Короны. Маска `RectMask2D` начинается в (100, 51) от верхнего левого угла слота. Высота 24, ширина `338 × clamp01(HP / maxHP)`. Дочернее заполнение закрепить слева с полной шириной. При гибели перейти на `Spent`, убрать заполнение, вывести ноль и снизить непрозрачность группы до 0,71. Вторую шкалу не гасить до её собственной смерти.
- Названия, числа и фаза — текст TMP из действующих данных. В прототипе кегли 29 и 22. `Caption` и `Star` служат пояснениям демонстрации. Плашку `Phase` согласовать с индикатором этажа, не добавлять второй номер. У декоративных Image и TMP выключить Raycast Target. Текущий источник угрозы и урон показывать у гекса с учётом края экрана. На телефоне знак прыжка, крест и безопасная трещина должны различаться без звука, наведения и цвета.
- Результаты отправлять в [CombatFloat](Assets/Resources/Scripts/MainScene/CombatFloat.cs). Возвращать «Блок» при полном поглощении. При одновременных 2 от эха и 25 по боссу развести числа по сторонам. В `pops` координаты служат примером. Одноразовые подсказки для следа, отхода и разделения взять из GD-16.
- В `Timeline` 111 вхождений звуков действий. Для каждой метки связать `name` с [существующим WAV](Assets/Resources/Music/Saga/), `time` с событием, `gain` и `rate` с локальной громкостью и скоростью. Учитывать настройки [MusicManager](Assets/Resources/Scripts/Music/MusicManager.cs). На III фазе усилить ритм, сохранить непрерывность Siege при расколе. Не воспроизводить голос гибели, финальную музыку и звук награды дважды.

#### 7. Сохранение и завершение

В [EnemySnapshot](Assets/Resources/Scripts/MainScene/Entitys/Enemys/EnemySnapshot.cs) и [RunCheckpoint](Assets/Resources/Scripts/MainScene/RunCheckpoint.cs) версионировать бой. Сохранить фазу и фазу серии, шаг ответа, ось, номер раскола, следы, прицел, погоню, тройку, волну, окончательный набор гексов с источниками и силой, факт разделения, роли, позиции и HP уцелевших, состояние завершения. При восстановлении сразу выставить облик, трон, лаву и подготовленную угрозу. Не повторять урон, всплеск, звук и выплату. Для старого незавершённого сохранения GD-16 предлагает сохранить долю HP с округлением вверх, снять старую защиту и начать с подходящего предупреждения. Состоявшуюся победу оставить завершённой.

Проверить единое условие завершения в `DungeonBoss.Dead`, [EnemyDeath](Assets/Resources/Scripts/MainScene/Entitys/Enemys/EnemyDeath.cs), `ScoreManager.OnEvent(EnemyDead)`, [SimpleMapPresenter.CheckEnemys](Assets/Resources/Scripts/MainScene/Map/Realizations/SimpleMapPresenter.cs), `MSManager.BossReturnAsync` и [Campaign.Return](Assets/Resources/Scripts/Campaign.cs). Во время раскола не отправлять событие убийства. После смерти первой части оставить бой и её боевые эффекты убийства. После смерти последней, включая одновременный взмах, один раз закончить Siege, проиграть финал, продвинуть `Finall` и открыть Храм Легенд. Оставить одно начисление 350 золота через существующий `pack.Credit`. Не начислять золото из всплывающего числа. Сохранить `LastBoss = 100` и `Passage.Floor = 101`. Без лестницы и выдачи карты за 100-й. Проверить «В хаб», «Дальше» с восстановлением HP и перезагрузку окна выбора.

#### 8. Синхронизация и приёмка после отдельного поручения

Ниже приведена исходная спецификация приёмки GD-16. Выполненные проверки и ограничения фиксируются в [отчёте YG-31](docs/history/YG-31.md). Источником общих настроек остаются книги.

1. В [Противники.xlsx](Assets/Resources/Баланс/Противники.xlsx) сверить `fire` на листе «Характеристики» с планом 360 HP, урон 2, золото 350. На листе «Умения» пороги `fire.shield = 240` и `fire.fury = 120`, оба старых параметра `fire.tankDamage` и `fire.killerDamage` по 2. Заменить устаревшие для Владыки `armor` и `throw`. Предложенные в GD-16 ключи `fire.jumpDamage`, `fire.echoDamage`, `fire.rayDamage`, `fire.trapDamage` и `fire.split` соответствуют 3, 2, 2, 25 и 60. Проверить порядок порогов и чётность последнего. Максимум части выводить из половины порога.
2. Обновить [Тексты.xlsx](Assets/Resources/Баланс/Тексты.xlsx), «Альманах» `SpecialEnemies.08` и `.09`, имена частей и подсказки. Согласовать [резервные строки](Assets/Resources/Scripts/Menu/SpecialEnemies.cs), `DataBook`, [импорт](Assets/Editor/BalanceWorkbookImporter.cs), [экспорт этажей](game%20design/talents/export_floors.py), [данные сайта](game%20design/talents/floors.js) и [модель боя](game%20design/talents/waves.js). Проверить на сайте те же опасные клетки, обе цели, предварительный урон и фактический результат. Выполнить [общую сверку](README.md#как-проверить-результат).
3. Дополнить `DungeonBossFlowTests`, `DungeonDecorTests`, `CheckpointTests`, `HundredFloorsTests`, `floors.test.cjs` и `lab.test.cjs`. Проверить 241 → 240, 121 → 120, 61 → 60, 68 → 53, остатки 1 и 0, переходы от ловушки, спутника и ответного урона. Проверить углы, занятый выход, «Пригвоздить», «Перехват», щит, две повторные погони, оба порядка гибели частей, взмах по двум целям и «Отскок». Сохраниться на каждом предупреждении и после смерти одной части. Пройти все пути Викинга и Лучника, вернуть сцены 20 и 50 для проверки прежних боссов.
4. В реальной сборке на компьютере и телефоне сравнить контрольные моменты с плеером. Проверить нажатия под разметкой, рамки шкал, края листов, читаемость без декоративных эффектов, быстрые ходы, пропуски кадров, паузу, восстановление, финальную награду и переход на 101-й этаж. См. также [проверки воспроизведения макета](docs/concepts/BossMotion/Fire/README.md).

<a id="fx-03"></a>
## FX-03 · Быстрые анимации трёх боссов

**Одобрен пример удара Владыки. Подготовлены обновлённые версии всех 20 игровых клипов для 31 демонстрационной сцены. Перенос в Unity остаётся отдельной задачей.** В текущей [YG-31](docs/technical/boss-motion.md) уже работают FX-01 и FX-02. Сохранить их привязки и правила боя. При обновлении темпа и поз брать этот раздел за основу.

[Комплект и команды](docs/concepts/BossMotion/Swift/README.md) · [Новые данные движения](docs/concepts/BossMotion/Swift/Unity/Motion.bytes) · [Сборщик патча](docs/concepts/BossMotion/Swift/Unity/prepare.cjs) · [Интерполяция](docs/concepts/BossMotion/Swift/Unity/README.md) · [Траектория лезвия](docs/concepts/BossMotion/Swift/Fire/README.md)

### Что должен увидеть игрок

В момент исполнения босс переносит вес, кисть ведёт оружие, лезвие ускоряется и проходит точку контакта. Сразу начинается короткая отдача с возвратом в стойку. Плечи, шлем и плащ догоняют корпус. Во время выбора хода остаются дыхание и подсветка. Угроза держится на тех же клетках до конца хода, сколько бы ни думал игрок. Тряска камеры, звук и декоративные эффекты не нужны для распознавания удара.

- **Страж подземелья.** Стопа опирается на клетку, корпус подаётся за топором. При ударе щитом сначала движется плечо. При промахе остаются поломка щита и шаг. Мощный удар проходит по широкой дуге, центр и края вспыхивают с прежним порядком. В броске топор отделяется, проходит три оборота и возвращается точно в кисть.
- **Ледяной ярл.** Секира уходит вниз с коротким отскоком. Осколок стартует из движущейся руки. В «Ледоколе» разгон переходит в упор ногами и отдачу. Отдельно показаны промах, полный блок, преграда, разрушение глыбы и панциря. В двойном таране поза второй подготовки начинается на месте завершения первого. При обездвиживании остаётся волна без бега.
- **Владыка пламени.** Утверждённое движение кисти используется для всех расколов, в том числе у отдельной Секиры. От начала исполнения до попадания 150 мс. По инерции лезвие проходит ещё около 20 мс и отскакивает. Прыжок заканчивается амортизацией коленей. При погоне она переходит в следующее приседание. Линии лучей загораются сразу по объявленным гексам. Световой блик бежит вдоль линии. В паре Секира и Корона действуют независимо при общей очереди. Сохраняются два порядка гибели, одновременная гибель, обрыв цепей и угасание зала.

### Время игровых действий

Все числа в таблице даны в миллисекундах. Первая колонка времени относится к подготовке перед ожиданием хода. Контакт и полное исполнение отсчитываются от `Play`, когда решение игрока уже принято. В роликах показаны укороченные демонстрационные паузы. Не переносить их в механику.

| Приём | Подготовка | Контакт YG-31 → FX-03 | Исполнение FX-03 целиком |
| --- | ---: | ---: | ---: |
| Обычный удар Стража и Ярла | — | 620 → 340 | 680 |
| Щит | 360 | 320 → 160 | 590 |
| Мощный удар | 400 | 310 → 180 | 630 |
| Возвратный бросок | — | 860 → 470 | 960 |
| Ледяной осколок | — | 950 → 500 | 830 |
| Один таран | 360 | 610 → 350 | 490 |
| Ледяная волна | 360 | 850 → 490 | 760 |
| Раскол Владыки или Секиры | 330 | 290 → 150 | 635 |
| Прыжок или погоня | 345 | 640 → 345 | 572,5 в I фазе, 735 во II и III |
| Огненная волна с места | 285 | 880 → 475 | 860 |
| Лучи / эхо | 220 / 120 | Сразу при исполнении | 385 |
| Раскол души | — | 1200 → 800 | 800 |
| Гибель части / последней цели Владыки | — | Начало затухания сразу | 440 / 1420 |

У обычного удара первые 190 мс исполнения занимает подъём, следующие 150 мс — движение лезвия к цели. У броска отрыв на 250 мс, попадание на 470 мс, ловля на 750 мс. В [общей таблице](docs/concepts/BossMotion/Swift/clock.js) также заданы шаг, реакции на рану и блок, разрушение щита и льда, смена фаз и смерть каждого босса.

### Как обновить игру по отдельному поручению

1. **Взять совместимый комплект.** Проверить текущую ветку и [логику боя](docs/technical/boss-fights.md). Команды в [FX-03](docs/concepts/BossMotion/Swift/README.md) создают `Builds/BossMotion/Swift/Update.patch` и данные вне Unity. Патч рассчитан на `251ea05`. Перед установкой выполнить `git apply --check`. Если связанные исходники изменились, сопоставить места вручную. Не восстанавливать поверх новых правок старые файлы целиком.
2. **Обновить позы и проигрыватель вместе.** Применить подготовленный текстовый патч и заменить только содержимое `Assets/Resources/Saga/Motion/Motion.bytes` на [готовый файл FX-03](docs/concepts/BossMotion/Swift/Unity/Motion.bytes). Сохранить исходный `Motion.bytes.meta` и все четыре атласа. Для новых скриптов сохранить Unity `.meta`. В сценах и префабах привязки остаются прежними. В `Assets` не копировать HTML, видео, пробные PNG, JSON и сам каталог документации.
3. **Сохранить одну шкалу событий.** В [BossMotion.Play](Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/Motion/BossMotion.cs) накапливать прошедшие секунды и [BossClock.Source](docs/concepts/BossMotion/Swift/Unity/BossClock.cs.txt) переводить их в прежнее время `_elapsed`. Оставить прежние `Shot.Resume`, `Contact`, `Duration` и флаг `fired`. По одной шкале идут `PathAt`, поза, звук и эффекты. Отменённый номер `_version` не может вызвать попадание. Не применять дополнительное ускорение через `Time.timeScale`, скорость клипа или частоту игрового хода.
4. **Разделить показ и хранение.** В [BossAtlas](Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/Motion/BossAtlas.cs) сохранить `Frame` для прямого доступа. Через [SamplePose](docs/concepts/BossMotion/Swift/Unity/BossAtlas.Blend.cs.txt) интерполировать две ближайшие записи на фактическом кадре. В [BossPose](Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/Motion/BossPose.cs) использовать одну выборку для `Lunge` и отрисовки фигуры. В `Hand` вычислять положение кисти по тем же правилам. При смене роли, слоёв, отражения или появлении новой искры не усреднять несвязанные положения. Оставить 30 ключей на исходную секунду. На экране с 60 Гц обновлять активное движение каждый кадр. При 30 Гц сохранять длительность и один контакт.
5. **Сохранить отзывчивость и бюджет.** В `LateUpdate` перерисовывать подъём оружия каждый кадр, после достижения `Hold` вернуть дыхание и мерцание к 30 Гц. Во время `Play` отрисовку выполняет только цикл действия. Восстановленная угроза сразу показывает готовую позу. В [BossEffects](Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/Motion/BossEffects.cs) заменить прежние отдельные дуги атак на [ленту лезвия](docs/concepts/BossMotion/Swift/Fire/Blade.cs.txt) в существующей сетке `BossBatch`. Не рисовать обе дуги одновременно. Для броска согласовать угол с хватом. В [FireHall](Assets/Resources/Scripts/MainScene/Entitys/Enemys/Boss/Motion/FireHall.cs) привязать разрушение трона и падение цепей к новым длительностям перехода и финала. Обычная лава сохраняет свой ритм.
6. **Закрепить изменения в упаковке.** Штатный [упаковщик YG-31](Tests/pack-boss-motion.cjs) читает старые позы. До следующей полной перепаковки подключить новую выборку поз из [bake.cjs](docs/concepts/BossMotion/Swift/bake.cjs) к его этапу `poses()` и сохранить преобразование относительно реальных клеток. Иначе следующая сборка данных вернёт старые движения. До изменения упаковщика пользоваться готовой заменой блока поз с тем же порядком спрайтов. Не менять индексы спрайтов, частоту и формат бинарного файла независимо друг от друга.

### Приёмка

Сверить [технические тесты YG-31](docs/technical/boss-motion.md#проверка), обновить в тестах ожидания по реальным секундам, сохранить проверки исходных ключей и числа контактов. Проверить одновременно 30 и 60 Гц, паузу, пропуск кадра через контакт, отмену, загрузку под разметкой и повторную атаку. Проверить отрыв и ловлю топора, оба тарана, приземление и ловушку, два раскола, разделение, попадание по обеим частям, отмену эффектов погибшей части и единственный финал. У героя остаются его текущие облик, экипировка и реакции. Метки клеток и цифры читаются при отключённых украшениях.

На компьютере и целевом телефоне измерить время кадра, пиковую память и `GC Alloc` после прогрева, особенно на двух целях с горящими лучами. Убедиться, что число текстур и материалов не выросло. Проверить старые сохранения, согласованность игры, книг и симулятора по [правилам проекта](README.md#как-проверить-результат). Реальная проверка Unity и WebGL выполняется после подключения. Результаты текущей подготовки приведены в [записи FX-03](docs/concepts/BossMotion/Swift/README.md).
