using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EM.Data;
using EM.Data.Json;
using EM.Data.Migrations;
using EM.Data.Validation;
using EM.Sim.Core.Common;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;
using EM.Tests.Fixtures;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace EM.Tests.DataFiles
{
    /// <summary>
    /// Compléments de pack (ADR-040) : les blocs privés d'une entité réelle de Data/ vivent dans un pack Real et se
    /// fusionnent au chargement. Toutes les identités sont inventées ; aucun complément n'écrit dans Errors.
    /// </summary>
    public sealed class PackComplementTests
    {
        private const string PackId = "pack-reel";
        private const string PlayerId = "exemple-reel";
        private const string StaffId = "coach-reel-test";
        private const string OrgId = "equipe-reelle-test";
        private const string ClubId = "club-test";
        private const string PlayersFolder = "complements/players";
        private const string StaffFolder = "complements/staff";
        private const string TeamsFolder = "complements/teams";

        /// <summary>Monde public de test (Data/) et compléments d'un pack Real ; chaque test modifie ce qu'il veut avant l'écriture.</summary>
        private sealed class Scenario
        {
            public Player Player = BasePlayer();
            public StaffMember Staff = BaseStaff();
            public Organization Club = TestWorld.Organization();
            public Organization Org = BaseOrganization();
            public PlayerComplement PlayerComplement = FullPlayerComplement();
            public StaffComplement StaffComplement = FullStaffComplement();
            public OrganizationComplement OrganizationComplement = FullOrganizationComplement();
            public Action<TestRoot> Extra;
        }

        private static Provenance Sourced() => new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test, consultée le 2026-12-11" } };

        private static Provenance Estimated() => TestPeople.Estimated("Méthode de test.");

        private static Player BasePlayer()
        {
            var player = TestPeople.RealPlayer();
            player.Ratings.Clear();
            player.Details = null;
            player.Profile.Provenance = Sourced();
            return player;
        }

        private static StaffMember BaseStaff()
        {
            var staff = TestPacks.RealStaff();
            staff.Ratings.Clear();
            return staff;
        }

        private static Organization BaseOrganization()
        {
            var org = TestPacks.RealOrganization();
            org.Snapshots.Clear();
            return org;
        }

        private static ContractTerms Contract() => new ContractTerms
        {
            Status = ContractStatus.Professional,
            MonthlySalary = 8000,
            Expires = new PartialDate(2027),
            Provenance = Estimated(),
        };

        private static PlayerComplement FullPlayerComplement() => new PlayerComplement
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = PlayerId,
            GameModuleId = "cs",
            ExternalIds = new ExternalIds { Liquipedia = "Exemple_Reel" },
            Personality = new PersonalityProfile
            {
                Ambition = 14,
                Provenance = Sourced(),
                Evidence = { new TraitEvidence { Trait = PersonalityTrait.Ambition, Sources = { "Source de test" } } },
            },
            Temperament = new TemperamentProfile
            {
                Composure = 12,
                Provenance = Sourced(),
                Evidence = { new TraitEvidence { Trait = PersonalityTrait.Composure, Sources = { "Source de test" } } },
            },
            Ratings = { Rated(TestPeople.Ratings(new DateTime(2026, 1, 1))) },
            Details = new PlayerDetails { Occupation = Occupation.FullTimePlayer, Languages = { "fr" }, Provenance = Estimated() },
            Contracts = { new PlayerContractEntry { OrganizationId = ClubId, ValidFrom = new PartialDate(2021, 3, 2), Status = MembershipStatus.Active, Contract = Contract() } },

            // Le fichier est estimé et douteux : rien de cela ne doit se retrouver dans un bloc.
            Provenance = new Provenance { Status = ProvenanceStatus.Estimated, Notes = "Complément de test.", Uncertain = true },
        };

        private static PlayerRatings Rated(PlayerRatings ratings)
        {
            ratings.Provenance = Estimated();
            return ratings;
        }

        private static StaffComplement FullStaffComplement()
        {
            var ratings = TestPeople.StaffRatings(new DateTime(2026, 1, 1));
            ratings.ManManagement = AttributeScale.Neutral;
            ratings.Provenance = Estimated();
            return new StaffComplement
            {
                SchemaVersion = DataSchema.CurrentVersion,
                Id = StaffId,
                GameModuleId = "cs",
                Personality = new PersonalityProfile
                {
                    Discipline = 15,
                    Provenance = Sourced(),
                    Evidence = { new TraitEvidence { Trait = PersonalityTrait.Discipline, Sources = { "Source de test" } } },
                },
                Ratings = { ratings },
                Details = new StaffDetails { Languages = { "da" }, Provenance = Estimated() },
                Contracts = { new StaffContractEntry { OrganizationId = OrgId, Position = StaffPosition.Coach, ValidFrom = new PartialDate(2025), Contract = Contract() } },
                Provenance = Estimated(),
            };
        }

        private static OrganizationComplement FullOrganizationComplement()
        {
            var snapshot = TestWorld.Snapshot(new DateTime(2026, 1, 1));
            snapshot.Climate = null;
            snapshot.Provenance = Estimated();
            return new OrganizationComplement
            {
                SchemaVersion = DataSchema.CurrentVersion,
                Id = OrgId,
                GameModuleId = "cs",
                Snapshots = { snapshot },
                Provenance = Estimated(),
            };
        }

        private static void WriteScenario(TestRoot root, Scenario s)
        {
            root.WriteBase("world/ecosystems", TestWorld.Ecosystem());
            root.WriteBase("world/data-state", TestDataStates.State(new DateTime(2026, 1, 1)));
            root.WriteBase("teams", s.Club);
            root.WriteBase("teams", s.Org);
            root.WriteBase("players", s.Player);
            root.WriteBase("staff", s.Staff);
            root.WritePack(TestPacks.Manifest(PackId, PackKind.Real));
            if (s.PlayerComplement != null) root.WritePackEntity(PackId, PlayersFolder, s.PlayerComplement);
            if (s.StaffComplement != null) root.WritePackEntity(PackId, StaffFolder, s.StaffComplement);
            if (s.OrganizationComplement != null) root.WritePackEntity(PackId, TeamsFolder, s.OrganizationComplement);
            s.Extra?.Invoke(root);
        }

        private static GameDataCatalog Load(Action<Scenario> arrange = null, Action<GameDataCatalog, TestRoot> inspect = null)
        {
            var scenario = new Scenario();
            arrange?.Invoke(scenario);
            using (var root = TestRoot.Create())
            {
                WriteScenario(root, scenario);
                var catalog = GameDataCatalog.Load(root.Root, new[] { PackId });
                inspect?.Invoke(catalog, root);
                return catalog;
            }
        }

        private static Player PlayerOf(GameDataCatalog catalog) => catalog.Players.Find(p => p.Id == PlayerId);

        private static StaffMember StaffOf(GameDataCatalog catalog) => catalog.Staff.Find(p => p.Id == StaffId);

        private static Organization OrganizationOf(GameDataCatalog catalog) => catalog.Organizations.Find(p => p.Id == OrgId);

        private static void AssertIssue(GameDataCatalog catalog, string fragment) =>
            Assert.That(catalog.PackIssues.Exists(i => i.Contains(fragment)), Is.True, "attendu « " + fragment + " » dans PackIssues :\n" + string.Join("\n", catalog.PackIssues));

        private static void AssertNoErrors(GameDataCatalog catalog) =>
            Assert.That(catalog.Errors, Is.Empty, "un complément n'écrit jamais dans Errors :\n" + string.Join("\n", catalog.Errors));

        private static ComplementStats Stats(GameDataCatalog catalog)
        {
            Assert.That(catalog.ComplementReport, Has.Count.EqualTo(1));
            return catalog.ComplementReport[0];
        }

        // --- Fusion de chaque bloc ---

        [Test]
        public void The_base_world_without_complement_is_clean()
        {
            var catalog = Load(s => { s.PlayerComplement = null; s.StaffComplement = null; s.OrganizationComplement = null; });
            AssertNoErrors(catalog);
            Assert.That(catalog.PackIssues.FindAll(i => !i.Contains(" : doute : ")), Is.Empty, string.Join("\n", catalog.PackIssues));
        }

        [Test]
        public void Every_block_of_a_player_complement_is_merged_with_its_own_provenance()
        {
            var catalog = Load();
            AssertNoErrors(catalog);
            Assert.That(catalog.PackIssues.FindAll(i => !i.Contains(" : doute : ")), Is.Empty, string.Join("\n", catalog.PackIssues));
            var player = PlayerOf(catalog);
            Assert.That(player.Personality.Ambition, Is.EqualTo(14));
            Assert.That(player.Temperament.Composure, Is.EqualTo(12));
            Assert.That(player.Ratings, Has.Count.EqualTo(1));
            Assert.That(player.Details.Occupation, Is.EqualTo(Occupation.FullTimePlayer));
            Assert.That(player.Memberships[1].Contract.Status, Is.EqualTo(ContractStatus.Professional));
            Assert.That(player.Memberships[0].Contract, Is.Null);

            // La provenance du fichier (Estimated, douteuse) n'est jamais héritée : chaque bloc garde la sienne.
            Assert.That(player.Personality.Provenance.Status, Is.EqualTo(ProvenanceStatus.Sourced));
            Assert.That(player.Ratings[0].Provenance.Status, Is.EqualTo(ProvenanceStatus.Estimated));
            Assert.That(player.Details.Provenance.Uncertain, Is.False);
            Assert.That(player.Provenance.Status, Is.EqualTo(ProvenanceStatus.Sourced), "la provenance de la cible ne change pas");
            Assert.That(player.Validate(), Is.Empty);
        }

        [Test]
        public void Every_block_of_a_staff_complement_is_merged()
        {
            var catalog = Load();
            AssertNoErrors(catalog);
            var staff = StaffOf(catalog);
            Assert.That(staff.Personality.Discipline, Is.EqualTo(15));
            Assert.That(staff.Ratings, Has.Count.EqualTo(1));
            Assert.That(staff.Details.Languages, Is.EqualTo(new[] { "da" }));
            Assert.That(staff.Positions[0].Contract.MonthlySalary, Is.EqualTo(8000));
            Assert.That(staff.Validate(), Is.Empty);
        }

        [Test]
        public void The_snapshots_of_an_organization_complement_are_merged_and_counted()
        {
            var catalog = Load();
            AssertNoErrors(catalog);
            Assert.That(OrganizationOf(catalog).Snapshots, Has.Count.EqualTo(1));
            Assert.That(OrganizationOf(catalog).Snapshots[0].Provenance.Status, Is.EqualTo(ProvenanceStatus.Estimated));
            var stats = Stats(catalog);
            Assert.That(stats.PackId, Is.EqualTo(PackId));
            Assert.That(stats.Applied, Is.EqualTo(3));
            Assert.That(stats.Blocks, Is.EqualTo(5 + 4 + 1));
            Assert.That(stats.Discarded + stats.BlocksRefused + stats.Orphans, Is.EqualTo(0));
        }

        [Test]
        public void A_complement_file_has_no_origin_and_no_flaws_key()
        {
            var text = DataJsonWriter.Serialize(FullPlayerComplement());
            Assert.That(text, Does.Not.Contain("\"origin\""));
            Assert.That(text, Does.Not.Contain("\"flaws\""));
        }

        // --- Cible ---

        [Test]
        public void A_complement_with_the_wrong_file_name_is_discarded()
        {
            var catalog = Load(s =>
            {
                var misnamed = s.PlayerComplement;
                s.PlayerComplement = null;
                s.Extra = root => root.Write(Path.Combine(root.Packs, PackId, "complements", "players", "autre-nom.json"), DataJsonWriter.Serialize(misnamed));
            });
            AssertIssue(catalog, "complément joueur autre-nom : le fichier ne porte pas le nom de l'identifiant");
            AssertIssue(catalog, "complément écarté");
            Assert.That(PlayerOf(catalog).Personality, Is.Null);
            AssertNoErrors(catalog);
        }

        [Test]
        public void An_absent_target_is_reported_and_counted_as_lost()
        {
            var catalog = Load(s =>
            {
                var lost = s.PlayerComplement;
                lost.Id = "joueur-disparu";
                lost.ExternalIds = null;
                s.PlayerComplement = null;
                s.Extra = root => root.WritePackEntity(PackId, PlayersFolder, lost);
            });
            AssertIssue(catalog, "complément joueur joueur-disparu : cible absente de Data/ ; complément écarté");
            Assert.That(Stats(catalog).Orphans, Is.EqualTo(1));
            Assert.That(catalog.ComplementOrphanCount, Is.EqualTo(1));
            Assert.That(PlayerOf(catalog).Personality, Is.Null);
            AssertNoErrors(catalog);
        }

        [Test]
        public void A_renamed_target_is_found_through_its_external_id_without_automatic_application()
        {
            var catalog = Load(s =>
            {
                var renamed = s.PlayerComplement;
                renamed.Id = "ancien-identifiant";
                s.PlayerComplement = null;
                s.Extra = root => root.WritePackEntity(PackId, PlayersFolder, renamed);
            });
            AssertIssue(catalog, "complément joueur ancien-identifiant : cible renommée en " + PlayerId + " (aucune application automatique)");
            Assert.That(PlayerOf(catalog).Personality, Is.Null, "aucune application automatique");
            Assert.That(Stats(catalog).Orphans, Is.EqualTo(1));
        }

        [Test]
        public void A_target_that_is_only_a_card_of_the_pack_is_absent_from_data()
        {
            var catalog = Load(s =>
            {
                var card = TestPeople.RealPlayer();
                card.Id = "joueur-du-pack";
                card.ExternalIds = new ExternalIds { Liquipedia = "Joueur_Du_Pack" };
                var complement = FullPlayerComplement();
                complement.Id = "joueur-du-pack";
                complement.ExternalIds = new ExternalIds { Liquipedia = "Joueur_Du_Pack" };
                complement.Contracts.Clear();
                s.Extra = root =>
                {
                    root.WritePackEntity(PackId, "players", card);
                    root.WritePackEntity(PackId, PlayersFolder, complement);
                };
            });
            AssertIssue(catalog, "complément joueur joueur-du-pack : cible absente de Data/");
            Assert.That(catalog.Players.Find(p => p.Id == "joueur-du-pack").Personality, Is.Null);
        }

        [Test]
        public void A_fictional_target_is_refused()
        {
            var catalog = Load(s =>
            {
                var fictional = TestPeople.FictionalPlayer();
                var complement = FullPlayerComplement();
                complement.Id = fictional.Id;
                complement.ExternalIds = null;
                complement.Contracts.Clear();
                s.Extra = root =>
                {
                    root.WriteBase("players", fictional);
                    root.WritePackEntity(PackId, PlayersFolder, complement);
                };
            });
            AssertIssue(catalog, "complément joueur joueur-test : cible fictive");
            AssertNoErrors(catalog);
        }

        [Test]
        public void A_target_of_another_type_is_refused()
        {
            var catalog = Load(s =>
            {
                var staffCalledLikeAPlayer = s.StaffComplement;
                staffCalledLikeAPlayer.Id = PlayerId;
                s.StaffComplement = null;
                s.Extra = root => root.WritePackEntity(PackId, StaffFolder, staffCalledLikeAPlayer);
            });
            AssertIssue(catalog, "complément staff " + PlayerId + " : cible d'un autre type que ce complément");
            Assert.That(Stats(catalog).Orphans, Is.EqualTo(0));
        }

        [Test]
        public void A_target_in_error_in_data_is_left_alone()
        {
            var catalog = Load(s =>
            {
                s.Player.Personality = new PersonalityProfile { Ambition = 14, Provenance = Sourced(), Evidence = { new TraitEvidence { Trait = PersonalityTrait.Ambition, Sources = { "Source de test" } } } };
                s.PlayerComplement.Personality = null;
            });
            Assert.That(catalog.Errors, Has.Some.Contains("personnalité interdite dans Data/"));
            AssertIssue(catalog, "complément joueur " + PlayerId + " : cible en erreur dans Data/");
            Assert.That(PlayerOf(catalog).Ratings, Is.Empty, "aucun bloc du complément n'est ajouté à une cible déjà fautive");
        }

        [Test]
        public void A_complement_of_the_wrong_game_or_with_another_external_id_is_refused()
        {
            var game = Load(s => s.PlayerComplement.GameModuleId = "autre-jeu");
            AssertIssue(game, "jeu différent de celui de la cible");
            var page = Load(s => s.PlayerComplement.ExternalIds = new ExternalIds { Liquipedia = "Autre_Page" });
            AssertIssue(page, "identifiant externe différent de celui de la cible");
            Assert.That(PlayerOf(page).Personality, Is.Null);
        }

        [Test]
        public void A_real_card_with_the_same_id_as_an_entity_of_data_stays_a_discarded_duplicate_that_points_to_the_complement()
        {
            var catalog = Load(s => s.Extra = root => root.WritePackEntity(PackId, "players", TestPeople.RealPlayer()));
            AssertIssue(catalog, "joueur " + PlayerId + " : identifiant déjà pris (jeu de base) ; fiche écartée ; pour rattacher des blocs privés à une entité de Data/, utiliser un complément");
            Assert.That(catalog.PackOf<Player>(PlayerId), Is.Null);
            Assert.That(PlayerOf(catalog).Personality, Is.Not.Null, "le complément s'applique malgré le doublon");
        }

        // --- Provenance jamais héritée, bloc par bloc ---

        [Test]
        public void A_block_without_its_own_provenance_is_refused_and_the_other_blocks_stay()
        {
            var cases = new Dictionary<string, Action<Scenario>>
            {
                ["ratings"] = s => s.PlayerComplement.Ratings[0].Provenance = null,
                ["personality"] = s => s.PlayerComplement.Personality.Provenance = null,
                ["temperament"] = s => s.PlayerComplement.Temperament.Provenance = null,
                ["details"] = s => s.PlayerComplement.Details.Provenance = null,
            };
            foreach (var pair in cases)
            {
                var catalog = Load(pair.Value);
                AssertIssue(catalog, "complément joueur " + PlayerId + " : " + pair.Key + " : provenance propre manquante (jamais héritée de celle du fichier) ; bloc écarté");
                AssertNoErrors(catalog);
                var player = PlayerOf(catalog);
                int merged = (player.Ratings.Count > 0 ? 1 : 0) + (player.Personality != null ? 1 : 0) + (player.Temperament != null ? 1 : 0) + (player.Details != null ? 1 : 0) + (player.Memberships[1].Contract != null ? 1 : 0);
                Assert.That(merged, Is.EqualTo(4), pair.Key);
                Assert.That(Stats(catalog).BlocksRefused, Is.EqualTo(1), pair.Key);
                Assert.That(Stats(catalog).Applied, Is.EqualTo(3), pair.Key);
            }
        }

        [Test]
        public void A_contract_or_a_snapshot_without_its_own_provenance_is_refused()
        {
            var contract = Load(s => s.PlayerComplement.Contracts[0].Contract.Provenance = null);
            AssertIssue(contract, "contrat n°1 : provenance propre manquante");
            Assert.That(PlayerOf(contract).Memberships[1].Contract, Is.Null);
            var snapshots = Load(s => s.OrganizationComplement.Snapshots[0].Provenance = null);
            AssertIssue(snapshots, "snapshots : provenance propre manquante");
            Assert.That(OrganizationOf(snapshots).Snapshots, Is.Empty);
            var staff = Load(s => s.StaffComplement.Ratings[0].Provenance = null);
            AssertIssue(staff, "complément staff " + StaffId + " : ratings : provenance propre manquante");
            AssertNoErrors(staff);
        }

        // --- Contrats ---

        [Test]
        public void A_contract_with_no_matching_membership_is_refused_and_counted_as_lost()
        {
            var catalog = Load(s => s.PlayerComplement.Contracts[0].OrganizationId = OrgId);
            AssertIssue(catalog, "contrat n°1 : aucune appartenance ne correspond (structure, début à précision égale, statut) ; contrat écarté");
            Assert.That(Stats(catalog).Orphans, Is.EqualTo(1));
            Assert.That(PlayerOf(catalog).Personality, Is.Not.Null, "les autres blocs restent");
            Assert.That(PlayerOf(catalog).Memberships[1].Contract, Is.Null);
        }

        [Test]
        public void A_contract_whose_start_date_is_less_precise_does_not_match()
        {
            var month = Load(s => s.PlayerComplement.Contracts[0].ValidFrom = new PartialDate(2021, 3));
            AssertIssue(month, "contrat n°1 : aucune appartenance ne correspond");
            Assert.That(PlayerOf(month).Memberships[1].Contract, Is.Null);
            var year = Load(s => s.PlayerComplement.Contracts[0].ValidFrom = new PartialDate(2021));
            AssertIssue(year, "contrat n°1 : aucune appartenance ne correspond");
        }

        [Test]
        public void An_ambiguous_contract_is_refused_until_the_status_tells_the_memberships_apart()
        {
            void AddBench(Scenario s) => s.Player.Memberships.Add(new PlayerMembership { OrganizationId = ClubId, ValidFrom = new PartialDate(2021, 3, 2), Status = MembershipStatus.Benched });

            var ambiguous = Load(s =>
            {
                AddBench(s);
                s.PlayerComplement.Contracts[0].Status = null;
            });
            AssertIssue(ambiguous, "contrat n°1 : plusieurs appartenances correspondent (préciser le statut) ; contrat écarté");
            Assert.That(PlayerOf(ambiguous).Memberships.Exists(m => m.Contract != null), Is.False);

            var precise = Load(s =>
            {
                AddBench(s);
                s.PlayerComplement.Contracts[0].Status = MembershipStatus.Benched;
            });
            AssertNoErrors(precise);
            Assert.That(precise.PackIssues.FindAll(i => !i.Contains(" : doute : ")), Is.Empty);
            Assert.That(PlayerOf(precise).Memberships[2].Contract, Is.Not.Null);
            Assert.That(PlayerOf(precise).Memberships[1].Contract, Is.Null);
        }

        [Test]
        public void A_contract_on_a_membership_outside_the_simulated_world_has_no_object()
        {
            var catalog = Load(s => s.PlayerComplement.Contracts[0] = new PlayerContractEntry
            {
                OrganizationName = "Ancienne équipe hors du monde",
                ValidFrom = new PartialDate(2019),
                Contract = Contract(),
            });
            AssertIssue(catalog, "contrat n°1 : appartenance hors du monde simulé : un contrat y est sans objet ; contrat écarté");
            Assert.That(Stats(catalog).Orphans, Is.EqualTo(0), "sans objet, pas perdu");
            Assert.That(catalog.ComplementOrphanCount, Is.EqualTo(0));
        }

        [Test]
        public void A_contract_that_expires_before_the_membership_starts_is_refused()
        {
            var catalog = Load(s => s.PlayerComplement.Contracts[0].Contract.Expires = new PartialDate(2020));
            AssertIssue(catalog, "contrat n°1 : fin de contrat antérieure au début de l'appartenance");
            Assert.That(PlayerOf(catalog).Memberships[1].Contract, Is.Null);

            // Une fin qui peut tomber après le début n'est pas certainement antérieure : « 2021 » couvre le 2021-03-02.
            var possible = Load(s => s.PlayerComplement.Contracts[0].Contract.Expires = new PartialDate(2021));
            Assert.That(PlayerOf(possible).Memberships[1].Contract, Is.Not.Null);
        }

        [Test]
        public void A_second_contract_on_the_same_membership_is_refused()
        {
            var catalog = Load(s => s.PlayerComplement.Contracts.Add(new PlayerContractEntry { OrganizationId = ClubId, ValidFrom = new PartialDate(2021, 3, 2), Contract = Contract() }));
            AssertIssue(catalog, "contrat n°2 : l'appartenance porte déjà un contrat ; contrat écarté");
            Assert.That(PlayerOf(catalog).Memberships[1].Contract, Is.Not.Null);
            Assert.That(Stats(catalog).BlocksRefused, Is.EqualTo(1));
        }

        [Test]
        public void Two_posts_of_the_same_structure_and_start_take_their_contracts_by_position()
        {
            var catalog = Load(s =>
            {
                s.Staff.Positions.Add(new StaffAssignment { OrganizationId = OrgId, Position = StaffPosition.Manager, ValidFrom = new PartialDate(2025) });
                s.StaffComplement.Contracts.Add(new StaffContractEntry { OrganizationId = OrgId, Position = StaffPosition.Manager, ValidFrom = new PartialDate(2025), Contract = Contract() });
            });
            AssertNoErrors(catalog);
            Assert.That(StaffOf(catalog).Positions.TrueForAll(p => p.Contract != null), Is.True);
            Assert.That(Stats(catalog).BlocksRefused, Is.EqualTo(0));
        }

        [Test]
        public void A_double_post_of_the_same_position_makes_the_staff_contract_ambiguous()
        {
            var catalog = Load(s => s.Staff.Positions.Add(new StaffAssignment { OrganizationId = OrgId, Position = StaffPosition.Coach, ValidFrom = new PartialDate(2025), ValidUntil = new PartialDate(2026) }));
            AssertIssue(catalog, "complément staff " + StaffId + " : contrat n°1 : plusieurs postes correspondent (même structure, même poste, même début) ; contrat écarté");
            Assert.That(StaffOf(catalog).Positions.Exists(p => p.Contract != null), Is.False);
            Assert.That(StaffOf(catalog).Personality, Is.Not.Null, "les autres blocs restent");
        }

        [Test]
        public void A_staff_contract_without_a_matching_post_or_outside_the_world_is_refused()
        {
            var wrongPosition = Load(s => s.StaffComplement.Contracts[0].Position = StaffPosition.Analyst);
            AssertIssue(wrongPosition, "contrat n°1 : aucun poste ne correspond");
            Assert.That(Stats(wrongPosition).Orphans, Is.EqualTo(1));
            var outside = Load(s => s.StaffComplement.Contracts[0] = new StaffContractEntry { OrganizationName = "Hors monde", Position = StaffPosition.Coach, ValidFrom = new PartialDate(2025), Contract = Contract() });
            AssertIssue(outside, "contrat n°1 : poste hors du monde simulé : un contrat y est sans objet");
            var lessPrecise = Load(s => s.StaffComplement.Contracts[0].ValidFrom = new PartialDate(2025, 1));
            AssertIssue(lessPrecise, "contrat n°1 : aucun poste ne correspond");
        }

        // --- Validation après fusion, annulation, routage ---

        [Test]
        public void An_invalid_merged_target_cancels_every_block_of_the_complement()
        {
            // Une personnalité sans preuve : seul Validate() de la cible fusionnée le voit.
            var catalog = Load(s => s.PlayerComplement.Personality.Evidence.Clear());
            AssertIssue(catalog, "complément joueur " + PlayerId + " : personnalité : ambition sans preuve");
            AssertIssue(catalog, "la cible fusionnée est invalide, tous les blocs sont annulés ; complément écarté");
            var player = PlayerOf(catalog);
            Assert.That(player.Personality, Is.Null);
            Assert.That(player.Temperament, Is.Null);
            Assert.That(player.Ratings, Is.Empty);
            Assert.That(player.Details, Is.Null);
            Assert.That(player.Memberships[1].Contract, Is.Null);
            Assert.That(Stats(catalog).Discarded, Is.EqualTo(1));
            Assert.That(Stats(catalog).Applied, Is.EqualTo(2), "le staff et la structure sont fusionnés");
            AssertNoErrors(catalog);
            Assert.That(ComplementGuard.IsComplemented(player), Is.False, "une cible annulée n'est pas marquée");
        }

        [Test]
        public void A_snapshot_outside_the_ecosystem_goes_to_pack_issues_and_never_to_errors()
        {
            var catalog = Load(s => s.OrganizationComplement.Snapshots[0].CircuitId = "circuit-absent");
            AssertIssue(catalog, "complément structure " + OrgId + " : instantané du 2026-01-01 : circuit circuit-absent absent de l'écosystème test-eco");
            AssertIssue(catalog, "complément écarté");
            AssertNoErrors(catalog);
            Assert.That(OrganizationOf(catalog).Snapshots, Is.Empty);
        }

        [Test]
        public void A_snapshot_older_than_the_foundation_is_refused_by_the_merged_target()
        {
            var catalog = Load(s => s.OrganizationComplement.Snapshots[0].AsOf = new DateTime(2010, 1, 1));
            AssertIssue(catalog, "instantané du 2010-01-01 : avant la fondation");
            AssertNoErrors(catalog);
            Assert.That(OrganizationOf(catalog).Snapshots, Is.Empty);
        }

        [Test]
        public void A_ratings_block_that_is_not_an_estimate_is_refused_after_the_merge()
        {
            var catalog = Load(s => s.PlayerComplement.Ratings[0].Provenance = Sourced());
            AssertIssue(catalog, "un attribut de joueur réel est une estimation");
            Assert.That(PlayerOf(catalog).Ratings, Is.Empty);
            AssertNoErrors(catalog);
        }

        [Test]
        public void The_messages_of_a_refused_complement_carry_no_private_value()
        {
            var catalog = Load(s =>
            {
                s.PlayerComplement.Ratings[0].Technical.Aim = 99.5;
                s.PlayerComplement.Details.Languages.Add("Zq1");
            });
            AssertIssue(catalog, "visée hors de [1, 20]");
            AssertIssue(catalog, "détails : langues : code invalide");
            var all = string.Join("\n", catalog.PackIssues);
            Assert.That(all, Does.Not.Contain("99.5"));
            Assert.That(all, Does.Not.Contain("Zq1"));
        }

        // --- Lecture stricte et dossiers ---

        private static void WriteRaw(TestRoot root, string folder, string id, Action<JObject> change)
        {
            var json = JsonDataLoader.ParseObject(DataJsonWriter.Serialize(FullPlayerComplement()), "test");
            change(json);
            root.Write(Path.Combine(root.Packs, PackId, folder.Replace('/', Path.DirectorySeparatorChar), id + ".json"), DataJsonWriter.Format(json));
        }

        [Test]
        public void A_complement_cannot_carry_flaws()
        {
            var catalog = Load(s => s.Extra = root => WriteRaw(root, PlayersFolder, PlayerId, json => json["flaws"] = new JArray("TiltProne")));
            AssertIssue(catalog, "complément joueur " + PlayerId + " : fichier illisible (");
            Assert.That(PlayerOf(catalog).Flaws, Is.Empty);
            Assert.That(PlayerOf(catalog).Personality, Is.Null);
            Assert.That(Stats(catalog).Discarded, Is.EqualTo(1));
        }

        [Test]
        public void An_unreadable_complement_names_no_value_of_the_file()
        {
            var catalog = Load(s => s.Extra = root => WriteRaw(root, PlayersFolder, PlayerId, json => json["personality"]["ambition"] = "ValeurSecrete"));
            AssertIssue(catalog, "complément joueur " + PlayerId + " : fichier illisible (");
            Assert.That(string.Join("\n", catalog.PackIssues), Does.Not.Contain("ValeurSecrete"));
        }

        [Test]
        public void A_complement_of_another_schema_version_or_with_a_missing_field_is_unreadable()
        {
            var version = Load(s => s.Extra = root => WriteRaw(root, PlayersFolder, PlayerId, json => json["schemaVersion"] = 0));
            AssertIssue(version, "fichier illisible");
            var missing = Load(s => s.Extra = root => WriteRaw(root, PlayersFolder, PlayerId, json => ((JObject)json["contracts"][0]).Remove("validFrom")));
            AssertIssue(missing, "fichier illisible");
            var module = Load(s => s.PlayerComplement.GameModuleId = null);
            AssertIssue(module, "jeu manquant");
        }

        [Test]
        public void The_complements_folder_is_admitted_in_a_real_pack_only()
        {
            var scenario = new Scenario();
            using (var root = TestRoot.Create())
            {
                WriteScenario(root, scenario);
                root.WritePack(TestPacks.Manifest("pack-perso", PackKind.Custom));
                root.WritePack(TestPacks.Manifest("pack-noms", PackKind.Names));
                foreach (var pack in new[] { "pack-perso", "pack-noms" })
                {
                    root.WritePackEntity(pack, PlayersFolder, FullPlayerComplement());
                }

                var custom = GameDataCatalog.Load(root.Root, new[] { "pack-perso" });
                AssertIssue(custom, "pack pack-perso : dossier complements écarté : un complément n'est admis que dans un pack Real");
                Assert.That(PlayerOf(custom).Personality, Is.Null);
                Assert.That(custom.ComplementReport, Is.Empty);
                var names = GameDataCatalog.Load(root.Root, new[] { "pack-noms" });
                AssertIssue(names, "pack pack-noms : dossier complements écarté");
            }
        }

        [Test]
        public void An_unknown_subfolder_and_a_json_outside_a_read_folder_are_reported()
        {
            var catalog = Load(s => s.Extra = root =>
            {
                root.Write(Path.Combine(root.Packs, PackId, "complements", "tournaments", "tournoi.json"), "{}\n");
                root.Write(Path.Combine(root.Packs, PackId, "complements", "isole.json"), "{}\n");
                root.Write(Path.Combine(root.Packs, PackId, "egare.json"), "{}\n");
            });
            AssertIssue(catalog, "complements/ : dossier inconnu ignoré : tournaments");
            AssertIssue(catalog, "complements/ : fichier hors d'un dossier lu, ignoré : isole.json");
            AssertIssue(catalog, "fichier hors d'un dossier lu, ignoré : egare.json");
            Assert.That(PlayerOf(catalog).Personality, Is.Not.Null, "le reste du pack se charge");
        }

        [Test]
        public void Loading_twice_gives_the_same_result()
        {
            var first = Load();
            var second = Load();
            Assert.That(second.PackIssues, Is.EqualTo(first.PackIssues));
            Assert.That(PlayerOf(second).Ratings, Has.Count.EqualTo(1), "la fusion ne s'applique qu'une fois par chargement");
        }

        // --- Garde à l'écriture ---

        [Test]
        public void An_entity_that_received_a_complement_is_never_serialized()
        {
            var catalog = Load();
            Assert.That(ComplementGuard.IsComplemented(PlayerOf(catalog)), Is.True);
            Assert.That(ComplementGuard.IsComplemented(StaffOf(catalog)), Is.True);
            Assert.That(ComplementGuard.IsComplemented(OrganizationOf(catalog)), Is.True);
            Assert.Throws<InvalidOperationException>(() => DataJsonWriter.Serialize(PlayerOf(catalog)));
            Assert.Throws<InvalidOperationException>(() => DataJsonWriter.Serialize(StaffOf(catalog)));
            Assert.Throws<InvalidOperationException>(() => DataJsonWriter.Serialize(OrganizationOf(catalog)));
            Assert.That(ComplementGuard.IsComplemented(catalog.Organizations.Find(o => o.Id == ClubId)), Is.False);
            Assert.That(ComplementGuard.IsComplemented(null), Is.False);
        }

        [Test]
        public void Writing_to_data_applies_every_check_of_the_loader()
        {
            using (var root = TestRoot.Create())
            {
                var fictional = TestPeople.FictionalPlayer();
                string path = DataJsonWriter.WriteEntity(root.Root, fictional);
                Assert.That(path, Is.EqualTo(Path.Combine(root.Data, "players", "joueur-test.json")));
                Assert.That(JsonDataLoader.LoadFile<Player>(path).Id, Is.EqualTo("joueur-test"));

                var real = BasePlayer();
                real.Id = "reel-propre";
                Assert.That(File.Exists(DataJsonWriter.WriteEntity(root.Root, real)), Is.True);

                var withPersonality = BasePlayer();
                withPersonality.Id = "reel-prive";
                withPersonality.Personality = FullPlayerComplement().Personality;
                var refused = Assert.Throws<InvalidDataException>(() => DataJsonWriter.WriteEntity(root.Root, withPersonality));
                StringAssert.Contains("personnalité interdite dans Data/", refused.Message);
                Assert.That(File.Exists(Path.Combine(root.Data, "players", "reel-prive.json")), Is.False);

                Assert.Throws<InvalidDataException>(() => DataJsonWriter.WriteEntity(root.Root, TestPeople.CustomPlayer()), "une entité Custom n'a pas sa place dans Data/");
                var invalid = TestPeople.FictionalPlayer();
                invalid.Identity = null;
                Assert.Throws<InvalidDataException>(() => DataJsonWriter.WriteEntity(root.Root, invalid));
                var badId = TestPeople.FictionalPlayer();
                badId.Id = "Mauvais Id";
                Assert.Throws<InvalidDataException>(() => DataJsonWriter.WriteEntity(root.Root, badId));
                var withExternal = TestPeople.FictionalPlayer();
                withExternal.ExternalIds = new ExternalIds { Liquipedia = "Page_Inventee" };
                Assert.Throws<InvalidDataException>(() => DataJsonWriter.WriteEntity(root.Root, withExternal));
                Assert.Throws<ArgumentException>(() => DataJsonWriter.WriteEntity(root.Root, FullPlayerComplement()), "un complément n'a pas de dossier dans Data/");
                Assert.Throws<ArgumentNullException>(() => DataJsonWriter.WriteEntity(root.Root, null));
            }
        }

        [Test]
        public void A_complemented_real_entity_is_refused_by_the_write_even_through_the_checks()
        {
            var catalog = Load(null, (c, root) =>
            {
                Assert.Throws<InvalidDataException>(() => DataJsonWriter.WriteEntity(root.Root, PlayerOf(c)));
                Assert.Throws<InvalidDataException>(() => DataJsonWriter.WriteEntity(root.Root, OrganizationOf(c)));
            });
            AssertNoErrors(catalog);
        }

        // --- Routage d'une erreur de Data/ (relecture du 2026-12-11) ---

        [Test]
        public void A_missing_region_of_a_complemented_organization_stays_an_error_of_data()
        {
            var catalog = Load(s => s.Org.RegionId = "region-absente");
            Assert.That(catalog.Errors.Exists(e => e.Contains("région region-absente absente des écosystèmes")), Is.True, string.Join("\n", catalog.Errors));
            Assert.That(catalog.PackIssues.Exists(i => i.Contains("région region-absente")), Is.False, string.Join("\n", catalog.PackIssues));
        }

        // --- Précision des dates (ADR-040 : début à précision égale) ---

        [Test]
        public void A_contract_start_with_the_same_first_day_but_another_precision_does_not_match()
        {
            var monthMembership = Load(s =>
            {
                s.Player.Memberships[1].ValidFrom = new PartialDate(2021, 3);
                s.PlayerComplement.Contracts[0].ValidFrom = new PartialDate(2021, 3, 1);
            });
            AssertIssue(monthMembership, "contrat n°1 : aucune appartenance ne correspond");
            Assert.That(PlayerOf(monthMembership).Memberships[1].Contract, Is.Null);

            var yearMembership = Load(s =>
            {
                s.Player.Memberships[1].ValidFrom = new PartialDate(2021);
                s.PlayerComplement.Contracts[0].ValidFrom = new PartialDate(2021, 1);
            });
            AssertIssue(yearMembership, "contrat n°1 : aucune appartenance ne correspond");
            Assert.That(PlayerOf(yearMembership).Memberships[1].Contract, Is.Null);

            var same = Load(s =>
            {
                s.Player.Memberships[1].ValidFrom = new PartialDate(2021, 3);
                s.PlayerComplement.Contracts[0].ValidFrom = new PartialDate(2021, 3);
            });
            Assert.That(PlayerOf(same).Memberships[1].Contract, Is.Not.Null);
        }

        // --- Confidentialité d'un fichier illisible : valeurs que citent les convertisseurs du chargeur ---

        [Test]
        public void An_unreadable_complement_never_quotes_a_value_read_by_a_converter()
        {
            var occupation = Load(s => s.Extra = root => WriteRaw(root, PlayersFolder, PlayerId, json => json["details"]["occupation"] = "EmploiSecret"));
            AssertIssue(occupation, "complément joueur " + PlayerId + " : fichier illisible (");
            Assert.That(string.Join("\n", occupation.PackIssues), Does.Not.Contain("EmploiSecret"));
            var date = Load(s => s.Extra = root => WriteRaw(root, PlayersFolder, PlayerId, json => json["contracts"][0]["contract"]["expires"] = "2019-13-45"));
            AssertIssue(date, "complément joueur " + PlayerId + " : fichier illisible (");
            Assert.That(string.Join("\n", date.PackIssues), Does.Not.Contain("2019-13-45"));
        }

        // --- Moitié staff de la fusion ---

        [Test]
        public void A_staff_block_without_its_own_provenance_is_refused_and_the_others_stay()
        {
            var cases = new Dictionary<string, Action<Scenario>>
            {
                ["details"] = s => s.StaffComplement.Details.Provenance = null,
                ["personality"] = s => s.StaffComplement.Personality.Provenance = null,
                ["ratings"] = s => s.StaffComplement.Ratings[0].Provenance = null,
            };
            foreach (var pair in cases)
            {
                var catalog = Load(pair.Value);
                AssertIssue(catalog, "complément staff " + StaffId + " : " + pair.Key + " : provenance propre manquante");
                AssertNoErrors(catalog);
                var staff = StaffOf(catalog);
                int merged = (staff.Ratings.Count > 0 ? 1 : 0) + (staff.Personality != null ? 1 : 0) + (staff.Details != null ? 1 : 0) + (staff.Positions[0].Contract != null ? 1 : 0);
                Assert.That(merged, Is.EqualTo(3), pair.Key);
                Assert.That(ComplementGuard.IsComplemented(staff), Is.True, pair.Key);
            }
        }

        [Test]
        public void A_staff_contract_is_refused_without_its_own_provenance_for_another_structure_twice_or_expired()
        {
            var noProvenance = Load(s => s.StaffComplement.Contracts[0].Contract.Provenance = null);
            AssertIssue(noProvenance, "complément staff " + StaffId + " : contrat n°1 : provenance propre manquante");
            Assert.That(StaffOf(noProvenance).Positions[0].Contract, Is.Null);

            var otherStructure = Load(s => s.StaffComplement.Contracts[0].OrganizationId = ClubId);
            AssertIssue(otherStructure, "complément staff " + StaffId + " : contrat n°1 : aucun poste ne correspond");
            Assert.That(StaffOf(otherStructure).Positions[0].Contract, Is.Null);

            var twice = Load(s => s.StaffComplement.Contracts.Add(new StaffContractEntry { OrganizationId = OrgId, Position = StaffPosition.Coach, ValidFrom = new PartialDate(2025), Contract = Contract() }));
            AssertIssue(twice, "complément staff " + StaffId + " : contrat n°2 : le poste porte déjà un contrat");
            Assert.That(StaffOf(twice).Positions[0].Contract, Is.Not.Null);

            var expired = Load(s => s.StaffComplement.Contracts[0].Contract.Expires = new PartialDate(2024));
            AssertIssue(expired, "complément staff " + StaffId + " : contrat n°1 : fin de contrat antérieure au début du poste");
            Assert.That(StaffOf(expired).Positions[0].Contract, Is.Null);
        }

        [Test]
        public void An_invalid_merged_staff_target_cancels_every_block_of_its_complement()
        {
            var catalog = Load(s => s.StaffComplement.Personality.Evidence.Clear());
            AssertIssue(catalog, "complément staff " + StaffId + " : la cible fusionnée est invalide, tous les blocs sont annulés");
            var staff = StaffOf(catalog);
            Assert.That(staff.Personality, Is.Null);
            Assert.That(staff.Ratings, Is.Empty);
            Assert.That(staff.Details, Is.Null);
            Assert.That(staff.Positions.Exists(p => p.Contract != null), Is.False);
            Assert.That(ComplementGuard.IsComplemented(staff), Is.False);
            AssertNoErrors(catalog);
        }

        [Test]
        public void A_complement_whose_blocks_are_all_refused_marks_nothing_and_counts_nothing()
        {
            var catalog = Load(s =>
            {
                s.PlayerComplement.Ratings[0].Provenance = null;
                s.PlayerComplement.Personality.Provenance = null;
                s.PlayerComplement.Temperament.Provenance = null;
                s.PlayerComplement.Details.Provenance = null;
                s.PlayerComplement.Contracts.Clear();
            });
            AssertIssue(catalog, "complément joueur " + PlayerId + " : aucun bloc fusionné ; complément écarté");
            Assert.That(ComplementGuard.IsComplemented(PlayerOf(catalog)), Is.False);
            Assert.That(Stats(catalog).Applied, Is.EqualTo(2), "le staff et la structure seulement");
            Assert.That(Stats(catalog).Discarded, Is.EqualTo(1));
        }

        // --- Dossiers : sous-dossiers et casse ---

        [Test]
        public void A_json_in_a_subfolder_of_a_read_complement_folder_is_reported()
        {
            var catalog = Load(s => s.Extra = root => root.Write(Path.Combine(root.Packs, PackId, "complements", "teams", "archive", "x.json"), "{}\n"));
            AssertIssue(catalog, "complements/teams/ : dossier inconnu ignoré : archive");
        }

        [Test]
        public void A_complements_folder_with_another_case_is_reported_and_not_merged()
        {
            var catalog = Load(s => s.Extra = root =>
            {
                string packDir = Path.Combine(root.Packs, PackId);
                Directory.Move(Path.Combine(packDir, "complements"), Path.Combine(packDir, "tmp-complements"));
                Directory.Move(Path.Combine(packDir, "tmp-complements"), Path.Combine(packDir, "Complements"));
            });
            AssertIssue(catalog, "dossier inconnu ignoré : Complements");
            Assert.That(PlayerOf(catalog).Personality, Is.Null, "ce qui est annoncé ignoré ne se fusionne pas");
        }

        // --- Garde d'écriture sur une liste ---

        [Test]
        public void A_list_holding_a_complemented_entity_is_never_serialized()
        {
            var catalog = Load();
            Assert.Throws<InvalidOperationException>(() => DataJsonWriter.Serialize(catalog.Organizations));
            Assert.Throws<InvalidOperationException>(() => DataJsonWriter.Serialize(catalog.Players));
            Assert.DoesNotThrow(() => DataJsonWriter.Serialize(new List<Organization> { catalog.Organizations.Find(o => o.Id == ClubId) }));
        }

        // --- Outil Tools/validators ---

        private static (int Code, string Output, string Errors) Report(GameDataCatalog catalog, bool details)
        {
            var output = new StringWriter();
            var errors = new StringWriter();
            int code = ValidatorReport.Write(catalog, new[] { PackId }, details, output, errors);
            return (code, output.ToString(), errors.ToString());
        }

        [Test]
        public void The_validator_report_exits_with_zero_on_a_clean_merge()
        {
            var report = Report(Load(), false);
            Assert.That(report.Code, Is.EqualTo(0), report.Errors + report.Output);
            StringAssert.Contains("compléments fusionnés 3 (10 bloc(s))", report.Output);
        }

        [Test]
        public void The_validator_report_exits_with_one_when_a_complement_or_a_contract_lost_its_target()
        {
            var lostComplement = Load(s =>
            {
                var lost = s.PlayerComplement;
                lost.Id = "joueur-disparu";
                s.PlayerComplement = null;
                s.Extra = root => root.WritePackEntity(PackId, PlayersFolder, lost);
            });
            var lostReport = Report(lostComplement, false);
            Assert.That(lostReport.Code, Is.EqualTo(1));
            StringAssert.Contains("1 complément(s) ou contrat(s) sans cible", lostReport.Output);

            var lostContract = Load(s => s.PlayerComplement.Contracts[0].OrganizationId = OrgId);
            Assert.That(Report(lostContract, false).Code, Is.EqualTo(1));

            var outsideWorld = Load(s => s.PlayerComplement.Contracts[0] = new PlayerContractEntry { OrganizationName = "Hors monde", ValidFrom = new PartialDate(2019), Contract = Contract() });
            Assert.That(Report(outsideWorld, false).Code, Is.EqualTo(0), "un contrat sans objet n'est pas un contrat perdu");
        }

        [Test]
        public void The_validator_report_hides_the_detail_unless_asked_and_marks_it_private()
        {
            var catalog = Load(s => s.PlayerComplement.Contracts[0].OrganizationId = OrgId);
            var summary = Report(catalog, false);
            StringAssert.Contains("pack pack-reel : compléments 1", summary.Output);
            StringAssert.Contains("pack pack-reel : compléments fusionnés 3", summary.Output);
            StringAssert.DoesNotContain(ValidatorReport.DetailsHeader, summary.Output);
            StringAssert.DoesNotContain("aucune appartenance ne correspond", summary.Output);
            StringAssert.DoesNotContain("complément joueur", summary.Output);

            var detail = Report(catalog, true);
            StringAssert.Contains(ValidatorReport.DetailsHeader + " :", detail.Output);
            StringAssert.Contains("aucune appartenance ne correspond", detail.Output);
        }

        [Test]
        public void The_validator_report_counts_requested_packs_that_did_not_load()
        {
            var catalog = Load();
            var output = new StringWriter();
            var errors = new StringWriter();
            int code = ValidatorReport.Write(catalog, new[] { PackId, "pack-absent" }, false, output, errors);
            Assert.That(code, Is.EqualTo(1));
            StringAssert.Contains("Pack demandé introuvable ou écarté : pack-absent", errors.ToString());
        }

        // --- Migration v0 vers v1 : details ---

        private static JObject VersionZero(object entity, bool player)
        {
            var json = JsonDataLoader.ParseObject(DataJsonWriter.Serialize(entity), "test");
            json.Remove("schemaVersion");
            var details = (JObject)json["details"];
            json.Remove("details");
            if (player)
            {
                var profile = (JObject)json["profile"];
                profile["occupation"] = details["occupation"];
                profile["languages"] = details["languages"];
            }
            else
            {
                json["profile"] = new JObject { ["languages"] = details["languages"], ["provenance"] = new JObject { ["status"] = "Design", ["notes"] = "Valeurs de test." } };
            }

            return json;
        }

        [Test]
        public void The_migration_moves_occupation_and_languages_into_details()
        {
            var migratedPlayer = DataMigrator.PersonToVersion1(VersionZero(TestPeople.FictionalPlayer(), true), true);
            var migratedStaff = DataMigrator.PersonToVersion1(VersionZero(TestPeople.FictionalStaff(), false), false);
            Assert.That(migratedPlayer.Properties().First().Name, Is.EqualTo("schemaVersion"));
            Assert.That(migratedPlayer["profile"]["occupation"], Is.Null);
            Assert.That(migratedPlayer["profile"]["languages"], Is.Null);
            Assert.That(migratedPlayer["details"]["occupation"].Value<string>(), Is.EqualTo("FullTimePlayer"));
            Assert.That(migratedStaff["profile"], Is.Null);
            Assert.That(((JArray)migratedStaff["details"]["languages"]).Count, Is.EqualTo(2));
            Assert.That(migratedStaff["details"]["provenance"]["status"].Value<string>(), Is.EqualTo("Design"));
        }

        [Test]
        public void The_migration_rewrites_person_files_of_data_and_packs_so_that_they_load_strictly()
        {
            using (var root = TestRoot.Create())
            {
                var player = TestPeople.FictionalPlayer();
                var staff = TestPeople.FictionalStaff();
                string playerPath = Path.Combine(root.Data, "players", player.Id + ".json");
                string staffPath = Path.Combine(root.Packs, "pack-perso", "staff", staff.Id + ".json");
                root.Write(playerPath, DataJsonWriter.Format(VersionZero(player, true)));
                root.Write(staffPath, DataJsonWriter.Format(VersionZero(staff, false)));
                root.WritePack(TestPacks.Manifest("pack-perso", PackKind.Custom));

                var dryRun = DataMigrator.Run(root.Root, true);
                Assert.That(dryRun.Errors, Is.Empty, string.Join("\n", dryRun.Errors));
                Assert.That(dryRun.Changes, Has.Some.Contains("occupation et langues déplacées dans details"));
                Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<Player>(playerPath), "à blanc, rien n'est écrit");

                var report = DataMigrator.Run(root.Root, false);
                Assert.That(report.Errors, Is.Empty, string.Join("\n", report.Errors));
                var loadedPlayer = JsonDataLoader.LoadFile<Player>(playerPath);
                Assert.That(loadedPlayer.Details.Languages, Is.EqualTo(new[] { "fr", "en" }));
                Assert.That(loadedPlayer.Profile.Roles, Has.Count.EqualTo(2));
                Assert.That(JsonDataLoader.LoadFile<StaffMember>(staffPath).Details.Languages, Is.EqualTo(new[] { "sv", "en" }));
                Assert.That(File.Exists(staffPath + ".v0.bak"), Is.True, "une copie protège le fichier de UserData/");
                Assert.That(File.Exists(playerPath + ".v0.bak"), Is.False);
                Assert.That(DataMigrator.Run(root.Root, false).Changes, Is.Empty, "une seconde exécution ne change rien");
            }
        }

        // --- Détails du joueur et du staff ---

        [Test]
        public void Details_are_required_for_a_non_real_person_and_optional_for_a_real_one()
        {
            var fictional = TestPeople.FictionalPlayer();
            fictional.Details = null;
            Assert.That(fictional.Validate(), Has.Some.Contains("détails manquants"));
            var staff = TestPeople.FictionalStaff();
            staff.Details = null;
            Assert.That(staff.Validate(), Has.Some.Contains("détails manquants"));
            Assert.That(BasePlayer().Validate(), Is.Empty);

            var incomplete = TestPeople.FictionalPlayer();
            incomplete.Details.Occupation = null;
            incomplete.Details.Languages.Clear();
            Assert.That(incomplete.Validate(), Has.Some.Contains("détails : occupation manquante"));
            Assert.That(incomplete.Validate(), Has.Some.Contains("détails : langues : aucun code"));
        }

        [Test]
        public void The_details_of_a_real_person_carry_their_own_estimated_or_sourced_provenance()
        {
            var player = BasePlayer();
            player.Details = new PlayerDetails { Occupation = Occupation.Student, Languages = { "fr" } };
            Assert.That(player.Validate(), Has.Some.Contains("détails d'une personne réelle sans provenance propre"));
            player.Details.Provenance = TestPeople.Estimated("Méthode de test.");
            Assert.That(player.Validate(), Is.Empty);
            var staff = BaseStaff();
            staff.Details = new StaffDetails { Languages = { "da" } };
            Assert.That(staff.Validate(), Has.Some.Contains("détails d'une personne réelle sans provenance propre"));
        }
    }
}
