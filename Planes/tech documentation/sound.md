# Звук

[Указатель](README.md) · [Настройки](menu.md) · [Пауза WebGL](webgl.md)

## Загрузка и громкость

[BootStrap.Awake](../../Assets/Resources/Scripts/BootStrap.cs) в сцене [Menu](../../Assets/Scenes/Menu.unity) вызывает [MusicManager.Init](../../Assets/Resources/Scripts/Music/MusicManager.cs). На сохраняемом между сценами BootStrap появляются 22 двумерных AudioSource с клипами. Один играет музыку, остальные 21 обслуживают эффекты. Ручная привязка новых файлов в сцене не требуется.

[Runelight.ogg](../../Assets/Resources/Music/Runelight.ogg) — оригинальная тема для игры. В ней 32 такта в размере 6/8, общая длительность 72 секунды. Мелодия с мягким импульсным тембром звучит над перебором, басом и тихой перкуссией. Отзвуки конца фразы переходят в начало петли. Init загружает `Music/Runelight` отдельно, включает `loop` и один раз вызывает `Play`. При переходе в обучение, забег и обратно в меню тот же источник продолжает играть. В WebGL при блокировке автовоспроизведения встроенный обработчик Unity возобновляет AudioContext по нажатию или касанию.

В списке сцены остаются два [SerialSound](../../Assets/Resources/Assets/Music) для Punch и прежнего DropAxe. Для броска теперь вызывается AxeCast. Ещё 19 клипов загружаются через `Resources.LoadAll<AudioClip>("Music/Saga")`. Ключ совпадает с именем файла без расширения и должен быть уникален среди всех эффектов. К 18 исходным [WAV](../../Assets/Resources/Music/Saga) добавлен эффект находки топора.

`PlaySound` вызывает PlayOneShot. Одинаковые вызовы в одном кадре объединяются, например при двойном ударе Берсерка. Разные эффекты могут играть одновременно. Флаг `oneSound` останавливает предыдущее воспроизведение этого клипа. Аргумент `isDestroyed` сохранён для совместимости. При уничтожении врага звук продолжает играть на BootStrap.

[SoundSettings](../../Assets/Resources/Scripts/Menu/SoundSettings.cs) управляет громкостью из главного меню и из паузы. Уровень от 0 до 100% меняется кнопками по 10 пунктов. Центральная кнопка запоминает ненулевой PreviousSoundPercent и отключает или возвращает звук. Изменения проходят через MusicManager.SetVolume и сохраняются в PlayerPrefs.SoundVolume. Громкость музыки равна `SoundVolume × MusicGain`, где MusicGain равен 0,12. При отключении звука тема продолжает идти беззвучно, а MusicManager останавливает активные эффекты и пропускает новые запросы. Щелчок включения играет уже с новой громкостью. Для исходных MP3 действуют коэффициенты 0,32 для Punch и 0,26 для DropAxe. [YandexGameBridge](../../Assets/Resources/Scripts/WebGL/YandexGameBridge.cs) во время платформенной паузы управляет AudioListener. При `AudioListener.pause` воспроизведение приостановлено, новые эффекты пропускаются.

В YG-17 заменены [Arrow](../../Assets/Resources/Music/Saga/Arrow.wav) и [Magic](../../Assets/Resources/Music/Saga/Magic.wav). Для стрелы используется спуск тетивы с посвистом, для мага шум вспышки и затухание огня. Оба эффекта созданы через Sound, прослушаны до и после обработки. В игру импортированы моно PCM 48 кГц, длительности 0,93 и 1,01 с.

## События

