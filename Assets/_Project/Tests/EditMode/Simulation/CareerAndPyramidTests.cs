using System;
using EM.Sim.Core.Careers;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.Teams;
using EM.Tests.Fixtures;
using NUnit.Framework;

namespace EM.Tests.Simulation
{
    public sealed class CareerAndPyramidTests
    {
        [Test]
        public void The_shortest_path_to_the_major_is_found()
        {
            var navigator = new PyramidNavigator(TestWorld.Ecosystem());
            CollectionAssert.AreEqual(new[] { "ladder", "tier2", "major" }, navigator.PathToMajor("ladder"));
            Assert.That(navigator.NextSteps("ladder").Count, Is.EqualTo(2));
            Assert.That(navigator.TierOf("league").Rank, Is.EqualTo(1));
        }

        [Test]
        public void A_broken_ecosystem_is_reported()
        {
            var ecosystem = TestWorld.Ecosystem();
            ecosystem.Circuits.RemoveAll(c => c.IsMajor);
            ecosystem.Links.Add(new ProgressionLink { FromCircuitId = "ghost", ToCircuitId = "league", Rule = ProgressionRule.TopFinishers, Value = 0 });
            var errors = ecosystem.Validate();
            Assert.That(errors.Exists(e => e.Contains("Major")), Is.True);
            Assert.That(errors.Exists(e => e.Contains("ghost")), Is.True);
            Assert.That(errors.Exists(e => e.Contains("valeur manquante")), Is.True);
            Assert.Throws<InvalidOperationException>(() => new PyramidNavigator(ecosystem));
        }

        [Test]
        public void From_zero_starts_broke_without_sponsor_gaming_house_or_board()
        {
            var state = CareerFactory.CreateFromZero(TestWorld.Config(CareerMode.FromZeroToMajor), TestWorld.ModeA(), TestWorld.Ecosystem());
            Assert.That(state.Organization.Cash, Is.EqualTo(1500));
            Assert.That(state.Organization.SponsorIds, Is.Empty);
            Assert.That(state.Organization.HasGamingHouse, Is.False);
            Assert.That(state.Expectations, Is.Null);
            Assert.That(state.TransferBudget, Is.EqualTo(0));
            Assert.That(state.CurrentCircuitId, Is.EqualTo("ladder"));
            Assert.That(state.PathToMajor[state.PathToMajor.Count - 1], Is.EqualTo("major"));
        }

        [Test]
        public void From_zero_refuses_the_other_mode()
        {
            Assert.Throws<ArgumentException>(() =>
                CareerFactory.CreateFromZero(TestWorld.Config(CareerMode.EstablishedTeam), TestWorld.ModeA(), TestWorld.Ecosystem()));
        }

        [Test]
        public void An_established_team_arrives_with_its_dna_and_its_board()
        {
            var club = TestWorld.Organization();
            var state = CareerFactory.CreateEstablished(TestWorld.Config(CareerMode.EstablishedTeam), club, TestWorld.Ecosystem(), TestWorld.DefaultClimate());
            Assert.That(state.Dna.IglAuthority, Is.EqualTo(IglAuthority.Dictatorial));
            Assert.That(state.Dna, Is.Not.SameAs(club.Snapshots[0].Dna));
            Assert.That(state.Expectations.MinimumTierRank, Is.EqualTo(2));
            Assert.That(state.TransferBudget, Is.EqualTo(500000));
            Assert.That(state.Organization.HasGamingHouse, Is.True);
            Assert.That(state.Organization.DisplayName, Is.EqualTo("Club de test"));
            Assert.That(state.PathToMajor[state.PathToMajor.Count - 1], Is.EqualTo("major"));
        }

        [Test]
        public void A_club_that_does_not_exist_yet_cannot_be_taken_over()
        {
            var club = TestWorld.Organization();
            club.FoundedOn = new PartialDate(2030);
            club.Snapshots[0].AsOf = new DateTime(2030, 1, 1);
            Assert.That(club.Validate(), Is.Empty);
            var e = Assert.Throws<InvalidOperationException>(() =>
                CareerFactory.CreateEstablished(TestWorld.Config(CareerMode.EstablishedTeam), club, TestWorld.Ecosystem(), TestWorld.DefaultClimate()));
            StringAssert.Contains("n'existe pas", e.Message);
        }

        [Test]
        public void A_club_takes_over_the_state_in_force_at_the_start_date()
        {
            var club = TestWorld.Organization();
            var later = TestWorld.Snapshot(new DateTime(2024, 6, 1));
            later.TransferBudget = 900000;
            club.Snapshots.Add(later);
            var state = CareerFactory.CreateEstablished(TestWorld.Config(CareerMode.EstablishedTeam), club, TestWorld.Ecosystem(), TestWorld.DefaultClimate());
            Assert.That(state.TransferBudget, Is.EqualTo(500000), "départ le 2024-01-01 : l'instantané de 2015 vaut encore");
        }

        [Test]
        public void A_club_without_a_known_state_at_the_start_date_is_refused()
        {
            var club = TestWorld.Organization();
            club.Snapshots[0].AsOf = new DateTime(2025, 1, 1);
            var e = Assert.Throws<InvalidOperationException>(() =>
                CareerFactory.CreateEstablished(TestWorld.Config(CareerMode.EstablishedTeam), club, TestWorld.Ecosystem(), TestWorld.DefaultClimate()));
            StringAssert.Contains("aucun état connu", e.Message);
        }

        [Test]
        public void A_renamed_club_shows_the_name_of_the_start_date()
        {
            var club = TestWorld.Organization();
            club.FormerNames.Add(new OrganizationName { DefaultName = "Ancien nom", ValidFrom = new PartialDate(2015), ValidUntil = new PartialDate(2024, 6) });
            var state = CareerFactory.CreateEstablished(TestWorld.Config(CareerMode.EstablishedTeam), club, TestWorld.Ecosystem(), TestWorld.DefaultClimate());
            Assert.That(state.Organization.DisplayName, Is.EqualTo("Ancien nom"));
            Assert.That(club.NameAt(new DateTime(2024, 6, 1)), Is.EqualTo("Club de test"));
        }

        [Test]
        public void A_start_date_outside_the_ecosystem_is_rejected()
        {
            var config = TestWorld.Config(CareerMode.FromZeroToMajor);
            config.StartDate = new DateTime(2001, 1, 1);
            Assert.Throws<InvalidOperationException>(() => CareerFactory.CreateFromZero(config, TestWorld.ModeA(), TestWorld.Ecosystem()));
        }
    }
}
