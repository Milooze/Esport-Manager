using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;
using NUnit.Framework;

namespace EM.Tests.Simulation
{
    /// <summary>Dates partielles, périodes datées (bornes résolues, chevauchement certain ou possible) et instantanés.</summary>
    public sealed class PartialDateAndPeriodTests
    {
        private sealed class Period : DatedPeriod
        {
            public Period(PartialDate from, PartialDate? until = null)
            {
                ValidFrom = from;
                ValidUntil = until;
            }
        }

        private sealed class Snap : ISnapshot
        {
            public Snap(DateTime? asOf)
            {
                AsOf = asOf;
            }

            public DateTime? AsOf { get; }
        }

        private static List<string> Validate(bool allowOverlap, List<string> warnings, params Period[] periods)
        {
            var errors = new List<string>();
            DatedPeriods.Validate(periods, "p", allowOverlap, errors, warnings);
            return errors;
        }

        [TestCase("2019", DatePrecision.Year)]
        [TestCase("2019-05", DatePrecision.Month)]
        [TestCase("2019-05-14", DatePrecision.Day)]
        public void A_partial_date_is_read_and_written_with_its_precision(string text, DatePrecision precision)
        {
            Assert.That(PartialDate.TryParse(text, out var date), Is.True);
            Assert.That(date.Precision, Is.EqualTo(precision));
            Assert.That(date.ToString(), Is.EqualTo(text));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("19")]
        [TestCase("0000")]
        [TestCase("2019-13")]
        [TestCase("2019-5")]
        [TestCase("2019-02-30")]
        [TestCase("2019-05-14-01")]
        [TestCase("2019/05")]
        [TestCase("２０１９")]
        public void A_malformed_or_impossible_date_is_refused(string text)
        {
            Assert.That(PartialDate.TryParse(text, out var date), Is.False);
            Assert.That(date.IsSet, Is.False);
        }

        [Test]
        public void A_partial_date_resolves_to_its_first_possible_day_and_ends_after_its_last()
        {
            Assert.That(new PartialDate(2019).Earliest, Is.EqualTo(new DateTime(2019, 1, 1)));
            Assert.That(new PartialDate(2019).LatestExclusive, Is.EqualTo(new DateTime(2020, 1, 1)));
            Assert.That(new PartialDate(2019, 12).Earliest, Is.EqualTo(new DateTime(2019, 12, 1)));
            Assert.That(new PartialDate(2019, 12).LatestExclusive, Is.EqualTo(new DateTime(2020, 1, 1)));
            Assert.That(new PartialDate(2020, 2, 29).LatestExclusive, Is.EqualTo(new DateTime(2020, 3, 1)));
        }

        [Test]
        public void A_missing_date_is_not_set_and_cannot_be_resolved()
        {
            var date = default(PartialDate);
            Assert.That(date.IsSet, Is.False);
            Assert.That(date.ToString(), Is.Empty);
            Assert.Throws<InvalidOperationException>(() => { var _ = date.Earliest; });
            Assert.Throws<InvalidOperationException>(() => { var _ = date.LatestExclusive; });
        }

