# Панель атаки · UI-01

[План выпуска](../../Roadmap.md) · [Боевой интерфейс](../../tech%20documentation/combat.md) · [Панель в игре](../../../Assets/Resources/Scripts/MainScene/Entitys/Player/UIs/DamageMedallion.cs)

**Выбор владельца игры — № 3 «Кузница» с отдельной ячейкой оружия.** [Согласованный рисунок](03-forge-slot.png) и [его примерка в бою](Battle/03-forge-slot.png). Слева у экипированного оружия бордовая подложка и замкнутая золотая рамка. Справа число на золотом поле. Вариант 03а без ячейки оставлен только для сравнения. Внедрение в Unity отложено до отдельного запроса.

## Сменное оружие и значение атаки

В [Forge.psd](Forge/Forge.psd) выбранная «Кузница» разделена на основание, ячейку, снаряжение, подпись и значение. [Шесть примеров](Forge/Examples.png) · [Пустая панель](Forge/empty.png) · [Отдельные PNG](Forge/) · [Координаты и порядок сборки](../../Дизайн.md). Снимки боя в исходном PSD сохранены для сравнения.

## Примерка на экране боя

[Открыть PSD с композициями слоёв](Battle/AttackPanel.psd) · [Кадр из Edge](Battle/00-original.png) · [Сравнение крупным планом](Battle/Comparison.png)

В локальной WebGL-сборке через «Настройки» → «Разработчик» → «Тестовый профиль» запущен четвёртый этаж за Викинга без усилений. В момент снимка у героя топор и атака 1. В Photoshop на месте прежней панели восстановлен участок [фона подземелья](../../../Assets/Resources/Saga/Dungeon.png). Каждая новая панель помещена на собственный слой, центр в координатах (171, 284). В меню «Окно» → «Композиции слоёв» можно переключать весь кадр. Показатель, оружие и рамка внутри варианта остаются единым рисунком.

![Верхний левый угол кадра в исходной игре и на пяти макетах](Battle/Comparison.png)

| Полный экран 1920 × 1080 | Как выделено текущее снаряжение |
| --- | --- |
| [01 · Медальон](Battle/01-seal.png) | Круг с замкнутым ободом перекликается с портретом героя. |
| [02 · Знамя](Battle/02-banner.png) | Топор на красной ткани выглядит скорее эмблемой. |
| [03 · Кузница](Battle/03-forge-slot.png) | [Обновлённый рисунок](03-forge-slot.png) отделяет предмет бордовой ячейкой, а число золотым полем. |
| [04 · Кость](Battle/04-bone.png) | У круглой подложки нет жёсткой границы ячейки. |
| [05 · Драккар](Battle/05-drakkar-slot.png) | [Обновлённый рисунок](05-drakkar-slot.png) переносит топор в такое же гнездо слева. Зелёное поле перекликается с названием класса. |

Для сравнения сохранены [03а](Battle/03-forge.png) и [05а](Battle/05-drakkar.png) без отдельной ячейки. Исходный зелёный вариант отклонён. В новых вариантах 03 и 05 один и тот же визуальный признак обозначает место экипированного оружия.

Проверено переключение восьми композиций в Photoshop. Во всех семи экспортированных макетах пиксели вне прямоугольника 310 × 117 с началом в (16, 226) совпадают с исходным кадром. Это статические макеты, сборка не менялась.

### Подготовка отдельных элементов «Кузницы»

Встроенный ImageGen восстановил фон за оружием и надписями. Из первого результата выделена [бордовая ячейка](Forge/socket.png). Второй дал [основание](Forge/plate.png) под ней. У всех трёх запросов включена прозрачность.

Из [исходного рисунка](03-forge-slot.png) по маскам выделены [топор](Forge/axe.png), [подпись](Forge/label.png) и [цифра](Forge/value-1.png). Увеличенная версия топора из третьего запроса сохранена [отдельно](Forge/axe-hd.png). В Photoshop собраны восемь композиций слоёв.

<details>
<summary>Три запроса к ImageGen</summary>

Пустая ячейка и чистые поля. Вход — 03-forge-slot.png.

