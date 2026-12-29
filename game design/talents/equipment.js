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
    "shop.bag2": 96,
    "shop.bag3": 264,
    "shop.skin1.price": 66,
    "shop.skin1.bonus": 1,
    "shop.skin1.life": 2,
    "shop.skin2.price": 204,
    "shop.skin2.bonus": 3,
    "shop.skin2.life": 3,
    "shop.skin3.price": 468,
    "shop.skin3.bonus": 5,
    "shop.skin3.life": 4,
    "shop.skin4.price": 864,
    "shop.skin4.bonus": 7,
    "shop.skin4.life": 5,
    "shop.skin5.price": 1440,
    "shop.skin5.bonus": 10,
    "shop.skin5.life": 8,
    "shop.axe1.price": 120,
    "shop.axe1.bonus": 1,
    "shop.axe1.life": 2,
    "shop.axe2.price": 342,
    "shop.axe2.bonus": 2,
    "shop.axe2.life": 3,
    "shop.axe3.price": 564,
    "shop.axe3.bonus": 3,
    "shop.axe3.life": 4,
    "shop.axe4.price": 1008,
    "shop.axe4.bonus": 4,
    "shop.axe4.life": 5,
    "shop.axe5.price": 1560,
    "shop.axe5.bonus": 5,
    "shop.axe5.life": 8,
    "shop.bomb.price": 34,
    "shop.bomb.bonus": 3,
    "shop.armor.price": 24,
    "shop.armor.bonus": 3,
    "potion.power": 3,
    "shop.power.price": 28,
    "shop.power.bonus": 2,
    "shop.immunity.price": 58,
    "shop.immunity.bonus": 3,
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
    "berserker.hits4": 3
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
      "tier": 4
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
        "power": 3,
        "uses": 1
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
        "power": 0,
        "uses": 2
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
        "price": 0
      },
      {
        "id": 1,
        "name": "Дружинник",
        "description": "Кожаный доспех дружинника.",
        "bonus": 1,
        "life": 2,
        "price": 66
      },
      {
        "id": 2,
        "name": "Ярл севера",
        "description": "Стальные латы и плащ ярла.",
        "bonus": 3,
        "life": 3,
        "price": 204
      },
      {
        "id": 3,
        "name": "Ледяной волк",
        "description": "Стальные пластины из ледяных шахт.",
        "bonus": 5,
        "life": 4,
        "price": 468
      },
      {
        "id": 4,
        "name": "Дракон",
        "description": "Поверх кольчуги гномы нашили чешую дракона.",
        "bonus": 7,
        "life": 5,
        "price": 864
      },
      {
        "id": 5,
        "name": "Асгард",
        "description": "Так одет страж звёздных врат.",
        "bonus": 10,
        "life": 8,
        "price": 1440
      }
    ],
    "axes": [
      {
        "id": 0,
        "name": "Простой топор",
        "description": "",
        "bonus": 0,
        "life": 0,
        "price": 0
      },
      {
        "id": 1,
        "name": "Ледоруб",
        "description": "Синяя сталь хранит холод фьордов.",
        "bonus": 1,
        "life": 2,
        "price": 120
      },
      {
        "id": 2,
        "name": "Громобой",
        "description": "Руны грома гудят перед ударом.",
        "bonus": 2,
        "life": 3,
        "price": 342
      },
      {
        "id": 3,
        "name": "Клык зимы",
        "description": "На стали искрится иней.",
        "bonus": 3,
        "life": 4,
        "price": 564
      },
      {
        "id": 4,
        "name": "Жар горы",
        "description": "Гномы ковали это оружие в сердце вулкана.",
        "bonus": 4,
        "life": 5,
        "price": 1008
      },
      {
        "id": 5,
        "name": "Звездопад",
        "description": "Золотые руны светятся даже в темноте.",
        "bonus": 5,
        "life": 8,
        "price": 1560
      }
    ],
    "items": [
      {
        "id": "bomb",
        "name": "Бомба",
        "description": "Выбери врага. Взрыв заденет и его соседей. Радиус — 1.",
        "bonus": 3,
        "life": 0,
        "price": 34
      },
      {
        "id": "immunity",
        "name": "Бессмертие",
        "description": "Выпей зелье, чтобы на время избежать урона.",
        "bonus": 3,
        "life": 0,
        "price": 58
      },
      {
        "id": "power",
        "name": "Сила",
        "description": "Выпей зелье. Следующие 3 хода твои атаки сильнее.",
        "bonus": 2,
        "life": 0,
        "price": 28
      },
      {
        "id": "armor",
        "name": "Броня",
        "description": "Даёт синие сердца до спуска. Их не может быть больше, чем красных.",
        "bonus": 3,
        "life": 0,
        "price": 24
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
            "gold": 95,
            "gems": 1
          },
          {
            "hp": 15,
            "damage": 8,
            "armor": 2,
            "cooldown": 4,
            "gold": 380,
            "gems": 2
          },
          {
            "hp": 18,
            "damage": 10,
            "armor": 2,
            "cooldown": 3,
            "gold": 855,
            "gems": 3
          },
          {
            "hp": 21,
            "damage": 12,
            "armor": 3,
            "cooldown": 2,
            "gold": 1520,
            "gems": 4
          }
        ],
        "description": "Бьёт топором вблизи. Броня принимает удар первой."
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
            "gold": 95,
            "gems": 1
          },
          {
            "hp": 11,
            "damage": 7,
            "armor": 0,
            "cooldown": 4,
            "gold": 380,
            "gems": 2
          },
          {
            "hp": 14,
            "damage": 9,
            "armor": 0,
            "cooldown": 3,
            "gold": 855,
            "gems": 3
          },
          {
            "hp": 17,
            "damage": 11,
            "armor": 0,
            "cooldown": 2,
            "gold": 1520,
            "gems": 4
          }
        ],
        "description": "Стреляет издалека. В начале новой вылазки можешь выбрать Лучника своим героем."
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
            "gold": 95,
            "gems": 1
          },
          {
            "hp": 3,
            "damage": 3,
            "armor": 0,
            "cooldown": 1,
            "gold": 380,
            "gems": 2
          },
          {
            "hp": 4,
            "damage": 4,
            "armor": 0,
            "cooldown": 1,
            "gold": 855,
            "gems": 3
          },
          {
            "hp": 5,
            "damage": 5,
            "armor": 0,
            "cooldown": 1,
            "gold": 1520,
            "gems": 4
          }
        ],
        "description": "Зови его на каждом этаже. Карта «Сила Роджера» усиливает его до конца вылазки."
      }
    ],
    "temple": [
      "После зачистки этажа на выбор даётся ещё одна карта награды.",
      "Раз за вылазку можно заменить все карты награды и выбрать из новых.",
      "После сбора огненной руны вторая остаётся на поле. Можно забрать обе.",
      "На каждом пятом этаже без босса появляется хранитель с самоцветом.",
      "Первый смертельный удар за вылазку оставит тебе одно красное сердце."
    ]
  }
};
