# YG-19. Снаряжение и детали подземелья

## Визуальные ориентиры

У [серий топоров Cobalt Graphics](https://cobaltgraphics.itch.io/axe-cleaver-evolution-1000-rpg-icons) несколько ступеней одной формы, у [серий доспехов](https://cobaltgraphics.itch.io/plate-armor-evolution-2000-rpg-icons) уровни меняют силуэт наплечников и шлема. В [подборке на Fab](https://www.fab.com/listings/3671fa6d-9042-436c-ad21-4f2bdda5218c) разницу между соседними ступенями показывают через материал, форму клинка и отделку. Для «Викинга в подземелье» выбраны те же принципы читаемости предмета в маленькой ячейке. Сторонние спрайты в проект не добавлялись.

| Ступень | Доспехи | Оружие |
| --- | --- | --- |
| I | Пластины рыжей кожи, простой шлем с заклёпкой, деревянный щит | Узкий односторонний ледоруб на деревянной рукояти, стальной лук |
| II | Короткий плащ на пряжке, стальная кираса и наручи | Крюк с молнией, бронзовый обух и руна грома, излом плеча лука |
| III | Белый мех, синие латы, серебряный волк на щите | Асимметричные ледяные зубцы, длинный клык на конце лезвия |
| IV | Чешуя, медная окантовка, рога и красный гребень | Двойная секира с мордой дракона, лук с огненными гребнями |
| V | Сохранены исходные спрайты Асгарда | Сохранены исходные золотые крылья и фиолетовая звезда |

## Подготовка игровых атласов

Фигуры созданы через ImageGen по четырём исходным атласам игры. Для Hird образцом послужил Trainees, для остальных комплектов — предыдущие версии одноимённых файлов. Каждый лист 1536 × 1024 содержит в верхнем ряду викинга, берсерка, стража, в нижнем — метателя, лучника и следопыта. В [HubArt](../../../Assets/Resources/Scripts/Hub/HubArt.cs) размеры фигур измеряются от левого нижнего угла исходного атласа, в [GuardianShield](../../../Assets/Resources/Scripts/MainScene/Entitys/Player/GuardianShield.cs) положение щита измеряется относительно его владельца. Подробности размещения и замены оружия описаны в [разделе хаба](../../tech%20documentation/hub.md).

Остальные рисунки строятся из векторных оригиналов. Из корня проекта при наличии `@resvg/resvg-js` в `Logs/SagaGraphics/node_modules` можно запустить команды ниже. Сама игра использует готовые PNG.

| Команда | Результат |
| --- | --- |
| `node Planes/Concepts/Floors19/medallions.cjs` | Четыре атласа портретов, по шесть в каждом. В медальон помещается фигура из комплекта |
| `node Planes/Concepts/Floors19/forge.cjs` | ForgeAxes и Bows. При пересборке HubGoods запускается после старого генератора goods.cjs |
| `node Planes/Concepts/Hub12/bows.cjs` | MasterBows с тремя старшими луками |
| `node Planes/Concepts/Floors19/relics.cjs` | DefeatSkull и DungeonDecor |

[Красный череп](../../../Assets/Resources/Saga/DefeatSkull.png) носит треснувший шлем с латунной полосой и заклёпками. Шесть деталей [пола](../../../Assets/Resources/Saga/DungeonDecor.png) нарисованы в приглушённых тонах под цвет песчаника. Это пучок травы, резная плитка, черепки, окаменелость, грибы и листья. [Алгоритм расстановки](../../tech%20documentation/map.md) исключает занятые позиции.

## Запросы к ImageGen

Общая часть для всех четырёх вариантов

```text
Use case: identity-preserve. Edit this existing 1536 by 1024 transparent 2D game spritesheet. Repaint COSTUME ONLY of all six figures. Preserve character identities, faces, body scale, facing right, hand positions and exact three columns by two rows positions. All six full bodies completely separate against genuine transparent background. Preserve all margins and leave clear space around figures. Preserve top right guardian's round shield in original size and position. Top left warrior, top middle berserker, top right guardian, bottom left thrower all must keep empty open fist ready for holding separate axe, no weapons in their hands. Bottom middle and right are young blonde archers with wooden bows in their right fists exactly as positioned before. Maintain original strong black outline, limited shading, rich printed woodcut style, high-contrast shapes, no lettering.
```

### Hird

```text
This is the most affordable leather brigade armor tier one step above these ragged trainees. Replace the patched tunics with tailored chestnut-brown leather lamellar vests over wool and plain sewn leather shoulder plates. Keep simple helmets of hammered iron, add a russet leather band and one central stud. Short dark blue scarves around the neck. Leather bracers with small silver buckles. Well-made plain leather boots. Replace guardian shield with oak planks with a dark iron rim and dark blue stripe, simple iron boss. Thrower and two archers wear green and brown hoods. No gold, no wings, no gems, no jewelry, no rips, no patches or glowing things.
```

### Jarls

```text
This tier represents a practical Northern STEEL guard with partial iron armor, the second cheapest of five tiers. Strip ALL gold decoration, gemstones, wings, ornate shoulders, monster heads, crowns, flames, and all magical effects away. Replace with well-made simple steel plates over deep brown leather tunics, matt blue-grey iron helmets without horns on warrior and guard, grey metal bracers on all six, short woollen mantles. Keep the current identifying colours for cloth cloaks, green, red, blue, forest, purple, teal. Shield of wooden boards painted cobalt blue with brushed iron rim and plain steel round boss. Simple leather boots. Strong crisp flat color.
```

### Frost

```text
This is a rare third tier of armor, visibly more protective than plain steel but far from legendary. Keep the dark blue padded coat and modest thick white fur collar, simplify it. Remove all wings, crystals, gemstones, extra spikes, floating cloth, and blue glow. Blue steel on shoulders, plain silver rimmed blue iron helmet with a small crescent shape instead of wings. Keep shield as a simple round navy shield with a silver rim and one neat white wolf emblem at the center. Warrior and guardian wear smooth rounded helmets, thrower and archers simple blue hoods. Ordinary wooden bows with a single silver tip. No elaborate shoulder wolf heads, just chunky white fur, silver buckle, deep blue cloak, dark boots with silver trim.
```

### Dragon

```text
This is an epic fourth tier of armor, visibly more protective than plain blue steel but less impressive than a god. Replace wings and oversized crowns with two short slim pointed dark horns on top of a dark steel helmet. Dragon-red interlocking scale coat and large pauldrons with warm copper edge trim, one red jewel in the center of the belt, simple dark crimson fabric capes and a small set of sculpted red dragon fins on the nearest shoulder. Remove all orange glow, gold, flames, fiery cracks and teeth. Reduce large dragon heads to a single stylized motif on the shield, polished dark metallic greaves. Dark simple recurve bows with a red tip. Aim for readable simple silhouettes.
```
