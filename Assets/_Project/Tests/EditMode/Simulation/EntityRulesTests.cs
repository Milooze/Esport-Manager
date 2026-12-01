using System;
using System.Collections.Generic;
using EM.Sim.Core.Careers;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;
using EM.Sim.Core.Teams;
using EM.Sim.Core.World;
using EM.Sim.Games.CounterStrike.Rules;
using EM.Tests.Fixtures;
using NUnit.Framework;

namespace EM.Tests.Simulation
{
    /// <summary>
    /// Règles de validation des joueurs, du staff et des structures, surtout celles des entités réelles (ADR-015, ADR-016,
    /// ADR-035) et des gabarits personnalisés (ADR-034) : pour chacune, un cas qui la déclenche et un qui la satisfait.
    /// </summary>
    public sealed class EntityRulesTests
    {
        private static Provenance Sourced() => new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test, consultée le 2026-11-30" } };

        private static void AssertError(List<string> errors, string fragment) =>
            Assert.That(errors.Exists(e => e.Contains(fragment)), Is.True, "attendu « " + fragment + " » dans :\n" + string.Join("\n", errors));

        private static StaffMember CustomStaff()
        {
            var staff = TestPeople.FictionalStaff();
            staff.Id = "custom-coach-1";
            staff.Origin = EntityOrigin.Custom;
            staff.Positions.Clear();
            staff.Ratings = new List<StaffRatings> { TestPeople.StaffRatings(null) };
            staff.Provenance = new Provenance { Status = ProvenanceStatus.Design, Notes = "Créé par l'utilisateur." };
            return staff;
        }

        private static Organization CustomOrganization()
        {
            var club = TestWorld.Organization();
            club.Id = "custom-org-1";
            club.Origin = EntityOrigin.Custom;
            club.Snapshots.Clear();
            return club;
        }

        [Test]
        public void The_fixtures_of_every_origin_are_valid()
        {
            Assert.That(TestPeople.FictionalPlayer().Validate(), Is.Empty);
            Assert.That(TestPeople.RealPlayer().Validate(), Is.Empty);
            Assert.That(TestPeople.CustomPlayer().Validate(), Is.Empty);
            Assert.That(TestPacks.RealStaff().Validate(), Is.Empty);
            Assert.That(CustomStaff().Validate(), Is.Empty);
            Assert.That(TestPacks.RealOrganization().Validate(), Is.Empty);
            Assert.That(CustomOrganization().Validate(), Is.Empty);
        }

        [Test]
        public void A_real_player_has_no_flaw()
        {
            var player = TestPeople.RealPlayer();
            player.Flaws.Add(Flaw.Undisciplined);
            AssertError(player.Validate(), "aucun défaut");

            var fictional = TestPeople.FictionalPlayer();
            fictional.Flaws.Add(Flaw.Undisciplined);
            Assert.That(fictional.Validate(), Is.Empty);
        }

        private static List<TraitEvidence> EvidenceFor(params PersonalityTrait[] traits)
        {
            var list = new List<TraitEvidence>();
            foreach (var trait in traits) list.Add(new TraitEvidence { Trait = trait, Sources = { "Source de test pour " + trait + ", consultée le 2026-11-30" } });
            return list;
        }

        private static readonly PersonalityTrait[] NinePersonalityTraits =
        {
            PersonalityTrait.Ambition, PersonalityTrait.Ego, PersonalityTrait.Discipline, PersonalityTrait.Professionalism, PersonalityTrait.Loyalty,
            PersonalityTrait.Sportsmanship, PersonalityTrait.SelfControl, PersonalityTrait.Provocation, PersonalityTrait.Sociability,
        };

