# Хаб и справочник · UI-02

[Открыть галерею](index.html) · [Скачать PSD](Hub.psd) · [Сравнить нижние панели](Comparison.png) · [План выпуска](../../Roadmap.md)

Пять макетов на одном снимке хаба. Интерфейс игры остаётся прежним. Выбор [боевой «Кузницы» № 3](../AttackPanel/03-forge-slot.png) записан отдельно в [UI-01](../AttackPanel/README.md). Номера вариантов хаба независимы от боевой панели.

## Как сравнить

Открыть `index.html` из этой папки в браузере. Сервер не нужен. Клавиши 1–5 и стрелки влево и вправо меняют оформление. Кнопка «?» на самом кадре открывает вкладку «Уроки» в том же стиле. «Назад» и Esc возвращают в хаб. Остальные части кадра статичны.

В Photoshop выбрать «Окно → Композиции слоёв». Первая композиция показывает исходный хаб с кадрированием до 1600 × 900. Дальше идут пять макетов хаба и пять вариантов списка уроков. В каждой группе хаба можно скрыть верхнюю панель, вывески, рамки со шкалами, предметы и подписи по отдельности. Текст в PSD растровый. В справочнике каждый вариант списка и вкладок лежит на одном слое над фоном подземелья.

| Хаб | Справочник | Иллюстрации | Шрифты | Особенность |
| --- | --- | --- | --- | --- |
| [01 · Кузница](01-forge.png) | [Уроки](Guide/01-forge.png) | [Атлас](Art/01-forge.png) | [Russo One](https://fonts.google.com/specimen/Russo+One), [Rubik](https://fonts.google.com/specimen/Rubik) | Бордовая ячейка перекликается с выбранной панелью боя. Прочность показана числом и делениями. |
| [02 · Знамёна](02-banners.png) | [Уроки](Guide/02-banners.png) | [Атлас](Art/02-banners.png) | [Nunito](https://fonts.google.com/specimen/Nunito) | У каждой из четырёх секций свой цвет, у надетых вещей круглые медальоны. Один ромб соответствует единице прочности. |
| [03 · Сага](03-skald.png) | [Уроки](Guide/03-skald.png) | [Атлас](Art/03-skald.png) | [Yeseva One](https://fonts.google.com/specimen/Yeseva+One), Rubik | Светлые плашки с тёмными названиями и щитами. Прочность видна по числам на цветных вставках. |
| [04 · Северный лёд](04-frost.png) | [Уроки](Guide/04-frost.png) | [Атлас](Art/04-frost.png) | [Exo 2](https://fonts.google.com/specimen/Exo+2) | Общая узкая панель. Форма ячеек повторяет поле, счётчик рюкзака расположен рядом с сумкой. |
| [05 · Таверна](05-hall.png) | [Уроки](Guide/05-hall.png) | [Атлас](Art/05-hall.png) | [Alegreya](https://fonts.google.com/specimen/Alegreya), Rubik | Оружие слева под кузницей, облик справа под доспехами. В центре рюкзак и число открытых слотов. |

![Сравнение нижних панелей](Comparison.png)

## Содержание

Во всех вариантах у Викинга есть 256 золота и 3 камня. Надеты «Ледяной волк» с прочностью 6/6 и «Громобой» с прочностью 5/5. В [панели снаряжения](../../../Assets/Resources/Scripts/Hub/HubShop.cs) счётчик 3/3 обозначает открытые слоты. Все три пусты, в каждом виден плюс. Кнопки покупки валюты отделены по форме или цвету от ячеек рюкзака. На [вывеске](../../../Assets/Resources/Scripts/Hub/HubBanner.cs) сохранён карандаш.

Рисунки взяты из новых атласов, собранных для этих эскизов. В верхнем ряду каждого атласа портрет и топор, в нижнем рюкзак и украшение вывески. Силуэты сверены с [портретом](../../../Assets/Resources/Saga/FrostPortraits.png), [топором](../../../Assets/Resources/Saga/ForgeAxes.png) и [рюкзаком](../../../Assets/Resources/Saga/HubGoods.png). Рамки, «?», «+» и кириллические надписи отрисованы отдельно от иллюстраций. Для фона под панелями использована [таверна](../../../Assets/Resources/Saga/Tavern.png).

В [справочнике](../../../Assets/Resources/Scripts/Tutor/LessonBook.cs) показан пример прокрученного списка открытых уроков, включая «Хаб и покупки». Использованы действующие названия вкладок и иллюстрации из игры. См. [правила хаба](../../tech%20documentation/hub.md) и [справочник](../../tech%20documentation/tutorial.md).

## Проверка

- Проверены 11 композиций слоёв в Photoshop. Экспортированы десять PNG по 1600 × 900. Верхние и нижние панели просмотрены также при 1280 × 720.
- В пяти макетах хаба пиксели двух горизонтальных полос игрового поля между вывесками совпали с кадрированным снимком. Положение героя и лавок сохранено.
- Галерея открыта локально в Edge. При 1600 × 1000, 1280 × 720, 844 × 390 и 390 × 844 проверены переключение оформления, переход по «?», возврат, размеры изображений и отсутствие обрезки. Ошибок страницы и загрузки ресурсов не было.
- Макеты показывают одно состояние рюкзака и вкладку «Уроки». Остальные вкладки, страницы уроков, занятые и закрытые ячейки, смена снаряжения и реальные касания на телефоне не проверялись. В Unity макеты не подключались.

## Запросы для иллюстраций

Встроенный ImageGen получил три игровых атласа по ссылкам выше. К общей части добавлен соответствующий абзац каждого варианта.

```text
Use case: stylized-concept. Deliver a polished production GAME ICON ATLAS. Square canvas divided into a strict grid 2 columns x 2 rows, exactly FOUR SEPARATE isolated sprites, one per quadrant. The background around and between each shape must be fully transparent, no ground or drop shadows. Do not draw the grid, no tile, no backing plate, no circle, no lettering. Leave a CLEAR transparent corridor along the middle horizontal and vertical axes. Each sprite centered within its own quadrant, equal visual mass, fully contained with comfortable 9% safe padding inside each cell. Strong outlines and brilliant large silhouettes that read from 80px away.
References are from this game's sprite library. Use ONLY: (reference 1) the FIRST TOP-LEFT ginger hero from portraits, (reference 2) the SECOND axe TOP RIGHT with the lightning bolt, (reference 3) the brown backpack from row two far right. These three exact designs are being REDRAWN in a new polished, consistent casual Viking RPG style. No other objects from the references.
TOP LEFT: one cheerful, determined ginger Viking face closeup bust facing three-quarters right, sunny orange moustache and full bushy orange beard, domed dark cobalt helmet with a silver riveted rim and silver crescent moon on the forehead. NO HORNS. White fur mantle, blue armor. Tight bust, shoulders end gracefully, isolated outline around helmet and beard, no circular backdrop.
TOP RIGHT: one iconic Thunder axe with single bright silver ice-blue blade on right, navy center with an unmistakable golden lightning bolt emblem, small metal solid hammer poll on left, warm leather wrapped brown handle and gold butt cap. Orient handle diagonally from bottom LEFT to blade top RIGHT within its own quadrant. Chunky handsome head and short handle.
BOTTOM LEFT: one beautiful plump warm cognac leather hiking backpack with curved carry loop, flap, side pockets and chunky golden square buckle seen front on. Absolutely NO supplies sticking out.
BOTTOM RIGHT:
```

### 01

```text
a single solid sculpted Norse golden DRAGON HEAD longship prow crest in profile, facing left, short curled neck, sweeping pointed horns. Gold and dark brown, one little sapphire eye. Decorative finial.
Art direction: THE FORGE. Crisp thick dark ink contours, bold polished armor facets, gleaming angular gold edging, strong shadows and highlights like painted cut gems. Lively but rested, classic high-end illustrated fantasy game assets, strong warm/cool contrast, deep navy ink and honey-gold metal. No writing or particles.
```

### 02

```text
a single crimson round Viking wooden shield with golden boss, four simple golden arrows painted radially, crossed small silver axes behind it, forming ONE coherent crest and easy to recognize silhouette.
Art direction: BANNERS. Ultra playful hand painted casual mobile game icons, warm confident BIG friendly eyes, vivid colors, bold graphic shapes, rounded beveled chunkiness with very satisfying light catching on curved surfaces and dark brown thick outlines, red stitched leather, blue enamel, orange and polished gold. No text or sparkles.
```

### 03

```text
a single stylized ink black and bronze carved wooden raven in profile facing inward (left), head, beak, neck and folded wing forming one simplified Nordic bird finial with one curling knot.
Art direction: SKALD. Completely hand inked classic Nordic storybook cut-paper woodcut illustration, chunky carved shapes, warm burnt umber bold outline, rich saturated flat color blocks of amber, red, ivory and lapis blue, sober engraved hatch accents along shadows only. Colorful and simple, no paper background or rectangle.
```

### 04

```text
one single emblem of an icy light blue angular carved gemstone snowflake with six simple strong arms in a silver edged gold setting.
Art direction: ICEBOUND HALL. Clean bold angular stylized fantasy comic art with precise navy ink contour, steel facets, white-blue frosted rimlight from above and vibrant warm gold glimpses. High contrast and sharp silver facets, saturated orange Viking beard. No glow outside object.
```

### 05

```text
one single highly polished wide V-shaped Nordic helmet emblem in gold and chestnut with symmetrical curved ivory horns, no head or face underneath it. Short angular metal nose guard.
Art direction: MEAD HALL. Lovable funny character, expressive chunky friendly big nose, great orange moustache, rich warm cartoon colors, beautiful softly painted sculpted shading on simple shapes and material texture with thick dark crisp contours. Wood, hand stitched leather, bronze, amber, white and deep royal blue. No words, no loose objects.
```
