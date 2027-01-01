#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Viking.Tests
{
    public sealed class ExpeditionTests
    {
        private static readonly Type Pack = Type.GetType("ExpeditionPack, Assembly-CSharp", true);
        private static readonly Type Shop = Type.GetType("Expedition, Assembly-CSharp", true);
        private object _state;

        private static object Item(string id) => Shop.GetMethod("Item").Invoke(null, new object[] { id });
        private T Value<T>(string field) => (T)Pack.GetField(field).GetValue(_state);

        private T Apply<T>(string method, params object[] args) =>
            (T)Pack.GetMethod(method).Invoke(_state, args);

        private static int ConfiguredLife(string id) =>
            (int)Type.GetType("DataBook, Assembly-CSharp", true).GetMethod("Int")
                .Invoke(null, new object[] { "shop." + id + ".life", -1 });

        private void Buy(string id)
        {
            var item = Item(id);
            int price = (int)item.GetType().GetProperty("Price").GetValue(item);
            int before = Value<int>("Gold");
            Assert.True(Apply<bool>("TryBuy", item, price));
            Assert.AreEqual(before - price, Value<int>("Gold"));
        }

        [SetUp]
        public void SetUp()
        {
            _state = Activator.CreateInstance(Pack);
            Pack.GetField("Gold").SetValue(_state, 5000);
        }

        [TestCase("skin3", 5)]
        [TestCase("skin4", 10)]
        [TestCase("skin5", 20)]
        [TestCase("axe3", 5)]
        [TestCase("axe4", 10)]
        [TestCase("axe5", 20)]
        public void HighTierGearRequiresBothCurrenciesAndChargesOnlyOnce(string id, int gems)
        {
            var item = Item(id);
            int price = (int)item.GetType().GetProperty("Price").GetValue(item);
            Assert.AreEqual(gems, item.GetType().GetProperty("Gems").GetValue(item));
            var journey = Value<object>("Journey");
            var stones = journey.GetType().GetField("Gems");
            var gold = Pack.GetField("Gold");
            stones.SetValue(journey, gems - 1);
            gold.SetValue(_state, price);
            Assert.False(Apply<bool>("TryBuy", item, price));
            Assert.AreEqual(price, Value<int>("Gold"));
            stones.SetValue(journey, gems);
            gold.SetValue(_state, price - 1);
            Assert.False(Apply<bool>("TryBuy", item, price));
            Assert.AreEqual(gems, stones.GetValue(journey));
            Assert.IsEmpty(Value<List<string>>("Stock"));
            gold.SetValue(_state, 2 * price);
            stones.SetValue(journey, 2 * gems);
            Assert.True(Apply<bool>("TryBuy", item, price));
            Assert.False(Apply<bool>("TryBuy", item, price));
            Assert.AreEqual(gems, stones.GetValue(journey));
            Assert.AreEqual(price, Value<int>("Gold"));
        }

        [Test]
        public void DefeatChargesWornGearAndLosesOnlyPackedSupplies()
        {
            Buy("skin1");
            Buy("skin2");
            Buy("axe2");
            Buy("bomb");
            Buy("bomb");
            int remaining = Value<int>("Gold");
            CollectionAssert.AreEqual(new[] { "bomb" }, Value<List<string>>("Bag"));
            Apply<object>("Finish", false);
            Assert.AreEqual("skin2", Value<string>("Skin"));
            Assert.AreEqual("axe2", Value<string>("Axe"));
            Assert.AreEqual(ConfiguredLife("skin2") - 1, Apply<int>("Life", Item("skin2")));
            Assert.AreEqual(ConfiguredLife("axe2") - 1, Apply<int>("Life", Item("axe2")));
            Assert.AreEqual(ConfiguredLife("skin1"), Apply<int>("Life", Item("skin1")));
            Assert.IsEmpty(Value<List<string>>("Bag"));
            CollectionAssert.AreEquivalent(new[] { "skin1", "skin2", "axe2", "bomb" }, Value<List<string>>("Stock"));
            Assert.AreEqual(remaining, Value<int>("Gold"));
        }

        [Test]
        public void LegacySupplyIsDiscardedWithoutDisplacingOtherGear()
        {
            Buy("axe1");
            Buy("bomb");
            Value<List<string>>("Stock").Add("insurance");
            Value<List<string>>("Bag").Insert(0, "insurance");
            Pack.GetMethod("Restore", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(_state, null);
            CollectionAssert.AreEqual(new[] { "bomb" }, Value<List<string>>("Bag"));
            CollectionAssert.AreEquivalent(new[] { "bomb", "axe1" }, Value<List<string>>("Stock"));
            Assert.AreEqual("axe1", Value<string>("Axe"));
            Assert.AreEqual(ConfiguredLife("axe1"), Apply<int>("Life", Item("axe1")));
        }

        [Test]
        public void BothSetsUseTheSameDurabilityAndVictoryKeepsSupplies()
        {
            int previous = 0;
            for (int i = 1; i <= 5; i++)
            {
                int life = ConfiguredLife("skin" + i);
                Assert.Greater(life, 0);
                Assert.GreaterOrEqual(life, previous);
                previous = life;
                Assert.AreEqual(life, ConfiguredLife("axe" + i));
                foreach (var id in new[] { "axe", "skin" })
                {
                    var item = Item(id + i);
                    Assert.AreEqual(life, item.GetType().GetField("Life").GetValue(item));
                }
            }
            Buy("skin1");
            Buy("axe1");
            Buy("bomb");
            Apply<object>("Finish", true);
            CollectionAssert.AreEqual(new[] { "bomb" }, Value<List<string>>("Bag"));
            CollectionAssert.Contains(Value<List<string>>("Stock"), "bomb");
            Assert.AreEqual(ConfiguredLife("axe1") - 1, Apply<int>("Life", Item("axe1")));
            Assert.AreEqual(ConfiguredLife("skin1") - 1, Apply<int>("Life", Item("skin1")));
        }

        [Test]
        public void ReducedDurabilityLeavesOneFinalChargeOnWornLegacyGear()
        {
            Buy("axe2");
            Value<List<string>>("Wear").AddRange(new[] { "axe2", "axe2", "axe2", "axe2" });
            Assert.AreEqual(1, Apply<int>("Life", Item("axe2")));
            Apply<object>("Finish", true);
            Assert.AreEqual(0, Apply<int>("Life", Item("axe2")));
            Assert.False(Value<List<string>>("Stock").Contains("axe2"));
        }

        [Test]
        public void DefeatBreaksOnlyWornGearAtZero()
        {
            Buy("skin2");
            Buy("skin1");
            Buy("axe1");
            var stored = Apply<int>("Life", Item("skin2"));
            int initial = Apply<int>("Life", Item("axe1"));
            for (int left = initial - 1; left >= 0; left--)
            {
                Apply<object>("Finish", false);
                Assert.AreEqual(left, Apply<int>("Life", Item("axe1")));
                Assert.AreEqual(left, Apply<int>("Life", Item("skin1")));
                Assert.AreEqual(stored, Apply<int>("Life", Item("skin2")));
            }
            Assert.IsNull(Value<string>("Skin"));
            Assert.IsNull(Value<string>("Axe"));
            CollectionAssert.AreEquivalent(new[] { "skin2" }, Value<List<string>>("Stock"));
        }

        [Test]
        public void RecordDoesNotPayForSkippedFloorsOrRepeatClears()
        {
            var journey = Value<object>("Journey");
            var method = journey.GetType().GetMethod("Cleared",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            int Clear(int floor) => (int)method.Invoke(journey, new object[] { floor });
            Assert.AreEqual(7, Clear(1) + Clear(2) + Clear(3));
            Assert.AreEqual(0, Clear(3));
            Assert.AreEqual(8, Clear(4));
            Assert.AreEqual(16, Clear(5));
            Assert.AreEqual(12, Clear(6));
            Assert.AreEqual(14, Clear(7));
            Assert.AreEqual(16, Clear(8));
            Assert.AreEqual(40, Clear(20));
            Assert.AreEqual(100, Clear(50));
            Assert.AreEqual(0, Clear(49));
            Assert.AreEqual(200, Clear(100));
            Assert.AreEqual(202, Clear(101));
            Assert.AreEqual(0, Clear(101));
            Assert.AreEqual(int.MaxValue, Clear(int.MaxValue));
        }

        [Test]
        public void OnlyEquippedWeaponsWearDownAndReplacementsAreNew()
        {
            Buy("axe1");
            var weapon = Item("axe1");
            int life = Apply<int>("Life", weapon);
            Assert.Greater(life, 0);
            Assert.True(Apply<bool>("TryEquip", weapon));
            Apply<object>("Finish", true);
            Assert.AreEqual(life, Apply<int>("Life", weapon));
            Assert.True(Apply<bool>("TryEquip", weapon));
            for (int i = life; i > 0; i--)
            {
                Apply<object>("Finish", true);
                Assert.AreEqual(i - 1, Apply<int>("Life", weapon));
            }
            Assert.IsNull(Value<string>("Axe"));
            Buy("axe1");
            Assert.AreEqual(life, Apply<int>("Life", weapon));
        }

        [Test]
        public void TranslationChecksProtectTheDisplayedStatAndArguments()
        {
            var importer = Type.GetType("BalanceWorkbookImporter, Assembly-CSharp-Editor", true);
            var check = importer.GetMethod("CheckTranslation",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            const string source = "<b>Урон +{0}%</b>\nна 2 хода";
            void Validate(string value) => check.Invoke(null, new object[] { "feat", "en", source, value });

            Validate("<b>Damage +{0}%</b>\nfor 2 turns");
            foreach (string invalid in new[] { "", source, "<b>Damage -{0}%</b>\nfor 2 turns",
                "<b>Damage +{0}</b>\nfor 2 turns", "<b>Damage +{1}%</b>\nfor 2 turns",
                "<b>Damage +{0}%</b>\nfor 3 turns", "Damage +{0}%\nfor 2 turns",
                "<b>Damage +{0}%</b> for 2 turns" })
            {
                var failure = Assert.Throws<System.Reflection.TargetInvocationException>(() => Validate(invalid));
                Assert.IsInstanceOf<System.IO.InvalidDataException>(failure.InnerException);
            }
        }

        [Test]
        public void WorkbooksAreValidAndResourcesContainAllRows()
        {
            var importer = Type.GetType("BalanceWorkbookImporter, Assembly-CSharp-Editor", true);
            importer.GetMethod("Validate").Invoke(null, null);
            var lookup = Type.GetType("DataBook, Assembly-CSharp", true).GetMethod("Text");
            foreach (string key in new[] { "warrior.1.gold", "wave.19.count", "shop.bomb.price",
                "HubTour.Plots", "HubTour.Depart", "Restart.Supplies", "Loot.WearAndBag",
                "Voyage16.First", "Voyage16.Frost", "Voyage16.New", "Voyage16.Resume",
                "Temple.Reroll",
                "Damage.Unarmed", "Loading.Caption",
                "event.bjorn.weight", "event.forge.chance", "event.archer.limit", "event.roger.first",
                "field.lampDamage", "field.lampHpPercent", "Field.StrikeChain", "ach.FieldChandelier.0.bonus",
                "field.lampChance", "field.iceDamage", "ach.FieldForge.floor", "ach.FieldForge.0.tip",
                "feat.Push.power4", "feat.Roll.rarity2", "feat.Chase.uses4", "feat.ReturnHit.info1",
                "feat.Split.info4", "card.speed1.info", "card.guard2.info", "card.agility4.info",
                "Field.Decline", "SkillFX.01", "Voyage16.Continue", "TalentOffers.11", "temple.gold5", "temple.gems2",
                "gold.hub", "draw.epic", "draw.talent", "gold.rune", "field.barrelChance",
                "wave.99.hp", "card.heal2.rarity", "card.heal4.rarity", "card.roger.rarity",
                "card.gold.rarity", "card.power.rarity", "card.agility3.rarity", "card.agility4.rarity",
                "thrower.interval1", "thrower.interval2", "thrower.interval3", "thrower.interval4",
                "Loot.Runes", "Damage.Total", "RewardCard.Talent", "Talents.Cadence",
                "ally.2.5.hp", "hound.splash", "shop.skin5.bonus", "viking.health", "GuardianShield.01", "ach.Stage4.0.tip", "TutorManager.01" })
            {
                Assert.IsNotEmpty((string)lookup.Invoke(null, new object[] { key, null }), key);
            }
        }
    }
}
#endif