        [Test]
        public void A_real_players_personality_is_absent_or_proved_trait_by_trait()
        {
            var player = TestPeople.RealPlayer();
            Assert.That(player.Personality, Is.Null);
            Assert.That(player.Validate(), Is.Empty);

            // Une source pour un trait, neuf valeurs : refusé.
            player.Personality = new PersonalityProfile { Ambition = 1, Ego = 20, Discipline = 1, Professionalism = 1, Loyalty = 1, Sportsmanship = 1, SelfControl = 1, Provocation = 20, Sociability = 1, Provenance = Sourced() };
            player.Personality.Evidence = EvidenceFor(PersonalityTrait.Ego);
            var errors = player.Validate();
            AssertError(errors, "ambition sans preuve");
            Assert.That(errors.Exists(e => e.Contains("ego sans preuve")), Is.False);

            // Neuf valeurs, neuf preuves : admis, même défavorables.
            player.Personality.Evidence = EvidenceFor(NinePersonalityTraits);
            Assert.That(player.Validate(), Is.Empty, "des traits défavorables mais prouvés un par un sont admis");

            // Un seul trait renseigné et prouvé, les autres null : admis.
            player.Personality = new PersonalityProfile { Provocation = 16, Provenance = Sourced(), Evidence = EvidenceFor(PersonalityTrait.Provocation) };
            Assert.That(player.Validate(), Is.Empty);

            // Preuve sans source, preuve pour un trait null, preuve en double, preuve d'un autre bloc : refusés.
            player.Personality.Evidence[0].Sources.Clear();
            AssertError(player.Validate(), "preuve de provocation sans source");
            player.Personality.Evidence = EvidenceFor(PersonalityTrait.Provocation, PersonalityTrait.Ego);
            AssertError(player.Validate(), "preuve pour ego, qui n'est pas renseigné");
            player.Personality.Evidence = EvidenceFor(PersonalityTrait.Provocation, PersonalityTrait.Provocation);
            AssertError(player.Validate(), "preuve en double");
            player.Personality.Evidence = EvidenceFor(PersonalityTrait.Provocation, PersonalityTrait.Composure);
            AssertError(player.Validate(), "trait étranger à ce bloc");

            // Aucun trait renseigné : le bloc se retire.
            player.Personality = new PersonalityProfile { Provenance = Sourced() };
            AssertError(player.Validate(), "aucun trait renseigné");

            foreach (var provenance in new[] { null, TestPeople.Estimated("Méthode."), new Provenance { Status = ProvenanceStatus.Unverified } })
            {
                player.Personality = new PersonalityProfile { Provocation = 16, Provenance = provenance, Evidence = EvidenceFor(PersonalityTrait.Provocation) };
                AssertError(player.Validate(), "personnalité d'une personne réelle");
            }
        }

        [Test]
        public void A_real_players_temperament_is_absent_or_proved_trait_by_trait()
        {
            var player = TestPeople.RealPlayer();
            player.Temperament = new TemperamentProfile { Composure = 20, Consistency = 1, BigMatch = 1, Provenance = Sourced() };
            AssertError(player.Validate(), "régularité sans preuve");

            player.Temperament.Evidence = EvidenceFor(PersonalityTrait.Composure, PersonalityTrait.Consistency, PersonalityTrait.BigMatch);
            Assert.That(player.Validate(), Is.Empty);

            player.Temperament.Provenance = TestPeople.Estimated("Méthode.");
            AssertError(player.Validate(), "tempérament d'une personne réelle");
            player.Temperament.Provenance = null;
            AssertError(player.Validate(), "tempérament d'une personne réelle");
        }

        [Test]
        public void A_non_real_player_writes_every_trait()
        {
            var player = TestPeople.FictionalPlayer();
            player.Personality.Ego = null;
            AssertError(player.Validate(), "ego manquant");
            player.Personality = PersonalityProfile.Neutral();
            player.Temperament.BigMatch = null;
            AssertError(player.Validate(), "grands matchs manquant");
        }

