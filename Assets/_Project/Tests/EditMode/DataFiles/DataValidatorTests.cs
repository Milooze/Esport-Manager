using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using EM.Data;
using EM.Data.Json;
using EM.Data.Validation;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;
using EM.Sim.Core.Ratings;
using EM.Sim.Core.World;
using EM.Sim.Games.CounterStrike.Meta;
using EM.Sim.Games.CounterStrike.Rules;
using EM.Tests.Fixtures;
using NUnit.Framework;

namespace EM.Tests.DataFiles
{
    /// <summary>
    /// Validateurs entre fichiers (DataValidator, appelé par GameDataCatalog.Load) : pour chaque contrôle, un test qui le
    /// déclenche et un qui le satisfait, sur des racines temporaires et des identités inventées.
    /// </summary>
    public sealed partial class DataValidatorTests
    {
        private const string RealPackId = "pack-reel";
        private const string CustomPackId = "pack-perso";

        /// <summary>Monde de base cohérent (aucun problème), que chaque test modifie avant l'écriture.</summary>
        private sealed class World
        {
            public EcosystemDefinition Eco = TestWorld.Ecosystem();
            public EcosystemDefinition Eco2;
            public CsRuleset Ruleset = TestRules.Ruleset();
            public Organization Org = TestWorld.Organization();
            public Organization Org2 = SecondOrganization();
            public Player Player = TestPeople.FictionalPlayer();
            public StaffMember Staff = TestPeople.FictionalStaff();
            public Tournament Tournament = TestCompetitionAndMeta.Tournament();
            public List<TacticalTechnology> Technologies = new List<TacticalTechnology> { BaseTechnology(), TestCompetitionAndMeta.Technology() };
            public List<WorldParams> Params = new List<WorldParams> { TestWorld.WorldParams() };
            public List<RatingModel> RatingModels = new List<RatingModel>();
            public List<DataState> DataStates = new List<DataState>();
            public List<ImportMap> ImportMaps = new List<ImportMap>();

            public World()
            {
                Ruleset.MapPool.AddRange(new[] { "map-a", "map-b", "map-c" });
            }

            /// <summary>Les structures passent au circuit « league » (présent partout) avant le second écosystème ; le tournoi aussi.</summary>
            public void TakeOver()
            {
                foreach (var org in new[] { Org, Org2 })
                {
                    var next = TestWorld.Snapshot(new DateTime(2023, 6, 1));
                    next.CircuitId = "league";
                    org.Snapshots.Add(next);
                }

                Tournament.CircuitId = "league";
            }

            /// <summary>Un second écosystème dès 2024, sans le circuit « tier2 » ; le premier s'arrête alors.</summary>
            public void AddSecondEcosystem()
            {
                Eco.ValidUntil = new DateTime(2024, 1, 1);
                Eco2 = TestWorld.Ecosystem();
                Eco2.Id = "test-eco-2";
                Eco2.ValidFrom = new DateTime(2024, 1, 1);
                Eco2.Circuits.RemoveAll(c => c.Id == "tier2");
                Eco2.Links.RemoveAll(l => l.FromCircuitId == "tier2" || l.ToCircuitId == "tier2");
                Eco2.Links.Add(new ProgressionLink { FromCircuitId = "league", ToCircuitId = "major", Rule = ProgressionRule.RankingPosition, Value = 16 });
            }
        }

        private static Organization SecondOrganization()
        {
            var org = TestWorld.Organization();
            org.Id = "club-deux";
            org.DefaultName = "Second club de test";
            return org;
        }

        private static TacticalTechnology BaseTechnology()
        {
            var tech = TestCompetitionAndMeta.Technology();
            tech.Id = "tech-base";
            tech.Prerequisites.Clear();
            return tech;
        }

        private static GameDataCatalog Load(Action<World> arrange = null, Action<TestRoot> extra = null, params string[] packs)
        {
            var world = new World();
            arrange?.Invoke(world);
            using (var root = TestRoot.Create())
            {
                root.WriteBase("eras/rulesets", world.Ruleset);
                root.WriteBase("world/ecosystems", world.Eco);
                if (world.Eco2 != null) root.WriteBase("world/ecosystems", world.Eco2);
                root.WriteBase("teams", world.Org);
                root.WriteBase("teams", world.Org2);
                root.WriteBase("players", world.Player);
                root.WriteBase("staff", world.Staff);
                root.WriteBase("tournaments", world.Tournament);
                foreach (var tech in world.Technologies) root.WriteBase("eras/tech", tech);
                foreach (var param in world.Params) root.WriteBase("world/params", param);
                foreach (var model in world.RatingModels) root.WriteBase("world/rating-models", model);
                foreach (var state in world.DataStates) root.WriteBase("world/data-state", state);
                foreach (var map in world.ImportMaps) root.WriteBase("world/import-maps", map);
                extra?.Invoke(root);
                return GameDataCatalog.Load(root.Root, packs.Length == 0 ? null : packs);
            }
        }

        private static void AssertError(GameDataCatalog catalog, string fragment) =>
            Assert.That(catalog.Errors.Exists(e => e.Contains(fragment)), Is.True, "attendu « " + fragment + " » dans Errors :\n" + string.Join("\n", catalog.Errors));

        private static void AssertPackIssue(GameDataCatalog catalog, string fragment) =>
            Assert.That(catalog.PackIssues.Exists(e => e.Contains(fragment)), Is.True, "attendu « " + fragment + " » dans PackIssues :\n" + string.Join("\n", catalog.PackIssues));

        private static void AssertNoError(GameDataCatalog catalog, string fragment) =>
            Assert.That(catalog.Errors.Exists(e => e.Contains(fragment)), Is.False, "« " + fragment + " » inattendu dans Errors :\n" + string.Join("\n", catalog.Errors));

