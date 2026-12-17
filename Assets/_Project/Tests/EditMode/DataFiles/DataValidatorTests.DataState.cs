using System;
using System.IO;
using EM.Data;
using EM.Data.Json;
using EM.Sim.Core.Common;
using EM.Tests.Fixtures;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace EM.Tests.DataFiles
{
    /// <summary>Date d'état de Data/ (ADR-043) : type, règles des validateurs, départ de carrière, pack réel d'une autre date.</summary>
    public sealed partial class DataValidatorTests
    {
        private static readonly DateTime StateDay = new DateTime(2026, 3, 5);
        private const string TimeRefused = "départ avec une heure : une date seule est attendue";

        // --- Type DataState ---

        [Test]
        public void A_data_state_with_or_without_a_date_is_valid()
        {
            Assert.That(TestDataStates.State(StateDay).Validate(), Is.Empty);
            Assert.That(TestDataStates.State(null).Validate(), Is.Empty);
        }

        [Test]
        public void An_invalid_data_state_gives_exact_messages()
        {
            var state = TestDataStates.State(StateDay);
            state.Id = null;
            state.GameModuleId = " ";
            state.Provenance = null;
            Assert.That(state.Validate(), Is.EqualTo(new[] { "identifiant manquant", "jeu manquant", "provenance manquante" }));

            var withTime = TestDataStates.State(StateDay.AddHours(3));
            Assert.That(withTime.Validate(), Is.EqualTo(new[] { "date d'état avec une heure : une date complète AAAA-MM-JJ est attendue" }));
        }

        [Test]
        public void A_data_state_file_without_state_date_is_refused_at_load()
        {
            using (var root = TestRoot.Create(false))
            {
                string json = DataJsonWriter.Serialize(TestDataStates.State(null));
                var token = JObject.Parse(json);
                Assert.That(token.Remove("stateDate"), Is.True);
                string path = root.Write(Path.Combine(root.Data, "etat-cs.json"), token.ToString());
                var e = Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<DataState>(path));
                StringAssert.Contains("stateDate", e.Message);
            }
        }

        [Test]
        public void The_data_state_file_of_the_repository_is_in_the_style_of_the_writer()
        {
            string path = Path.Combine(ProjectPaths.DataDirectory(DataFilesTests.FindRoot()), "world", "data-state", "etat-cs.json");
            var state = JsonDataLoader.LoadFile<DataState>(path);
            Assert.That(File.ReadAllText(path), Is.EqualTo(DataJsonWriter.Serialize(state)));
        }

        // --- Règles des validateurs (Data/) ---

        [Test]
        public void At_most_one_data_state_per_game()
        {
            var catalog = Load(w =>
            {
                w.DataStates.Add(TestDataStates.State(StateDay));
                w.DataStates.Add(TestDataStates.State(StateDay, "etat-bis"));
            });
            AssertError(catalog, "date d'état etat-cs : le jeu cs a déjà une date d'état (etat-bis)");
        }

        [Test]
        public void Data_states_of_two_games_are_accepted()
        {
            var catalog = Load(w =>
            {
                w.DataStates.Add(TestDataStates.State(StateDay));
                w.DataStates.Add(TestDataStates.State(null, "etat-autre", "autre"));
            });
            AssertNoError(catalog, "a déjà une date d'état");
        }

        [Test]
        public void A_written_state_date_needs_a_sourced_provenance()
        {
            var catalog = Load(w =>
            {
                var state = TestDataStates.State(StateDay);
                state.Provenance = TestWorld.TestProvenance();
                w.DataStates.Add(state);
            });
            AssertError(catalog, "date d'état etat-cs : provenance Sourced attendue pour une date écrite");
            AssertClean(Load(w => w.DataStates.Add(TestDataStates.State(StateDay))));
        }

        [Test]
        public void A_null_state_date_needs_a_design_provenance()
        {
            var catalog = Load(w =>
            {
                var state = TestDataStates.State(null);
                state.Provenance = SourcedProvenance();
                w.DataStates.Add(state);
            });
            AssertError(catalog, "date d'état etat-cs : provenance Design attendue sans date");
            AssertClean(Load(w => w.DataStates.Add(TestDataStates.State(null))));
        }

        [Test]
        public void A_fictional_world_needs_no_data_state()
        {
            AssertClean(Load());
            AssertClean(Load(w => w.DataStates.Add(TestDataStates.State(null))));
        }

        [Test]
        public void A_real_entity_of_data_needs_a_written_state_date_for_its_game()
        {
            Action<World>[] arrangements =
            {
                w => w.Player = PublicPlayer(),
                w => { w.Staff = PublicStaff(); w.Staff.Positions[0].OrganizationId = "club-test"; },
                w => { w.Org2 = PublicOrganization(); w.Org2.Id = "club-deux"; },
                w => w.Tournament = RealTournament(),
            };
            string[] firsts = { "joueur exemple-reel", "staff coach-reel-test", "structure club-deux", "tournoi tournoi-reel-test" };
            for (int i = 0; i < arrangements.Length; i++)
            {
                var arrange = arrangements[i];
                string expected = "jeu cs : 1 entité(s) réelle(s) de Data/ sans date d'état écrite (premier : " + firsts[i] + ")";
                AssertError(Load(arrange), expected);
                AssertError(Load(w => { arrange(w); w.DataStates.Add(TestDataStates.State(null)); }), expected);
                AssertError(Load(w => { arrange(w); w.DataStates.Add(TestDataStates.State(StateDay, "etat-autre", "autre")); }), expected);
                var withState = Load(w => { arrange(w); w.DataStates.Add(TestDataStates.State(StateDay)); });
                AssertNoError(withState, "sans date d'état écrite");
            }
        }

        [Test]
        public void Real_entities_of_a_pack_are_not_concerned_by_the_state_date_of_data()
        {
            var stateOfData = new DateTime(2025, 3, 8);
            var catalog = Load(w => w.DataStates.Add(TestDataStates.State(stateOfData)),
                root => RealPack(root, manifest: m => m.ReferenceDate = stateOfData, tournament: t => { }), RealPackId);
            Assert.That(catalog.Tournaments.Exists(t => t.Id == "tournoi-reel-test"), Is.True);
            AssertNoError(catalog, "sans date d'état écrite");
            AssertNoError(catalog, "des résultats");
            AssertNoPackName(catalog, "tournoi-reel-test", "exemple-reel");
            Assert.That(catalog.PackIssues.Exists(i => i.Contains("date d'état")), Is.False);

            var withoutState = Load(null, root => RealPack(root, tournament: t => { }), RealPackId);
            AssertNoError(withoutState, "sans date d'état écrite");
        }

        [Test]
        public void A_real_tournament_with_results_must_not_end_on_or_after_the_state_date()
        {
            Action<World, DateTime> arrange = (w, state) =>
            {
                w.Tournament = RealTournament();
                w.DataStates.Add(TestDataStates.State(state));
            };
            var late = Load(w => arrange(w, new DateTime(2025, 3, 8)));
            AssertError(late, "tournoi tournoi-reel-test : des résultats pour un tournoi qui finit le 2025-03-09, le jour de la date d'état de Data/ (2025-03-08) ou après");
            AssertError(Load(w => arrange(w, new DateTime(2025, 3, 9))), "des résultats pour un tournoi qui finit le 2025-03-09, le jour de la date d'état de Data/ (2025-03-09) ou après");
            AssertNoError(Load(w => arrange(w, new DateTime(2025, 3, 10))), "des résultats");
        }

        [Test]
        public void A_real_tournament_result_for_a_structure_dissolved_before_it_started_is_refused()
        {
            Func<PartialDate, GameDataCatalog> load = dissolved => Load(w =>
            {
                w.Tournament = RealTournament();
                w.DataStates.Add(TestDataStates.State(new DateTime(2026, 1, 1)));
                w.Org.DissolvedOn = dissolved;
            });
            string refused = "tournoi tournoi-reel-test : un résultat pour club-test, dissoute (2022-06-01) avant le début du tournoi (2025-03-01)";
            AssertError(load(new PartialDate(2022, 6, 1)), refused);
            AssertError(load(new PartialDate(2025, 3, 1)), "dissoute (2025-03-01) avant le début du tournoi (2025-03-01)");
            AssertNoError(load(new PartialDate(2025, 3, 2)), "avant le début du tournoi");
            AssertNoError(load(new PartialDate(2025)), "avant le début du tournoi");
            AssertNoError(Load(w => { w.Tournament = RealTournament(); w.DataStates.Add(TestDataStates.State(new DateTime(2026, 1, 1))); }), "avant le début du tournoi");
        }

        [Test]
        public void A_fictional_tournament_result_for_a_dissolved_structure_is_not_checked()
        {
            AssertNoError(Load(w => w.Org.DissolvedOn = new PartialDate(2022, 6, 1)), "avant le début du tournoi");
        }

        [Test]
        public void A_future_real_tournament_without_results_is_accepted()
        {
            var catalog = Load(w =>
            {
                w.Tournament = RealTournament();
                w.Tournament.Results.Clear();
                w.DataStates.Add(TestDataStates.State(new DateTime(2025, 3, 8)));
            });
            AssertNoError(catalog, "des résultats");
            AssertNoError(catalog, "sans date d'état écrite");
        }

        [Test]
        public void A_fictional_tournament_with_results_after_the_state_date_is_accepted()
        {
            AssertClean(Load(w => w.DataStates.Add(TestDataStates.State(new DateTime(2025, 3, 8)))));
        }

        // --- Départ de carrière ---

        [Test]
        public void Without_state_date_or_real_pack_any_start_is_accepted()
        {
            var catalog = Load(w => w.DataStates.Add(TestDataStates.State(null)));
            Assert.That(catalog.StateDateOf("cs"), Is.Null);
            Assert.That(catalog.CareerStartIssue("cs", new DateTime(2019, 7, 1)), Is.Null);
            Assert.That(catalog.CareerStartIssue("cs", StateDay.AddHours(5)), Is.EqualTo(TimeRefused));
        }

        [Test]
        public void With_a_state_date_the_start_is_exactly_that_date()
        {
            var catalog = Load(w => w.DataStates.Add(TestDataStates.State(StateDay)));
            Assert.That(catalog.StateDateOf("cs"), Is.EqualTo(StateDay));
            Assert.That(catalog.StateDateOf("autre"), Is.Null);
            Assert.That(catalog.CareerStartIssue("cs", StateDay), Is.Null);
            const string refused = "départ le {0} refusé : la carrière part de la date d'état de Data/, le 2026-03-05";
            Assert.That(catalog.CareerStartIssue("cs", StateDay.AddDays(1)), Is.EqualTo(string.Format(refused, "2026-03-06")));
            Assert.That(catalog.CareerStartIssue("cs", StateDay.AddDays(-1)), Is.EqualTo(string.Format(refused, "2026-03-04")));
            Assert.That(catalog.CareerStartIssue("cs", StateDay.AddTicks(1)), Is.EqualTo(TimeRefused));
            Assert.That(catalog.CareerStartIssue("cs", StateDay.AddHours(5)), Is.EqualTo(TimeRefused));
            Assert.That(catalog.CareerStartIssue("autre", new DateTime(2019, 7, 1)), Is.Null, "la date d'état d'un autre jeu ne s'applique pas");
        }

        [Test]
        public void Without_state_date_a_loaded_real_pack_fixes_the_start_at_its_reference_date()
        {
            var catalog = Load(null, root => RealPack(root), RealPackId);
            Assert.That(catalog.CareerStartIssue("cs", new DateTime(2026, 1, 1)), Is.Null);
            Assert.That(catalog.CareerStartIssue("cs", new DateTime(2026, 1, 2)),
                Is.EqualTo("départ le 2026-01-02 refusé : la carrière part de la date de référence du pack réel " + RealPackId + ", le 2026-01-01"));
            Assert.That(catalog.CareerStartIssue("autre", new DateTime(2026, 1, 2)), Is.Null);
        }

        [Test]
        public void A_custom_pack_does_not_fix_the_start()
        {
            var catalog = Load(null, root => CustomPack(root), CustomPackId);
            Assert.That(catalog.CareerStartIssue("cs", new DateTime(2019, 7, 1)), Is.Null);
        }

        [Test]
        public void The_state_date_takes_precedence_over_the_pack_reference_date()
        {
            var catalog = Load(w => w.DataStates.Add(TestDataStates.State(StateDay)), root => RealPack(root), RealPackId);
            Assert.That(catalog.CareerStartIssue("cs", StateDay), Is.Null);
            StringAssert.Contains("date d'état de Data/", catalog.CareerStartIssue("cs", new DateTime(2026, 1, 1)));
        }

        // --- Pack réel d'une autre date ---

        [Test]
        public void A_real_pack_with_another_reference_date_gets_an_issue_and_is_kept()
        {
            var catalog = Load(w => w.DataStates.Add(TestDataStates.State(StateDay)), root => RealPack(root), RealPackId);
            Assert.That(catalog.PackIssues, Has.Member("pack " + RealPackId + " : date de référence 2026-01-01 différente de la date d'état de Data/ (2026-03-05) : ses blocs décrivent un autre moment"));
            Assert.That(catalog.Packs.Count, Is.EqualTo(1));
            Assert.That(catalog.Players.Exists(p => p.Id == "exemple-reel"), Is.True);
        }

        [Test]
        public void A_real_pack_with_the_same_reference_date_or_no_state_date_gets_no_such_issue()
        {
            var same = Load(w => w.DataStates.Add(TestDataStates.State(new DateTime(2026, 1, 1))), root => RealPack(root), RealPackId);
            Assert.That(same.PackIssues.Exists(i => i.Contains("date d'état")), Is.False, string.Join("\n", same.PackIssues));
            var none = Load(w => w.DataStates.Add(TestDataStates.State(null)), root => RealPack(root), RealPackId);
            Assert.That(none.PackIssues.Exists(i => i.Contains("date d'état")), Is.False);
            var custom = Load(w => w.DataStates.Add(TestDataStates.State(StateDay)), root => CustomPack(root), CustomPackId);
            Assert.That(custom.PackIssues.Exists(i => i.Contains("date d'état")), Is.False);
        }

        [Test]
        public void Missing_state_date_counts_every_real_entity_and_names_the_first()
        {
            var catalog = Load(w =>
            {
                w.Player = PublicPlayer();
                w.Tournament = RealTournament();
            });
            AssertError(catalog, "jeu cs : 2 entité(s) réelle(s) de Data/ sans date d'état écrite (premier : joueur exemple-reel)");
        }

        [Test]
        public void A_written_state_date_needs_a_source_that_carries_the_date()
        {
            var state = TestDataStates.State(StateDay);
            state.Provenance.Sources.Clear();
            state.Provenance.Sources.Add("Source de test, consulté le 2026-03-06");
            var catalog = Load(w => w.DataStates.Add(state));
            AssertError(catalog, "date d'état etat-cs : aucune source ne porte la date 2026-03-05 (forme « consulté le AAAA-MM-JJ », ADR-043)");
            AssertNoPackName(catalog, "source de test");
            var two = TestDataStates.State(StateDay);
            two.Provenance.Sources.Insert(0, "Autre source sans date");
            AssertClean(Load(w => w.DataStates.Add(two)));
        }

        [Test]
        public void A_pack_that_is_neither_real_nor_a_start_gives_no_date_issue_even_with_a_written_reference_date()
        {
            var other = new DateTime(2019, 7, 1);
            foreach (var kind in new[] { PackKind.Custom, PackKind.Names })
            {
                Action<TestRoot> pack = root =>
                {
                    var manifest = TestPacks.Manifest(CustomPackId, kind);
                    manifest.ReferenceDate = other;
                    root.WritePack(manifest);
                };
                var withState = Load(w => w.DataStates.Add(TestDataStates.State(StateDay)), pack, CustomPackId);
                Assert.That(withState.Packs.Count, Is.EqualTo(1), kind.ToString());
                Assert.That(withState.PackIssues.Exists(i => i.Contains("date d'état")), Is.False, kind.ToString());
                Assert.That(withState.CareerStartIssue("cs", StateDay), Is.Null, kind.ToString());
                var without = Load(null, pack, CustomPackId);
                Assert.That(without.CareerStartIssue("cs", new DateTime(2020, 1, 1)), Is.Null, kind.ToString());
                Assert.That(without.CareerStartIssue("cs", other), Is.Null, kind.ToString());
            }
        }
    }
}