        [Test]
        public void A_fictional_player_needs_its_personality_and_temperament_blocks()
        {
            var player = TestPeople.FictionalPlayer();
            player.Personality = null;
            player.Temperament = null;
            var errors = player.Validate();
            AssertError(errors, "personnalité manquante");
            AssertError(errors, "tempérament manquant");
        }

        [Test]
        public void A_real_players_attributes_are_estimated_with_a_method()
        {
            var player = TestPeople.RealPlayer();
            player.Ratings[0].Provenance = null;
            AssertError(player.Validate(), "un attribut de joueur réel est une estimation");

            player.Ratings[0].Provenance = Sourced();
            AssertError(player.Validate(), "un attribut de joueur réel est une estimation");

            player.Ratings[0].Provenance = new Provenance { Status = ProvenanceStatus.Estimated };
            AssertError(player.Validate(), "Estimated sans méthode");

            player.Ratings.Clear();
            Assert.That(player.Validate(), Is.Empty, "les attributs d'un joueur réel peuvent manquer");
        }

        [Test]
        public void A_birth_keeps_the_year_only_for_a_real_person_and_is_required_otherwise()
        {
            var player = TestPeople.RealPlayer();
            player.Birth.Date = new PartialDate(2001, 5);
            AssertError(player.Validate(), "l'année seule");
            player.Birth = null;
            Assert.That(player.Validate(), Is.Empty);

            var fictional = TestPeople.FictionalPlayer();
            fictional.Birth.Date = new PartialDate(2003);
            Assert.That(fictional.Validate(), Is.Empty);
            fictional.Birth = null;
            AssertError(fictional.Validate(), "naissance manquante");
            fictional.Birth = new Birth();
            AssertError(fictional.Validate(), "date manquante");
        }

        [Test]
        public void A_real_contract_carries_its_own_provenance()
        {
            var player = TestPeople.RealPlayer();
            player.Memberships[1].Contract = new ContractTerms { Status = ContractStatus.Professional, MonthlySalary = 9000 };
            AssertError(player.Validate(), "contrat d'une personne réelle sans provenance propre");

            player.Memberships[1].Contract.Provenance = TestPeople.Estimated("Salaire estimé d'après le palier.");
            Assert.That(player.Validate(), Is.Empty);

            var fictional = TestPeople.FictionalPlayer();
            Assert.That(fictional.Memberships[0].Contract.Provenance, Is.Null);
            Assert.That(fictional.Validate(), Is.Empty);
        }

        [Test]
        public void A_contract_refuses_none_negative_amounts_and_an_empty_expiry()
        {
            var player = TestPeople.FictionalPlayer();
            var contract = player.Memberships[0].Contract;
            contract.Status = ContractStatus.None;
            contract.MonthlySalary = -1;
            contract.Buyout = -5;
            contract.Expires = default(PartialDate);
            var errors = player.Validate();
            AssertError(errors, "statut de contrat manquant ou None");
            AssertError(errors, "salaire négatif");
            AssertError(errors, "clause de départ négatif");
            AssertError(errors, "fin de contrat écrite mais vide");
        }

        [Test]
        public void A_membership_names_a_simulated_team_or_an_outside_team_never_both_or_neither()
        {
            var player = TestPeople.FictionalPlayer();
            player.Memberships[0].OrganizationName = "Équipe hors du monde";
            AssertError(player.Validate(), "l'un ou l'autre");
            player.Memberships[0].OrganizationId = null;
            Assert.That(player.Validate(), Is.Empty);
            player.Memberships[0].OrganizationName = null;
            AssertError(player.Validate(), "l'un ou l'autre");
        }