        /// <summary>Ni erreur, ni problème de pack ; les doutes d'un pack (préfixe « doute : ») ne sont pas des problèmes.</summary>
        private static void AssertClean(GameDataCatalog catalog)
        {
            Assert.That(catalog.Errors, Is.Empty, string.Join("\n", catalog.Errors));
            var problems = catalog.PackIssues.FindAll(i => !i.Contains(" : doute : "));
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        /// <summary>Errors et Warnings ne citent ni nom ni identifiant d'une entité de pack, sans tenir compte de la casse.</summary>
        private static void AssertNoPackName(GameDataCatalog catalog, params string[] forbidden)
        {
            foreach (var line in catalog.Errors.Concat(catalog.Warnings))
            {
                foreach (var name in forbidden)
                {
                    Assert.That(line.IndexOf(name, StringComparison.OrdinalIgnoreCase), Is.LessThan(0), "« " + name + " » cité dans : " + line);
                }
            }
        }

        private static void RealPack(TestRoot root, Action<Player> player = null, Action<StaffMember> staff = null, Action<PackManifest> manifest = null, Action<Organization> org = null, Action<Tournament> tournament = null)
        {
            var packManifest = TestPacks.Manifest(RealPackId, PackKind.Real);
            manifest?.Invoke(packManifest);
            root.WritePack(packManifest);
            var realOrganization = TestPacks.RealOrganization();
            org?.Invoke(realOrganization);
            root.WritePackEntity(RealPackId, "teams", realOrganization);
            if (tournament != null)
            {
                var realTournament = RealTournament();
                tournament(realTournament);
                root.WritePackEntity(RealPackId, "tournaments", realTournament);
            }

            var realStaff = TestPacks.RealStaff();
            staff?.Invoke(realStaff);
            root.WritePackEntity(RealPackId, "staff", realStaff);
            var realPlayer = TestPeople.RealPlayer();
            player?.Invoke(realPlayer);
            root.WritePackEntity(RealPackId, "players", realPlayer);
        }

        private static Tournament RealTournament()
        {
            var tournament = TestCompetitionAndMeta.Tournament();
            tournament.Id = "tournoi-reel-test";
            tournament.Origin = EntityOrigin.Real;
            tournament.DefaultName = "Tournoi Inventé Open";
            tournament.Provenance = new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test, consultée le 2026-11-30" } };
            return tournament;
        }

        private static Organization CustomOrganization()
        {
            var org = TestWorld.Organization();
            org.Id = "custom-club-1";
            org.Origin = EntityOrigin.Custom;
            org.Snapshots.Clear();
            org.FoundedOn = null;
            org.Provenance = new Provenance { Status = ProvenanceStatus.Design, Notes = "Créé par l'utilisateur (menu F1)." };
            return org;
        }

        private static void CustomPack(TestRoot root)
        {
            root.WritePack(TestPacks.Manifest(CustomPackId, PackKind.Custom));
            root.WritePackEntity(CustomPackId, "teams", CustomOrganization());
        }

        // --- Le monde de test est cohérent ---

        [Test]
        public void The_consistent_test_world_has_no_error()
        {
            AssertClean(Load());
            Assert.That(Load().Warnings, Is.Empty);
        }

        [Test]
        public void A_real_pack_on_the_consistent_world_adds_no_issue_and_only_a_doubt()
        {
            var catalog = Load(null, root => RealPack(root), RealPackId);
            AssertClean(catalog);
            Assert.That(catalog.PackIssues.Exists(w => w.Contains("pack " + RealPackId + " : joueur exemple-reel : doute : ") && w.Contains("peut-être")), Is.True, string.Join("\n", catalog.PackIssues));
            Assert.That(catalog.Warnings, Is.Empty, "un doute de pack ne va pas dans Warnings");
        }

        // --- Références : organisations ---

        [Test]
        public void A_membership_in_an_unknown_organization_is_an_error()
        {
            var catalog = Load(w => w.Player.Memberships[0].OrganizationId = "club-absent");
            AssertError(catalog, "joueur joueur-test : appartenance (2024-01-15) : organisation introuvable : club-absent");
        }

        [Test]
        public void A_membership_in_a_loaded_organization_is_accepted()
        {
            AssertClean(Load(w => w.Player.Memberships[0].OrganizationId = "club-deux"));
        }

        [Test]
        public void A_staff_position_in_an_unknown_organization_is_an_error()
        {
            AssertError(Load(w => w.Staff.Positions[0].OrganizationId = "club-absent"), "staff coach-test : poste");
        }

        [Test]
        public void A_staff_position_in_a_loaded_organization_is_accepted()
        {
            AssertClean(Load(w => w.Staff.Positions[0].OrganizationId = "club-deux"));
        }

        [Test]
        public void A_staff_player_id_must_exist()
        {
            AssertError(Load(w => w.Staff.PlayerId = "joueur-absent"), "staff coach-test : joueur lié : joueur introuvable : joueur-absent");
            AssertClean(Load(w => w.Staff.PlayerId = "joueur-test"));
        }

        [Test]
        public void A_parent_organization_must_exist()
        {
            AssertError(Load(w => w.Org2.ParentOrganizationId = "club-absent"), "organisation club-deux : structure mère");
        }

        [Test]
        public void A_parent_organization_that_is_loaded_is_accepted()
        {
            AssertClean(Load(w => w.Org2.ParentOrganizationId = "club-test"));
        }

        [Test]
        public void An_unknown_tournament_participant_or_result_is_an_error()
        {
            var catalog = Load(w =>
            {
                w.Tournament.Participants.Add(new TournamentParticipant { OrganizationId = "club-absent", Entry = EntryKind.Qualifier });
                w.Tournament.Results.Add(new TournamentResult { OrganizationId = "club-absent", PlaceFrom = 2, PlaceTo = 2 });
            });
            AssertError(catalog, "tournoi tournoi-test : participant");
            AssertError(catalog, "tournoi tournoi-test : résultat");
        }

        [Test]
        public void Known_tournament_participants_and_results_are_accepted()
        {
            AssertClean(Load(w => w.Tournament.Results.Add(new TournamentResult { OrganizationId = "club-deux", PlaceFrom = 2, PlaceTo = 2 })));
        }

        // --- Références : portée des packs ---

        [Test]
        public void A_base_entity_cannot_reference_an_organization_of_a_pack()
        {
            var catalog = Load(w => w.Player.Memberships[0].OrganizationId = "equipe-reelle-test", root => RealPack(root), RealPackId);
            AssertError(catalog, "joueur joueur-test : appartenance (2024-01-15) : organisation d'un pack, hors de portée du jeu de base");
            AssertNoPackName(catalog, "equipe-reelle-test", "Équipe Inventée");
            AssertPackIssue(catalog, "jeu de base : joueur joueur-test : appartenance (2024-01-15) : organisation equipe-reelle-test du pack " + RealPackId + " hors de portée");
        }

        [Test]
        public void A_pack_entity_cannot_reference_another_pack_without_depends_on()
        {
            var catalog = Load(null, root =>
            {
                CustomPack(root);
                RealPack(root, player: p => p.Memberships.Add(new PlayerMembership { OrganizationId = "custom-club-1", ValidFrom = new PartialDate(2022), ValidUntil = new PartialDate(2023), Status = MembershipStatus.Benched }));
            }, CustomPackId, RealPackId);
            AssertPackIssue(catalog, "pack " + RealPackId + " : joueur exemple-reel : appartenance (2022) : organisation custom-club-1 hors de portée");
            AssertPackIssue(catalog, "pack " + RealPackId + " : joueur exemple-reel : fiche écartée");
            Assert.That(catalog.Errors, Is.Empty);
            Assert.That(catalog.Players.Exists(p => p.Id == "exemple-reel"), Is.False, "la fiche est écartée");
        }

        [Test]
        public void A_pack_entity_can_reference_a_pack_of_its_depends_on()
        {
            var catalog = Load(null, root =>
            {
                CustomPack(root);
                RealPack(
                    root,
                    player: p => p.Memberships.Add(new PlayerMembership { OrganizationId = "custom-club-1", ValidFrom = new PartialDate(2022), ValidUntil = new PartialDate(2023), Status = MembershipStatus.Benched }),
                    manifest: m => m.DependsOn.Add(CustomPackId));
            }, CustomPackId, RealPackId);
            AssertClean(catalog);
        }

        // --- Références : tournoi, circuit et cartes ---

        [Test]
        public void A_tournament_circuit_missing_from_the_ecosystem_in_force_is_an_error()
        {
            AssertError(Load(w => w.Tournament.CircuitId = "circuit-absent"), "tournoi tournoi-test : circuit circuit-absent absent");
        }

        [Test]
        public void A_tournament_circuit_of_the_ecosystem_in_force_is_accepted()
        {
            AssertClean(Load(w => w.Tournament.CircuitId = "league"));
        }

        [Test]
        public void A_tournament_starting_before_any_ecosystem_is_an_error()
        {
            AssertError(Load(w => MoveTournament(w, new DateTime(2019, 3, 1))), "aucun écosystème en vigueur le 2019-03-01");
        }

        [Test]
        public void A_design_ecosystem_name_without_source_or_notes_is_an_error_of_the_base_game()
        {
            var noSource = Load(w =>
            {
                w.Eco.Tiers[1].NameProvenance = new Provenance { Status = ProvenanceStatus.Design, Notes = "Regroupe des ligues." };
                w.Eco.Circuits[2].NameProvenance = new Provenance { Status = ProvenanceStatus.Design, Notes = "Regroupe.", Sources = new List<string> { "  " } };
            });
            AssertError(noSource, "palier t1 : nom : libellé Design sans source");
            AssertError(noSource, "circuit tier2 : nom : libellé Design sans source");
            AssertClean(Load());
        }

        [Test]
        public void A_circuit_that_the_ecosystem_at_the_start_date_lacks_is_an_error()
        {
            // Le circuit existe dans le premier écosystème, mais le tournoi est postérieur au second, qui ne l'a plus.
            AssertError(Load(w => w.AddSecondEcosystem()), "circuit tier2 absent des écosystèmes en vigueur le 2025-03-01");
            AssertClean(Load(w =>
            {
                w.AddSecondEcosystem();
                w.TakeOver();
            }));
        }

        private static void MoveTournament(World w, DateTime start)
        {
            var span = w.Tournament.EndDate - w.Tournament.StartDate;
            foreach (var stage in w.Tournament.Stages)
            {
                var offset = stage.StartDate - w.Tournament.StartDate;
                var length = stage.EndDate - stage.StartDate;
                stage.StartDate = start + offset;
                stage.EndDate = stage.StartDate + length;
            }

            w.Tournament.StartDate = start;
            w.Tournament.EndDate = start + span;
        }

        [Test]
        public void A_tournament_map_missing_from_the_ruleset_pool_is_an_error()
        {
            AssertError(Load(w => w.Tournament.MapPool.Add("map-z")), "tournoi tournoi-test : carte map-z absente du pool");
        }

        [Test]
        public void Tournament_maps_of_the_ruleset_pool_are_accepted()
        {
            AssertClean(Load(w => w.Tournament.MapPool.Add("map-c")));
        }

        // --- Références : paramètres du monde et technologies ---

        [Test]
        public void A_world_params_region_or_tier_missing_from_the_ecosystems_is_an_error()
        {
            var catalog = Load(w =>
            {
                w.Params[0].Regions[0].Tiers[0].TierId = "t-absent";
                w.Params[0].Regions.Add(new RegionParams { RegionId = "region-absente", Tiers = { new TierParams { TierId = "t2", TeamCount = 4, AverageLevel = 10, MedianMonthlySalary = 1000, AnnualPrizeMoney = 1000, AverageStaffSize = 1 } } });
            });
            AssertError(catalog, "palier t-absent absent des écosystèmes de la région europe");
            AssertError(catalog, "région region-absente absente des écosystèmes");
        }

        [Test]
        public void World_params_regions_and_tiers_of_the_ecosystems_are_accepted()
        {
            AssertClean(Load());
        }

        [Test]
        public void A_missing_technology_prerequisite_is_an_error()
        {
            AssertError(Load(w => w.Technologies[1].Prerequisites[0] = "tech-absente"), "technologie tech-test : prérequis introuvable : tech-absente");
        }

        [Test]
        public void A_technology_prerequisite_cycle_is_an_error()
        {
            AssertError(Load(w => w.Technologies[0].Prerequisites.Add("tech-test")), "cycle de prérequis");
        }

        [Test]
        public void An_acyclic_technology_chain_is_accepted()
        {
            AssertClean(Load());
        }

        // --- Instantanés d'organisation ---

        [Test]
        public void A_snapshot_circuit_missing_from_an_ecosystem_in_force_during_it_is_an_error()
        {
            AssertError(Load(w => w.AddSecondEcosystem()), "organisation club-test : instantané du 2015-01-01 : circuit tier2 absent de l'écosystème test-eco-2");
        }

        [Test]
        public void A_snapshot_circuit_is_accepted_when_the_next_snapshot_takes_over()
        {
            AssertClean(Load(w =>
            {
                w.AddSecondEcosystem();
                w.TakeOver();
            }));
        }

        // --- Dates impossibles ---

        [Test]
        public void A_membership_that_certainly_starts_before_the_birth_is_an_error()
        {
            AssertError(Load(w => w.Player.Memberships[0].ValidFrom = new PartialDate(2002, 12)), "commence avant la naissance");
        }

        [Test]
        public void A_membership_that_may_start_after_the_birth_is_accepted()
        {
            // Naissance 2003-04-12 : un début en « 2003 » peut être postérieur.
            AssertClean(Load(w =>
            {
                w.Org.FoundedOn = new PartialDate(2000);
                w.Player.Memberships[0].ValidFrom = new PartialDate(2003);
            }));
        }

        [Test]
        public void A_staff_position_that_certainly_starts_before_the_birth_is_an_error()
        {
            // Fondation en 1970 : seule la naissance (1990) est en cause.
            var catalog = Load(w =>
            {
                w.Org.FoundedOn = new PartialDate(1970);
                w.Staff.Positions[0].ValidFrom = new PartialDate(1980);
            });
            Assert.That(catalog.Errors, Is.EqualTo(new[] { "staff coach-test : poste Coach à club-test (1980) : commence avant la naissance (1990)" }));
        }

        [Test]
        public void A_membership_that_certainly_starts_before_the_foundation_is_an_error()
        {
            AssertError(Load(w => w.Player.Memberships[0].ValidFrom = new PartialDate(2014, 6)), "commence avant la fondation");
        }

        [Test]
        public void A_membership_that_may_start_after_the_foundation_is_accepted()
        {
            AssertClean(Load(w => w.Player.Memberships[0].ValidFrom = new PartialDate(2015)));
        }

        [Test]
        public void A_membership_after_the_dissolution_is_an_error()
        {
            AssertError(Load(w => w.Org.DissolvedOn = new PartialDate(2020, 5, 1)), "commence après la dissolution");
        }

        [Test]
        public void An_open_membership_in_a_dissolved_organization_is_an_error()
        {
            var catalog = Load(w =>
            {
                w.Player.Memberships[0].ValidUntil = null;
                w.Org.DissolvedOn = new PartialDate(2025, 1, 1);
            });
            AssertError(catalog, "se prolonge après la dissolution");
        }

        [Test]
        public void A_membership_inside_the_life_of_the_organization_is_accepted()
        {
            AssertClean(Load(w =>
            {
                w.Org.DissolvedOn = new PartialDate(2026, 1, 1);
                w.Player.Memberships[0].ValidUntil = new PartialDate(2025, 12);
                w.Staff.Positions[0].ValidUntil = new PartialDate(2025, 12);
            }));
        }

        // --- Chevauchements ---

        [Test]
        public void Two_active_memberships_that_certainly_overlap_are_an_error()
        {
            AssertError(Load(w => w.Player.Memberships.Add(new PlayerMembership { OrganizationId = "club-deux", ValidFrom = new PartialDate(2024, 6, 1), Status = MembershipStatus.Active })), "appartenances Active qui se chevauchent (début");
        }

        [Test]
        public void An_active_and_a_benched_membership_may_coexist()
        {
            AssertClean(Load(w => w.Player.Memberships.Add(new PlayerMembership { OrganizationId = "club-deux", ValidFrom = new PartialDate(2024, 6, 1), Status = MembershipStatus.Benched })));
        }

        [Test]
        public void Active_memberships_that_only_possibly_overlap_are_a_warning()
        {
            var catalog = Load(w =>
            {
                w.Player.Memberships[0].ValidFrom = new PartialDate(2024, 1, 1);
                w.Player.Memberships[0].ValidUntil = new PartialDate(2024, 6);
                w.Player.Memberships.Add(new PlayerMembership { OrganizationId = "club-deux", ValidFrom = new PartialDate(2024, 6, 2), Status = MembershipStatus.Active });
            });
            AssertClean(catalog);
            Assert.That(catalog.Warnings.Exists(x => x.Contains("joueur joueur-test") && x.Contains("peut-être")), Is.True, string.Join("\n", catalog.Warnings));
        }

        [Test]
        public void Consecutive_active_memberships_do_not_overlap()
        {
            var catalog = Load(w =>
            {
                w.Player.Memberships[0].ValidUntil = new PartialDate(2024, 6, 1);
                w.Player.Memberships.Add(new PlayerMembership { OrganizationId = "club-deux", ValidFrom = new PartialDate(2024, 6, 1), Status = MembershipStatus.Active });
            });
            AssertClean(catalog);
            Assert.That(catalog.Warnings, Is.Empty);
        }

        [Test]
        public void Two_positions_of_the_same_type_in_the_same_structure_that_overlap_are_an_error()
        {
            AssertError(Load(w => w.Staff.Positions.Add(new StaffAssignment { OrganizationId = "club-test", Position = StaffPosition.Coach, ValidFrom = new PartialDate(2024, 3, 1) })), "postes du même type dans la même structure qui se chevauchent");
        }

        [Test]
        public void Overlapping_positions_of_different_types_or_structures_are_accepted()
        {
            AssertClean(Load(w =>
            {
                w.Staff.Positions.Add(new StaffAssignment { OrganizationId = "club-test", Position = StaffPosition.Analyst, ValidFrom = new PartialDate(2024, 3, 1) });
                w.Staff.Positions.Add(new StaffAssignment { OrganizationId = "club-deux", Position = StaffPosition.Coach, ValidFrom = new PartialDate(2024, 3, 1) });
            }));
        }

        // --- Paramètres du monde : une année par jeu ---

        [Test]
        public void Two_world_params_for_the_same_game_and_year_are_an_error()
        {
            var second = TestWorld.WorldParams();
            second.Id = "world-test-2026-bis";
            AssertError(Load(w => w.Params.Add(second)), "l'année 2026 du jeu cs est déjà documentée");
        }

        [Test]
        public void World_params_of_different_years_or_games_are_accepted()
        {
            var otherYear = TestWorld.WorldParams();
            otherYear.Id = "world-test-2025";
            otherYear.Year = 2025;
            var otherGame = TestWorld.WorldParams();
            otherGame.Id = "world-autre-jeu-2026";
            otherGame.GameModuleId = "autre-jeu";
            AssertClean(Load(w =>
            {
                w.Params.Add(otherYear);
                w.Params.Add(otherGame);
            }));
        }

        // --- Modèles de niveau : un par jeu et par date de début ---

        /// <summary>Le modèle de niveau du jeu de base, lu dans Data/ (fichier réel, pas une fixture).</summary>
        private static RatingModel BaseRatingModel() =>
            JsonDataLoader.LoadFile<RatingModel>(Path.Combine(ProjectPaths.DataDirectory(DataFilesTests.FindRoot()), "world", "rating-models", "cs-moderne.json"));

        [Test]
        public void Two_rating_models_of_a_game_in_force_at_the_same_date_are_an_error()
        {
            var copy = BaseRatingModel();
            copy.Id = "cs-moderne-copie";
            var catalog = Load(w =>
            {
                w.RatingModels.Add(BaseRatingModel());
                w.RatingModels.Add(copy);
            });

            // Lecture dans l'ordre ordinal des fichiers : « cs-moderne-copie.json » avant « cs-moderne.json ».
            Assert.That(catalog.Errors, Has.Member("modèle de niveau cs-moderne : le jeu cs a déjà un modèle en vigueur à la même date (cs-moderne-copie)"), string.Join("\n", catalog.Errors));
            Assert.That(catalog.Errors.Count, Is.EqualTo(1), string.Join("\n", catalog.Errors));
        }

        [Test]
        public void Rating_models_of_different_dates_or_games_are_accepted_and_the_latest_in_force_is_chosen()
        {
            var dated = BaseRatingModel();
            dated.Id = "cs-futur";
            dated.ValidFrom = new DateTime(2030, 1, 1);
            var otherGame = BaseRatingModel();
            otherGame.Id = "autre-jeu-moderne";
            otherGame.GameModuleId = "autre-jeu";
            var catalog = Load(w =>
            {
                w.RatingModels.Add(BaseRatingModel());
                w.RatingModels.Add(dated);
                w.RatingModels.Add(otherGame);
            });

            AssertClean(catalog);
            Assert.That(catalog.RatingModelAt("cs", new DateTime(2029, 12, 31)).Id, Is.EqualTo("cs-moderne"));
            Assert.That(catalog.RatingModelAt("cs", new DateTime(2030, 1, 1)).Id, Is.EqualTo("cs-futur"));
            Assert.That(catalog.RatingModelAt("autre-jeu", new DateTime(2026, 1, 5)).Id, Is.EqualTo("autre-jeu-moderne"));
            Assert.That(catalog.RatingModelAt("jeu-absent", new DateTime(2026, 1, 5)), Is.Null);

            var onlyDated = Load(w => w.RatingModels.Add(dated));
            Assert.That(onlyDated.RatingModelAt("cs", new DateTime(2029, 12, 31)), Is.Null, "aucun modèle en vigueur avant le premier début");
        }

        /// <summary>
        /// Une ère de plus, puis le modèle moderne daté : trois modèles (depuis toujours, 2012, 2023), le plus récent en
        /// vigueur gagne, quel que soit l'ordre de lecture des fichiers (relecture du 2026-12-13, constat 6).
        /// </summary>
        [Test]
        public void The_rating_model_in_force_is_the_latest_started_among_several_dated_ones()
        {
            var always = BaseRatingModel();
            always.Id = "cs-c-origines";
            always.ValidFrom = null;
            var global = BaseRatingModel();
            global.Id = "cs-b-global-offensive";
            global.ValidFrom = new DateTime(2012, 8, 21);
            var modern = BaseRatingModel();
            modern.Id = "cs-a-cs2";
            modern.ValidFrom = new DateTime(2023, 9, 27);
            var catalog = Load(w =>
            {
                w.RatingModels.Add(always);
                w.RatingModels.Add(global);
                w.RatingModels.Add(modern);
            });

            AssertClean(catalog);
            Assert.That(catalog.RatingModelAt("cs", new DateTime(2011, 1, 1)).Id, Is.EqualTo("cs-c-origines"));
            Assert.That(catalog.RatingModelAt("cs", new DateTime(2012, 8, 21)).Id, Is.EqualTo("cs-b-global-offensive"), "début inclus");
            Assert.That(catalog.RatingModelAt("cs", new DateTime(2015, 6, 1)).Id, Is.EqualTo("cs-b-global-offensive"));
            Assert.That(catalog.RatingModelAt("cs", new DateTime(2024, 6, 1)).Id, Is.EqualTo("cs-a-cs2"));
        }

        /// <summary>Un modèle de niveau est un choix de conception : une autre provenance est une erreur (constat 11).</summary>
        [Test]
        public void A_rating_model_that_is_not_design_is_an_error()
        {
            var unverified = BaseRatingModel();
            unverified.Provenance.Status = ProvenanceStatus.Unverified;
            var catalog = Load(w => w.RatingModels.Add(unverified));
            Assert.That(catalog.Errors, Is.EqualTo(new[] { "modèle de niveau cs-moderne : provenance Design attendue (des choix de conception, ADR-042)" }), string.Join("\n", catalog.Errors));
        }

        // --- Routage : base dans Errors, pack dans PackIssues ---

        [Test]
        public void A_problem_in_a_pack_entity_goes_to_pack_issues_without_blocking()
        {
            var catalog = Load(null, root => RealPack(root, player: p => p.Memberships[0].ValidFrom = new PartialDate(1990)), RealPackId);
            AssertPackIssue(catalog, "pack " + RealPackId + " : joueur exemple-reel : appartenance à Ancienne équipe hors du monde (1990) : commence avant la naissance (2001)");
            Assert.That(catalog.Errors, Is.Empty);
            // Une date impossible n'écarte pas la fiche.
            Assert.That(catalog.Players.Exists(p => p.Id == "exemple-reel"), Is.True);
            Assert.That(catalog.PackOf<Player>("exemple-reel"), Is.EqualTo(RealPackId));
        }

        // --- Fiches de pack fautives : écartées (références) ou gardées (dates) ---

        [Test]
        public void A_pack_organization_with_an_unknown_parent_is_discarded_and_the_references_to_it_cascade()
        {
            var catalog = Load(null, root => RealPack(root, org: o => o.ParentOrganizationId = "equipe-absente"), RealPackId);
            AssertPackIssue(catalog, "pack " + RealPackId + " : organisation equipe-reelle-test : structure mère : organisation introuvable : equipe-absente");
            AssertPackIssue(catalog, "pack " + RealPackId + " : organisation equipe-reelle-test : fiche écartée");
            // Cascade : le poste du staff visait la structure écartée.
            AssertPackIssue(catalog, "pack " + RealPackId + " : staff coach-reel-test : poste (2025) : organisation equipe-reelle-test écartée");
            AssertPackIssue(catalog, "pack " + RealPackId + " : staff coach-reel-test : fiche écartée");
            Assert.That(catalog.Organizations.Exists(o => o.Id == "equipe-reelle-test"), Is.False);
            Assert.That(catalog.Staff.Exists(x => x.Id == "coach-reel-test"), Is.False);
            Assert.That(catalog.PackOf<Organization>("equipe-reelle-test"), Is.Null, "retirée de l'index des identifiants");
            // Le joueur ne visait que le jeu de base et un nom hors du monde : il reste.
            Assert.That(catalog.Players.Exists(p => p.Id == "exemple-reel"), Is.True);
            Assert.That(catalog.Errors, Is.Empty);
        }

        [Test]
        public void A_base_reference_to_a_discarded_pack_organization_does_not_name_it()
        {
            var catalog = Load(w => w.Player.Memberships[0].OrganizationId = "equipe-reelle-test", root => RealPack(root, org: o => o.ParentOrganizationId = "equipe-absente"), RealPackId);
            AssertError(catalog, "joueur joueur-test : appartenance (2024-01-15) : organisation d'un pack, hors de portée du jeu de base");
            AssertNoPackName(catalog, "equipe-reelle-test", "Équipe Inventée", "exemple");
        }

        [Test]
        public void A_pack_staff_cannot_link_a_player_of_another_pack_outside_its_depends_on()
        {
            Action<TestRoot> arrange = root =>
            {
                CustomPack(root);
                root.WritePackEntity(CustomPackId, "players", TestPeople.CustomPlayer());
                RealPack(root, staff: s => s.PlayerId = "custom-joueur-1");
            };
            var outside = Load(null, arrange, CustomPackId, RealPackId);
            AssertPackIssue(outside, "pack " + RealPackId + " : staff coach-reel-test : joueur lié : joueur custom-joueur-1 hors de portée");
            Assert.That(outside.Staff.Exists(x => x.Id == "coach-reel-test"), Is.False);
            Assert.That(outside.Errors, Is.Empty);

            Action<TestRoot> withDependency = root =>
            {
                CustomPack(root);
                root.WritePackEntity(CustomPackId, "players", TestPeople.CustomPlayer());
                RealPack(root, staff: s => s.PlayerId = "custom-joueur-1", manifest: m => m.DependsOn.Add(CustomPackId));
            };
            AssertClean(Load(null, withDependency, CustomPackId, RealPackId));
        }

        [Test]
        public void Pack_depends_on_is_transitive()
        {
            Action<PackManifest> real = m => m.DependsOn.Add("pack-b");
            Action<TestRoot> arrange = root =>
            {
                CustomPack(root);
                var middle = TestPacks.Manifest("pack-b", PackKind.Custom);
                middle.DependsOn.Add(CustomPackId);
                root.WritePack(middle);
                RealPack(root, player: p => p.Memberships.Add(new PlayerMembership { OrganizationId = "custom-club-1", ValidFrom = new PartialDate(2022), ValidUntil = new PartialDate(2023), Status = MembershipStatus.Benched }), manifest: real);
            };
            AssertClean(Load(null, arrange, CustomPackId, "pack-b", RealPackId));
        }

        [Test]
        public void Pack_depends_on_cycles_do_not_loop_and_stay_in_scope()
        {
            Action<TestRoot> arrange = root =>
            {
                root.WritePack(TestPacks.Manifest("pack-b", PackKind.Custom));
                var first = TestPacks.Manifest(CustomPackId, PackKind.Custom);
                first.DependsOn.Add("pack-b");
                root.WritePack(first);
                var second = TestPacks.Manifest("pack-b", PackKind.Custom);
                second.DependsOn.Add(CustomPackId);
                root.WritePack(second);
                root.WritePackEntity(CustomPackId, "teams", CustomOrganization());
                RealPack(root, player: p => p.Memberships.Add(new PlayerMembership { OrganizationId = "custom-club-1", ValidFrom = new PartialDate(2022), ValidUntil = new PartialDate(2023), Status = MembershipStatus.Benched }), manifest: m => m.DependsOn.Add("pack-b"));
            };
            AssertClean(Load(null, arrange, CustomPackId, "pack-b", RealPackId));
        }

        // --- Références : région, circuit d'entrée, règles ---

        [Test]
        public void A_tournament_region_without_ecosystem_is_an_error()
        {
            AssertError(Load(w => w.Tournament.RegionId = "north-america"), "tournoi tournoi-test : aucun écosystème en vigueur le 2025-03-01 pour la région north-america");
            AssertClean(Load(w => w.Tournament.RegionId = "europe"));
        }

        [Test]
        public void An_organization_region_unknown_to_every_ecosystem_is_an_error()
        {
            AssertError(Load(w => w.Org.RegionId = "eruope"), "organisation club-test : région eruope absente des écosystèmes");
        }

        [Test]
        public void A_mode_a_entry_circuit_must_exist_in_an_ecosystem()
        {
            var profile = TestWorld.ModeA();
            profile.EntryCircuitId = "circuit-absent";
            AssertError(Load(null, root => root.WriteBase("world/careers", profile)), "profil test-mode-a : circuit d'entrée circuit-absent absent de tous les écosystèmes");
            AssertClean(Load(null, root => root.WriteBase("world/careers", TestWorld.ModeA())));
        }

        [Test]
        public void A_tournament_map_pool_before_the_first_ruleset_cannot_be_checked()
        {
            AssertError(Load(w => MoveTournament(w, new DateTime(2010, 3, 1))), "tournoi tournoi-test : aucune règle en vigueur le 2010-03-01 : pool de cartes invérifiable");
        }

        [Test]
        public void An_empty_ruleset_map_pool_skips_the_tournament_map_check()
        {
            AssertClean(Load(w =>
            {
                w.Ruleset.MapPool.Clear();
                w.Tournament.MapPool.Add("map-z");
            }));
        }

        // --- Instantanés : vie de la structure, région, écosystème en vigueur ---

        [Test]
        public void A_dissolved_structure_is_not_checked_against_ecosystems_after_its_dissolution()
        {
            AssertClean(Load(w =>
            {
                w.AddSecondEcosystem();
                w.Tournament.CircuitId = "league";
                var next = TestWorld.Snapshot(new DateTime(2023, 6, 1));
                next.CircuitId = "league";
                w.Org2.Snapshots.Add(next);
                w.Org.DissolvedOn = new PartialDate(2022, 6, 1);
                w.Player.Memberships[0].ValidFrom = new PartialDate(2021, 1, 1);
                w.Player.Memberships[0].ValidUntil = new PartialDate(2022, 1, 1);
                w.Staff.Positions[0].ValidFrom = new PartialDate(2021, 1, 1);
                w.Staff.Positions[0].ValidUntil = new PartialDate(2022, 1, 1);
            }));
        }

        [Test]
        public void A_first_snapshot_without_date_starts_with_the_foundation()
        {
            AssertClean(Load(w =>
            {
                // Ancien écosystème sans « tier2 », antérieur à la fondation des deux structures.
                w.Eco2 = TestWorld.Ecosystem();
                w.Eco2.Id = "test-eco-old";
                w.Eco2.ValidFrom = new DateTime(2010, 1, 1);
                w.Eco2.ValidUntil = new DateTime(2020, 1, 1);
                w.Eco2.Circuits.RemoveAll(c => c.Id == "tier2");
                w.Eco2.Links.RemoveAll(l => l.FromCircuitId == "tier2" || l.ToCircuitId == "tier2");
                w.Eco2.Links.Add(new ProgressionLink { FromCircuitId = "league", ToCircuitId = "major", Rule = ProgressionRule.RankingPosition, Value = 16 });
                foreach (var org in new[] { w.Org, w.Org2 })
                {
                    org.FoundedOn = new PartialDate(2021);
                    org.Snapshots[0].AsOf = null;
                }

                w.Player.Memberships[0].ValidFrom = new PartialDate(2024, 1, 15);
            }));
        }

        [Test]
        public void A_snapshot_that_no_ecosystem_of_the_region_covers_is_an_error()
        {
            // Premier écosystème en 2020 : l'instantané de 2016, remplacé en 2019, ne tombe dans aucun écosystème.
            var catalog = Load(w =>
            {
                w.Org.Snapshots[0].AsOf = new DateTime(2016, 1, 1);
                w.Org.Snapshots[0].CircuitId = "circuit-absent";
                w.Org.Snapshots.Add(TestWorld.Snapshot(new DateTime(2019, 1, 1)));
            });
            AssertError(catalog, "organisation club-test : instantané du 2016-01-01 : aucun écosystème de la région europe en vigueur pendant cet instantané");
        }

        [Test]
        public void World_params_tiers_are_checked_against_the_ecosystems_in_force_that_year()
        {
            // « t2 » n'existe plus dans le second écosystème (dès 2024) : les paramètres de 2026 ne peuvent plus le citer.
            Action<World> withoutT2 = w =>
            {
                w.AddSecondEcosystem();
                w.Eco2.Tiers.RemoveAll(t => t.Id == "t2");
                w.TakeOver();
            };
            AssertError(Load(withoutT2), "paramètres du monde world-test-2026 : palier t2 absent des écosystèmes de la région europe en vigueur en 2026");
            AssertNoError(Load(w =>
            {
                withoutT2(w);
                w.Params[0].Year = 2023;
                w.Params[0].Id = "world-test-2023";
            }), "paramètres du monde");
        }

        [Test]
        public void World_params_of_a_year_without_ecosystem_are_an_error()
        {
            AssertError(Load(w =>
            {
                w.Params[0].Year = 2019;
                w.Params[0].Id = "world-test-2019";
            }), "paramètres du monde world-test-2019 : aucun écosystème en vigueur en 2019 pour la région europe");
        }

        // --- Dates et chevauchements restants ---

        [Test]
        public void A_closed_membership_that_ends_after_the_dissolution_is_an_error()
        {
            var catalog = Load(w =>
            {
                w.Org.DissolvedOn = new PartialDate(2025, 1, 1);
                w.Player.Memberships[0].ValidUntil = new PartialDate(2025, 6);
            });
            AssertError(catalog, "joueur joueur-test : appartenance à club-test (2024-01-15) : se prolonge après la dissolution de la structure (2025-01-01)");
        }

        [Test]
        public void A_closed_membership_that_ends_with_the_dissolution_is_accepted()
        {
            AssertClean(Load(w =>
            {
                w.Org.DissolvedOn = new PartialDate(2025, 1, 1);
                w.Player.Memberships[0].ValidUntil = new PartialDate(2025, 1, 1);
                w.Staff.Positions[0].ValidUntil = new PartialDate(2025, 1, 1);
            }));
        }

        [Test]
        public void Overlapping_positions_are_grouped_by_organization_name_when_there_is_no_id()
        {
            var first = new StaffAssignment { OrganizationName = "Structure hors du monde", Position = StaffPosition.Coach, ValidFrom = new PartialDate(2024, 3, 1) };
            var second = new StaffAssignment { OrganizationName = "Structure hors du monde", Position = StaffPosition.Coach, ValidFrom = new PartialDate(2024, 6, 1) };
            AssertError(Load(w => w.Staff.Positions.AddRange(new[] { first, second })), "staff coach-test : postes du même type dans la même structure qui se chevauchent");
            var other = new StaffAssignment { OrganizationName = "Autre structure hors du monde", Position = StaffPosition.Coach, ValidFrom = new PartialDate(2024, 6, 1) };
            AssertClean(Load(w => w.Staff.Positions.AddRange(new[] { first, other })));
        }

        // --- Routage : Errors et Warnings ne citent jamais une entité de pack ---

        [Test]
        public void Pack_doubts_go_to_pack_issues_prefixed_and_never_to_warnings()
        {
            var catalog = Load(null, root => RealPack(root), RealPackId);
            Assert.That(catalog.Warnings, Is.Empty);
            Assert.That(catalog.PackIssues.FindAll(i => i.Contains("doute")), Is.Not.Empty);
            AssertNoPackName(catalog, "exemple", "equipe-reelle-test");
        }

        // --- Errors sans entité de pack ---

        [Test]
        public void A_base_membership_in_a_pack_organization_does_not_check_its_dates_in_errors()
        {
            var catalog = Load(w =>
            {
                w.Player.Memberships[0].OrganizationId = "equipe-reelle-test";
                w.Player.Memberships[0].ValidFrom = new PartialDate(2016, 1, 1);
            }, root => RealPack(root), RealPackId);
            AssertError(catalog, "joueur joueur-test : appartenance (2016-01-01) : organisation d'un pack, hors de portée du jeu de base");
            AssertNoError(catalog, "fondation");
            AssertNoPackName(catalog, "equipe-reelle-test", "Équipe Inventée", "2018");
        }

        [Test]
        public void A_base_position_in_a_pack_organization_does_not_check_its_dates_in_errors()
        {
            var catalog = Load(w =>
            {
                w.Staff.Positions[0].OrganizationId = "equipe-reelle-test";
                w.Staff.Positions[0].ValidFrom = new PartialDate(2016, 1, 1);
            }, root => RealPack(root), RealPackId);
            AssertError(catalog, "staff coach-test : poste (2016-01-01) : organisation d'un pack, hors de portée du jeu de base");
            AssertNoError(catalog, "fondation");
            AssertNoPackName(catalog, "equipe-reelle-test", "Équipe Inventée", "2018");
        }

        [Test]
        public void A_base_reference_to_a_pack_organization_discarded_when_read_does_not_name_it()
        {
            Action<TestRoot> invalid = root => RealPack(root, org: o => o.CountryCode = "xx1");
            var catalog = Load(w => w.Player.Memberships[0].OrganizationId = "equipe-reelle-test", invalid, RealPackId);
            AssertPackIssue(catalog, "pack " + RealPackId + " : organisation equipe-reelle-test : fiche écartée");
            AssertError(catalog, "joueur joueur-test : appartenance (2024-01-15) : organisation d'un pack, hors de portée du jeu de base");
            AssertNoError(catalog, "introuvable");
            AssertNoPackName(catalog, "equipe-reelle-test", "Équipe Inventée");
            AssertPackIssue(catalog, "jeu de base : joueur joueur-test : appartenance (2024-01-15) : organisation equipe-reelle-test du pack " + RealPackId + " hors de portée");
        }

        [Test]
        public void A_pack_reference_to_a_pack_organization_discarded_when_read_discards_the_referencing_sheet()
        {
            Action<TestRoot> invalid = root => RealPack(root, org: o => o.CountryCode = "xx1");
            var catalog = Load(null, invalid, RealPackId);
            AssertPackIssue(catalog, "pack " + RealPackId + " : staff coach-reel-test : poste (2025) : organisation equipe-reelle-test écartée");
            Assert.That(catalog.Errors, Is.Empty);
        }

        // --- Errors sans id de structure de pack, même écartée (OrganizationLabel) ---

        [Test]
        public void A_base_membership_or_position_before_the_birth_in_a_discarded_pack_organization_does_not_name_it()
        {
            Action<World> membership = w =>
            {
                w.Player.Memberships[0].OrganizationId = "equipe-reelle-test";
                w.Player.Memberships[0].ValidFrom = new PartialDate(2002, 12);
            };
            Action<World> position = w =>
            {
                w.Staff.Positions[0].OrganizationId = "equipe-reelle-test";
                w.Staff.Positions[0].ValidFrom = new PartialDate(1980);
            };

            // Écartée dès la lecture, puis écartée par la passe (parent introuvable).
            foreach (Action<TestRoot> pack in new Action<TestRoot>[]
            {
                root => RealPack(root, org: o => o.CountryCode = "xx1"),
                root => RealPack(root, org: o => o.ParentOrganizationId = "equipe-absente"),
            })
            {
                foreach (var arrange in new[] { membership, position })
                {
                    var catalog = Load(arrange, pack, RealPackId);
                    AssertError(catalog, "commence avant la naissance");
                    AssertNoPackName(catalog, "equipe-reelle-test", "Équipe Inventée");
                }
            }
        }

        [Test]
        public void A_pack_duplicate_of_a_base_organization_id_keeps_the_base_checks_and_label()
        {
            string baseId = TestWorld.Organization().Id;
            Action<TestRoot> pack = root => RealPack(root, org: o => o.Id = baseId);

            var membership = Load(w => w.Player.Memberships[0].ValidFrom = new PartialDate(2014, 6), pack, RealPackId);
            AssertError(membership, "commence avant la fondation");

            var position = Load(w => w.Staff.Positions[0].ValidFrom = new PartialDate(1980), pack, RealPackId);
            Assert.That(position.Errors, Has.Some.Contains("à " + baseId + " (1980) : commence avant la naissance"));
            Assert.That(position.Errors, Has.None.Contains("une structure d'un pack"));
        }

        // --- Contrôle « rien de privé dans Data/ » (ADR-039) ---

        private static Provenance SourcedProvenance() => new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test, consultée le 2026-12-09" } };

        /// <summary>Joueur réel inventé tel que Data/ l'admet : identité, année de naissance, profil et équipes sourcés, rien d'estimé.</summary>
        private static Player PublicPlayer()
        {
            var player = TestPeople.RealPlayer();
            player.Ratings.Clear();
            player.Details = null;
            player.Profile.Provenance = SourcedProvenance();
            return player;
        }

        private static StaffMember PublicStaff()
        {
            var staff = TestPacks.RealStaff();
            staff.Ratings.Clear();
            return staff;
        }

        private static Organization PublicOrganization()
        {
            var org = TestPacks.RealOrganization();
            org.Snapshots.Clear();
            return org;
        }

        private static void AssertPublicRefusal(Action<World> arrange, string fragment)
        {
            var catalog = Load(arrange);
            AssertError(catalog, fragment);
        }

        [Test]
        public void A_clean_real_entity_is_accepted_in_data()
        {
            var catalog = Load(w =>
            {
                w.Player = PublicPlayer();
                w.Staff = PublicStaff();
                w.Org2 = PublicOrganization();
                w.Org2.Id = "club-deux";
                w.Staff.Positions[0].OrganizationId = "club-deux";
                w.Tournament = RealTournament();
                w.DataStates.Add(TestDataStates.State(new DateTime(2026, 1, 1)));
            });
            Assert.That(catalog.Errors, Is.Empty, string.Join("\n", catalog.Errors));
            Assert.That(catalog.Players[0].Origin, Is.EqualTo(EntityOrigin.Real));
        }

        [Test]
        public void A_real_player_in_data_carries_no_personality_temperament_flaw_rating_or_contract()
        {
            var personality = new PersonalityProfile { Ambition = 14, Provenance = SourcedProvenance(), Evidence = { new TraitEvidence { Trait = PersonalityTrait.Ambition, Sources = { "Source de test" } } } };
            AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Personality = personality; }, "personnalité interdite dans Data/");
            AssertPublicRefusal(w =>
            {
                w.Player = PublicPlayer();
                w.Player.Temperament = new TemperamentProfile { Composure = 12, Provenance = SourcedProvenance(), Evidence = { new TraitEvidence { Trait = PersonalityTrait.Composure, Sources = { "Source de test" } } } };
            }, "tempérament interdit dans Data/");
            AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Flaws.Add(Flaw.TiltProne); }, "défauts interdits dans Data/");
            AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Ratings.Add(TestPeople.Ratings(new DateTime(2026, 1, 1))); w.Player.Ratings[0].Provenance = TestPeople.Estimated("Méthode de test."); }, "attributs de jeu interdits dans Data/");
            AssertPublicRefusal(w =>
            {
                w.Player = PublicPlayer();
                w.Player.Memberships[1].Contract = new ContractTerms { Status = ContractStatus.Professional, Provenance = SourcedProvenance() };
            }, "contrat interdit dans Data/");
        }

        [Test]
        public void A_real_staff_in_data_carries_no_personality_rating_or_contract()
        {
            AssertPublicRefusal(w =>
            {
                w.Staff = PublicStaff();
                w.Staff.Personality = new PersonalityProfile { Ambition = 14, Provenance = SourcedProvenance(), Evidence = { new TraitEvidence { Trait = PersonalityTrait.Ambition, Sources = { "Source de test" } } } };
            }, "personnalité interdite dans Data/");
            AssertPublicRefusal(w =>
            {
                w.Staff = PublicStaff();
                var ratings = TestPeople.StaffRatings(new DateTime(2026, 1, 1));
                ratings.ManManagement = AttributeScale.Neutral;
                ratings.Provenance = TestPeople.Estimated("Méthode de test.");
                w.Staff.Ratings.Add(ratings);
            }, "attributs de jeu interdits dans Data/");
            AssertPublicRefusal(w =>
            {
                w.Staff = PublicStaff();
                w.Staff.Positions[0].Contract = new ContractTerms { Status = ContractStatus.Professional, Provenance = SourcedProvenance() };
            }, "contrat interdit dans Data/");
        }

        [Test]
        public void A_real_organization_in_data_carries_no_snapshot_even_a_sourced_one()
        {
            AssertPublicRefusal(w =>
            {
                w.Org2 = PublicOrganization();
                var snapshot = TestWorld.Snapshot(new DateTime(2026, 1, 1));
                snapshot.Climate = null;
                snapshot.Provenance = SourcedProvenance();
                w.Org2.Snapshots.Add(snapshot);
            }, "instantanés interdits dans Data/");
        }

        [Test]
        public void A_real_block_or_file_that_is_not_sourced_is_refused()
        {
            // Profil estimé : bloc non Sourced.
            AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Profile.Provenance = TestPeople.Estimated("Méthode de test."); }, "profil : Data/ n'admet que des données Sourced");

            // Provenance du fichier non Sourced (Estimated, Unverified), pour chaque type.
            foreach (var status in new[] { ProvenanceStatus.Estimated, ProvenanceStatus.Unverified })
            {
                var provenance = new Provenance { Status = status, Notes = "méthode de test" };
                AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Provenance = provenance; }, "fichier : Data/ n'admet que des données Sourced");
                AssertPublicRefusal(w => { w.Staff = PublicStaff(); w.Staff.Provenance = provenance; }, "fichier : Data/ n'admet que des données Sourced");
                AssertPublicRefusal(w => { w.Org2 = PublicOrganization(); w.Org2.Provenance = provenance; }, "fichier : Data/ n'admet que des données Sourced");
                AssertPublicRefusal(w => { w.Tournament = RealTournament(); w.Tournament.Provenance = provenance; }, "fichier : Data/ n'admet que des données Sourced");
            }

            // Une appartenance Estimated ou Unverified dans un joueur Sourced.
            AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Memberships[1].Provenance = TestPeople.Estimated("Méthode de test."); }, "appartenance : Data/ n'admet que des données Sourced");

            // Identité du joueur Estimated, ou Unverified.
            AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Identity.Provenance = TestPeople.Estimated("Méthode de test."); }, "identité : Data/ n'admet que des données Sourced");
            AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Identity.Provenance = new Provenance { Status = ProvenanceStatus.Unverified, Notes = "non vérifié" }; }, "identité : Data/ n'admet que des données Sourced");

            // Blocs du staff : identité, naissance (Estimated) et poste (Unverified), chacun dans un fichier Sourced.
            AssertPublicRefusal(w => { w.Staff = PublicStaff(); w.Staff.Identity.Provenance = TestPeople.Estimated("Méthode de test."); }, "identité : Data/ n'admet que des données Sourced");
            AssertPublicRefusal(w =>
            {
                w.Staff = PublicStaff();
                w.Staff.Birth = new Birth { Date = new PartialDate(1990), Provenance = TestPeople.Estimated("Méthode de test.") };
            }, "naissance : Data/ n'admet que des données Sourced");
            AssertPublicRefusal(w => { w.Staff = PublicStaff(); w.Staff.Positions[0].Provenance = new Provenance { Status = ProvenanceStatus.Unverified, Notes = "non vérifié" }; }, "poste : Data/ n'admet que des données Sourced");
        }

        [Test]
        public void A_real_organization_and_tournament_keep_their_notes_and_doubts_in_data()
        {
            // Une structure ou un tournoi n'est pas une personne : notes et doutes sourcés y restent admis.
            var catalog = Load(w =>
            {
                w.Org2 = PublicOrganization();
                w.Org2.Id = "club-deux";
                w.Org2.Provenance = new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test, consultée le 2026-12-09" }, Notes = "Nom exact incertain.", Uncertain = true };
                w.Tournament = RealTournament();
                w.Tournament.Provenance = new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test, consultée le 2026-12-09" }, Notes = "Dotation approximative.", Uncertain = true };
                w.DataStates.Add(TestDataStates.State(new DateTime(2026, 1, 1)));
            });
            Assert.That(catalog.Errors, Is.Empty, string.Join("\n", catalog.Errors));
        }

        [Test]
        public void A_real_person_profile_in_data_keeps_the_roles_only()
        {
            // Cas positif : rôles seuls, pour le joueur ; ni occupation ni langues (bloc details) pour le joueur et le staff.
            var clean = Load(w =>
            {
                w.Player = PublicPlayer();
                w.Staff = PublicStaff();
                w.Org2 = PublicOrganization();
                w.Org2.Id = "club-deux";
                w.Staff.Positions[0].OrganizationId = "club-deux";
                w.DataStates.Add(TestDataStates.State(new DateTime(2026, 1, 1)));
            });
            Assert.That(clean.Errors, Is.Empty, string.Join(", ", clean.Errors));
            Assert.That(clean.Players[0].Profile.Roles, Has.Count.EqualTo(1));

            // Un cas par champ refusé.
            AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Details = new PlayerDetails { Occupation = Occupation.Student, Provenance = SourcedProvenance() }; }, PublicDataRules.DetailsRefused);
            AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Details = new PlayerDetails { Languages = { "fr" }, Provenance = SourcedProvenance() }; }, PublicDataRules.DetailsRefused);
            AssertPublicRefusal(w => { w.Staff = PublicStaff(); w.Staff.Details = new StaffDetails { Languages = { "fr" }, Provenance = SourcedProvenance() }; }, PublicDataRules.DetailsRefused);
        }

        // --- Classification figée des propriétés (ADR-039, complément du 2026-12-09) ---

        private enum DataClass
        {
            /// <summary>Admis dans Data/ pour une entité réelle.</summary>
            Admitted,

            /// <summary>Interdit, quel que soit le statut : l'ensemble du sous-arbre l'est aussi.</summary>
            Forbidden,

            /// <summary>Admis pour une structure ou un tournoi, interdit sur une personne.</summary>
            ForbiddenOnPerson,
        }

        private const string PlayerEntityFields = "SchemaVersion Id Origin GameModuleId ExternalIds Identity Birth Profile Provenance";
        private const string StaffEntityFields = "SchemaVersion Id Origin GameModuleId ExternalIds Identity Birth Provenance";

        /// <summary>Table figée : « Type.Propriété » (type déclarant) vers sa classe. Un nouveau champ doit y être classé.</summary>
        private static Dictionary<string, DataClass> Classification()
        {
            var table = new Dictionary<string, DataClass>(StringComparer.Ordinal);
            void Add(DataClass kind, string type, string names)
            {
                foreach (var name in names.Split(' ')) table[type + "." + name] = kind;
            }

            Add(DataClass.Admitted, "Player", PlayerEntityFields + " Memberships");
            Add(DataClass.Forbidden, "Player", "Ratings Personality Temperament Flaws Details");
            Add(DataClass.Admitted, "StaffMember", StaffEntityFields + " PlayerId Positions");
            Add(DataClass.Forbidden, "StaffMember", "Ratings Personality Details");
            Add(DataClass.Admitted, "Organization", "SchemaVersion Id Origin GameModuleId ExternalIds DefaultName ShortName FormerNames Aliases RegionId CountryCode FoundedOn DissolvedOn ParentOrganizationId Provenance");
            Add(DataClass.Forbidden, "Organization", "Snapshots");
            Add(DataClass.Admitted, "Tournament", "SchemaVersion Id Origin GameModuleId ExternalIds DefaultName CircuitId SeriesId RegionId Venue StartDate EndDate PrizePool Payouts MapPool Stages Participants Results Provenance");
            Add(DataClass.Admitted, "ExternalIds", "Liquipedia");
            Add(DataClass.Admitted, "PersonIdentity", "Nickname Aliases GivenName FamilyName Nationalities Provenance");
            Add(DataClass.Admitted, "Birth", "Date Provenance");
            Add(DataClass.Admitted, "PlayerProfile", "Roles Provenance");
            Add(DataClass.Admitted, "RoleAssignment", "Role Primary");
            Add(DataClass.Admitted, "DatedPeriod", "ValidFrom ValidUntil");
            Add(DataClass.Admitted, "PlayerMembership", "OrganizationId OrganizationName Status Provenance");
            Add(DataClass.Forbidden, "PlayerMembership", "Contract");
            Add(DataClass.Admitted, "StaffAssignment", "OrganizationId OrganizationName Position Provenance");
            Add(DataClass.Forbidden, "StaffAssignment", "Contract");
            Add(DataClass.Admitted, "OrganizationName", "DefaultName ShortName");
            Add(DataClass.Admitted, "Payout", "PlaceFrom PlaceTo Prize RankingPoints");
            Add(DataClass.Admitted, "TournamentStage", "Id DefaultName Format BestOf DecidersBestOf FinalBestOf TeamCount AdvancingCount StartDate EndDate");
            Add(DataClass.Admitted, "TournamentParticipant", "OrganizationId OrganizationName Entry StartStageId Seed");
            Add(DataClass.Admitted, "TournamentResult", "OrganizationId OrganizationName PlaceFrom PlaceTo");
            Add(DataClass.Admitted, "Provenance", "Status Sources");
            Add(DataClass.ForbiddenOnPerson, "Provenance", "Notes Uncertain");
            return table;
        }

        /// <summary>Struct du projet lues par un convertisseur (une seule valeur JSON) : feuilles, jamais parcourues.</summary>
        private static readonly HashSet<Type> ConverterLeaves = new HashSet<Type> { typeof(PartialDate) };

        /// <summary>
        /// Types du projet (classes et struct EM) portés par un membre : le type lui-même, son Nullable, les éléments d'un
        /// tableau et chaque argument générique (liste, Dictionary et leurs valeurs).
        /// </summary>
        private static IEnumerable<Type> ProjectTypesOf(Type memberType)
        {
            var type = Nullable.GetUnderlyingType(memberType) ?? memberType;
            if (type.IsArray)
            {
                foreach (var inner in ProjectTypesOf(type.GetElementType())) yield return inner;
                yield break;
            }

            if (type.IsGenericType)
            {
                foreach (var argument in type.GetGenericArguments())
                {
                    foreach (var inner in ProjectTypesOf(argument)) yield return inner;
                }

                yield break;
            }

            bool project = type.Namespace != null && type.Namespace.StartsWith("EM.", StringComparison.Ordinal);
            if (project && (type.IsClass || (type.IsValueType && !type.IsEnum && !type.IsPrimitive)) && !ConverterLeaves.Contains(type)) yield return type;
        }

        /// <summary>
        /// Propriétés publiques lisibles et écrivables (celles que le sérialiseur écrit et lit), propriétés publiques en
        /// lecture seule de type référence (non écrites, non lues, mais gardées pour qu'une régression se voie) et champs
        /// publics d'instance, de chaque type atteignable depuis une entité, en s'arrêtant aux propriétés interdites.
        /// Les propriétés calculées de type valeur (DatedPeriod.Start, IsOutsideWorld...) sont exclues : le lecteur les ignore.
        /// Clés triées.
        /// </summary>
        private static SortedSet<string> ReachableMembers(Dictionary<string, DataClass> table, params Type[] roots) =>
            new SortedSet<string>(ReachableMemberTypes(table, roots).Keys, StringComparer.Ordinal);

        /// <summary>Comme ReachableMembers, avec le type déclaré de chaque membre.</summary>
        private static SortedDictionary<string, Type> ReachableMemberTypes(Dictionary<string, DataClass> table, params Type[] roots)
        {
            var found = new SortedDictionary<string, Type>(StringComparer.Ordinal);
            var visited = new HashSet<Type>();
            var queue = new Queue<Type>(roots);
            while (queue.Count > 0)
            {
                var type = queue.Dequeue();
                if (!visited.Add(type)) continue;
                var members = new List<(string Key, Type MemberType)>();
                foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (property.GetIndexParameters().Length > 0 || property.GetGetMethod() == null) continue;
                    if (property.GetSetMethod() == null && (property.PropertyType.IsValueType || property.PropertyType == typeof(string))) continue;
                    members.Add((property.DeclaringType.Name + "." + property.Name, property.PropertyType));
                }

                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    members.Add((field.DeclaringType.Name + "." + field.Name, field.FieldType));
                }

                members.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
                foreach (var member in members)
                {
                    found[member.Key] = member.MemberType;
                    bool forbidden = table.TryGetValue(member.Key, out var kind) && kind == DataClass.Forbidden;
                    if (forbidden) continue;
                    foreach (var next in ProjectTypesOf(member.MemberType)) queue.Enqueue(next);
                }
            }

            return found;
        }

        /// <summary>Propriétés calculées de type valeur, exclues du parcours : sans setter, le lecteur et l'écrivain les ignorent.</summary>
        private static readonly string[] ComputedValueProperties =
        {
            "DatedPeriod.Start", "DatedPeriod.End", "ExternalIds.IsEmpty", "PlayerMembership.IsOutsideWorld", "StaffAssignment.IsOutsideWorld",
        };

        [Test]
        public void The_computed_value_properties_excluded_from_the_walk_are_read_only_and_ignored_by_the_reader()
        {
            var types = new[] { typeof(DatedPeriod), typeof(ExternalIds), typeof(PlayerMembership), typeof(StaffAssignment) };
            foreach (var key in ComputedValueProperties)
            {
                var parts = key.Split('.');
                var property = types.Single(t => t.Name == parts[0]).GetProperty(parts[1]);
                Assert.That(property, Is.Not.Null, key);
                Assert.That(property.GetSetMethod(), Is.Null, key + " doit rester sans setter public");
                Assert.That(property.PropertyType.IsValueType, Is.True, key);
            }
        }

        [Test]
        public void Every_property_of_a_real_entity_is_classified_as_admitted_or_forbidden_in_data()
        {
            var table = Classification();
            var found = ReachableMembers(table, typeof(Player), typeof(StaffMember), typeof(Organization), typeof(Tournament));
            var unclassified = found.Where(k => !table.ContainsKey(k)).ToList();
            var vanished = table.Keys.Where(k => !found.Contains(k)).OrderBy(k => k, StringComparer.Ordinal).ToList();
            Assert.That(unclassified, Is.Empty, "propriétés non classées (à ranger dans la table : admis ou interdit dans Data/ pour une entité réelle, puis dans PublicDataRules si interdit) : " + string.Join(", ", unclassified));
            Assert.That(vanished, Is.Empty, "la table cite des propriétés disparues : " + string.Join(", ", vanished));
        }

        [Test]
        public void Each_complement_holds_exactly_the_forbidden_members_of_its_target_plus_the_header()
        {
            var table = Classification();
            string[] header = { "SchemaVersion", "Id", "GameModuleId", "ExternalIds", "Provenance" };

            void Check(Type complement, string target, string contractOwner, params string[] excluded)
            {
                var expected = new SortedSet<string>(header, StringComparer.Ordinal);
                foreach (var pair in table)
                {
                    if (pair.Value != DataClass.Forbidden) continue;
                    var parts = pair.Key.Split('.');
                    if (parts[0] == target && !excluded.Contains(parts[1])) expected.Add(parts[1]);
                    if (parts[0] == contractOwner && parts[1] == "Contract") expected.Add("Contracts");
                }

                var actual = new SortedSet<string>(complement.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name), StringComparer.Ordinal);
                Assert.That(actual.ToList(), Is.EqualTo(expected.ToList()), complement.Name);
            }

            // Aucun défaut sur une personne réelle (ADR-015) : le seul membre interdit que le joueur ne reçoit pas.
            Check(typeof(PlayerComplement), "Player", "PlayerMembership", "Flaws");
            Check(typeof(StaffComplement), "StaffMember", "StaffAssignment");
            Check(typeof(OrganizationComplement), "Organization", null);
            Assert.That(typeof(PlayerComplement).GetProperty("Flaws"), Is.Null);

            // Les clés de correspondance des contrats sont figées : un champ de plus serait lu sans contrôle.
            void Frozen(Type entry, params string[] members) =>
                Assert.That(entry.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).ToList(),
                    Is.EqualTo(members.OrderBy(n => n, StringComparer.Ordinal).ToList()), entry.Name);
            Frozen(typeof(PlayerContractEntry), "OrganizationId", "OrganizationName", "ValidFrom", "Status", "Contract");
            Frozen(typeof(StaffContractEntry), "OrganizationId", "OrganizationName", "Position", "ValidFrom", "Contract");
            // Does.Not.Contain ne vise que les chaînes dans le NUnit d'Unity (3.5) : écrire la condition à la main.
            foreach (var complementType in new[] { typeof(PlayerComplement), typeof(StaffComplement), typeof(OrganizationComplement) })
                Assert.That(typeof(IOriginEntity).IsAssignableFrom(complementType), Is.False, complementType.Name + " : un complément n'a pas d'origine ni d'index commun avec les fiches");
        }

        [Test]
        public void Every_forbidden_property_is_refused_when_it_is_filled_in()
        {
            var personality = new PersonalityProfile { Ambition = 14, Provenance = SourcedProvenance(), Evidence = { new TraitEvidence { Trait = PersonalityTrait.Ambition, Sources = { "Source de test" } } } };
            var refusals = new Dictionary<string, (Action<World> Arrange, string Fragment)>(StringComparer.Ordinal)
            {
                ["Player.Ratings"] = (w => { w.Player = PublicPlayer(); w.Player.Ratings.Add(TestPeople.Ratings(new DateTime(2026, 1, 1))); w.Player.Ratings[0].Provenance = TestPeople.Estimated("Méthode de test."); }, "attributs de jeu interdits dans Data/"),
                ["Player.Personality"] = (w => { w.Player = PublicPlayer(); w.Player.Personality = personality; }, "personnalité interdite dans Data/"),
                ["Player.Temperament"] = (w => { w.Player = PublicPlayer(); w.Player.Temperament = new TemperamentProfile { Composure = 12, Provenance = SourcedProvenance(), Evidence = { new TraitEvidence { Trait = PersonalityTrait.Composure, Sources = { "Source de test" } } } }; }, "tempérament interdit dans Data/"),
                ["Player.Flaws"] = (w => { w.Player = PublicPlayer(); w.Player.Flaws.Add(Flaw.TiltProne); }, "défauts interdits dans Data/"),
                ["PlayerMembership.Contract"] = (w => { w.Player = PublicPlayer(); w.Player.Memberships[1].Contract = new ContractTerms { Status = ContractStatus.Professional, Provenance = SourcedProvenance() }; }, "appartenance : contrat interdit dans Data/"),
                ["Player.Details"] = (w => { w.Player = PublicPlayer(); w.Player.Details = new PlayerDetails { Occupation = Occupation.Student, Languages = { "fr" }, Provenance = SourcedProvenance() }; }, PublicDataRules.DetailsRefused),
                ["StaffMember.Ratings"] = (w =>
                {
                    w.Staff = PublicStaff();
                    var ratings = TestPeople.StaffRatings(new DateTime(2026, 1, 1));
                    ratings.ManManagement = AttributeScale.Neutral;
                    ratings.Provenance = TestPeople.Estimated("Méthode de test.");
                    w.Staff.Ratings.Add(ratings);
                }, "attributs de jeu interdits dans Data/"),
                ["StaffMember.Personality"] = (w => { w.Staff = PublicStaff(); w.Staff.Personality = personality; }, "personnalité interdite dans Data/"),
                ["StaffAssignment.Contract"] = (w => { w.Staff = PublicStaff(); w.Staff.Positions[0].Contract = new ContractTerms { Status = ContractStatus.Professional, Provenance = SourcedProvenance() }; }, "poste : contrat interdit dans Data/"),
                ["StaffMember.Details"] = (w => { w.Staff = PublicStaff(); w.Staff.Details = new StaffDetails { Languages = { "fr" }, Provenance = SourcedProvenance() }; }, PublicDataRules.DetailsRefused),
                ["Organization.Snapshots"] = (w =>
                {
                    w.Org2 = PublicOrganization();
                    var snapshot = TestWorld.Snapshot(new DateTime(2026, 1, 1));
                    snapshot.Climate = null;
                    snapshot.Provenance = SourcedProvenance();
                    w.Org2.Snapshots.Add(snapshot);
                }, "instantanés interdits dans Data/"),
            };

            var expected = Classification().Where(p => p.Value == DataClass.Forbidden).Select(p => p.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();
            Assert.That(refusals.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList(), Is.EqualTo(expected), "chaque propriété interdite a son cas de refus");
            foreach (var key in expected)
            {
                var catalog = Load(refusals[key].Arrange);
                AssertError(catalog, refusals[key].Fragment);
            }
        }

        /// <summary>Cas de remplissage d'une provenance par chemin : clé « type racine : Type.Membre », bloc attendu dans le message et accès.</summary>
        private static Dictionary<string, (string Block, Action<World, Provenance> Set)> PersonProvenancePaths() =>
            new Dictionary<string, (string, Action<World, Provenance>)>(StringComparer.Ordinal)
            {
                ["Player: Player.Provenance"] = ("fichier", (w, p) => { w.Player = PublicPlayer(); w.Player.Provenance = p; }),
                ["Player: PersonIdentity.Provenance"] = ("identité", (w, p) => { w.Player = PublicPlayer(); w.Player.Identity.Provenance = p; }),
                ["Player: Birth.Provenance"] = ("naissance", (w, p) => { w.Player = PublicPlayer(); w.Player.Birth.Provenance = p; }),
                ["Player: PlayerProfile.Provenance"] = ("profil", (w, p) => { w.Player = PublicPlayer(); w.Player.Profile.Provenance = p; }),
                ["Player: PlayerMembership.Provenance"] = ("appartenance", (w, p) => { w.Player = PublicPlayer(); w.Player.Memberships[0].Provenance = p; }),
                ["StaffMember: StaffMember.Provenance"] = ("fichier", (w, p) => { w.Staff = PublicStaff(); w.Staff.Provenance = p; }),
                ["StaffMember: PersonIdentity.Provenance"] = ("identité", (w, p) => { w.Staff = PublicStaff(); w.Staff.Identity.Provenance = p; }),
                ["StaffMember: Birth.Provenance"] = ("naissance", (w, p) => { w.Staff = PublicStaff(); w.Staff.Birth = new Birth { Date = new PartialDate(1990), Provenance = p }; }),
                ["StaffMember: StaffAssignment.Provenance"] = ("poste", (w, p) => { w.Staff = PublicStaff(); w.Staff.Positions[0].Provenance = p; }),
            };

        [Test]
        public void A_note_or_a_doubt_is_refused_on_every_provenance_of_a_real_person()
        {
            var table = Classification();
            var paths = PersonProvenancePaths();

            // Les chemins viennent de la réflexion : une provenance ajoutée à une personne doit recevoir son cas ici.
            var reflected = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var root in new[] { typeof(Player), typeof(StaffMember) })
            {
                foreach (var member in ReachableMemberTypes(table, root).Where(m => m.Value == typeof(Provenance))) reflected.Add(root.Name + ": " + member.Key);
            }

            Assert.That(paths.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList(), Is.EqualTo(reflected.ToList()), "un cas par provenance atteignable depuis une personne");
            Assert.That(table.Where(p => p.Value == DataClass.ForbiddenOnPerson).Select(p => p.Key).OrderBy(k => k, StringComparer.Ordinal).ToList(),
                Is.EqualTo(new[] { "Provenance.Notes", "Provenance.Uncertain" }), "les deux champs de provenance interdits sur une personne");

            foreach (var path in paths)
            {
                var (block, set) = path.Value;
                var note = new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test" }, Notes = "remarque" };
                AssertError(Load(w => set(w, note)), block + " : note interdite");
                var doubt = new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test" }, Uncertain = true, Notes = "doute" };
                AssertError(Load(w => set(w, doubt)), block + " : doute (uncertain) interdit");
            }
        }

        [Test]
        public void The_classification_walk_reaches_the_nested_blocks_and_stops_at_forbidden_roots()
        {
            // Garde du parcours lui-même : sans lui, le test de classification passerait à vide.
            var table = Classification();
            var found = ReachableMembers(table, typeof(Player), typeof(StaffMember), typeof(Organization), typeof(Tournament));
            Assert.That(found, Does.Contain("PersonIdentity.Nickname"));
            Assert.That(found, Does.Contain("DatedPeriod.ValidFrom"));
            Assert.That(found, Does.Contain("TournamentResult.PlaceTo"));
            Assert.That(found, Does.Contain("Provenance.Notes"));
            Assert.That(found, Does.Contain("PlayerMembership.Contract"));
            Assert.That(found, Does.Not.Contain("ContractTerms.MonthlySalary"));
            Assert.That(found, Does.Not.Contain("OrganizationSnapshot.Cash"));
        }

        [Test]
        public void A_fictional_entity_with_an_external_id_is_refused_in_data()
        {
            var externalIds = new ExternalIds { Liquipedia = "Page_Inventee" };
            AssertPublicRefusal(w => w.Player.ExternalIds = externalIds, "identifiant externe");
            AssertPublicRefusal(w => w.Staff.ExternalIds = externalIds, "identifiant externe");
            AssertPublicRefusal(w => w.Org.ExternalIds = externalIds, "identifiant externe");
            AssertPublicRefusal(w => w.Tournament.ExternalIds = externalIds, "identifiant externe");
            AssertNoError(Load(w => w.Player.ExternalIds = new ExternalIds()), "identifiant externe");
        }

        [Test]
        public void A_sourced_provenance_without_a_source_is_refused_by_the_generic_check()
        {
            AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Provenance = new Provenance { Status = ProvenanceStatus.Sourced }; }, "provenance Sourced sans source");
            AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Identity.Provenance = new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "  " } }; }, "provenance Sourced sans source");
            AssertPublicRefusal(w => { w.Tournament = RealTournament(); w.Tournament.Provenance = new Provenance { Status = ProvenanceStatus.Sourced, Sources = { " " } }; }, "provenance Sourced sans source");
        }

        [Test]
        public void A_note_or_a_doubt_about_a_real_person_is_refused_in_data()
        {
            AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Provenance = new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test" }, Notes = "remarque" }; }, "note interdite sur une personne réelle");
            AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Birth.Provenance = new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test" }, Uncertain = true, Notes = "date contredite" }; }, "doute (uncertain) interdit sur une personne réelle");
            AssertPublicRefusal(w => { w.Staff = PublicStaff(); w.Staff.Provenance = new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test" }, Uncertain = true, Notes = "source ambiguë" }; }, "doute (uncertain) interdit sur une personne réelle");
        }

        [Test]
        public void A_complete_birth_date_of_a_real_person_is_refused()
        {
            AssertPublicRefusal(w => { w.Player = PublicPlayer(); w.Player.Birth.Date = new PartialDate(2001, 4, 12); }, "l'année seule");
            AssertPublicRefusal(w => { w.Staff = PublicStaff(); w.Staff.Birth = new Birth { Date = new PartialDate(1990, 6) }; }, "l'année seule");
        }

        [Test]
        public void A_generated_or_custom_entity_is_refused_in_data()
        {
            var generated = TestPeople.FictionalPlayer();
            generated.Id = "gen-joueur-1";
            generated.Origin = EntityOrigin.Generated;
            AssertPublicRefusal(w => w.Player = generated, "n'a pas sa place dans Data/");
            AssertPublicRefusal(w => w.Player = TestPeople.CustomPlayer(), "n'a pas sa place dans Data/");
            AssertPublicRefusal(w => w.Org2 = CustomOrganization(), "n'a pas sa place dans Data/");
        }

        [Test]
        public void The_private_content_errors_name_no_person()
        {
            var catalog = Load(w =>
            {
                w.Player = PublicPlayer();
                w.Player.Personality = PersonalityProfile.Neutral();
                w.Player.Identity.Nickname = "Pseudoinvente";
                w.Player.Identity.GivenName = "Prenominvente";
                w.Player.Identity.FamilyName = "Nominvente";
            });
            AssertError(catalog, "personnalité interdite dans Data/");
            AssertNoPackName(catalog, "pseudoinvente", "prenominvente", "nominvente");
        }

        [Test]
        public void A_real_pack_keeps_its_personality_attributes_and_estimates()
        {
            var catalog = Load(null, root => RealPack(root, player: p =>
            {
                p.Personality = new PersonalityProfile { Ambition = 14, Provenance = SourcedProvenance(), Evidence = { new TraitEvidence { Trait = PersonalityTrait.Ambition, Sources = { "Source de test" } } } };
                p.Temperament = new TemperamentProfile { Composure = 12, Provenance = SourcedProvenance(), Evidence = { new TraitEvidence { Trait = PersonalityTrait.Composure, Sources = { "Source de test" } } } };
            }), RealPackId);
            AssertClean(catalog);
            var player = catalog.Players.Find(p => p.Id == "exemple-reel");
            Assert.That(player.Personality, Is.Not.Null);
            Assert.That(player.Ratings, Is.Not.Empty);
            Assert.That(catalog.Organizations.Find(o => o.Id == "equipe-reelle-test").Snapshots, Is.Not.Empty);
        }

        [Test]
        public void A_real_pack_on_a_copy_of_the_real_data_does_not_block_the_base_game()
        {
            using (var root = TestRoot.Create(false))
            {
                string source = ProjectPaths.DataDirectory(DataFilesTests.FindRoot());
                foreach (var file in Directory.GetFiles(source, "*.json", SearchOption.AllDirectories))
                {
                    string relative = file.Substring(source.Length + 1);
                    if (relative.StartsWith("_cache" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
                    // Ce que dépose un import réel (date d'état, fiches réelles) ne fait pas partie de la structure copiée ici :
                    // le test reste le même avant et après le premier import.
                    if (relative.StartsWith(Path.Combine("world", "data-state") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
                    if (System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(file), "\"origin\"\\s*:\\s*\"Real\"")) continue;
                    string target = Path.Combine(root.Data, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(file, target, true);
                }

                // Le circuit du bloc privé de la structure est un circuit du vrai Data/ (copié ci-dessus), et le joueur du pack y
                // joue : la structure avec son instantané, le staff et le joueur doivent tous se charger.
                string circuit = RealCircuitId(root.Data);
                RealPack(root, org: o => o.Snapshots[0].CircuitId = circuit, player: p => p.Memberships[1].OrganizationId = "equipe-reelle-test");
                var catalog = GameDataCatalog.Load(root.Root, new[] { RealPackId });
                Assert.That(catalog.Errors, Is.Empty, string.Join(", ", catalog.Errors));
                Assert.That(catalog.Warnings, Is.Empty, string.Join(", ", catalog.Warnings));
                Assert.That(catalog.PackOf<Organization>("equipe-reelle-test"), Is.EqualTo(RealPackId));
                Assert.That(catalog.PackOf<StaffMember>("coach-reel-test"), Is.EqualTo(RealPackId));
                Assert.That(catalog.PackOf<Player>("exemple-reel"), Is.EqualTo(RealPackId));
                Assert.That(catalog.Organizations.Exists(o => o.Id == "equipe-reelle-test"), Is.True);
                Assert.That(catalog.Organizations.Find(o => o.Id == "equipe-reelle-test").Snapshots, Is.Not.Empty, "le bloc privé de la structure est chargé");
                Assert.That(catalog.Staff.Exists(s => s.Id == "coach-reel-test"), Is.True);
                Assert.That(catalog.Players.Exists(p => p.Id == "exemple-reel"), Is.True);
                // Seul constat attendu : le doute de la fixture sur deux appartenances aux dates partielles ; aucune fiche écartée.
                Assert.That(catalog.PackIssues, Has.Count.EqualTo(1), string.Join(", ", catalog.PackIssues));
                Assert.That(catalog.PackIssues[0], Does.Contain("pack " + RealPackId + " : joueur exemple-reel : doute : appartenances Active qui se chevauchent peut-être"));
            }
        }

        /// <summary>Identifiant d'un circuit de l'écosystème du vrai Data/ copié (le premier du premier fichier).</summary>
        private static string RealCircuitId(string dataDirectory)
        {
            var ecosystems = EM.Data.Json.JsonDataLoader.LoadDirectory<EcosystemDefinition>(Path.Combine(dataDirectory, "world", "ecosystems"));
            Assert.That(ecosystems, Is.Not.Empty);
            return ecosystems[0].Circuits[0].Id;
        }

        [Test]
        public void An_unknown_entity_type_is_refused_as_a_real_entity_in_data()
        {
            Assert.That(PublicDataRules.Check(new UnlistedEntity()), Has.Some.Contains("absent de la liste blanche"));
        }

        private sealed class UnlistedEntity : IOriginEntity
        {
            public int SchemaVersion { get; set; }
            public string Id => "autre";
            public EntityOrigin Origin => EntityOrigin.Real;
            public Provenance Provenance => null;
            public List<string> Validate() => new List<string>();
        }
    }
}
