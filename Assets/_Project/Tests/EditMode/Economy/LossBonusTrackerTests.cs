using System.Collections.Generic;
using EM.Sim.Games.CounterStrike.Economy;
using EM.Sim.Games.CounterStrike.Rules;
using EM.Tests.Fixtures;
using NUnit.Framework;

namespace EM.Tests.Economy
{
    public sealed class LossBonusTrackerTests
    {
        [Test]
        public void Ladder_climbs_then_stays_at_its_maximum()
        {
            var tracker = new LossBonusTracker(TestRules.Economy());
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(1400));
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(1900));
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(2400));
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(2900));
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(3400));
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(3400));
            Assert.That(tracker.IsMaxed, Is.True);
        }

        [Test]
        public void A_win_resets_the_counter_with_the_reset_policy()
        {
            var tracker = new LossBonusTracker(TestRules.Economy(LossBonusAfterWin.Reset));
            tracker.RegisterLoss();
            tracker.RegisterLoss();
            tracker.RegisterLoss();
            tracker.RegisterWin();
            Assert.That(tracker.LossCount, Is.EqualTo(0));
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(1400));
        }

        [Test]
        public void A_win_removes_a_single_level_with_the_decrement_policy()
        {
            var tracker = new LossBonusTracker(TestRules.Economy(LossBonusAfterWin.DecrementOne));
            tracker.RegisterLoss();
            tracker.RegisterLoss();
            tracker.RegisterLoss();
            tracker.RegisterWin();
            Assert.That(tracker.LossCount, Is.EqualTo(2));
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(2400));
        }

        [Test]
        public void A_starting_loss_count_pays_the_second_level_on_the_first_loss()
        {
            var tracker = new LossBonusTracker(TestRules.Economy(LossBonusAfterWin.DecrementOne, startingLossCount: 1));
            Assert.That(tracker.NextLossBonus, Is.EqualTo(1900));
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(1900));
        }

        [Test]
        public void A_new_half_restores_the_starting_count()
        {
            var tracker = new LossBonusTracker(TestRules.Economy(startingLossCount: 1));
            tracker.RegisterLoss();
            tracker.RegisterLoss();
            tracker.ResetForHalf();
            Assert.That(tracker.LossCount, Is.EqualTo(1));
        }

        [Test]
        public void A_capped_counter_drops_a_level_after_a_win_at_the_maximum()
        {
            var rules = TestRules.Economy(LossBonusAfterWin.DecrementOne, startingLossCount: 1);
            rules.LossCountCapAfterPayout = 4;
            var tracker = new LossBonusTracker(rules);
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(1900));
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(2400));
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(2900));
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(3400));
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(3400));
            Assert.That(tracker.IsMaxed, Is.True);
            tracker.RegisterWin();
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(2900));
        }

        [Test]
        public void A_single_level_ladder_pays_a_fixed_amount()
        {
            var rules = TestRules.Economy();
            rules.LossBonusLadder = new List<int> { 1500 };
            var tracker = new LossBonusTracker(rules);
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(1500));
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(1500));
            tracker.RegisterWin();
            Assert.That(tracker.RegisterLoss(), Is.EqualTo(1500));
        }
    }
}