        [Test]
        public void Former_names_that_certainly_overlap_are_an_error_but_partial_dates_that_might_are_not()
        {
            var club = TestWorld.Organization();
            club.FormerNames.Add(new OrganizationName { DefaultName = "Ancien un", ValidFrom = new PartialDate(2016, 1, 1), ValidUntil = new PartialDate(2018, 1, 1) });
            club.FormerNames.Add(new OrganizationName { DefaultName = "Ancien deux", ValidFrom = new PartialDate(2017, 6, 1), ValidUntil = new PartialDate(2019, 1, 1) });
            AssertError(club.Validate(), "se chevauchent");

            var partial = TestWorld.Organization();
            partial.FormerNames.Add(new OrganizationName { DefaultName = "Ancien un", ValidFrom = new PartialDate(2016), ValidUntil = new PartialDate(2018, 3) });
            partial.FormerNames.Add(new OrganizationName { DefaultName = "Ancien deux", ValidFrom = new PartialDate(2018, 3, 2), ValidUntil = new PartialDate(2019) });
            Assert.That(partial.Validate(), Is.Empty);
            Assert.That(partial.NameAt(new DateTime(2017, 1, 1)), Is.EqualTo("Ancien un"));
            Assert.That(partial.NameAt(new DateTime(2020, 1, 1)), Is.EqualTo("Club de test"));
        }

        [Test]
        public void A_players_memberships_may_overlap_for_a_loan_or_a_stand_in()
        {
            var player = TestPeople.FictionalPlayer();
            player.Memberships.Add(new PlayerMembership { OrganizationId = "club-deux", ValidFrom = new PartialDate(2024, 6, 1), ValidUntil = new PartialDate(2024, 7, 1), Status = MembershipStatus.StandIn });
            Assert.That(player.Validate(), Is.Empty);
            Assert.That(player.MembershipsAt(new DateTime(2024, 6, 15)).Count, Is.EqualTo(2));
            Assert.That(player.MembershipsAt(new DateTime(2024, 7, 1)).Count, Is.EqualTo(1), "la fin est exclue");
        }

        [Test]
        public void A_custom_player_is_a_template_without_team_and_with_one_always_valid_attribute_block()
        {
            var withTeam = TestPeople.CustomPlayer();
            withTeam.Memberships.Add(new PlayerMembership { OrganizationId = "club-test", ValidFrom = new PartialDate(2025), Status = MembershipStatus.Active });
            AssertError(withTeam.Validate(), "gabarit, sans équipe");

            var dated = TestPeople.CustomPlayer();
            dated.Ratings[0].AsOf = new DateTime(2025, 1, 1);
            AssertError(dated.Validate(), "un seul bloc d'attributs, valable depuis toujours");

            var two = TestPeople.CustomPlayer();
            two.Ratings.Add(TestPeople.Ratings(new DateTime(2025, 1, 1)));
            AssertError(two.Validate(), "un seul bloc d'attributs");

            var none = TestPeople.CustomPlayer();
            none.Ratings.Clear();
            AssertError(none.Validate(), "un seul bloc d'attributs");

            var noPrefix = TestPeople.CustomPlayer();
            noPrefix.Id = "mon-joueur";
            AssertError(noPrefix.Validate(), "commence par « custom- »");
        }

        [Test]
        public void A_custom_staff_member_and_a_custom_organization_are_templates_too()
        {
            var staff = CustomStaff();
            staff.Positions.Add(new StaffAssignment { OrganizationId = "club-test", Position = StaffPosition.Coach, ValidFrom = new PartialDate(2025) });
            AssertError(staff.Validate(), "gabarit, sans poste");

            var datedStaff = CustomStaff();
            datedStaff.Ratings[0].AsOf = new DateTime(2025, 1, 1);
            AssertError(datedStaff.Validate(), "un seul bloc d'attributs");

            var club = CustomOrganization();
            club.Snapshots.Add(TestWorld.Snapshot(new DateTime(2025, 1, 1)));
            AssertError(club.Validate(), "gabarit, sans instantané");
        }

