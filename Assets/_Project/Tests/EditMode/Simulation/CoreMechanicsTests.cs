using EM.Sim.Core.People;
using EM.Sim.Core.Rng;
using EM.Sim.Core.Teams;
using EM.Tests.Fixtures;
using NUnit.Framework;

namespace EM.Tests.Simulation
{
    public sealed class CoreMechanicsTests
    {
        [Test]
        public void The_same_seed_gives_the_same_sequence()
        {
            var a = new DeterministicRng(123);
            var b = new DeterministicRng(123);
            for (int i = 0; i < 100; i++) Assert.That(a.NextUInt(), Is.EqualTo(b.NextUInt()));
        }

        [Test]
        public void Different_seeds_diverge()
        {
            var a = new DeterministicRng(1);
            var b = new DeterministicRng(2);
            bool differs = false;
            for (int i = 0; i < 10; i++) differs |= a.NextUInt() != b.NextUInt();
            Assert.That(differs, Is.True);
        }

        [Test]
        public void NextInt_stays_in_range()
        {
            var rng = new DeterministicRng(7);
            for (int i = 0; i < 1000; i++) Assert.That(rng.NextInt(-3, 4), Is.InRange(-3, 3));
        }

        [Test]
        public void Team_scrims_are_limited_by_the_least_available_player()
        {
            var rules = TestWorld.ModeA().Availability;
            Assert.That(rules.TeamScrimHours(new[] { Occupation.Student, Occupation.FullTimeJob, Occupation.FullTimePlayer }), Is.EqualTo(6));
        }

        [Test]
        public void Contracts_protect_players_from_poaching()
        {
            var rules = TestWorld.Poaching();
            double free = PoachingModel.MonthlyApproachChance(ContractStatus.None, 0.8, 1.0, rules);
            double pro = PoachingModel.MonthlyApproachChance(ContractStatus.Professional, 0.8, 1.0, rules);
            Assert.That(free, Is.GreaterThan(pro));
            Assert.That(free, Is.LessThanOrEqualTo(rules.MaxMonthlyChance));
            Assert.That(PoachingModel.MonthlyApproachChance(ContractStatus.None, 1.0, 0.0, rules), Is.EqualTo(0));
        }

        [Test]
        public void A_misfit_in_a_rigid_system_costs_cohesion_and_time()
        {
            var dna = new TeamDna { SystemRigidity = 0.9 };
            var climate = new TeamClimate { EgoTension = 0.6 };
            var rules = new IntegrationRules { MaxCohesionLoss = 0.3, EgoFrictionWeight = 0.2, MaxAdaptationWeeks = 8 };
            var misfit = RecruitIntegration.Forecast(dna, climate, 0.2, 0.8, rules);
            var perfect = RecruitIntegration.Forecast(dna, climate, 1.0, 0.0, rules);
            Assert.That(misfit.CohesionDelta, Is.LessThan(0));
            Assert.That(misfit.AdaptationWeeks, Is.GreaterThan(0));
            Assert.That(perfect.CohesionDelta, Is.EqualTo(0));
            Assert.That(perfect.AdaptationWeeks, Is.EqualTo(0));
        }
    }
}
