using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using EM.Data;
using EM.Data.Json;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;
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
    public sealed class DataValidatorTests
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
                extra?.Invoke(root);
                return GameDataCatalog.Load(root.Root, packs.Length == 0 ? null : packs);
            }
        }

        private static void AssertError(GameDataCatalog catalog, string fragment) =>
            Assert.That(catalog.Errors.Exists(e => e.Contains(fragment)), Is.True, "attendu « " + fragment + " » dans Errors :\n" + string.Join("\n", catalog.Errors));

        private static void AssertPackIssue(GameDataCatalog catalog, string fragment) =>
            Assert.That(catalog.PackIssues.Exists(e => e.Contains(fragment)), Is.True, "attendu « " + fragment + " » dans PackIssues :\n" + string.Join("\n", catalog.PackIssues));

        private static void AssertLeakIssue(GameDataCatalog catalog, string fragment) =>
            Assert.That(catalog.LeakGuardIssues.Exists(e => e.Contains(fragment)), Is.True, "attendu « " + fragment + " » dans LeakGuardIssues :\n" + string.Join("\n", catalog.LeakGuardIssues));

        private static void AssertNoError(GameDataCatalog catalog, string fragment) =>
            Assert.That(catalog.Errors.Exists(e => e.Contains(fragment)), Is.False, "« " + fragment + " » inattendu dans Errors :\n" + string.Join("\n", catalog.Errors));

        /// <summary>Ni erreur, ni problème de pack ; les doutes d'un pack (préfixe « doute : ») ne sont pas des problèmes.</summary>
        private static void AssertClean(GameDataCatalog catalog)
        {
            Assert.That(catalog.Errors, Is.Empty, string.Join("\n", catalog.Errors));
            Assert.That(catalog.LeakGuardIssues, Is.Empty, string.Join("\n", catalog.LeakGuardIssues));
            var problems = catalog.PackIssues.FindAll(i => !i.Contains(" : doute : "));
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        /// <summary>Errors, Warnings et LeakGuardIssues ne citent ni nom ni identifiant d'une entité de pack, sans tenir compte de la casse.</summary>
        private static void AssertNoPackName(GameDataCatalog catalog, params string[] forbidden)
        {
            foreach (var line in catalog.Errors.Concat(catalog.Warnings).Concat(catalog.LeakGuardIssues))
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

        /// <summary>Pack de noms (names/noms.json) d'un pack de la nature donnée.</summary>
        private static void NamesPack(TestRoot root, string packId, PackKind kind, params NameEntry[] entries)
        {
            if (kind == PackKind.Names) root.WritePack(TestPacks.Manifest(packId, kind));
            var names = new NamePack { SchemaVersion = DataSchema.CurrentVersion, Id = "noms" };
            names.Names.AddRange(entries);
            root.Write(Path.Combine(root.Packs, packId, "names", "noms.json"), DataJsonWriter.Serialize(names));
        }

        /// <summary>Copie tout le vrai Data/ (hors _cache) dans la racine temporaire.</summary>
        private static void CopyRealData(TestRoot root)
        {
            string source = ProjectPaths.DataDirectory(DataFilesTests.FindRoot());
            foreach (var file in Directory.GetFiles(source, "*.json", SearchOption.AllDirectories))
            {
                string relative = file.Substring(source.Length + 1);
                if (relative.StartsWith("_cache" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
                string target = Path.Combine(root.Data, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, true);
            }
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

        // --- Garde contre la fuite de noms réels ---

        private const string GuardedFile = "Data/teams/club-test.json";

        /// <summary>Le nom placé dans le fichier de base est signalé : fichier et pack dans LeakGuardIssues (Errors reste vide), détail dans PackIssues, aucun nom réel ni identifiant.</summary>
        private static GameDataCatalog AssertLeak(Action<World> arrange, Action<TestRoot> pack, string file, string detail, params string[] forbidden)
        {
            var catalog = Load(arrange, pack, RealPackId);
            Assert.That(catalog.Errors, Is.Empty, "une fuite n'est pas une erreur bloquante :\n" + string.Join("\n", catalog.Errors));
            Assert.That(catalog.LeakGuardIssues.Exists(e => e.StartsWith("fichier " + file)), Is.True, "LeakGuardIssues :\n" + string.Join("\n", catalog.LeakGuardIssues) + "\nPackIssues :\n" + string.Join("\n", catalog.PackIssues));
            AssertLeakIssue(catalog, "fichier " + file + " : contient un nom d'une entité du pack " + RealPackId + " (détail dans PackIssues)");
            AssertPackIssue(catalog, "garde des noms réels : " + file + " contient un nom de " + detail);
            AssertNoPackName(catalog, forbidden);
            return catalog;
        }

        [Test]
        public void A_real_name_in_a_base_file_is_an_error_without_copying_the_name_or_the_id()
        {
            var catalog = AssertLeak(w => w.Org.DefaultName = "Club EXEMPLE de test", root => RealPack(root), GuardedFile, "le joueur exemple-reel", "exemple", "equipe-reelle-test");
            Assert.That(catalog.LeakGuardIssues.Count, Is.EqualTo(1), string.Join("\n", catalog.LeakGuardIssues));
        }

        [Test]
        public void A_person_alias_is_guarded()
        {
            AssertLeak(w => w.Org.DefaultName = "Pseudoalias Club", root => RealPack(root, player: p => p.Identity.Aliases.Add("PseudoAlias")), GuardedFile, "le joueur exemple-reel", "pseudoalias", "exemple");
        }

        [Test]
        public void A_full_name_is_guarded_but_the_given_name_alone_is_not()
        {
            Action<Player> named = p =>
            {
                p.Identity.GivenName = "Prenomtest";
                p.Identity.FamilyName = "Nomtest";
            };
            AssertLeak(w => w.Org.DefaultName = "Prenomtest Nomtest Club", root => RealPack(root, player: named), GuardedFile, "le joueur exemple-reel", "prenomtest", "nomtest");
            AssertClean(Load(w => w.Org.DefaultName = "Prenomtest Club", root => RealPack(root, player: named), RealPackId));
            AssertClean(Load(w => w.Org.DefaultName = "Nomtest Club", root => RealPack(root, player: named), RealPackId));
        }

        [Test]
        public void A_staff_nickname_is_guarded()
        {
            AssertLeak(w => w.Org2.DefaultName = "Preparateur Inconnu FC", root => RealPack(root, staff: s => s.Identity.Nickname = "Preparateur Inconnu"), "Data/teams/club-deux.json", "le staff coach-reel-test", "preparateur", "coach-reel-test");
        }

        [TestCase("default")]
        [TestCase("short")]
        [TestCase("alias")]
        [TestCase("former-default")]
        [TestCase("former-short")]
        public void Every_organization_name_of_a_pack_is_guarded(string field)
        {
            Action<Organization> org = o =>
            {
                o.DefaultName = "Nomstructure Defaut";
                o.ShortName = "Abrevstruct";
                o.Aliases.Add("Aliasstruct");
                o.FormerNames.Add(new OrganizationName { DefaultName = "Ancienmot Structure", ShortName = "Ancabrev", ValidFrom = new PartialDate(2018), ValidUntil = new PartialDate(2020) });
            };
            string name = field == "default" ? "Nomstructure Defaut" : field == "short" ? "Abrevstruct" : field == "alias" ? "Aliasstruct" : field == "former-default" ? "Ancienmot Structure" : "Ancabrev";
            AssertLeak(w => w.Org.DefaultName = "Le " + name, root => RealPack(root, org: org), GuardedFile, "la structure equipe-reelle-test", "nomstructure", "abrevstruct", "aliasstruct", "ancienmot", "ancabrev", "equipe-reelle-test");
        }

        [Test]
        public void A_pack_tournament_name_is_guarded()
        {
            // Participants et résultats du tournoi réel portent des noms distincts de ceux du tournoi de base : seul son nom le désigne.
            AssertLeak(w => w.Tournament.DefaultName = "Tournoi Inventé Open", root => RealPack(root, tournament: t => RenameTeams(t, null, null)), "Data/tournaments/tournoi-test.json", "le tournoi tournoi-reel-test", "tournoi inventé", "tournoi-reel-test");
        }

        [Test]
        public void An_organization_name_outside_the_world_is_guarded_in_memberships_positions_participants_and_results()
        {
            AssertLeak(w => w.Org.DefaultName = "Ancienne équipe hors du monde", root => RealPack(root), GuardedFile, "le joueur exemple-reel", "ancienne équipe", "exemple");
            Action<StaffMember> staff = s => s.Positions.Add(new StaffAssignment { OrganizationName = "Structure externe de test", Position = StaffPosition.Analyst, ValidFrom = new PartialDate(2024) });
            AssertLeak(w => w.Org.DefaultName = "Structure externe de test", root => RealPack(root, staff: staff), GuardedFile, "le staff coach-reel-test", "structure externe", "coach-reel-test");
            AssertLeak(w => w.Org.DefaultName = "Équipe d'une autre région", root => RealPack(root, tournament: t => { }), GuardedFile, "le tournoi tournoi-reel-test", "autre région", "tournoi-reel-test");
            Action<Tournament> result = t =>
            {
                t.Participants[2].OrganizationName = "Équipe finaliste de test";
                t.Results[1].OrganizationName = "Équipe finaliste de test";
            };
            AssertLeak(w => w.Org.DefaultName = "Équipe finaliste de test", root => RealPack(root, tournament: result), GuardedFile, "le tournoi tournoi-reel-test", "finaliste", "tournoi-reel-test");
        }

        [TestCase(NameTarget.Circuit)]
        [TestCase(NameTarget.Tier)]
        [TestCase(NameTarget.Sponsor)]
        public void Names_of_circuits_tiers_and_sponsors_of_a_names_pack_are_guarded(NameTarget target)
        {
            Action<TestRoot> names = root => NamesPack(root, "noms-reels-test", PackKind.Names, new NameEntry { Id = "id-autre", Target = target, Name = "Nomreel Special" });
            var catalog = Load(w =>
            {
                w.Eco.Circuits[0].DefaultName = "Nomreel Special";
                w.Eco.Tiers[0].DefaultName = "Nomreel Special";
            }, names, "noms-reels-test");
            AssertLeakIssue(catalog, "fichier Data/world/ecosystems/test-eco.json : contient un nom d'une entité du pack noms-reels-test (détail dans PackIssues)");
            AssertPackIssue(catalog, "garde des noms réels : Data/world/ecosystems/test-eco.json contient un nom de le nom " + target + " id-autre du pack de noms noms");
            AssertNoPackName(catalog, "nomreel");
        }

        [Test]
        public void Names_of_maps_items_and_modules_are_not_guarded()
        {
            Action<TestRoot> names = root => NamesPack(root, "noms-reels-test", PackKind.Names,
                new NameEntry { Id = "map-a", Target = NameTarget.Map, Name = "Nomcarte Speciale" },
                new NameEntry { Id = "item-a", Target = NameTarget.Item, Name = "Nomobjet Special" },
                new NameEntry { Id = "cs", Target = NameTarget.GameModule, Name = "Nommodule Special" });
            AssertClean(Load(w => w.Org.DefaultName = "Nomcarte Speciale Nomobjet Special Nommodule Special", names, "noms-reels-test"));
        }

        [Test]
        public void The_names_folder_of_a_real_pack_is_guarded()
        {
            AssertLeak(w => w.Eco.Circuits[1].DefaultName = "Nomreel Special", root =>
            {
                RealPack(root);
                NamesPack(root, RealPackId, PackKind.Real, new NameEntry { Id = "id-autre", Target = NameTarget.Circuit, Name = "Nomreel Special" });
            }, "Data/world/ecosystems/test-eco.json", "le nom Circuit id-autre du pack de noms noms", "nomreel");
        }

        [Test]
        public void A_discarded_pack_entity_still_feeds_the_guard()
        {
            AssertLeak(w => w.Org.DefaultName = "Équipe Inventée", root => RealPack(root, org: o => o.ParentOrganizationId = "equipe-absente"), GuardedFile, "la structure equipe-reelle-test", "inventée", "equipe-reelle-test");
        }

        [Test]
        public void Files_under_the_cache_folder_are_not_guarded()
        {
            var catalog = Load(null, root =>
            {
                RealPack(root);
                root.Write(Path.Combine(root.Data, "_cache", "page.json"), "{ \"defaultName\": \"Exemple\" }");
            }, RealPackId);
            AssertClean(catalog);
        }

        [Test]
        public void The_word_limit_is_tested_only_on_the_side_where_the_term_starts_or_ends_with_a_letter_or_digit()
        {
            AssertClean(Load(w => w.Org.DefaultName = "XExemple Club", root => RealPack(root), RealPackId));
            AssertClean(Load(w => w.Org.DefaultName = "Exemplesque Club", root => RealPack(root), RealPackId));
            AssertLeak(w => w.Org.DefaultName = "Club-Exemple", root => RealPack(root), GuardedFile, "le joueur exemple-reel", "exemple");
            AssertLeak(w => w.Org.DefaultName = "Exemple-Club", root => RealPack(root), GuardedFile, "le joueur exemple-reel", "exemple");

            // Un terme qui finit par une ponctuation : la limite après lui ne compte pas.
            AssertLeak(w => w.Org.DefaultName = "Club Pointfinal.Suite", root => RealPack(root, player: p => p.Identity.Nickname = "Pointfinal."), GuardedFile, "le joueur exemple-reel", "pointfinal");
        }

        [Test]
        public void A_name_written_with_a_json_escape_or_in_another_unicode_form_is_guarded()
        {
            Action<TestRoot> escaped = root =>
            {
                RealPack(root, player: p => p.Identity.Nickname = "Éclair");
                string path = Path.Combine(root.Data, "teams", "club-test.json");
                File.WriteAllText(path, File.ReadAllText(path, Encoding.UTF8).Replace("\"Club de test\"", "\"Club \\u00c9clair\""), new UTF8Encoding(false));
            };
            AssertLeak(null, escaped, GuardedFile, "le joueur exemple-reel", "éclair", "eclair");

            Action<TestRoot> decomposed = root =>
            {
                RealPack(root, player: p => p.Identity.Nickname = "Éclair");
                string path = Path.Combine(root.Data, "teams", "club-test.json");
                File.WriteAllText(path, File.ReadAllText(path, Encoding.UTF8).Replace("\"Club de test\"", "\"Club E\\u0301clair\""), new UTF8Encoding(false));
            };
            AssertLeak(null, decomposed, GuardedFile, "le joueur exemple-reel", "éclair", "eclair");
        }

        [Test]
        public void The_provenance_of_a_base_file_is_not_guarded()
        {
            AssertClean(Load(w =>
            {
                w.Org.Provenance.Notes = "Voir la page Exemple et equipe-reelle-test";
                w.Org.Provenance.Sources.Add("Exemple, https://exemple.test/exemple, consulté le 2026-12-05");
            }, root => RealPack(root), RealPackId));
        }

        [Test]
        public void Ids_and_keys_are_not_guarded()
        {
            // L'identifiant « club-deux » et la clé « defaultName » ne sont pas des valeurs de nom.
            AssertClean(Load(null, root => RealPack(root, player: p => p.Identity.Nickname = "defaultName"), RealPackId));
            AssertClean(Load(null, root => RealPack(root, player: p => p.Identity.Nickname = "club-deux"), RealPackId));
        }

        [Test]
        public void A_real_pack_on_a_copy_of_the_real_data_does_not_block_the_base_game()
        {
            // Une abréviation qui est un mot des sources et un pseudo égal à un nom de carte : aucune fuite, Errors vide.
            Action<TestRoot> arrange = root =>
            {
                RealPack(root, org: o => { o.ShortName = "consulté"; }, player: p => p.Identity.Nickname = "Inferno");
            };
            using (var root = TestRoot.Create(false))
            {
                CopyRealData(root);
                arrange(root);
                var catalog = GameDataCatalog.Load(root.Root, new[] { RealPackId });
                Assert.That(catalog.Errors, Is.Empty, string.Join("\n", catalog.Errors));
                Assert.That(catalog.Warnings, Is.Empty);
                Assert.That(catalog.LeakGuardIssues, Is.Empty, string.Join("\n", catalog.LeakGuardIssues));
            }
        }

        [Test]
        public void The_guard_runs_for_a_names_pack_but_not_for_a_custom_pack()
        {
            Action<TestRoot> names = root => NamesPack(root, "noms-reels-test", PackKind.Names, new NameEntry { Id = "id-autre", Target = NameTarget.Circuit, Name = "Exemple Circuit" });
            AssertLeakIssue(Load(w => w.Org.DefaultName = "Exemple Circuit", names, "noms-reels-test"), "contient un nom d'une entité du pack noms-reels-test");
            AssertClean(Load(w => w.Org.DefaultName = "Exemple Club", CustomPack, CustomPackId));
        }

        [Test]
        public void A_real_name_shorter_than_four_characters_is_guarded_only_as_the_whole_value_of_a_name_field()
        {
            Action<TestRoot> pack = root => RealPack(root, player: p => p.Identity.Nickname = "Zed");
            AssertLeak(w => w.Player.Identity.Nickname = "zED", pack, "Data/players/joueur-test.json", "le joueur exemple-reel", "zed");
            AssertLeak(w => w.Player.Identity.Aliases.Add("Zed"), pack, "Data/players/joueur-test.json", "le joueur exemple-reel", "zed");
            AssertLeak(w => w.Org.ShortName = "Zed", pack, GuardedFile, "le joueur exemple-reel", "zed");

            // Le nom d'un club (defaultName) se compare aussi à la valeur entière ; jamais comme partie d'une valeur, ni avec une autre lettre.
            AssertLeak(w => w.Org.DefaultName = "Zed", pack, GuardedFile, "le joueur exemple-reel", "zed");
            AssertClean(Load(w => w.Org.DefaultName = "Zed Club", pack, RealPackId));
            AssertClean(Load(w => w.Player.Identity.Nickname = "Zed2", pack, RealPackId));
            AssertClean(Load(w => w.Player.Identity.Nickname = "Zéd", pack, RealPackId));
        }

        [Test]
        public void A_short_real_name_is_compared_in_nfc()
        {
            AssertLeak(w => w.Player.Identity.Nickname = "\u00c9a", root => RealPack(root, player: p => p.Identity.Nickname = "E\u0301a"), "Data/players/joueur-test.json", "le joueur exemple-reel", "éa");
        }

        [Test]
        public void A_real_name_written_in_decomposed_form_in_the_pack_is_guarded()
        {
            AssertLeak(w => w.Org.DefaultName = "Club \u00c9clair", root => RealPack(root, player: p => p.Identity.Nickname = "E\u0301clair"), GuardedFile, "le joueur exemple-reel", "éclair", "eclair");
        }

        // --- Entrées d'un pack de noms sans cible : lues d'après l'identifiant dans le jeu de base ---

        private static Action<TestRoot> NamesOnly(params NameEntry[] entries) => root => NamesPack(root, "noms-reels-test", PackKind.Names, entries);

        [TestCase("league")]
        [TestCase("t2")]
        [TestCase("sponsor-a")]
        [TestCase("id-inconnu-du-jeu")]
        public void A_name_entry_without_target_is_guarded_when_its_id_is_a_circuit_a_tier_a_sponsor_or_unknown(string id)
        {
            var catalog = Load(w => w.Org.DefaultName = "Nomreel Sanscible", NamesOnly(new NameEntry { Id = id, Name = "Nomreel Sanscible" }), "noms-reels-test");
            Assert.That(catalog.Errors, Is.Empty);
            AssertLeakIssue(catalog, "fichier " + GuardedFile + " : contient un nom d'une entité du pack noms-reels-test (détail dans PackIssues)");
            AssertPackIssue(catalog, "garde des noms réels : " + GuardedFile + " contient un nom de le nom ");
            AssertNoPackName(catalog, "nomreel");
            Assert.That(catalog.GuardedNameCounts["noms-reels-test"], Is.EqualTo(1));
        }

        [TestCase("map-a")]
        [TestCase("awp")]
        [TestCase("cs")]
        public void A_name_entry_without_target_is_ignored_when_its_id_is_a_map_an_item_or_a_game_module(string id)
        {
            var catalog = Load(w => w.Org.DefaultName = "Nomreel Sanscible", NamesOnly(new NameEntry { Id = id, Name = "Nomreel Sanscible" }), "noms-reels-test");
            AssertClean(catalog);
            Assert.That(catalog.GuardedNameCounts["noms-reels-test"], Is.EqualTo(0));
        }

        private const string Redundant = "pack noms-reels-test : entrée ";
        private const string RedundantTail = " : nom identique à un nom du jeu de base, à retirer du pack local";

        [Test]
        public void A_name_entry_equal_to_a_base_name_is_reported_as_redundant_even_for_the_same_id()
        {
            // Palier « t2 » : nom de base « Tier 2 » ; casse ignorée. Aucune exclusion calculée sur Data/ : le constat vient toujours.
            var same = Load(null, NamesOnly(new NameEntry { Id = "t2", Name = "TIER 2" }), "noms-reels-test");
            AssertLeakIssue(same, Redundant + "t2" + RedundantTail);
            Assert.That(same.GuardedNameCounts["noms-reels-test"], Is.EqualTo(1));
            AssertNoPackName(same, "tier 2");
            Assert.That(same.Errors, Is.Empty);

            // Avec une cible écrite, même résultat.
            AssertLeakIssue(Load(null, NamesOnly(new NameEntry { Id = "t2", Target = NameTarget.Tier, Name = "Tier 2" }), "noms-reels-test"), Redundant + "t2" + RedundantTail);

            // Un vrai nom recopié dans le defaultName du même id : le constat vient aussi (retirer l'entrée sans lire Data/ cacherait la fuite).
            string circuit = TestWorld.Ecosystem().Circuits[0].Id;
            AssertLeakIssue(Load(w => w.Eco.Circuits[0].DefaultName = "Nomreel Special", NamesOnly(new NameEntry { Id = circuit, Name = "Nomreel Special" }), "noms-reels-test"), Redundant + circuit + RedundantTail);
        }

        [Test]
        public void A_name_entry_is_compared_in_nfc_whatever_the_form_written_in_data_or_in_the_pack()
        {
            AssertLeakIssue(Load(w => w.Eco.Tiers[1].DefaultName = "Ligué", NamesOnly(new NameEntry { Id = "t1", Name = "Ligué" }), "noms-reels-test"), Redundant + "t1" + RedundantTail);
            AssertLeakIssue(Load(w => w.Eco.Tiers[1].DefaultName = "Ligué", NamesOnly(new NameEntry { Id = "t1", Name = "Ligué" }), "noms-reels-test"), Redundant + "t1" + RedundantTail);
        }

        [Test]
        public void A_name_entry_that_only_appears_inside_a_longer_name_is_a_leak_but_not_redundant()
        {
            var catalog = Load(w => w.Org.DefaultName = "Tier Deux Special Club", NamesOnly(new NameEntry { Id = "t2", Name = "Tier Deux Special" }), "noms-reels-test");
            AssertLeakIssue(catalog, "contient un nom d'une entité du pack noms-reels-test");
            Assert.That(catalog.LeakGuardIssues.Exists(i => i.Contains("nom identique")), Is.False);
        }

        [Test]
        public void An_unreadable_data_file_is_a_leak_guard_issue_and_not_an_error()
        {
            var catalog = Load(null, root =>
            {
                NamesPack(root, "noms-reels-test", PackKind.Names, new NameEntry { Id = "league", Name = "Nomreel Un" });
                root.Write(Path.Combine(root.Data, "autre", "illisible.json"), "{ pas du json");
            }, "noms-reels-test");
            AssertLeakIssue(catalog, "fichier Data/autre/illisible.json : illisible pour la garde des noms réels");
            Assert.That(catalog.Errors.Exists(e => e.Contains("illisible pour la garde")), Is.False, string.Join("\n", catalog.Errors));
        }

        [Test]
        public void Each_names_pack_is_counted_on_its_own_terms()
        {
            Action<TestRoot> two = root =>
            {
                NamesPack(root, "noms-un", PackKind.Names, new NameEntry { Id = "league", Name = "Nomreel Un" });
                NamesPack(root, "noms-deux", PackKind.Names, new NameEntry { Id = "league", Name = "Nomreel Deux" }, new NameEntry { Id = "tier2", Name = "Nomreel Trois" });
            };
            var catalog = Load(null, two, "noms-un", "noms-deux");
            Assert.That(catalog.GuardedNameCounts["noms-un"], Is.EqualTo(1));
            Assert.That(catalog.GuardedNameCounts["noms-deux"], Is.EqualTo(2));
        }

        [Test]
        public void A_pack_that_gives_no_guarded_name_is_counted_as_zero_and_one_that_does_as_its_distinct_names()
        {
            Action<TestRoot> two = root => NamesPack(root, "noms-reels-test", PackKind.Names,
                new NameEntry { Id = "league", Name = "Nomreel Un" },
                new NameEntry { Id = "tier2", Name = "Nomreel Deux" },
                new NameEntry { Id = "map-a", Name = "Nomcarte Speciale" });
            Assert.That(Load(null, two, "noms-reels-test").GuardedNameCounts["noms-reels-test"], Is.EqualTo(2));
            Assert.That(Load(null, root => RealPack(root), RealPackId).GuardedNameCounts[RealPackId], Is.GreaterThan(0));
            Assert.That(Load().GuardedNameCounts, Is.Empty, "sans pack Real ni Names, la garde ne tourne pas");
        }

        // --- Constats de la garde : liste séparée, non bloquante pour jouer ---

        [Test]
        public void A_coincidence_with_a_fictional_name_is_a_leak_guard_issue_and_not_an_error()
        {
            using (var root = TestRoot.Create(false))
            {
                CopyRealData(root);
                RealPack(root, player: p => p.Identity.Nickname = "Static");
                var catalog = GameDataCatalog.Load(root.Root, new[] { RealPackId });
                Assert.That(catalog.Errors, Is.Empty, string.Join("\n", catalog.Errors));
                Assert.That(catalog.Warnings, Is.Empty);
                Assert.That(catalog.LeakGuardIssues, Is.EqualTo(new[] { "fichier Data/teams/club-crown-static.json : contient un nom d'une entité du pack " + RealPackId + " (détail dans PackIssues)" }));
            }
        }

        // --- Champs de Data/ comparés ---

        [Test]
        public void A_full_name_written_in_two_fields_of_a_base_person_is_guarded_but_a_single_field_is_not()
        {
            Action<Player> named = p =>
            {
                p.Identity.GivenName = "Prenomtest";
                p.Identity.FamilyName = "Nomtest";
            };
            AssertLeak(w =>
            {
                w.Player.Identity.GivenName = "Prenomtest";
                w.Player.Identity.FamilyName = "Nomtest";
            }, root => RealPack(root, player: named), "Data/players/joueur-test.json", "le joueur exemple-reel", "prenomtest", "nomtest");
            AssertClean(Load(w =>
            {
                w.Player.Identity.GivenName = "Prenomtest";
                w.Player.Identity.FamilyName = "Autrenom";
            }, root => RealPack(root, player: named), RealPackId));
        }

        [Test]
        public void The_label_of_a_dated_ruleset_is_not_compared()
        {
            // Un libellé de règles cite des cartes et des armes admises (ADR-031) : ni lui ni aucun label n'est comparé.
            var catalog = Load(w => w.Ruleset.Label = "Tournoi Inventé Open Inferno", root => RealPack(root, tournament: t => RenameTeams(t, "Équipe distincte de test", "Équipe distincte de test"), player: p => p.Identity.Nickname = "Inferno"), RealPackId);
            Assert.That(catalog.PackIssues.FindAll(i => !i.Contains(" : doute : ")), Is.Empty, string.Join(" / ", catalog.PackIssues));
        }

        [Test]
        public void A_term_equal_to_the_display_name_of_a_map_an_item_or_a_module_is_not_guarded()
        {
            var catalog = Load(w =>
            {
                w.Ruleset.MapPool.Add("de_testmap");
                w.Org.DefaultName = "Testmap";
                w.Org2.DefaultName = "Map A";
                w.Player.Identity.Nickname = "AWP";
            }, root => RealPack(root, player: p =>
            {
                p.Identity.Nickname = "Testmap";
                p.Identity.Aliases.Add("map_a");
                p.Identity.Aliases.Add("awp");
            }), RealPackId);
            AssertClean(catalog);
            Assert.That(catalog.GuardedNameCounts[RealPackId], Is.GreaterThan(0), "les autres noms du pack restent gardés");
        }

        [Test]
        public void A_short_name_is_guarded_from_every_source_in_exact_equality_of_the_whole_value()
        {
            // defaultName d'une structure de pack, abrégé en shortName de base.
            AssertLeak(w => w.Org2.ShortName = "Zed", root => RealPack(root, org: o => o.DefaultName = "Zed"), "Data/teams/club-deux.json", "la structure equipe-reelle-test", "zed");
            AssertClean(Load(w => w.Org2.ShortName = "Zed Club", root => RealPack(root, org: o => o.DefaultName = "Zed"), RealPackId));

            // organizationName d'une appartenance de pack, retrouvé dans un participant de base.
            AssertLeak(w => { w.Tournament.Participants[2].OrganizationName = "Abc"; w.Tournament.Results[1].OrganizationName = "Abc"; }, root => RealPack(root, player: p => p.Memberships[0].OrganizationName = "Abc"), "Data/tournaments/tournoi-test.json", "le joueur exemple-reel", "abc");

            // entrée d'un pack de noms.
            var catalog = Load(w => w.Org.DefaultName = "Ab", NamesOnly(new NameEntry { Id = "league", Name = "Ab" }), "noms-reels-test");
            AssertLeakIssue(catalog, "fichier " + GuardedFile + " : contient un nom d'une entité du pack noms-reels-test");
            Assert.That(catalog.GuardedNameCounts["noms-reels-test"], Is.EqualTo(1), "un pack dont le seul nom est court protège un nom");
        }

        [Test]
        public void A_real_entity_discarded_when_read_still_feeds_the_guard()
        {
            // Fiche invalide (code pays) : écartée dès la lecture, son pseudo reste gardé.
            Action<TestRoot> invalid = root => RealPack(root, player: p =>
            {
                p.Identity.Nickname = "Pseudoecarte";
                p.Identity.Nationalities.Add("zzz1");
            });
            AssertLeak(w => w.Org.DefaultName = "Pseudoecarte Club", invalid, GuardedFile, "le joueur exemple-reel", "pseudoecarte");

            // Identifiant déjà pris par une fiche de base : écartée aussi, pseudo gardé.
            Action<TestRoot> duplicate = root => RealPack(root, player: p =>
            {
                p.Id = "joueur-test";
                p.Identity.Nickname = "Pseudodouble";
            });
            var catalog = AssertLeak(w => w.Org.DefaultName = "Pseudodouble Club", duplicate, GuardedFile, "le joueur joueur-test", "pseudodouble");
            AssertPackIssue(catalog, "identifiant déjà pris");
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

        // --- Couverture des sources de termes (une source à la fois) ---

        private static void RenameTeams(Tournament tournament, string participant, string result)
        {
            tournament.Participants[2].OrganizationName = participant ?? "Participant distinct de test";
            tournament.Results[1].OrganizationName = result ?? "Résultat distinct de test";
        }

        [Test]
        public void A_participant_name_alone_of_a_pack_tournament_is_guarded()
        {
            AssertLeak(w => w.Org.DefaultName = "Equipe participante seule", root => RealPack(root, tournament: t => RenameTeams(t, "Equipe participante seule", null)), GuardedFile, "le tournoi tournoi-reel-test", "participante seule", "tournoi-reel-test");
        }

        [Test]
        public void A_result_name_alone_of_a_pack_tournament_is_guarded()
        {
            AssertLeak(w => w.Org.DefaultName = "Equipe classee seule", root => RealPack(root, tournament: t => RenameTeams(t, null, "Equipe classee seule")), GuardedFile, "le tournoi tournoi-reel-test", "classee seule", "tournoi-reel-test");
        }

        [Test]
        public void The_names_of_a_custom_pack_are_not_guarded_even_when_a_real_pack_is_loaded()
        {
            Action<TestRoot> both = root =>
            {
                CustomPack(root);
                NamesPack(root, CustomPackId, PackKind.Custom, new NameEntry { Id = "league", Target = NameTarget.Circuit, Name = "Nomperso Special" });
                RealPack(root);
            };
            var catalog = Load(w => w.Org.DefaultName = "Nomperso Special", both, CustomPackId, RealPackId);
            AssertClean(catalog);
            Assert.That(catalog.GuardedNameCounts.ContainsKey(CustomPackId), Is.False);
        }

        [Test]
        public void The_guard_reports_terms_in_sorted_order_whatever_the_order_they_were_collected_in()
        {
            // Collecte : la structure (« Zulu ») avant le joueur (« Alpha »). Ordre attendu : les termes triés.
            Action<TestRoot> pack = root => RealPack(root, org: o => o.DefaultName = "Zulu Terme", player: p => p.Identity.Nickname = "Alpha Terme");
            var catalog = Load(w => w.Org.DefaultName = "Zulu Terme Alpha Terme", pack, RealPackId);
            var lines = catalog.PackIssues.FindAll(i => i.Contains("garde des noms réels"));
            Assert.That(lines, Is.EqualTo(new[]
            {
                "pack " + RealPackId + " : garde des noms réels : " + GuardedFile + " contient un nom de le joueur exemple-reel",
                "pack " + RealPackId + " : garde des noms réels : " + GuardedFile + " contient un nom de la structure equipe-reelle-test",
            }));
        }

        [Test]
        public void The_guard_reports_the_owners_of_a_term_in_sorted_order()
        {
            // Collecte : le joueur avant la structure écartée (fiche invalide, ajoutée en dernier). Ordre attendu : triés.
            Action<TestRoot> pack = root => RealPack(root, org: o =>
            {
                o.CountryCode = "xx1";
                o.Aliases.Add("Termecommun");
            }, player: p => p.Identity.Nickname = "Termecommun");
            var catalog = Load(w => w.Org.DefaultName = "Termecommun Club", pack, RealPackId);
            var lines = catalog.PackIssues.FindAll(i => i.Contains("garde des noms réels"));
            Assert.That(lines, Is.EqualTo(new[]
            {
                "pack " + RealPackId + " : garde des noms réels : " + GuardedFile + " contient un nom de la structure equipe-reelle-test",
                "pack " + RealPackId + " : garde des noms réels : " + GuardedFile + " contient un nom de le joueur exemple-reel",
            }));
        }

        [Test]
        public void The_guard_reports_in_a_stable_order()
        {
            Action<World> arrange = w =>
            {
                w.Org.DefaultName = "Exemple Pseudoalias Prenomtest Nomtest";
                w.Org2.DefaultName = "Nomstructure Defaut";
            };
            Action<TestRoot> pack = root => RealPack(
                root,
                player: p =>
                {
                    p.Identity.Aliases.Add("Pseudoalias");
                    p.Identity.GivenName = "Prenomtest";
                    p.Identity.FamilyName = "Nomtest";
                },
                org: o => o.DefaultName = "Nomstructure Defaut");
            var first = Load(arrange, pack, RealPackId);
            var second = Load(arrange, pack, RealPackId);
            Assert.That(first.LeakGuardIssues, Is.EqualTo(second.LeakGuardIssues));
            Assert.That(first.PackIssues, Is.EqualTo(second.PackIssues));
            Assert.That(first.PackIssues.FindAll(i => i.Contains("garde des noms réels")).Count, Is.EqualTo(2));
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

        // --- Fichiers d'un pack refusés à la lecture : comptés, noms gardés quand le JSON se relit ---

        private static string WithUnknownField(string path)
        {
            File.WriteAllText(path, File.ReadAllText(path, Encoding.UTF8).Replace("\"schemaVersion\": 1,", "\"schemaVersion\": 1,\n  \"champInconnu\": 1,"), new UTF8Encoding(false));
            return path;
        }

        [Test]
        public void A_pack_file_refused_by_the_strict_read_is_counted_and_its_names_are_still_guarded()
        {
            Action<TestRoot> pack = root =>
            {
                RealPack(root);
                var second = TestPeople.RealPlayer();
                second.Id = "exemple-reel-deux";
                second.Identity.Nickname = "Pseudosouple";
                WithUnknownField(root.WritePackEntity(RealPackId, "players", second));
            };
            var catalog = Load(w => w.Org.DefaultName = "Pseudosouple Club", pack, RealPackId);
            AssertLeakIssue(catalog, "pack " + RealPackId + " : 1 fichier(s) illisible(s) ou écarté(s) à la lecture");
            AssertLeakIssue(catalog, "fichier " + GuardedFile + " : contient un nom d'une entité du pack " + RealPackId);
            AssertNoPackName(catalog, "pseudosouple", "exemple-reel-deux");
            Assert.That(catalog.Errors, Is.Empty);
        }

        [Test]
        public void A_names_file_refused_when_read_is_counted_and_its_names_are_still_guarded()
        {
            // Deux noms du même id sur la même période : Validate refuse le fichier.
            var catalog = Load(w => w.Org.DefaultName = "Nomreel Un Club", NamesOnly(new NameEntry { Id = "league", Name = "Nomreel Un" }, new NameEntry { Id = "league", Name = "Nomreel Deux" }), "noms-reels-test");
            AssertLeakIssue(catalog, "pack noms-reels-test : 1 fichier(s) illisible(s) ou écarté(s) à la lecture");
            AssertLeakIssue(catalog, "fichier " + GuardedFile + " : contient un nom d'une entité du pack noms-reels-test");
            AssertNoPackName(catalog, "nomreel");
            Assert.That(catalog.Errors, Is.Empty);
        }

        [Test]
        public void A_names_file_that_is_not_json_is_counted_without_a_name()
        {
            Action<TestRoot> pack = root =>
            {
                NamesPack(root, "noms-reels-test", PackKind.Names, new NameEntry { Id = "league", Name = "Nomreel Un" });
                root.Write(Path.Combine(root.Packs, "noms-reels-test", "names", "casse.json"), "{ pas du json");
            };
            var catalog = Load(null, pack, "noms-reels-test");
            AssertLeakIssue(catalog, "pack noms-reels-test : 1 fichier(s) illisible(s) ou écarté(s) à la lecture");
            Assert.That(catalog.GuardedNameCounts["noms-reels-test"], Is.EqualTo(1), "le fichier lisible reste gardé");
        }

        [Test]
        public void A_real_entity_discarded_when_read_is_counted_and_a_custom_pack_never_is()
        {
            var duplicate = Load(null, root => RealPack(root, player: p => p.Id = "joueur-test"), RealPackId);
            AssertLeakIssue(duplicate, "pack " + RealPackId + " : 1 fichier(s) illisible(s) ou écarté(s) à la lecture");

            var custom = Load(null, root =>
            {
                CustomPack(root);
                root.Write(Path.Combine(root.Packs, CustomPackId, "players", "casse.json"), "{ pas du json");
            }, CustomPackId);
            Assert.That(custom.LeakGuardIssues, Is.Empty);
        }

        [Test]
        public void A_clean_real_pack_reports_no_unread_file()
        {
            var catalog = Load(null, root => RealPack(root), RealPackId);
            Assert.That(catalog.LeakGuardIssues, Is.Empty);
        }
    }
}