        [Test]
        public void A_player_has_exactly_one_primary_role_and_no_duplicate_role()
        {
            var player = TestPeople.FictionalPlayer();
            player.Profile.Roles[1].Primary = true;
            AssertError(player.Validate(), "exactement un rôle principal (lu : 2)");
            player.Profile.Roles[0].Primary = false;
            player.Profile.Roles[1].Primary = false;
            AssertError(player.Validate(), "exactement un rôle principal (lu : 0)");
            player.Profile.Roles[1].Role = PlayerRole.Sniper;
            player.Profile.Roles[0].Primary = true;
            AssertError(player.Validate(), "rôle en double");
        }

        [TestCase(0.99, false)]
        [TestCase(1.0, true)]
        [TestCase(20.0, true)]
        [TestCase(20.01, false)]
        [TestCase(double.NaN, false)]
        public void An_attribute_lies_in_one_to_twenty_decimals_included(double value, bool valid)
        {
            var player = TestPeople.FictionalPlayer();
            player.Ratings[0].Technical.Aim = value;
            Assert.That(player.Validate().Count == 0, Is.EqualTo(valid));
        }

        [Test]
        public void A_real_profile_carries_its_own_provenance_but_may_be_absent()
        {
            var player = TestPeople.RealPlayer();
            player.Profile.Provenance = null;
            AssertError(player.Validate(), "profil d'une personne réelle sans provenance propre");
            player.Profile = null;
            Assert.That(player.Validate(), Is.Empty);
        }

        [Test]
        public void A_real_staff_members_people_management_stays_neutral()
        {
            var staff = TestPacks.RealStaff();
            staff.Ratings[0].ManManagement = 11;
            AssertError(staff.Validate(), "gestion humaine d'une personne réelle neutre");

            var fictional = TestPeople.FictionalStaff();
            Assert.That(fictional.Ratings[0].ManManagement, Is.Not.EqualTo(AttributeScale.Neutral));
            Assert.That(fictional.Validate(), Is.Empty);
        }

        [Test]
        public void A_real_staff_members_attributes_are_estimated()
        {
            var staff = TestPacks.RealStaff();
            staff.Ratings[0].Provenance = null;
            AssertError(staff.Validate(), "un attribut de personne réelle est une estimation");
        }

        [Test]
        public void A_real_organization_state_is_sourced_or_estimated_on_its_own()
        {
            var club = TestPacks.RealOrganization();
            club.Snapshots[0].Provenance = null;
            AssertError(club.Validate(), "sans provenance propre Estimated ou Sourced");
            club.Snapshots[0].Provenance = new Provenance { Status = ProvenanceStatus.Unverified };
            AssertError(club.Validate(), "sans provenance propre Estimated ou Sourced");
            club.Snapshots[0].Provenance = Sourced();
            Assert.That(club.Validate(), Is.Empty);
        }

        [Test]
        public void The_dressing_room_climate_of_a_real_structure_needs_a_source()
        {
            var club = TestPacks.RealOrganization();
            club.Snapshots[0].Climate = TestWorld.DefaultClimate();
            AssertError(club.Validate(), "climat du vestiaire d'une structure réelle exige sa propre provenance Sourced");

            // La provenance de l'instantané ne suffit pas.
            club.Snapshots[0].Provenance = Sourced();
            AssertError(club.Validate(), "climat du vestiaire d'une structure réelle exige sa propre provenance Sourced");

            club.Snapshots[0].Climate.Provenance = Sourced();
            Assert.That(club.Validate(), Is.Empty);

            var fictional = TestWorld.Organization();
            Assert.That(fictional.Snapshots[0].Climate, Is.Not.Null);
            Assert.That(fictional.Validate(), Is.Empty);
        }

        [Test]
        public void A_contested_igl_authority_in_a_real_structure_needs_a_source()
        {
            var club = TestPacks.RealOrganization();
            club.Snapshots[0].Dna.IglAuthority = IglAuthority.Contested;
            AssertError(club.Validate(), "autorité d'IGL contestée exige la provenance propre Sourced de l'ADN");

            club.Snapshots[0].Provenance = Sourced();
            AssertError(club.Validate(), "autorité d'IGL contestée exige la provenance propre Sourced de l'ADN");

            club.Snapshots[0].Dna.Provenance = Sourced();
            Assert.That(club.Validate(), Is.Empty);

            var fictional = TestWorld.Organization();
            fictional.Snapshots[0].Dna.IglAuthority = IglAuthority.Contested;
            Assert.That(fictional.Validate(), Is.Empty);
        }