        [Test]
        public void Impossible_components_are_refused_by_the_constructors()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PartialDate(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PartialDate(2019, 13));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PartialDate(2019, 2, 29));
        }

        [Test]
        public void Dates_of_different_precision_are_different_values()
        {
            Assert.That(new PartialDate(2019), Is.Not.EqualTo(new PartialDate(2019, 1)));
            Assert.That(new PartialDate(2019, 1, 1), Is.EqualTo(PartialDate.FromDate(new DateTime(2019, 1, 1))));
        }

        [Test]
        public void A_period_is_half_open_and_an_open_period_has_no_end()
        {
            var closed = new Period(new PartialDate(2020, 1, 10), new PartialDate(2020, 3));
            Assert.That(closed.Covers(new DateTime(2020, 1, 10)), Is.True);
            Assert.That(closed.Covers(new DateTime(2020, 2, 29)), Is.True);
            Assert.That(closed.Covers(new DateTime(2020, 3, 1)), Is.False, "ValidUntil est exclu");
            Assert.That(closed.Covers(new DateTime(2020, 1, 9)), Is.False);
            Assert.That(new Period(new PartialDate(2020)).Covers(new DateTime(2099, 1, 1)), Is.True);
        }

        [Test]
        public void Periods_that_certainly_overlap_are_an_error()
        {
            var errors = Validate(false, null, new Period(new PartialDate(2019, 1, 1), new PartialDate(2020, 1, 1)), new Period(new PartialDate(2019, 6, 1)));
            Assert.That(errors, Has.Count.EqualTo(1));
            StringAssert.Contains("se chevauchent", errors[0]);
        }

        [Test]
        public void Partial_dates_that_only_possibly_overlap_are_a_warning_not_an_error()
        {
            var warnings = new List<string>();
            var errors = Validate(false, warnings, new Period(new PartialDate(2019), new PartialDate(2021, 3)), new Period(new PartialDate(2021, 3, 2)));
            Assert.That(errors, Is.Empty);
            Assert.That(warnings, Has.Count.EqualTo(1));
            StringAssert.Contains("peut-être", warnings[0]);
        }

        [Test]
        public void Consecutive_precise_periods_do_not_overlap_at_all()
        {
            var warnings = new List<string>();
            var errors = Validate(false, warnings, new Period(new PartialDate(2019, 1, 1), new PartialDate(2020, 1, 1)), new Period(new PartialDate(2020, 1, 1)));
            Assert.That(errors, Is.Empty);
            Assert.That(warnings, Is.Empty);
        }

        [Test]
        public void Overlap_is_accepted_when_the_list_allows_it()
        {
            Assert.That(Validate(true, null, new Period(new PartialDate(2019)), new Period(new PartialDate(2019, 6))), Is.Empty);
        }

        [Test]
        public void A_period_needs_a_start_and_an_end_after_its_start()
        {
            Assert.That(Validate(true, null, new Period(default)), Does.Contain("p : début manquant"));
            Assert.That(Validate(true, null, new Period(new PartialDate(2020, 5, 10), new PartialDate(2020, 5, 10))), Has.Count.EqualTo(1));
            Assert.That(Validate(true, null, new Period(new PartialDate(2020, 5, 10), new PartialDate(2020, 5))), Is.Empty, "fin « 2020-05 » : au plus tôt le 1er, mais jusqu'au 31");
            Assert.That(Validate(true, null, new Period(new PartialDate(2020, 5, 10), default(PartialDate))), Does.Contain("p : fin écrite mais vide"));
        }

        [Test]
        public void A_snapshot_without_date_means_always_and_only_the_first_may_have_it()
        {
            var ok = new List<string>();
            Snapshots.Validate(new[] { new Snap(null), new Snap(new DateTime(2020, 1, 1)) }, "s", true, ok);
            Assert.That(ok, Is.Empty);

            var bad = new List<string>();
            Snapshots.Validate(new[] { new Snap(new DateTime(2020, 1, 1)), new Snap(null) }, "s", true, bad);
            Assert.That(bad, Has.Count.EqualTo(1));
            StringAssert.Contains("seul le premier", bad[0]);
        }

        [Test]
        public void Snapshots_must_be_strictly_increasing_and_present_when_required()
        {
            var errors = new List<string>();
            Snapshots.Validate(new[] { new Snap(new DateTime(2020, 1, 1)), new Snap(new DateTime(2020, 1, 1)) }, "s", false, errors);
            Snapshots.Validate(new[] { new Snap(new DateTime(2021, 1, 1)), new Snap(new DateTime(2020, 1, 1)) }, "s", false, errors);
            Assert.That(errors, Has.Count.EqualTo(2));

            var none = new List<string>();
            Snapshots.Validate(new Snap[0], "s", true, none);
            Snapshots.Validate(new Snap[0], "s", false, none);
            Assert.That(none, Is.EqualTo(new[] { "s : aucun instantané" }));
        }

        [Test]
        public void The_snapshot_in_force_is_the_latest_not_after_the_date()
        {
            var always = new Snap(null);
            var january = new Snap(new DateTime(2020, 1, 1));
            var list = new[] { always, january };
            Assert.That(Snapshots.At(list, new DateTime(1999, 1, 1)), Is.SameAs(always));
            Assert.That(Snapshots.At(list, new DateTime(2020, 1, 1)), Is.SameAs(january));
            Assert.That(Snapshots.At(new[] { january }, new DateTime(2019, 12, 31)), Is.Null);
            Assert.That(Snapshots.Label(null), Is.EqualTo("depuis toujours"));
        }
    }
}
