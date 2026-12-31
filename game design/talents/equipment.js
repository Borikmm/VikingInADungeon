// Снимок книг Баланс и Тексты. Обновление через export_equipment.py --write
const ExpeditionData = {
  "values": {
    "viking.bossMelee": 5,
    "viking.bossThrow": 7,
    "viking.fist": 1,
    "viking.health": 3,
    "viking.melee": 1,
    "viking.throw": 2,
    "throw.floor": 4,
    "feat.Grit.cap1": 4,
    "feat.Grit.cap2": 6,
    "berserker.heal": 2,
    "berserker.health": 3,
    "berserker.penalty": 2,
    "guardian.block": 2,
    "guardian.bossCounter": 2,
    "guardian.counter": 1,
    "guardian.health": 2,
    "guardian.riposte": 1,
    "guardian.strength": 2,
    "path.weapon": 1,
    "thrower.throw": 1,
    "feat.Grit.cap3": 10,
    "rune.capacity": 2,
    "rune.power": 2,
    "rune.shield": 1,
    "bomb.radius": 1,
    "shop.bag2": 300,
    "shop.bag3": 600,
    "shop.skin1.price": 250,
    "shop.skin1.bonus": 1,
    "shop.skin1.life": 2,
    "shop.skin2.price": 520,
    "shop.skin2.bonus": 2,
    "shop.skin2.life": 2,
    "shop.skin3.price": 890,
    "shop.skin3.bonus": 3,
    "shop.skin3.life": 3,
    "shop.skin4.price": 1520,
    "shop.skin4.bonus": 4,
    "shop.skin4.life": 3,
    "shop.skin5.price": 2500,
    "shop.skin5.bonus": 6,
    "shop.skin5.life": 4,
    "shop.axe1.price": 350,
    "shop.axe1.bonus": 1,
    "shop.axe1.life": 2,
    "shop.axe2.price": 580,
    "shop.axe2.bonus": 2,
    "shop.axe2.life": 2,
    "shop.axe3.price": 920,
    "shop.axe3.bonus": 3,
    "shop.axe3.life": 3,
    "shop.axe4.price": 1520,
    "shop.axe4.bonus": 4,
    "shop.axe4.life": 3,
    "shop.axe5.price": 2400,
    "shop.axe5.bonus": 5,
    "shop.axe5.life": 4,
    "shop.bomb.price": 150,
    "shop.bomb.bonus": 3,
    "shop.armor.price": 150,
    "shop.armor.bonus": 3,
    "potion.power": 3,
    "shop.power.price": 150,
    "shop.power.bonus": 2,
    "shop.immunity.price": 350,
    "shop.immunity.bonus": 3,
    "shop.skin3.gems": 5,
    "shop.skin4.gems": 10,
    "shop.skin5.gems": 20,
    "shop.axe3.gems": 5,
    "shop.axe4.gems": 10,
    "shop.axe5.gems": 20,
    "temple.gold1": 500,
    "temple.gold2": 900,
    "temple.gems2": 2,
    "temple.gold3": 1500,
    "temple.gems3": 4,
    "temple.gold4": 2400,
    "temple.gems4": 7,
    "temple.gold5": 4000,
    "temple.gems5": 12,
    "draw.talent": 40,
    "draw.common": 100,
    "draw.unusual": 60,
    "draw.rare": 32,
    "draw.epic": 7,
    "draw.legendary": 1,
    "draw.ward": 15,
    "draw.armor": 50,
    "field.barrelChance": 50,
    "feat.CheatDeath.cooldown1": 5,
    "feat.CheatDeath.cooldown2": 3,
    "feat.CheatDeath.cooldown3": 3,
    "temple.thor4": 3,
    "temple.thor5": 5,
    "temple.rerolls2": 1,
    "temple.rerolls5": 2,
    "gold.runPercent": 80,
    "field.barrelRange": 3,
    "field.lampDamage": 2,
    "field.pairStart": 11,
    "field.pairEvery": 10,
    "field.iceChance": 15,
    "field.lampChance": 15,
    "field.hornChance": 15,
    "field.iceDamage": 2,
    "ach.FieldBarrel.priority": 1,
    "ach.FieldBarrel.floor": 7,
    "ach.FieldBarrel.target": 1,
    "field.lampHpPercent": 67,
    "rescue.archerRange": 3,
    "rescue.archerArrows": 3,
    "reward.heal": 2,
    "reward.healLarge": 3,
    "reward.healDeep": 4,
    "reward.ward": 2,
    "reward.strike": 3,
    "reward.strikeHeal": 1,
    "reward.armorCap": 6,
    "reward.edgeCap": 8,
    "reward.heartCap": 10,
    "speed.interval": 4,
    "speed.interval2": 3,
    "reward.rogerHealth": 1,
    "reward.rogerPower": 1,
    "berserker.pull1": 1,
    "berserker.range1": 2,
    "berserker.pull2": 2,
    "berserker.range2": 2,
    "berserker.guard1": 1,
    "berserker.hits1": 1,
    "berserker.guard2": 1,
    "berserker.hits2": 2,
    "thrower.interval1": 5,
    "thrower.interval2": 4,
    "thrower.interval3": 3,
    "thrower.interval4": 2,
    "berserker.pull3": 2,
    "berserker.range3": 3,
    "berserker.pull4": 2,
    "berserker.range4": 3,
    "berserker.guard3": 2,
    "berserker.hits3": 2,
    "berserker.guard4": 3,
    "berserker.hits4": 3,
    "deep.offerEvery": 5,
    "deep.trialEvery": 10,
    "deep.shield": 25,
    "deep.rainEvery": 3,
    "deep.rainCells": 3,
    "deep.huntEvery": 2,
    "deep.runes": 3,
    "deep.targets": 2,
    "deep.kills": 3,
    "deep.crack": 3
  },
  "cards": {
    "heal2": {
      "name": "Лечение",
      "tier": 1
    },
    "heal3": {
      "name": "Большое лечение",
      "tier": 2
    },
    "heal4": {
      "name": "Сильное лечение",
      "tier": 3
    },
    "ward": {
      "name": "Оберег",
      "tier": 1
    },
    "dash": {
      "name": "Рывок",
      "tier": 1
    },
    "strike": {
      "name": "Натиск",
      "tier": 1
    },
    "armor": {
      "name": "Доспех",
      "tier": 4
    },
    "edge": {
      "name": "Заточка",
      "tier": 2
    },
    "heart": {
      "name": "Закалка",
      "tier": 2
    },
    "roger": {
      "name": "Сила Роджера",
      "tier": 4,
      "effect": "Здоровье {0} → {1} (+{2})\nАтака {3} → {4} (+{5})"
    },
    "gold": {
      "name": "Сокровища",
      "tier": 1
    },
    "power": {
      "name": "Сила",
      "tier": 2
    }
  },
  "feats": {
    "Pierce": [
      {
        "power": 2,
        "uses": 1
      },
      {
        "power": 2,
        "uses": 2
      },
      {
        "power": 2,
        "uses": 3
      }
    ],
    "Breath": [
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 1,
        "uses": 2
      },
      {
        "power": 1,
        "uses": 3
      }
    ],
    "Gather": [
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 2,
        "uses": 2
      },
      {
        "power": 2,
        "uses": 3
      }
    ],
    "Finish": [
      {
        "power": 2,
        "uses": 1
      },
      {
        "power": 2,
        "uses": 2
      },
      {
        "power": 2,
        "uses": 3
      }
    ],
    "Cover": [
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 1,
        "uses": 2
      },
      {
        "power": 1,
        "uses": 3
      }
    ],
    "Retreat": [
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 1,
        "uses": 2
      },
      {
        "power": 1,
        "uses": 3
      }
    ],
    "Intercept": [
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 1,
        "uses": 2
      },
      {
        "power": 2,
        "uses": 2
      },
      {
        "power": 3,
        "uses": 3
      }
    ],
    "Split": [
      {
        "power": 2,
        "uses": 1
      },
      {
        "power": 2,
        "uses": 2
      },
      {
        "power": 3,
        "uses": 2
      },
      {
        "power": 4,
        "uses": 3
      }
    ],
    "Stock": [
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 2,
        "uses": 1
      },
      {
        "power": 2,
        "uses": 2
      }
    ],
    "Charge": [
      {
        "power": 1,
        "uses": 0
      },
      {
        "power": 2,
        "uses": 0
      },
      {
        "power": 3,
        "uses": 0
      },
      {
        "power": 4,
        "uses": 0
      }
    ],
    "Roll": [
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 1,
        "uses": 2
      },
      {
        "power": 2,
        "uses": 3
      }
    ],
    "Wall": [
      {
        "power": 2,
        "uses": 0
      },
      {
        "power": 3,
        "uses": 0
      },
      {
        "power": 4,
        "uses": 0
      },
      {
        "power": 5,
        "uses": 0
      }
    ],
    "Chase": [
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 1,
        "uses": 2
      },
      {
        "power": 1,
        "uses": 3
      },
      {
        "power": 1,
        "uses": 4
      }
    ],
    "Disarm": [
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 1,
        "uses": 2
      },
      {
        "power": 1,
        "uses": 3
      }
    ],
    "Thorns": [
      {
        "power": 1,
        "uses": 2
      },
      {
        "power": 1,
        "uses": 3
      },
      {
        "power": 2,
        "uses": 3
      },
      {
        "power": 2,
        "uses": 4
      }
    ],
    "Dent": [
      {
        "power": 1,
        "uses": 0
      },
      {
        "power": 2,
        "uses": 0
      },
      {
        "power": 3,
        "uses": 0
      }
    ],
    "Skin": [
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 2,
        "uses": 1
      },
      {
        "power": 2,
        "uses": 2
      },
      {
        "power": 3,
        "uses": 2
      }
    ],
    "Chime": [
      {
        "power": 0,
        "uses": 1
      },
      {
        "power": 1,
        "uses": 2
      },
      {
        "power": 3,
        "uses": 3
      },
      {
        "power": 3,
        "uses": 3
      }
    ],
    "Crowd": [
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 1,
        "uses": 2
      },
      {
        "power": 1,
        "uses": 3
      },
      {
        "power": 2,
        "uses": 3
      }
    ],
    "Grit": [
      {
        "power": 1,
        "uses": 0
      },
      {
        "power": 1,
        "uses": 0
      },
      {
        "power": 1,
        "uses": 0
      }
    ],
    "Press": [
      {
        "power": 1,
        "uses": 0
      },
      {
        "power": 2,
        "uses": 0
      },
      {
        "power": 3,
        "uses": 0
      },
      {
        "power": 0,
        "uses": 0
      }
    ],
    "Overflow": [
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 1,
        "uses": 2
      },
      {
        "power": 2,
        "uses": 2
      }
    ],
    "Pin": [
      {
        "power": 1,
        "uses": 0
      },
      {
        "power": 2,
        "uses": 0
      }
    ],
    "Rest": [
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 2,
        "uses": 1
      },
      {
        "power": 3,
        "uses": 1
      }
    ],
    "Chips": [
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 2,
        "uses": 1
      },
      {
        "power": 3,
        "uses": 2
      }
    ],
    "Bounce": [
      {
        "power": 1,
        "uses": 2
      },
      {
        "power": 2,
        "uses": 2
      },
      {
        "power": 3,
        "uses": 3
      }
    ],
    "Push": [
      {
        "power": 0,
        "uses": 1
      },
      {
        "power": 1,
        "uses": 1
      },
      {
        "power": 1,
        "uses": 2
      },
      {
        "power": -1,
        "uses": 2
      }
    ],
    "Barrel": [
      {
        "power": 2,
        "uses": 1
      },
      {
        "power": 3,
        "uses": 1
      },
      {
        "power": 3,
        "uses": 2
      },
      {
        "power": 4,
        "uses": 2
      }
    ],
    "ReturnHit": [
      {
        "power": 1,
        "uses": 1
      }
    ],
    "Hook": [
      {
        "power": 1,
        "uses": 1
      }
    ],
    "CheatDeath": [
      {
        "power": 1,
        "uses": 0
      },
      {
        "power": 33,
        "uses": 0
      },
      {
        "power": 50,
        "uses": 0
      }
    ],
    "Thor": [
      {
        "power": 25,
        "uses": 1
      }
    ],
    "HuntSeal": [
      {
        "power": 2,
        "uses": 3,
        "template": "Печать отмечает врага, у которого в начале боя больше всего здоровья. Когда вы убиваете другого врага оружием, отмеченный получает {0} урона."
      }
    ],
    "ThunderRing": [
      {
        "power": 2,
        "uses": 2,
        "template": "Шагните на три разные клетки. Молнии нанесут по {0} урона двум ближайшим врагам. Атаки сохраняют шаги. После разряда круг начинается заново."
      }
    ],
    "SmokeTrail": [
      {
        "power": 1,
        "uses": 3,
        "template": "После шага на прошлой клетке до конца ответа врагов остаётся дым. Первая стрела лучника или выстрел мага через него наносит на {0} урона меньше. Затем дым исчезает."
      }
    ],
    "ReturnBanner": [
      {
        "power": 3,
        "uses": 1,
        "template": "После трёх ваших убийств загорается знамя на стартовой клетке. Вернитесь к нему до конца боя, чтобы восстановить {0} ед. здоровья."
      }
    ],
    "FlameLegacy": [
      {
        "power": 3,
        "uses": 2,
        "template": "Первые два врага, убитые вашим оружием, оставляют тлеющие трещины. Вступивший на трещину враг и его соседи получают по {0} урона. Союзники в безопасности. Взрыв не создаёт ловушек."
      }
    ],
    "Giant": [
      {
        "step": 10,
        "power": 1,
        "cap": 2
      },
      {
        "step": 8,
        "power": 1,
        "cap": 4
      },
      {
        "step": 6,
        "power": 1,
        "cap": 6
      }
    ],
    "Hunger": [
      {
        "step": 24,
        "power": 1,
        "cap": 2
      },
      {
        "step": 18,
        "power": 1,
        "cap": 3
      }
    ],
    "Lure": [
      {
        "arrows": 1,
        "magic": 0,
        "barrier": 0
      },
      {
        "arrows": 1,
        "magic": 1,
        "barrier": 1
      }
    ],
    "Call": [
      {
        "power": 0,
        "uses": 1
      },
      {
        "power": 0,
        "uses": 2
      },
      {
        "power": 1,
        "uses": 2
      }
    ]
  },
  "gear": {
    "skins": [
      {
        "id": 0,
        "name": "Походная одежда",
        "description": "",
        "bonus": 0,
        "life": 0,
        "price": 0,
        "gems": 0
      },
      {
        "id": 1,
        "name": "Дружинник",
        "description": "Мягкая кожа. В плечах не жмёт, руки свободны.",
        "bonus": 1,
        "life": 2,
        "price": 250,
        "gems": 0
      },
      {
        "id": 2,
        "name": "Ярл севера",
        "description": "Латы гремят так, что ярла узнают ещё на лестнице.",
        "bonus": 2,
        "life": 2,
        "price": 520,
        "gems": 0
      },
      {
        "id": 3,
        "name": "Ледяной волк",
        "description": "Сталь из ледяных шахт. Дыхнёте на неё — выступит иней.",
        "bonus": 3,
        "life": 3,
        "price": 890,
        "gems": 5
      },
      {
        "id": 4,
        "name": "Дракон",
        "description": "Гномы нашили на кольчугу настоящую чешую дракона!",
        "bonus": 4,
        "life": 3,
        "price": 1520,
        "gems": 10
      },
      {
        "id": 5,
        "name": "Асгард",
        "description": "В таких латах стоят на страже звёздных врат.",
        "bonus": 6,
        "life": 4,
        "price": 2500,
        "gems": 20
      }
    ],
    "axes": [
      {
        "id": 0,
        "name": "Простой топор",
        "description": "",
        "bonus": 0,
        "life": 0,
        "price": 0,
        "gems": 0
      },
      {
        "id": 1,
        "name": "Ледоруб",
        "description": "Даже у горна от синей стали тянет холодом фьордов.",
        "bonus": 1,
        "life": 2,
        "price": 350,
        "gems": 0
      },
      {
        "id": 2,
        "name": "Громобой",
        "description": "Руны загудели? Сейчас как громыхнёт!",
        "bonus": 2,
        "life": 2,
        "price": 580,
        "gems": 0
      },
      {
        "id": 3,
        "name": "Клык зимы",
        "description": "Стряхните иней с рукояти. Глядите, опять нарос.",
        "bonus": 3,
        "life": 3,
        "price": 920,
        "gems": 5
      },
      {
        "id": 4,
        "name": "Жар горы",
        "description": "Гномы ковали его в жерле вулкана. До сих пор греет!",
        "bonus": 4,
        "life": 3,
        "price": 1520,
        "gems": 10
      },
      {
        "id": 5,
        "name": "Звездопад",
        "description": "Стоит факелу погаснуть, как засияют золотые руны.",
        "bonus": 5,
        "life": 4,
        "price": 2400,
        "gems": 20
      }
    ],
    "items": [
      {
        "id": "bomb",
        "name": "Бомба",
        "description": "Бах! Взрыв заденет цель и врагов в радиусе 1 кл.",
        "bonus": 3,
        "life": 0,
        "price": 150,
        "gems": 0
      },
      {
        "id": "immunity",
        "name": "Бессмертие",
        "description": "Зелье защитит от урона. Берегитесь бездны!",
        "bonus": 3,
        "life": 0,
        "price": 350,
        "gems": 0
      },
      {
        "id": "power",
        "name": "Сила",
        "description": "Вот это сила! Следующие 3 хода оружие бьёт сильнее.",
        "bonus": 2,
        "life": 0,
        "price": 150,
        "gems": 0
      },
      {
        "id": "armor",
        "name": "Броня",
        "description": "Выпейте зелье, чтобы получить броню до спуска.",
        "bonus": 3,
        "life": 0,
        "price": 150,
        "gems": 0
      }
    ],
    "allies": [
      {
        "id": "bjorn",
        "name": "Бьёрн",
        "levels": [
          {
            "hp": 9,
            "damage": 4,
            "armor": 1,
            "cooldown": 6,
            "gold": 0,
            "gems": 0
          },
          {
            "hp": 12,
            "damage": 6,
            "armor": 1,
            "cooldown": 5,
            "gold": 285,
            "gems": 2
          },
          {
            "hp": 15,
            "damage": 8,
            "armor": 2,
            "cooldown": 4,
            "gold": 550,
            "gems": 3
          },
          {
            "hp": 18,
            "damage": 10,
            "armor": 2,
            "cooldown": 3,
            "gold": 1200,
            "gems": 4
          },
          {
            "hp": 21,
            "damage": 12,
            "armor": 3,
            "cooldown": 2,
            "gold": 2500,
            "gems": 5
          }
        ],
        "description": "Бьёрн рубит топором вблизи. Сначала врагам придётся пробить его броню."
      },
      {
        "id": "archer",
        "name": "Лучник",
        "levels": [
          {
            "hp": 5,
            "damage": 3,
            "armor": 0,
            "cooldown": 6,
            "gold": 0,
            "gems": 0
          },
          {
            "hp": 8,
            "damage": 5,
            "armor": 0,
            "cooldown": 5,
            "gold": 285,
            "gems": 2
          },
          {
            "hp": 11,
            "damage": 7,
            "armor": 0,
            "cooldown": 4,
            "gold": 550,
            "gems": 3
          },
          {
            "hp": 14,
            "damage": 9,
            "armor": 0,
            "cooldown": 3,
            "gold": 1200,
            "gems": 4
          },
          {
            "hp": 17,
            "damage": 11,
            "armor": 0,
            "cooldown": 2,
            "gold": 2500,
            "gems": 5
          }
        ],
        "description": "Вдали стреляет из лука. Вплотную и с пустым колчаном бьёт ножом."
      },
      {
        "id": "roger",
        "name": "Роджер",
        "levels": [
          {
            "hp": 1,
            "damage": 1,
            "armor": 0,
            "cooldown": 1,
            "gold": 0,
            "gems": 0
          },
          {
            "hp": 2,
            "damage": 2,
            "armor": 0,
            "cooldown": 1,
            "gold": 285,
            "gems": 2
          },
          {
            "hp": 3,
            "damage": 3,
            "armor": 0,
            "cooldown": 1,
            "gold": 550,
            "gems": 3
          },
          {
            "hp": 4,
            "damage": 4,
            "armor": 0,
            "cooldown": 1,
            "gold": 1200,
            "gems": 4
          },
          {
            "hp": 5,
            "damage": 5,
            "armor": 0,
            "cooldown": 1,
            "gold": 2500,
            "gems": 5
          }
        ],
        "description": "Зовите Роджера на каждом этаже. Карта «Сила Роджера» усилит его до конца вылазки."
      }
    ],
    "temple": [
      "После зачистки у вас на выбор ещё одна карта! Взять можно только одну.",
      "Карты не по душе? Смените весь набор. Перебросов за вылазку — {0}.",
      "Открывает талант «Обман смерти». Он спасает тебя от гибели. Ищи его среди наград.",
      "Слышите гром? «Гнев Тора» бьёт врага молнией. Ударов за вылазку — {0}.",
      "Усиливает все предыдущие дары храма."
    ]
  }
};
