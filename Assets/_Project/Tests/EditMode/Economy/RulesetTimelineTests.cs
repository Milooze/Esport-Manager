using System;
using System.Collections.Generic;
using EM.Sim.Games.CounterStrike;
using EM.Sim.Games.CounterStrike.Economy;
using EM.Sim.Games.CounterStrike.Rules;
using EM.Tests.Fixtures;
using NUnit.Framework;

namespace EM.Tests.Economy
{
    public sealed class RulesetTimelineTests
    {
        private static CsRuleset At(string id, DateTime from, int roundsPerHalf)
        {
            var ruleset = TestRules.Ruleset(roundsPerHalf);
            ruleset.Id = id;
            ruleset.ValidFrom = from;
            return ruleset;
        }

        [Test]
        public void The_ruleset_in_force_at_a_date_is_returned()
        {
            var timeline = new RulesetTimeline(new[] { At("cs2", new DateTime(2023, 9, 27), 12), At("csgo", new DateTime(2012, 8, 21), 15) });
            Assert.That(timeline.GetAt(new DateTime(2020, 1, 1)).Id, Is.EqualTo("csgo"));
            Assert.That(timeline.GetAt(new DateTime(2023, 9, 27)).MatchFormat.Label, Is.EqualTo("MR12"));
        }

        [Test]
        public void A_date_before_the_first_ruleset_is_rejected()
        {
            var timeline = new RulesetTimeline(new[] { At("csgo", new DateTime(2012, 8, 21), 15) });
            Assert.Throws<ArgumentOutOfRangeException>(() => timeline.GetAt(new DateTime(2000, 1, 1)));
        }

        [Test]
        public void Two_rulesets_starting_the_same_day_are_rejected()
        {
            var day = new DateTime(2012, 8, 21);
            Assert.Throws<ArgumentException>(() => new RulesetTimeline(new[] { At("a", day, 15), At("b", day, 15) }));
        }

        [Test]
        public void Validation_catches_kits_with_unknown_or_wrong_side_items()
        {
            var ruleset = TestRules.Ruleset();
            ruleset.BuyKits.Add(new BuyKit { Type = BuyType.ForceBuy, Side = Side.Terrorists, ItemIds = new List<string> { "laser-rifle" } });
            ruleset.BuyKits.Add(new BuyKit { Type = BuyType.HalfBuy, Side = Side.Terrorists, ItemIds = new List<string> { "defuser" } });
            var errors = ruleset.Validate();
            Assert.That(errors.Exists(e => e.Contains("laser-rifle")), Is.True);
            Assert.That(errors.Exists(e => e.Contains("defuser")), Is.True);
        }

        [Test]
        public void The_fixture_ruleset_is_valid() => Assert.That(TestRules.Ruleset().Validate(), Is.Empty);
    }
}
