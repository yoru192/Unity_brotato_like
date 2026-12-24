# Sound brief (for Astra)

**Rejected (2026-12-24):** the user did not like the synthesized test batch, nothing went into the game. Next time take ready-made sounds from free libraries; the lists of missing sounds and the integration notes below are still valid.

- **Why:** the game has 8 sounds (sword swing, bow shot, dash, walk, run, shop, campfire x2). Hits, enemy deaths, hero damage, XP, level-up, buttons, explosions and the whole boss fight are silent.
- **How:** Astra synthesizes WAV files with a Node script (no external samples, so no licence questions). Astra cannot record sound, so a small test batch comes first: the user listens and decides whether this approach is good enough.
- **Order:** step 1 (8 sounds) → the user listens → step 2.
- **Integration (Claude):** new `AudioClipId` values at the END of the enum, entries in `AudioStaticData`, calls at the point of use. `AudioService` has a pool of 8 sources and cuts `_pool[0]` when all are busy: frequent sounds (hits, deaths, XP) need random variants, a minimum interval per id and a priority for important ones. Claude can measure files (length, peak, loudness, loop seam) but cannot judge how they sound.
- Music is not in this brief.

```text
Завдання: звукові ефекти для гри Duskward. Зараз майже весь бій беззвучний: не чути влучань, смерті ворогів, шкоди по герою, досвіду й атак боса.

ПРАВИЛА
- Не використовуй MCP, не відкривай Unity, не чіпай Assets, docs, код гри й git. Усі файли клади лише в art-drafts/audio/.
- Звуки створи синтезом: скрипт на Node.js без сторонніх пакетів, лежить у art-drafts/audio/src/. Нічого не завантажуй з інтернету й не бери чужих записів.
- Наявні звуки гри лежать в Assets/Resources/Audio/ (тільки читати). Для орієнтиру: удар меча METLFric_SWING..., постріл mixkit-arrow-shot-through-air-2771.wav.
- Формат: WAV, 44100 Гц, 16 біт, моно. Пік не вище -3 dBFS. Без тиші на початку (звук починається в перші 5 мс), у кінці плавне згасання до нуля, без клацань.

ХАРАКТЕР
- Казковий нічний ліс, мальовані герої з товстим контуром: щури в каптурах, кажани, кабан, Королева рою. Звуки теплі, короткі, трохи іграшкові: дерево, тканина, шкіра, кістка, дзвіночок, віск.
- Не 8-біт, не аркадні "піу", не sci-fi, не реалістичне м'ясо й крики.
- Складай кожен звук із 2-4 шарів: короткий удар на початку, тіло, хвіст. Використовуй фільтрований шум, резонанси, зміну висоти, легку випадковість. Чистий синус чи пилка без обробки звучать дешево.
- У бою одночасно до 50 ворогів. Часті звуки мають бути м'які, короткі, без різких верхів (2-5 кГц не випинати), щоб не втомлювали за 10 хвилин. Важливі попередження мають вирізнятися.

КРОК 1. Проба, 8 звуків у art-drafts/audio/step1/
1) hit_1.wav, hit_2.wav, hit_3.wav - влучання по ворогу, до 0.15 с. Глухий удар по тканині й хутру. Найчастіший звук гри. Три різні варіанти.
2) hit_crit.wav - критичне влучання, до 0.3 с. Той самий удар, але важчий, із коротким дзвоном.
3) enemy_die_1.wav, enemy_die_2.wav, enemy_die_3.wav - смерть звичайного ворога, до 0.35 с. М'який "пуф" із тріском гілочки. Дуже частий.
4) player_hurt.wav - герой отримав шкоду, до 0.35 с. Низький удар, його чути крізь натовп, без голосу.
5) xp_1.wav, xp_2.wav, xp_3.wav - підібрано кристал досвіду, до 0.2 с. Тихий скляний дзвіночок, три сусідні ноти однієї мажорної пентатоніки.
6) level_up.wav - новий рівень, 1-1.4 с. Тепла висхідна фраза з 3-4 нот у тій самій тональності, що xp.
7) ui_click.wav - натискання кнопки, до 0.12 с. Дерев'яний клац.
8) boss_roar.wav - рев Королеви рою, 1.5-2 с. Низьке гудіння комахи й хрип, наростає і спадає. Страшно, але казково.

Також зроби:
- step1/mix.wav, 15 с: приклад бою. Часті влучання (6-8 на секунду), смерті, досвід, раз шкода по герою, новий рівень, наприкінці рев. Гучність кожного звуку така, як радиш для гри. Пік не вище -1 dBFS, без перевантаження.
- step1/index.html: проста сторінка, відкривається подвійним кліком: кнопка на кожен звук і на mix, повзунок гучності.
- step1/list.md: таблиця: файл, тривалість, пік у dBFS, рекомендована гучність у грі від 0 до 1.

Після цього ЗУПИНИСЬ і чекай на відповідь. Крок 2 роби лише після неї.

КРОК 2, після підтвердження, art-drafts/audio/step2/
Вороги: explosion (вибух камікадзе, 0.7), fuse (гніт, що шипить, 0.8), bat_wave (хвиля кажана, 0.4), charger_windup (кабан рие землю, 0.7), charger_dash (ривок, 0.5), frost_trap (крижана пастка, 0.6), shield_block (удар об щит скарабея, 0.25), splitter_burst (паразит лопається, 0.4), enemy_heal (лікування привида, 0.6), champion (поява чемпіона, 1.0).
Бос: boss_spit (плювок кислотою, 0.4), egg_fall (свист яйця, 0.8), egg_hit (яйце розбилося, 0.5), boss_summon (личинки вилазять, 0.8), boss_die (смерть Королеви, 2.5).
Герой: dragon_wave (хвиля вогню меча, 0.7), ricochet (стріла відскочила, 0.25), second_chance (порятунок від смерті, 1.2), heal (лікування, 0.6), stamina_out (витривалість скінчилась, 0.4).
Інтерфейс: card_flip (0.25), card_pick (0.5), buy (монети, 0.4), denied (бракує золота, 0.25), wave_done (1.2), victory (3), defeat (3).
Фон, безшовні петлі по 30 с: forest_loop (нічний ліс: вітер, листя, рідкі цвіркуни, далека сова), lair_loop (вулик: низьке гудіння, краплі, шурхіт). Дуже тихі, без мелодії, кінець точно переходить у початок.
Для explosion, shield_block, ricochet і egg_hit зроби по 2 варіанти. Додай index.html і list.md, як у кроці 1.

ПЕРЕВІР ПЕРЕД ЗДАЧЕЮ
- Скриптом: формат, тривалість, пік, немає тиші на початку й клацання в кінці, немає перевантаження.
- hit, enemy_die і xp мають бути тихіші за player_hurt і boss_roar.
- Файли збережено на диск. У відповіді наведи список файлів із тривалістю й розміром. Чесно напиши, якими звуками ти не впевнена.
```
