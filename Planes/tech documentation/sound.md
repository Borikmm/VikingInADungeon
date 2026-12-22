# Звук

[Указатель](README.md) · [Настройки](menu.md) · [Пауза WebGL](webgl.md)

## Загрузка и громкость

[BootStrap.Awake](../../Assets/Resources/Scripts/BootStrap.cs) в сцене [Menu](../../Assets/Scenes/Menu.unity) вызывает [MusicManager.Init](../../Assets/Resources/Scripts/Music/MusicManager.cs). В списке сцены остаются две ссылки на [SerialSound](../../Assets/Resources/Assets/Music) для обычного удара и броска топора. Остальные 11 клипов загружаются через `Resources.LoadAll<AudioClip>("Music/Saga")`. Ключ для нового звука совпадает с именем файла без расширения и должен быть уникален среди всех 13 звуков. Все новые [WAV](../../Assets/Resources/Music/Saga) синтезированы специально для игры из затухающих колебаний и фильтрованного шума. Ручная привязка файлов в сцене не требуется.

Каждому клипу соответствует двумерный AudioSource на сохраняемом между сценами BootStrap. `PlaySound` вызывает PlayOneShot. Одинаковые вызовы в одном кадре объединяются, например при двойном ударе Берсерка. Разные звуки могут играть одновременно. Флаг `oneSound` останавливает предыдущее воспроизведение этого клипа. Аргумент `isDestroyed` сохранён для совместимости. При уничтожении врага звук продолжает играть на BootStrap.

[SagaMenu](../../Assets/Resources/Scripts/Menu/SagaMenu.cs) переключает `PlayerPrefs.SoundVolume` между 0 и 1. MusicManager применяет новое значение ко всем своим источникам. При отключении он останавливает их и пропускает новые запросы. Щелчок включения играет уже с новой громкостью. Коэффициенты исходных MP3 при воспроизведении составляют 0,32 для Punch и 0,26 для DropAxe, поэтому переключение звука сохраняет баланс. [YandexGameBridge](../../Assets/Resources/Scripts/WebGL/YandexGameBridge.cs) на время платформенной паузы управляет AudioListener. При `AudioListener.pause` новые звуки пропускаются.

## События

| Ключ | Вызов |
| --- | --- |
| Button | [Кнопки меню](../../Assets/Resources/Scripts/Menu/SagaMenu.cs), переключатели героев, [подтверждение награды](../../Assets/Resources/Scripts/MainScene/GameMechanics/Rewards/Managers/VikingRewardsManager.cs) и продолжение после открытия |
| LockAppear, LockClick, Unlock | [Окно открытия](../../Assets/Resources/Scripts/MainScene/GameMechanics/Achievements/Notification.cs) вызывает нарастание при появлении, щелчок защёлки при нажатии и восходящий перезвон при раскрытии. Наведение остаётся бесшумным |
| Step | [MovePlayerAsync](../../Assets/Resources/Scripts/MainScene/Entitys/BaseEntity.cs) при начале перемещения героя. Шаги врагов не озвучены |
| Arrow | Начало полёта стрелы [героя](../../Assets/Resources/Scripts/MainScene/Entitys/Player/Archer/Mods/PlayerArcherRangeAttackMode.cs) или [скелета-лучника](../../Assets/Resources/Scripts/MainScene/Entitys/Enemys/Archer.cs) |
| Magic | [Огненный шар](../../Assets/Resources/Scripts/MainScene/Entitys/Enemys/Mag.cs) при выстреле мага |
| Punch, DropAxe | Обычная атака, [бросок](../../Assets/Resources/Scripts/MainScene/Entitys/Weapon/Axe/AxeThrow.cs) и [попадание топора](../../Assets/Resources/Scripts/MainScene/Entitys/Player/Viking/Mods/PlayerVikingRangeAttackMode.cs) |
| Hurt, Heal | [Player](../../Assets/Resources/Scripts/MainScene/Entitys/Player/Player.cs) при фактической потере здоровья в GetDamage и при восстановлении в Heal. Полностью поглощённый удар и лечение при полном запасе не запускают эффект |
| Bones, Crumble | [Гибель врага](../../Assets/Resources/Scripts/MainScene/Entitys/Enemys/EnemyDeath.cs). Кости рассыпаются за 0,48 секунды, тяжёлый звук мага и босса затухает за 0,60 секунды |

## Проверки

Проверены 13 ключей по исходникам и именам ресурсов. В 11 WAV суммарно 387 416 байт. Формат моно PCM 16 бит, 44 100 Гц. Длительности от 0,112 до 0,986 секунды. Первый и последний отсчёт каждого клипа близки к нулю. Пиковые уровни новых клипов от −15,6 до −9,9 дБFS.

При проверке исходных файлов отдельно от Unity смешаны пять комбинаций с учётом коэффициентов MusicManager. Проверены удар с гибелью, лечением и появлением замка, два дальних выстрела с ранением, бросок с попаданием и гибелью, выбор лечения с появлением замка и три стадии открытия с подтверждением. Наибольший пик составил −4,3 дБFS при одновременных Arrow, Magic и Hurt. Это оценка до импорта и сжатия WebGL.

Логика MusicManager отдельно проверена в памяти на подставных AudioSource, AudioListener, PlayerPrefs и Time. Прошли восемь проверок, включая остановку двух активных эффектов, молчание при нулевой громкости и паузе, возврат к половинной и полной громкости, подавление дублей и сохранение коэффициента удара. Такая проверка не охватывает воспроизведение в Unity.

В локальной [веб-сборке](webgl.md) прослушаны шаг, удар, бросок топора, ранение, лечение, рассыпание костей, появление замка, щелчок и перезвон после нажатия. Переключатель «Звук выключен» сохранил состояние после перезагрузки. Перед игрой звук снова включён в тестовом профиле. На телефоне остаётся проверить сворачивание во время перезвона, слышимость шагов и резкость металлических звуков.
