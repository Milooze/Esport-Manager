using EM.Sim.Games.CounterStrike;
using EM.Sim.Games.CounterStrike.Economy;
using EM.Sim.Games.CounterStrike.Match;
using EM.Sim.Games.CounterStrike.Rules;
using EM.Tests.Fixtures;
using NUnit.Framework;

namespace EM.Tests.Economy
{
    public sealed class MatchStateTests
    {
        private static MatchFormatRules Mr(int roundsPerHalf, bool overtime = true) =>
            new MatchFormatRules { RoundsPerHalf = roundsPerHalf, OvertimeEnabled = overtime, OvertimeRoundsPerHalf = 3 };

        private static void Win(MatchState match, int team, int count)
        {
            for (int i = 0; i < count; i++) match.RegisterRoundWin(team);
        }

        private static void Alternate(MatchState match, int rounds)
        {
            for (int i = 0; i < rounds; i++) match.RegisterRoundWin(i % 2);
        }

        [Test]
        public void Mr15_is_won_at_sixteen()
        {
            var match = new MatchState(Mr(15));
            Win(match, 0, 15);
            Assert.That(match.IsFinished, Is.False);
            match.RegisterRoundWin(0);
            Assert.That(match.IsFinished, Is.True);
            Assert.That(match.WinnerIndex, Is.EqualTo(0));
            Assert.That(match.ScoreA, Is.EqualTo(16));
        }

        [Test]
        public void Mr12_is_won_at_thirteen()
        {
            var match = new MatchState(Mr(12));
            Win(match, 1, 13);
            Assert.That(match.IsFinished, Is.True);
            Assert.That(match.WinnerIndex, Is.EqualTo(1));
        }

        [Test]
        public void Pistol_rounds_open_each_regulation_half()
        {
            var match = new MatchState(Mr(12));
            Assert.That(match.NextIsPistolRound, Is.True);
            match.RegisterRoundWin(0);
            Assert.That(match.NextIsPistolRound, Is.False);
            Assert.That(match.PreviousWasPistolRound, Is.True);
            Alternate(match, 11);
            Assert.That(match.LastRoundEndedHalf, Is.True);
            Assert.That(match.NextIsPistolRound, Is.True);
        }

        [Test]
        public void The_last_round_of_a_half_is_flagged_before_it_is_played()
        {
            var match = new MatchState(Mr(15));
            Alternate(match, 14);
            Assert.That(match.NextIsLastRoundOfHalf, Is.True);
        }

        [Test]
        public void Overtime_is_played_in_mr3_periods_until_a_team_takes_four()
        {
            var match = new MatchState(Mr(15));
            Alternate(match, 30);
            Assert.That(match.InOvertime, Is.True);
            Assert.That(match.LastRoundEndedHalf, Is.True);
            Assert.That(match.ScoreA, Is.EqualTo(15));
            Alternate(match, 6);
            Assert.That(match.IsFinished, Is.False);
            Win(match, 0, 4);
            Assert.That(match.IsFinished, Is.True);
            Assert.That(match.WinnerIndex, Is.EqualTo(0));
            Assert.That(match.ScoreA, Is.EqualTo(22));
            Assert.That(match.ScoreB, Is.EqualTo(18));
        }

        [Test]
        public void Without_overtime_a_tied_match_is_a_draw()
        {
            var match = new MatchState(Mr(15, overtime: false));
            Alternate(match, 30);
            Assert.That(match.IsFinished, Is.True);
            Assert.That(match.WinnerIndex, Is.EqualTo(-1));
        }

        [Test]
        public void Match_point_is_detected()
        {
            var match = new MatchState(Mr(12));
            Win(match, 0, 12);
            Assert.That(match.IsMatchPoint(0), Is.True);
            Assert.That(match.IsMatchPoint(1), Is.False);
        }

        [Test]
        public void Halftime_switches_sides_and_resets_money()
        {
            var rules = TestRules.Ruleset();
            var a = TestRules.Team("A", Side.CounterTerrorists, rules.Economy);
            var b = TestRules.Team("B", Side.Terrorists, rules.Economy);
            var economy = new MatchEconomy(rules, a, b);
            for (int i = 0; i < 15; i++)
            {
                economy.CompleteRound(new RoundResult { WinnerSide = economy.Team(i % 2).Side, Condition = RoundWinCondition.Elimination });
            }

            Assert.That(economy.Match.ScoreA, Is.EqualTo(8));
            Assert.That(a.Side, Is.EqualTo(Side.Terrorists));
            Assert.That(b.Side, Is.EqualTo(Side.CounterTerrorists));
            Assert.That(a.Wallet("A1").Money, Is.EqualTo(800));
            Assert.That(b.LossBonus.LossCount, Is.EqualTo(0));
        }

        [Test]
        public void Overtime_starts_with_overtime_money()
        {
            var rules = TestRules.Ruleset();
            var a = TestRules.Team("A", Side.CounterTerrorists, rules.Economy);
            var b = TestRules.Team("B", Side.Terrorists, rules.Economy);
            var economy = new MatchEconomy(rules, a, b);
            for (int i = 0; i < 30; i++)
            {
                economy.CompleteRound(new RoundResult { WinnerSide = economy.Team(i % 2).Side, Condition = RoundWinCondition.Elimination });
            }

            Assert.That(economy.Match.InOvertime, Is.True);
            Assert.That(a.Wallet("A1").Money, Is.EqualTo(10000));
            Assert.That(b.Wallet("B5").Money, Is.EqualTo(10000));
        }
    }
}
