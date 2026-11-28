using System.Linq;
using EM.Sim.Games.CounterStrike;
using EM.Sim.Games.CounterStrike.Economy;
using EM.Sim.Games.CounterStrike.Match;
using EM.Sim.Games.CounterStrike.Rules;
using EM.Tests.Fixtures;
using NUnit.Framework;

namespace EM.Tests.Economy
{
    public sealed class BuyPlannerTests
    {
        private CsRuleset _rules;
        private BuyPolicy _policy;
        private TeamEconomy _team;

        [SetUp]
        public void SetUp()
        {
            _rules = TestRules.Ruleset();
            _policy = TestRules.Policy();
            _team = TestRules.Team("T", Side.Terrorists, _rules.Economy);
        }

        /// <summary>L'adversaire gagne d'abord ses rounds, puis nous les nôtres (nous sommes l'équipe 0).</summary>
        private MatchState MatchAfter(int roundsWonByUs, int roundsWonByThem)
        {
            var match = new MatchState(_rules.MatchFormat);
            for (int i = 0; i < roundsWonByThem; i++) match.RegisterRoundWin(1);
            for (int i = 0; i < roundsWonByUs; i++) match.RegisterRoundWin(0);
            return match;
        }

        private void SetMoney(int money)
        {
            foreach (var wallet in _team.Players) wallet.Reset(money);
        }

        private BuyPlan Decide(MatchState match) => BuyPlanner.Decide(_team, 0, match, _rules, _policy);

        [Test]
        public void The_first_round_is_a_pistol_round() => Assert.That(Decide(MatchAfter(0, 0)).Type, Is.EqualTo(BuyType.Pistol));

        [Test]
        public void A_rich_team_full_buys()
        {
            SetMoney(6000);
            Assert.That(Decide(MatchAfter(1, 2)).Type, Is.EqualTo(BuyType.FullBuy));
        }

        [Test]
        public void The_team_ecos_when_it_guarantees_a_full_buy_next_round()
        {
            SetMoney(3200);
            _team.LossBonus.RegisterLoss();
            Assert.That(Decide(MatchAfter(0, 3)).Type, Is.EqualTo(BuyType.Eco));
        }

        [Test]
        public void A_rich_player_hero_buys_during_a_team_eco()
        {
            SetMoney(3200);
            _team.Wallet("T1").Reset(12000);
            _team.LossBonus.RegisterLoss();
            var plan = Decide(MatchAfter(0, 3));
            Assert.That(plan.Type, Is.EqualTo(BuyType.HeroBuy));
            Assert.That(plan.HeroPlayerId, Is.EqualTo("T1"));
        }

        [Test]
        public void The_last_round_before_the_money_reset_is_forced()
        {
            SetMoney(1000);
            Assert.That(Decide(MatchAfter(7, 7)).Type, Is.EqualTo(BuyType.ForceBuy));
        }

        [Test]
        public void Pistol_winners_buy_a_bonus_round()
        {
            SetMoney(4000);
            Assert.That(Decide(MatchAfter(1, 0)).Type, Is.EqualTo(BuyType.ForceBuy));
        }

        [Test]
        public void A_maxed_loss_bonus_leads_to_a_force_buy()
        {
            SetMoney(500);
            for (int i = 0; i < 5; i++) _team.LossBonus.RegisterLoss();
            Assert.That(Decide(MatchAfter(0, 5)).Type, Is.EqualTo(BuyType.ForceBuy));
        }

        [Test]
        public void A_broke_team_without_a_maxed_bonus_half_buys()
        {
            SetMoney(500);
            _team.LossBonus.RegisterLoss();
            Assert.That(Decide(MatchAfter(0, 3)).Type, Is.EqualTo(BuyType.HalfBuy));
        }

        [Test]
        public void An_opponent_match_point_forces_the_buy()
        {
            SetMoney(1000);
            Assert.That(Decide(MatchAfter(10, 15)).Type, Is.EqualTo(BuyType.ForceBuy));
        }

        [Test]
        public void The_executor_falls_back_to_what_each_player_can_afford()
        {
            SetMoney(6000);
            _team.Wallet("T5").Reset(1000);
            var purchases = BuyExecutor.Execute(new BuyPlan(BuyType.FullBuy, null, "test"), _team, _rules);
            Assert.That(purchases.Count(p => p.Kit == BuyType.FullBuy), Is.EqualTo(4));
            Assert.That(purchases.Single(p => p.PlayerId == "T5").Kit, Is.EqualTo(BuyType.HalfBuy));
            Assert.That(_team.Wallet("T5").Money, Is.EqualTo(1000 - 950));
            Assert.That(_team.Wallet("T1").Money, Is.EqualTo(6000 - 4500));
        }

        [Test]
        public void Hopeless_rounds_are_saved_when_the_gear_is_worth_it()
        {
            var decision = SaveAdvisor.Decide(0.05, 4700, 0, _policy, out var reason);
            Assert.That(decision, Is.EqualTo(RoundEndDecision.Save));
            Assert.That(reason, Does.StartWith("save"));
        }

        [Test]
        public void Saving_terrorists_weigh_the_loss_bonus_they_would_forfeit()
        {
            Assert.That(SaveAdvisor.Decide(0.05, 2700, 1900, _policy, out _), Is.EqualTo(RoundEndDecision.Play));
        }
    }
}