```text
Use case: precise-object-edit. Image 1 is the edit target, our approved transparent, wide game HUD sprite. Create the clean EMPTY version of this EXACT panel to put live text and weapons on. Erase ONLY the entire silver axe with handle and its shadow from the burgundy slot, erase all five white Cyrillic letters in the center and the black numeral on the right, and fill underneath them seamlessly. Left socket must be empty, filled with uninterrupted rich dark burgundy leather with the existing fine even grain, slight soft darkening at its INside edges, NO marks or graphics. Preserve the existing raised clipped-square thick gold frame of the slot, the original dark charcoal navy smooth center, the blank flat warm golden yellow number field and diagonal separator with a thin black line. No remaining numbers, letters, silhouettes, symbols, ornaments or highlights in the blank areas. Pixel-accurate straight-on, keep identical alignment, aspect ratio, framing, original long hex shape, black outlines, edge bevels, proportions and colors, full pointed ends uncropped. Preserve transparent background outside its silhouette. A single isolated, empty equipment plate only.
```

Основание. Вход — результат первого запроса.

```text
Use case: precise-object-edit. Image 1 is the edit target, our user-owned blank game GUI sprite. Remove ONLY the entire small square socket from the left: remove its red/burgundy interior, the whole raised gold square bevel around it, its clipped corner borders, black rim and cast shadow. Fill the space underneath the removed socket entirely with a seamless continuation of the adjacent smooth unmarked dark navy-charcoal steel, all the way to the existing border of the large hexagon. The result is a single isolated clean EMPTY elongated six-sided plate with one long uninterrupted dark navy field on the left and across the center, and the original empty bright warm golden wedge on the right, with absolutely no letters, digits, markings, slots, symbols, weapons or decorations anywhere. Leave the entire existing long gold hexagonal outline with thin black edge, dark inner trim, the right amber area with the original diagonal black separator, colors, size and layout exactly as in the input. Preserve the same full wide uncropped framing and transparent margin outside, both extreme tips visible, original aspect ratio and original orientation. Do not bend or stretch.
```

Увеличенная версия топора. Вход — 03-forge-slot.png.

```text
Use case: background-extraction. Input 1 is the edit target, our approved equipment badge. Extract exclusively the existing tiny silver axe from the left-hand red item slot of this input, as ONE isolated weapon inventory sprite on real transparent alpha. Exact same depicted ornate squat double-headed axe in exactly the same diagonal pose, with the short handle oriented down to the lower left, the double blades at the top crossing the handle, the top cap pointing up and right. Match the silhouette, angular silver highlights, understated cool gray flat graphic shading, black ink outer contour, the proportions with a thick rolled brown leather grip, and the same gold rings, gold cap and end as faithfully as possible. Preserve exact shape, angle and aspect of the source icon. No redesign. Entire original weapon, center in a square canvas so the weapon fills it with modest clear padding. Erase every single other element, no red material, no drop shadow outside weapon, no frame, letters, digits, UI, panels, outlines detached from weapon, background, or other objects.
```

</details>

### Запросы для двух обновлённых панелей

Встроенный ImageGen получил исходный рисунок соответствующей панели. К общему запросу добавлялось одно из двух уточнений.

```text
Edit this individual hand-inked fantasy HUD panel sprite on true transparent background. Match its very wide compact 2.65:1 aspect ratio, fully in frame with slim clear margin around it. Preserve the illustrated style, high-contrast large clean typography, colors, bright steel double headed hand axe and gold trim. Same front view, same horizontal framing and proportions. The critical change: EQUIPPED WEAPON SLOT. Make a separate, unmistakable, large self-contained recessed square inventory slot with clipped corners occupying the full left third of the silhouette. Use a dark oxblood red leather square backing, a chunky bright gold beveled complete outline around all four sides of this square, with inner shadow. The bright silver double axe leaning 25 degrees clockwise must be entirely contained INSIDE that socket with breathing room all around. Equipment icon clearly separate from the rest of the plaque, looks removable like a currently equipped item. One and only one weapon, one label, one value. Exact Cyrillic word "Атака" and numeric "1", separated with space. No other glyph, no badge, no check mark, no text outside, no watermark, no background.

03
Keep the right yellow wedge with a large black 1 and the black-blue center with white Атака. Delete the two orange streaks, replace the entire left part with the new cut-corner equipment square. The panel must read: framed axe, Атака, 1. Leave a comfortable gap each side of the word.

05
Rearrange the green longship. Axe inside the new gold-rimmed oxblood equipment slot at LEFT, creamy white "Атака" in center, then large gold "1" on right on deep forest green. Keep small sculpted gold dragon head as the extreme right end of the frame. Minimal carving. Top priority is the large separate equipment slot. No axe at right.
```