        [Test]
        public void An_organization_refuses_inconsistent_dates()
        {
            var club = TestWorld.Organization();
            club.DissolvedOn = new PartialDate(2014);
            var errors = club.Validate();
            AssertError(errors, "au plus tôt à la fondation");
            AssertError(errors, "après la dissolution");

            var early = TestWorld.Organization();
            early.Snapshots.Insert(0, TestWorld.Snapshot(new DateTime(2014, 12, 31)));
            AssertError(early.Validate(), "avant la fondation");

            var open = TestWorld.Organization();
            open.DissolvedOn = new PartialDate(2030);
            Assert.That(open.Validate(), Is.Empty);
            Assert.That(open.IsActiveAt(new DateTime(2029, 12, 31)), Is.True);
            Assert.That(open.IsActiveAt(new DateTime(2030, 1, 1)), Is.False);
        }

        [Test]
        public void An_organization_refuses_a_self_parent_and_unordered_snapshots()
        {
            var club = TestWorld.Organization();
            club.ParentOrganizationId = club.Id;
            club.Snapshots.Add(TestWorld.Snapshot(new DateTime(2015, 1, 1)));
            var errors = club.Validate();
            AssertError(errors, "structure mère");
            AssertError(errors, "non triés par date croissante ou en double");
        }

        [Test]
        public void A_dna_and_a_climate_refuse_unknown_values_duplicate_books_and_ratios_out_of_range()
        {
            var dna = new TeamDna { SystemRigidity = 1.5 };
            Assert.That(dna.Validate(), Has.Count.EqualTo(4));

            var climate = TestWorld.DefaultClimate();
            Assert.That(climate.Validate(), Is.Empty);
            climate.MapBooks.Add(new MapBook { MapId = "map-a", Maturity = 0.5 });
            climate.MapBooks.Add(new MapBook { MapId = "map-a", Maturity = 1.5 });
            climate.Morale = -0.1;
            var errors = climate.Validate();
            AssertError(errors, "livre tactique en double");
            AssertError(errors, "maturité du livre map-a hors de [0, 1]");
            AssertError(errors, "moral hors de [0, 1]");
        }

        [Test]
        public void A_mode_b_start_without_a_climate_copies_the_default_climate_of_the_caller()
        {
            var club = TestWorld.Organization();
            club.Snapshots[0].Climate = null;
            var fallback = TestWorld.DefaultClimate();
            var state = CareerFactory.CreateEstablished(TestWorld.Config(CareerMode.EstablishedTeam), club, TestWorld.Ecosystem(), fallback);
            Assert.That(state.Climate, Is.Not.SameAs(fallback));
            Assert.That(state.Climate.Cohesion, Is.EqualTo(fallback.Cohesion));
            Assert.That(state.Climate.InCrisis, Is.False);
            Assert.That(state.Climate.MapBooks, Is.Empty);
        }

        [Test]
        public void A_mode_b_start_requires_a_valid_default_climate()
        {
            var club = TestWorld.Organization();
            Assert.Throws<ArgumentNullException>(() => CareerFactory.CreateEstablished(TestWorld.Config(CareerMode.EstablishedTeam), club, TestWorld.Ecosystem(), null));
            var invalid = TestWorld.DefaultClimate();
            invalid.Morale = 2;
            Assert.Throws<InvalidOperationException>(() => CareerFactory.CreateEstablished(TestWorld.Config(CareerMode.EstablishedTeam), club, TestWorld.Ecosystem(), invalid));
        }

