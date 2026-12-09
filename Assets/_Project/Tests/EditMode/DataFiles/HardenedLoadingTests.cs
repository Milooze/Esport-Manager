using System;
using System.Collections.Generic;
using System.IO;
using EM.Data;
using EM.Data.Json;
using EM.Sim.Core.Careers;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;
using EM.Tests.Fixtures;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace EM.Tests.DataFiles
{
    /// <summary>
    /// Durcissement de la lecture : packs robustes, entiers et dates stricts, listes jamais écrites null, versions de
    /// schéma hors limites, garde de Data/ (ADR-034).
    /// </summary>
    public sealed class HardenedLoadingTests
    {
        private static JObject Json(object entity) => JsonDataLoader.ParseObject(DataJsonWriter.Serialize(entity), "test");

        private static void AssertIssue(GameDataCatalog catalog, string fragment) =>
            Assert.That(catalog.PackIssues.Exists(i => i.Contains(fragment)), Is.True, "attendu « " + fragment + " » dans :\n" + string.Join("\n", catalog.PackIssues));

        // --- Packs robustes ---

        [Test]
        public void A_list_written_null_is_reported_and_the_pack_still_loads()
        {
            using (var root = TestRoot.Create())
            {
                root.WritePack(TestPacks.Manifest("reel-test", PackKind.Real));
                var json = Json(TestPeople.RealPlayer());
                json["memberships"] = JValue.CreateNull();
                root.Write(Path.Combine(root.Packs, "reel-test", "players", "exemple-reel.json"), json.ToString());

                var catalog = GameDataCatalog.Load(root.Root, new[] { "reel-test" });
                Assert.That(catalog.Errors, Is.Empty);
                Assert.That(catalog.Players, Is.Empty);
                AssertIssue(catalog, "exemple-reel.json");
                AssertIssue(catalog, "liste écrite null");
            }
        }

        [Test]
        public void A_list_written_null_in_the_base_game_is_refused()
        {
            using (var root = TestRoot.Create(false))
            {
                var json = Json(TestWorld.Organization());
                json["formerNames"] = JValue.CreateNull();
                string path = root.Write(Path.Combine(root.Data, "teams", "club-test.json"), json.ToString());
                var e = Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<Organization>(path));
                StringAssert.Contains("liste écrite null", e.Message);
            }
        }

        [Test]
        public void A_key_aimed_at_a_read_only_property_is_refused_like_an_unknown_field()
        {
            // Le lecteur suit le contrat de l'écrivain : une propriété sans setter public n'est ni écrite ni lue.
            using (var root = TestRoot.Create(false))
            {
                var json = Json(TestWorld.Organization());
                json["externalIds"] = new JObject { ["isEmpty"] = true };
                string path = root.Write(Path.Combine(root.Data, "teams", "club-test.json"), json.ToString());
                var e = Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<Organization>(path));
                StringAssert.Contains("isEmpty", e.Message);
            }
        }

        [Test]
        public void The_last_representable_year_is_refused_so_that_the_day_after_never_overflows()
        {
            Assert.That(PartialDate.TryParse("9999", out _), Is.False);
            Assert.That(PartialDate.TryParse("9999-12-31", out _), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => new PartialDate(9999, 12, 31));
            Assert.That(PartialDate.TryParse("9998-12-31", out var last), Is.True);
            Assert.That(last.LatestExclusive, Is.EqualTo(new DateTime(9999, 1, 1)));
        }

        [Test]
        public void A_far_future_date_in_a_pack_discards_the_file_without_blocking_the_load()
        {
            using (var root = TestRoot.Create())
            {
                root.WritePack(TestPacks.Manifest("reel-test", PackKind.Real));
                var json = Json(TestPacks.RealOrganization());
                json["foundedOn"] = "9999-12-31";
                root.Write(Path.Combine(root.Packs, "reel-test", "teams", "equipe-reelle-test.json"), json.ToString());

                var catalog = GameDataCatalog.Load(root.Root, new[] { "reel-test" });
                Assert.That(catalog.Errors, Is.Empty);
                Assert.That(catalog.Organizations, Is.Empty);
                AssertIssue(catalog, "equipe-reelle-test.json");
            }
        }

        [TestCase("99999999999")]
        [TestCase("-1")]
        [TestCase("99999999999999999999999")]
        public void A_schema_version_out_of_range_is_refused_and_a_pack_carrying_it_is_discarded(string version)
        {
            using (var root = TestRoot.Create())
            {
                var manifest = Json(TestPacks.Manifest("reel-test", PackKind.Real));
                manifest["schemaVersion"] = JToken.Parse(version);
                string path = root.Write(Path.Combine(root.Packs, "reel-test", "pack.json"), manifest.ToString());
                Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<PackManifest>(path));

                var catalog = GameDataCatalog.Load(root.Root, new[] { "reel-test" });
                Assert.That(catalog.Errors, Is.Empty);
                Assert.That(catalog.Packs, Is.Empty);
                AssertIssue(catalog, "pack.json");

                var issues = new List<string>();
                Assert.That(GameDataCatalog.ListPacks(root.Root, issues), Is.Empty);
                Assert.That(issues.Exists(i => i.Contains("pack.json")), Is.True);
            }
        }

        // --- Entiers et dates stricts ---

        [Test]
        public void A_decimal_in_an_integer_field_is_refused()
        {
            var profile = Json(TestWorld.ModeA());
            profile["rosterSkillMin"] = 11.5;
            Assert.That(FieldPresence.Missing(profile, typeof(ModeAProfile)).Exists(m => m.StartsWith("rosterSkillMin (", StringComparison.Ordinal)), Is.True);

            var tournament = Json(TestCompetitionAndMeta.Tournament());
            tournament["stages"][0]["bestOf"] = 2.5;
            Assert.That(FieldPresence.Missing(tournament, typeof(Tournament)), Has.Some.StartsWith("stages[0].bestOf ("));

            tournament["stages"][0]["bestOf"] = 3;
            tournament["prizePool"] = 1.5;
            Assert.That(FieldPresence.Missing(tournament, typeof(Tournament)), Has.Some.StartsWith("prizePool ("));

            tournament["prizePool"] = 250000;
            Assert.That(FieldPresence.Missing(tournament, typeof(Tournament)), Is.Empty);
        }

        [Test]
        public void A_decimal_in_an_integer_field_is_refused_at_load()
        {
            using (var root = TestRoot.Create(false))
            {
                var profile = Json(TestWorld.ModeA());
                profile["rosterSkillMin"] = 11.5;
                string path = root.Write(Path.Combine(root.Data, "world", "careers", profile["id"] + ".json"), profile.ToString());
                var e = Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<ModeAProfile>(path));
                StringAssert.Contains("rosterSkillMin", e.Message);
            }
        }

        [TestCase("2026-05")]
        [TestCase("01/05/2026")]
        [TestCase("")]
        [TestCase("2026-01-05T00:30:00+02:00")]
        [TestCase("2026-1-5")]
        [TestCase("2026-02-30")]
        public void A_calendar_date_other_than_yyyy_mm_dd_is_refused(string text)
        {
            using (var root = TestRoot.Create(false))
            {
                var json = Json(TestCompetitionAndMeta.Tournament());
                json["startDate"] = text;
                string path = root.Write(Path.Combine(root.Data, "tournaments", "tournoi-test.json"), json.ToString());
                var e = Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<Tournament>(path));
                StringAssert.Contains("AAAA-MM-JJ", e.Message);
            }
        }

        [Test]
        public void A_calendar_date_is_read_the_same_whatever_the_machine()
        {
            using (var root = TestRoot.Create(false))
            {
                var json = Json(TestCompetitionAndMeta.Tournament());
                json["startDate"] = "2025-03-01";
                string path = root.Write(Path.Combine(root.Data, "tournaments", "tournoi-test.json"), json.ToString());
                var tournament = JsonDataLoader.LoadFile<Tournament>(path);
                Assert.That(tournament.StartDate, Is.EqualTo(new DateTime(2025, 3, 1)));
                Assert.That(tournament.StartDate.Kind, Is.EqualTo(DateTimeKind.Unspecified));
            }
        }

        [Test]
        public void Two_keys_equal_apart_from_their_case_are_refused()
        {
            var e = Assert.Throws<InvalidDataException>(() => JsonDataLoader.ParseObject("{ \"schemaVersion\": 1, \"cash\": 1, \"Cash\": 2 }", "test"));
            StringAssert.Contains("à la casse près", e.Message);
            e = Assert.Throws<InvalidDataException>(() => JsonDataLoader.ParseObject("{ \"a\": [ { \"cash\": 1, \"CASH\": 2 } ] }", "test"));
            StringAssert.Contains("à la casse près", e.Message);
        }

        // --- Contenu de Data/ ---

        [Test]
        public void A_real_entity_with_private_content_in_the_base_game_is_an_error()
        {
            using (var root = TestRoot.Create())
            {
                root.WriteBase("players", TestPeople.RealPlayer());
                var catalog = GameDataCatalog.Load(root.Root);
                Assert.That(catalog.Errors.Exists(m => m.Contains("attributs de jeu interdits dans Data/")), Is.True, string.Join("\n", catalog.Errors));
            }
        }

        [TestCase("players/import/x.json")]
        [TestCase("joueurs/x.json")]
        [TestCase("x.json")]
        [TestCase("eras/x.json")]
        public void A_json_file_outside_a_known_folder_of_data_is_an_error(string relative)
        {
            using (var root = TestRoot.Create())
            {
                root.Write(Path.Combine(root.Data, relative.Replace('/', Path.DirectorySeparatorChar)), "{ }");
                var catalog = GameDataCatalog.Load(root.Root);
                Assert.That(catalog.Errors.Exists(m => m.Contains(relative) && m.Contains("hors d'un dossier connu")), Is.True, string.Join("\n", catalog.Errors));
            }
        }

        [Test]
        public void The_cache_folder_of_data_is_ignored_by_the_guard()
        {
            using (var root = TestRoot.Create())
            {
                root.Write(Path.Combine(root.Data, "_cache", "liquipedia", "page.json"), "{ }");
                var catalog = GameDataCatalog.Load(root.Root);
                Assert.That(catalog.Errors, Is.Empty, string.Join("\n", catalog.Errors));
            }
        }
    }
}