## Первая серия до примерки

Пять эскизов для выбора оформления. У всех одинаковое состояние героя с топором и силой удара 1. В Unity остаётся прежняя панель. В PNG оружие, подпись и значение нарисованы вместе.

![Сравнение пяти панелей в двух размерах](Comparison.png)

| Вариант | Что оценить | Контраст числа | Контраст подписи |
| --- | --- | ---: | ---: |
| [01 · Медальон](01-seal.png) | Привычный порядок чтения. Наклонный топор занимает почти весь круг. | 10,3∶1 | 15,9∶1 |
| [02 · Знамя](02-banner.png) | На второй строке больше места для роста урона. При уменьшении подпись мельче остальных. | 9,8∶1 | 14,9∶1 |
| [03 · Кузница](03-forge.png) | Чёрное число на золотом поле можно искать взглядом всегда в одном месте. Шестиугольный контур повторяет клетки поля. | 11,3∶1 | 17,5∶1 |
| [04 · Кость](04-bone.png) | Светлая пластина выделяется в подземелье и близка по цвету к самому полю. | 7,1∶1 | 13,8∶1 |
| [05 · Драккар](05-drakkar.png) | Число видно первым слева. Обратный порядок непривычен, сочетание «1 Атака» можно принять за число действий. | 11,9∶1 | 14,3∶1 |

Для первого теста в бою предлагаю **03**. Для чисел из двух знаков стоит расширить золотую вставку за счёт небольшого уменьшения подписи. У **02** достаточно укоротить декоративные штрихи.

## Что проверено

Все пять исходных PNG имеют прозрачный фон. На листе сравнения каждый рисунок вписан с сохранением пропорций в области 309 × 119 и 206 × 79 на фрагменте [Dungeon](../../../Assets/Resources/Saga/Dungeon.png). Размеры взяты из панели при опорном разрешении 1920 × 1080 и при пропорциональном уменьшении до 1280 × 720. Это статическая примерка. В игре и на телефоне новые варианты не испытывались.