        [Test]
        public void A_mode_b_start_copies_the_climate_it_is_given()
        {
            var club = TestWorld.Organization();
            var state = CareerFactory.CreateEstablished(TestWorld.Config(CareerMode.EstablishedTeam), club, TestWorld.Ecosystem(), TestWorld.DefaultClimate());
            Assert.That(state.Climate.Cohesion, Is.EqualTo(0.75));
            Assert.That(state.Climate, Is.Not.SameAs(club.Snapshots[0].Climate));
        }

        [Test]
        public void A_technology_needs_a_date_or_a_chance_and_cannot_require_itself()
        {
            var tech = TestCompetitionAndMeta.Technology();
            Assert.That(tech.Validate(), Is.Empty);
            tech.IntroducedOn = null;
            tech.YearlyDiscoveryChance = null;
            AssertError(tech.Validate(), "ni date d'apparition historique ni chance de découverte");
            tech.YearlyDiscoveryChance = 1.2;
            AssertError(tech.Validate(), "chance de découverte annuelle hors de [0, 1]");
            tech.YearlyDiscoveryChance = 0.1;
            tech.Prerequisites.Add(tech.Id);
            AssertError(tech.Validate(), "se requiert elle-même");
        }

        [Test]
        public void A_technology_exists_only_under_rules_that_offer_its_mechanics()
        {
            var tech = TestCompetitionAndMeta.Technology();
            Assert.That(tech.IsPossibleUnder(new UtilityMechanics { MolotovAvailable = true }), Is.True);
            Assert.That(tech.IsPossibleUnder(new UtilityMechanics { MolotovAvailable = false }), Is.False);
            Assert.That(tech.IsPossibleUnder(null), Is.False);
            tech.RequiredMechanics.Clear();
            Assert.That(tech.IsPossibleUnder(null), Is.True);
        }

        [Test]
        public void World_parameters_refuse_an_inverted_frontier_duplicate_regions_and_a_year_out_of_range()
        {
            var world = TestWorld.WorldParams();
            world.SkillFrontier = new SkillFrontier { Average = 15, Ceiling = 12 };
            world.Year = 1998;
            world.Regions.Add(new RegionParams { RegionId = "europe" });
            var errors = world.Validate();
            AssertError(errors, "moyenne au-dessus du plafond");
            AssertError(errors, "année hors de [1999, 2200]");
            AssertError(errors, "région en double : europe");

            var valid = TestWorld.WorldParams();
            valid.Year = 1999;
            valid.SkillFrontier = new SkillFrontier { Average = 12, Ceiling = 12 };
            Assert.That(valid.Validate(), Is.Empty);
        }

        [TestCase("best-of", "BO4 non admis")]
        [TestCase("pool", "les montants par place")]
        [TestCase("stage-dates", "hors des dates du tournoi")]
        [TestCase("stranger", "résultat d'une équipe absente des participants")]
        [TestCase("both", "l'un ou l'autre")]
        [TestCase("venue", "lieu manquant ou Unknown")]
        [TestCase("advancing", "nombre d'équipes qualifiées invalide")]
        public void A_tournament_refuses_inconsistent_content(string defect, string expected)
        {
            var tournament = TestCompetitionAndMeta.Tournament();
            Assert.That(tournament.Validate(), Is.Empty);
            switch (defect)
            {
                case "best-of": tournament.Stages[0].BestOf = 4; break;
                case "pool": tournament.PrizePool = 100000; break;
                case "stage-dates": tournament.Stages[1].EndDate = new DateTime(2025, 3, 10); break;
                case "stranger": tournament.Results[0].OrganizationId = "club-inconnu"; break;
                case "both": tournament.Participants[0].OrganizationName = "Autre"; break;
                case "venue": tournament.Venue = Venue.Unknown; break;
                case "advancing": tournament.Stages[0].AdvancingCount = 16; break;
            }

            AssertError(tournament.Validate(), expected);
        }
    }
}
