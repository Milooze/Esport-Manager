using System;
using System.Linq;
using EM.Sim.Games.CounterStrike;
using EM.Sim.Games.CounterStrike.Economy;
using EM.Sim.Games.CounterStrike.Rules;
using EM.Tests.Fixtures;
using NUnit.Framework;

namespace EM.Tests.Economy
{
    public sealed class RoundEconomyResolverTests
    {
        private CsRuleset _rules;
        private TeamEconomy _t;
        private TeamEconomy _ct;

        [SetUp]
        public void SetUp()
        {
            _rules = TestRules.Ruleset();
            _t = TestRules.Team("T", Side.Terrorists, _rules.Economy);
            _ct = TestRules.Team("C", Side.CounterTerrorists, _rules.Economy);
        }

        [Test]
        public void An_elimination_win_pays_the_win_reward_kills_and_the_loss_bonus()
        {
            var result = new RoundResult
            {
                WinnerSide = Side.Terrorists,
                Condition = RoundWinCondition.Elimination,
                Kills = { new KillEvent("T1", "C1", "ak47"), new KillEvent("T1", "C2", "ak47") },
            };
            RoundEconomyResolver.Resolve(result, _t, _ct, _rules);
            Assert.That(_t.Wallet("T1").Money, Is.EqualTo(800 + 600 + 3250));
            Assert.That(_t.Wallet("T2").Money, Is.EqualTo(800 + 3250));
            Assert.That(_ct.Wallet("C1").Money, Is.EqualTo(800 + 1400));
        }

        [Test]
        public void A_planted_bomb_pays_the_terrorists_even_when_they_lose()
        {
            var result = new RoundResult
            {
                WinnerSide = Side.CounterTerrorists,
                Condition = RoundWinCondition.BombDefused,
                PlanterId = "T2",
                DefuserId = "C3",
            };
            RoundEconomyResolver.Resolve(result, _t, _ct, _rules);
            Assert.That(_t.Wallet("T1").Money, Is.EqualTo(800 + 1400 + 800));
            Assert.That(_t.Wallet("T2").Money, Is.EqualTo(800 + 1400 + 800 + 300));
            Assert.That(_ct.Wallet("C1").Money, Is.EqualTo(800 + 3500));
            Assert.That(_ct.Wallet("C3").Money, Is.EqualTo(800 + 3500 + 300));
        }

        [Test]
        public void Kill_rewards_follow_the_weapon_category_and_its_overrides()
        {
            var result = new RoundResult
            {
                WinnerSide = Side.CounterTerrorists,
                Condition = RoundWinCondition.Elimination,
                Kills = { new KillEvent("C1", "T1", "awp"), new KillEvent("C2", "T2", "knife"), new KillEvent("C3", "T3", "mp9") },
            };
            RoundEconomyResolver.Resolve(result, _t, _ct, _rules);
            Assert.That(_ct.Wallet("C1").Money, Is.EqualTo(800 + 3250 + 100));
            Assert.That(_ct.Wallet("C2").Money, Is.EqualTo(800 + 3250 + 1500));
            Assert.That(_ct.Wallet("C3").Money, Is.EqualTo(800 + 3250 + 600));
        }

        [Test]
        public void Team_kills_pay_nothing()
        {
            var result = new RoundResult
            {
                WinnerSide = Side.CounterTerrorists,
                Condition = RoundWinCondition.Elimination,
                Kills = { new KillEvent("T1", "T2", "ak47") },
            };
            RoundEconomyResolver.Resolve(result, _t, _ct, _rules);
            Assert.That(_t.Wallet("T1").Money, Is.EqualTo(800 + 1400));
        }

        [Test]
        public void Money_never_exceeds_the_cap()
        {
            _t.Wallet("T1").Reset(15900);
            var result = new RoundResult { WinnerSide = Side.Terrorists, Condition = RoundWinCondition.BombDetonated, PlanterId = "T1" };
            var transactions = RoundEconomyResolver.Resolve(result, _t, _ct, _rules);
            Assert.That(_t.Wallet("T1").Money, Is.EqualTo(16000));
            Assert.That(transactions.Where(x => x.PlayerId == "T1").Sum(x => x.Applied), Is.EqualTo(100));
        }

        [Test]
        public void Saving_terrorists_lose_their_loss_bonus_when_time_runs_out()
        {
            var result = new RoundResult
            {
                WinnerSide = Side.CounterTerrorists,
                Condition = RoundWinCondition.TimeExpired,
                SurvivorIds = { "T4", "T5" },
            };
            RoundEconomyResolver.Resolve(result, _t, _ct, _rules);
            Assert.That(_t.Wallet("T1").Money, Is.EqualTo(800 + 1400));
            Assert.That(_t.Wallet("T4").Money, Is.EqualTo(800));
            Assert.That(_t.Wallet("T5").Money, Is.EqualTo(800));
        }

        [Test]
        public void Two_teams_on_the_same_side_are_rejected()
        {
            var other = TestRules.Team("X", Side.Terrorists, _rules.Economy);
            var result = new RoundResult { WinnerSide = Side.Terrorists, Condition = RoundWinCondition.Elimination };
            Assert.Throws<InvalidOperationException>(() => RoundEconomyResolver.Resolve(result, _t, other, _rules));
        }
    }
}