| Ключ | Вызов |
| --- | --- |
| Button | [Кнопки меню](../../Assets/Resources/Scripts/Menu/SagaMenu.cs), переключатели героев, продолжение рассказа в обучении, [подтверждение награды](../../Assets/Resources/Scripts/MainScene/GameMechanics/Rewards/Managers/VikingRewardsManager.cs) и продолжение после открытия |
| LockAppear, LockClick, Unlock | [Окно открытия](../../Assets/Resources/Scripts/MainScene/GameMechanics/Achievements/Notification.cs) вызывает нарастание при появлении, щелчок защёлки при нажатии и восходящий перезвон при раскрытии. Наведение остаётся бесшумным |
| Step | [MovePlayerAsync](../../Assets/Resources/Scripts/MainScene/Entitys/BaseEntity.cs) при начале перемещения героя. Шаги врагов не озвучены |
| Arrow | Начало полёта стрелы [героя](../../Assets/Resources/Scripts/MainScene/Entitys/Player/Archer/Mods/PlayerArcherRangeAttackMode.cs) или [скелета-лучника](../../Assets/Resources/Scripts/MainScene/Entitys/Enemys/Archer.cs) |
| Magic | [Огненный шар](../../Assets/Resources/Scripts/MainScene/Entitys/Enemys/Mag.cs) при выстреле мага |
| AxeFound | При подборе топора во [вступлении](../../Assets/Resources/Scripts/Tutor/TutorManager.cs) на этапе Found слышен [звон находки](../../Assets/Resources/Music/Saga/AxeFound.wav). Он не звучит при обычном подборе топора в забеге |
| Rattle | Только после нажатия «Дальше» на этапе Skeleton слышен стук костей. Фокус переходит на появившегося скелета |
| AxeCast | В начале [броска топора](../../Assets/Resources/Scripts/MainScene/Entitys/Weapon/Axe/AxeThrow.cs) слышен мягкий взмах с понижением тона и приглушёнными высокими частотами. Длительность 0,376 секунды |
| Punch | Обычная атака и [попадание топора](../../Assets/Resources/Scripts/MainScene/Entitys/Player/Viking/Mods/PlayerVikingRangeAttackMode.cs) |
| Break, Pickup | [FloorPickup](../../Assets/Resources/Scripts/MainScene/Map/FloorPickup.cs) воспроизводит хруст дерева при разрушении ящика, перезвон при успешном подборе руны. Если запас полон, перезвона нет. При подборе сердца звучит Heal |
| Hurt, Heal | [Player](../../Assets/Resources/Scripts/MainScene/Entitys/Player/Player.cs) при фактической потере здоровья в GetDamage и при восстановлении в Heal. При гибели игрока вместо Hurt слышен HeroFall. Полностью поглощённый удар и лечение при полном запасе не запускают эффект |
| Bones, Crumble | [Гибель врага](../../Assets/Resources/Scripts/MainScene/Entitys/Enemys/EnemyDeath.cs). Кости рассыпаются за 0,48 секунды, тяжёлый звук мага и босса затухает за 0,60 секунды |
| ShieldDrop | [Щит Стража](../../Assets/Resources/Scripts/MainScene/Entitys/Player/GuardianShield.cs) звенит при отлёте. При подборе играет Pickup |
| HeroFall | При гибели героя MusicManager.BeginDefeat приостанавливает Runelight и запускает короткий голосовой выдох. Синтез с нисходящим тоном, шумом дыхания и формантами гласного, длительность 0,828 с. Множитель 0,46 даёт среднеквадратичный уровень −22,9 дБFS при полной громкости |
| DefeatSong | После [падения героя](../../Assets/Resources/Scripts/MainScene/Entitys/Player/HeroFall.cs) одновременно с экраном поражения звучит нисходящая фраза длиной 4,05 с. Переход в меню или новый забег останавливает её и возобновляет тему. Победа не меняет музыку |

## Проверки

Для YG-12 эффект AxeFound получен через Sound. Из стерео сделано моно, убрана тишина, хвост плавно затухает. Исходная и итоговая записи прослушаны. Итоговый PCM 16 бит при 48 000 Гц длится 0,74 с. Пик −5,64 дБFS, среднеквадратичный уровень −26,06 дБFS. [Проверка вступления](../../Assets/Tests/PlayMode/DungeonFlowTests.cs) учитывает 22 источника и сверяет порядок вызовов AxeFound и Rattle при включённом звуке.

До YG-12 сверены 20 ключей с вызовами и ресурсами. Из них 19 используются в игре, DropAxe сохранён в сцене для совместимости. В исходных 18 WAV суммарно 1 048 872 байта. Формат моно PCM 16 бит, 44 100 Гц. Длительности от 0,112 до 4,05 секунды. Первый и последний отсчёт каждого WAV близки к нулю. Пик AxeCast равен −7,9 дБFS, среднеквадратичный уровень −21,7 дБFS.

Runelight в формате Ogg Vorbis занимает 384 195 байт. После декодирования получено 2 304 000 отсчётов моно при 32 000 Гц. При MusicGain 0,12 пик равен −20,6 дБFS, среднеквадратичный уровень −31,5 дБFS. Прослушаны стык петли и фрагмент с эффектами. Проверены девять сочетаний с учётом громкости музыки, в том числе бросок и попадание, шаг и шум костей, разрушение ящика с получением руны или сердца. Сумма пика эффектов и пика музыки не превысила −3,1 дБFS. Это оценка до импорта в Unity и сжатия WebGL.

Для MusicManager прошли десять отдельных проверок в памяти с подставными AudioSource, AudioListener, PlayerPrefs и Time. Проверены старт с отключённым звуком, один запуск петли, остановка эффектов, тишина при паузе, возврат к половинной и полной громкости, подавление дублей, коэффициенты музыки и ударов.

В [PlayMode](../../Assets/Tests/PlayMode/DungeonFlowTests.cs) прошёл сценарий `SoundtrackPersistsWhenTheTutorialIsSkipped`. В saga12-Play2 проверены 22 клипа, единственный зацикленный источник и продолжение его работы после пропуска обучения. В том же прогоне прошёл сценарий NewVikingClearsTutorialAndFirstFloorThenSelectsArcher с дополнительной проверкой порядка звуков. В [сценарии поражения](../../Assets/Tests/PlayMode/CampaignTests.cs) проверены приостановка темы, отдельный звук поражения и возвращение музыки после перезапуска. Результаты запусков см. в [проверках проекта](checks.md). В [веб-сборке](webgl.md) на телефоне проверить старт после первого касания, паузу при сворачивании и рекламе, восстановление после возврата, слышимость шагов и настройку звука после перезагрузки.