В таблице приведены точечные замеры контраста внутри штриха и на ближайшем фоне по относительной яркости sRGB. Это выборка для сравнения, она не определяет минимум на всей текстуре. Ориентир для обычного текста — 4,5∶1 по [Xbox Accessibility Guideline 102](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/102). Для оружия важен узнаваемый силуэт в малом размере по [рекомендациям Pixune для казуальных игр](https://pixune.com/blog/casual-game-art/). Спокойная поверхность помогает отличить показатель от кнопки действия, как описано в [руководстве Unity по игровым интерфейсам](https://unity.com/blog/video-game-ui-ux-basics).

## При переносе в игру

Сохранить отдельные слои рамки, сменного оружия, стрелки броска, подписи и числа с областью наведения. Показатель означает урон одного попадания до защиты врага. Для числа «88» по [метрикам Liberation Sans](../../../Assets/TextMesh%20Pro/Resources/Fonts%20%26%20Materials/LiberationSans%20SDF.asset) при кегле 55 потребуется ориентировочно 66 из 72 единиц текущей области с учётом жирного начертания. При кегле 38 это около 45 единиц. На эскизах 01, 04 и 05 места меньше 66, поэтому понадобится автоподбор размера или смещение подписи. После разделения слоёв проверить «1», «88» и «—», лук, нож, кулак, бросок, подсказку на числе и расстояние до блока Стража.

## Запросы для рисунков

Использован встроенный ImageGen с прозрачным фоном. Для каждого эскиза к общему тексту добавлен свой вариант. Ориентиром служил снимок панели из задания.

```text
Use case: ui-mockup. Make ONE polished finished 2D game HUD sprite for a casual Viking hex dungeon adventure. The attached tiny screenshot is a content reference only. Fully REDRAW the weapon and attack indicator with a new composition as directed below, beautiful studio-quality stylised hand-inked Nordic saga game art. Transparent PNG outside the silhouette. Straight-on orthographic view, perfectly horizontal. Single compact wide plaque with total visible silhouette aspect ratio 2.65:1 (309 by 119 in game), closely framed in a wide landscape canvas, no cropping, slim transparent margin all around. Strong clean dark ink outer contour, crisp cel-shaded facets, warm upper-left highlights, restrained golden accents, economical bold silhouettes like carved woodblock art. This is a read-only stat, keep the surface matte and the type area very calm. Must be extremely easy to read at only 206px wide.
Only THREE elements: one generous iconic steel double-headed Viking axe with two symmetrical bright silver crescent blades, dark blue-grey metal facets, a short leather-wrapped warm brown handle and gold binding, the single Russian word "Атака" (exactly Cyrillic, capital А then lowercase т а к а), and the large digit "1" exactly once, with a clear angled flag and foot. Heavy friendly legible upright type, optical centering, clear gaps. Number has most visual weight, clearly separated from label with room for a second digit. Opaque interior. No other writing, no decorations resembling text, no tooltip, no plus, no sword, no gems, no sparkles, no glossy bulging button, no tiny filigree. Ignore all surroundings in reference, no scenery or background or presentation board.
```

### 01

```text
DESIGN 1 — The Jarl's seal. Single line. A restrained elegant refinement in the game's existing family. Slim cut-corner dark oxblood leather rectangle with a single narrow chamfered honey-gold edge and a tiny stamped lozenge on the far right edge. Overlap the LEFT end with a proud dark petrol-blue circular medallion the full HEIGHT of the complete silhouette, simple thin gold rim, no inner ring, bearing a large silver double axe tipped 28 degrees clockwise from upright. In the center the creamy white bold simple sans "Атака", on the right an imposing warm amber-yellow "1" about 1.8 times the height of the word. Align on optical middle. Deep flat burgundy underneath both. Make the rim quiet so the text and bright blade pop.
```

### 02

```text
DESIGN 2 — Raven banner. Strongly asymmetric two-line layout. At LEFT, oversized silver axe leaning right across a red cloth vertical banner with a simple V point at bottom, hanging from a short bronze rod. Banner and axe take up the entire left third. Attached behind it a shorter, broad midnight petrol almost-black horizontal enamel panel with fine brass trim, square right corners with small cuts. CENTERED IN RIGHT TWO THIRDS the warm ivory chunky sans label "Атака" above, then a HUGE sunny gold "1" directly below, flanked by two short quiet horizontal gold tapered engraving strokes. Text on TWO LINES, tightly stacked yet airy. Axe almost full panel height. Clean unmistakable heraldic silhouette. No circle or shield.
```

### 03

```text
DESIGN 3 — Mountain forge. Bold graphic one-line design with a distinctive numerical end cap. The plate is a flat, horizontally elongated blackened navy steel hexagon with clipped ends keyed to the hex board. A bright oversized silver and copper double axe angled 35 degrees clockwise on the left sits directly on the slate, NO round socket, with two small russet slash marks behind its head. Middle: warm white heavy sans "Атака". The entire RIGHT quarter is a contrasting solid light honey amber enamel inset with one diagonal left seam echoing the end of the hexagon, and a bold BLACK INK "1" in its center. Make this digit enormous, much taller than letters. A single narrow gold outline unifies the shapes. Graphic screenprinted finish, very little texture. No runes, no circle.
```

### 04

```text
DESIGN 4 — Bone and iron. A bright, distinctive alternative. Strong dark coffee ink text on a wide LIGHT warm ivory carved bone tablet, richly inked dark brown silhouette. Slim aged bronze corner fittings and one discreet large Norse weave notch on the far right. LEFT occupies a third: a crisp upright bright silver double axe with broad graphic crescent blades and leather handle in front of a flat dark burnt-sienna brush circle printed on the ivory, no ring or metal socket. A single line of bold dark espresso "Атака" with subtle wedge terminals and a very large deep red "1" to the right, with a generous gap. Hand printed Nordic storybook quality. Bone surface stays clean, subtle chiselled texture only on edges. Bright warm, calm and graphic, no ribbons or rolled up scroll.
```

### 05

```text
DESIGN 5 — Dragon prow. Make the value the FIRST thing from the left: a very large pale butter-yellow "1" centered in the left quarter, followed by creamy white chunky sans "Атака" centered in the middle, and a high-contrast oversized silver double axe tilted counterclockwise in the RIGHT third. One-line layout 1 Атака axe. A single piece of very dark carved pine painted deep pine green with a sweeping, elegant stylized Norse dragon-head prow silhouette in gold and green forming the outer RIGHT edge behind the axe, like a Viking longship woodcut. A single simple knot cut in gold at the left rim, slim muted gold top and bottom rails. Flat quiet forest-green behind all the text. No circle, no badge, no separate compartments. Keep the dragon graphic secondary and extremely simple, axe beautifully clear against dark green.
```
