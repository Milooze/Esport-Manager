using System.Collections.Generic;
using System.IO;
using EM.Data;
using EM.Data.Json;
using EM.Sim.Core.Common;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;
using EM.Tests.Fixtures;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace EM.Tests.DataFiles
{
    /// <summary>
    /// Lecture stricte (champs obligatoirement écrits, clé en double, version de schéma) et packs de UserData/ : chargés à
    /// la demande, fiche fautive écartée dans PackIssues sans bloquer Errors.
    /// </summary>
    public sealed class StrictLoadingAndPacksTests
    {
        private static JObject Json(object entity) => JsonDataLoader.ParseObject(DataJsonWriter.Serialize(entity), "test");

        private static List<string> Missing<T>(JObject json) => FieldPresence.Missing(json, typeof(T));

        private static void AssertIssue(GameDataCatalog catalog, string fragment) =>
            Assert.That(catalog.PackIssues.Exists(i => i.Contains(fragment)), Is.True, "attendu « " + fragment + " » dans :\n" + string.Join("\n", catalog.PackIssues));

        // --- Champs obligatoirement écrits ---

        [Test]
        public void A_non_nullable_value_that_is_not_written_is_reported_with_its_path()
        {
            var json = Json(TestWorld.Organization());
            Assert.That(Missing<Organization>(json), Is.Empty);
            ((JObject)json["snapshots"][0]).Remove("hasGamingHouse");
            ((JObject)json["snapshots"][0]["dna"]).Remove("playstyle");
            Assert.That(Missing<Organization>(json), Is.EquivalentTo(new[] { "snapshots[0].dna.playstyle", "snapshots[0].hasGamingHouse" }));
        }

        [Test]
        public void A_nullable_field_marked_must_be_written_needs_its_key_but_accepts_null()
        {
            var json = Json(TestWorld.Organization());
            Assert.That(json["dissolvedOn"].Type, Is.EqualTo(JTokenType.Null), "le writer écrit null explicitement");
            Assert.That(Missing<Organization>(json), Is.Empty);
            json.Remove("dissolvedOn");
            ((JObject)json["snapshots"][0]).Remove("asOf");
            Assert.That(Missing<Organization>(json), Is.EquivalentTo(new[] { "dissolvedOn", "snapshots[0].asOf" }));
        }

        [Test]
        public void A_period_end_must_be_written_even_when_open()
        {
            var json = Json(TestPeople.FictionalPlayer());
            Assert.That(json["memberships"][0]["validUntil"].Type, Is.EqualTo(JTokenType.Null));
            ((JObject)json["memberships"][0]).Remove("validUntil");
            Assert.That(Missing<Player>(json), Is.EqualTo(new[] { "memberships[0].validUntil" }));
        }

        [Test]
        public void A_value_that_may_be_omitted_and_an_optional_nullable_do_not_count_as_missing()
        {
            var json = Json(TestPeople.FictionalPlayer());
            ((JObject)json["provenance"]).Remove("uncertain");
            ((JObject)json["memberships"][0]["contract"]).Remove("buyout");
            json.Remove("externalIds");
            Assert.That(Missing<Player>(json), Is.Empty);
        }

        [Test]
        public void A_file_missing_a_required_field_is_refused_at_load()
        {
            using (var root = TestRoot.Create())
            {
                var json = Json(TestPeople.FictionalPlayer());
                ((JObject)json["profile"]["roles"][0]).Remove("primary");
                string path = root.Write(Path.Combine(root.Data, "players", "joueur-test.json"), json.ToString());
                var e = Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<Player>(path));
                StringAssert.Contains("profile.roles[0].primary", e.Message);
            }
        }

        // --- Clé en double, version de schéma, champ inconnu ---

        [TestCase("{ \"schemaVersion\": 1, \"id\": \"a\", \"id\": \"b\" }", "JSON invalide")]
        [TestCase("[1, 2]", "Objet JSON attendu")]
        [TestCase("{ \"schemaVersion\": 1 } { }", "JSON invalide")]
        public void A_malformed_file_is_refused(string text, string expected)
        {
            using (var root = TestRoot.Create(false))
            {
                string path = root.Write(Path.Combine(root.Data, "teams", "a.json"), text);
                var e = Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<Organization>(path));
                StringAssert.Contains(expected, e.Message);
            }
        }

        [TestCase(null, "Schéma version 0")]
        [TestCase("2", "Schéma version 2")]
        [TestCase("0", "Schéma version 0")]
        [TestCase("\"1\"", "pas un entier")]
        [TestCase("1.5", "pas un entier")]
        public void A_schema_version_other_than_the_current_one_is_refused(string version, string expected)
        {
            using (var root = TestRoot.Create(false))
            {
                var json = Json(TestWorld.Organization());
                if (version == null) json.Remove("schemaVersion");
                else json["schemaVersion"] = JToken.Parse(version);
                string path = root.Write(Path.Combine(root.Data, "teams", "club-test.json"), json.ToString());
                var e = Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<Organization>(path));
                StringAssert.Contains(expected, e.Message);
            }
        }

        [Test]
        public void An_unknown_field_and_an_invalid_partial_date_are_refused()
        {
            using (var root = TestRoot.Create(false))
            {
                var json = Json(TestWorld.Organization());
                json["surnom"] = "x";
                string path = root.Write(Path.Combine(root.Data, "teams", "club-test.json"), json.ToString());
                Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<Organization>(path));

                json.Remove("surnom");
                json["foundedOn"] = "2015-02-30";
                path = root.Write(path, json.ToString());
                var e = Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<Organization>(path));
                StringAssert.Contains("AAAA, AAAA-MM ou AAAA-MM-JJ", e.Message);
            }
        }

        // --- Packs ---

        [Test]
        public void Packs_are_loaded_only_on_request()
        {
            using (var root = TestRoot.Create())
            {
                root.WriteBase("world/ecosystems", TestWorld.Ecosystem());
                root.WriteBase("teams", TestWorld.Organization());
                root.WritePack(TestPacks.Manifest("reel-test", PackKind.Real));
                root.WritePackEntity("reel-test", "players", TestPeople.RealPlayer());

                var without = GameDataCatalog.Load(root.Root);
                Assert.That(without.Packs, Is.Empty);
                Assert.That(without.Players, Is.Empty);
                Assert.That(without.PackIssues, Is.Empty);

                var with = GameDataCatalog.Load(root.Root, new[] { "reel-test" });
                Assert.That(with.Errors, Is.Empty, string.Join("\n", with.Errors));
                Assert.That(with.PackIssues.FindAll(i => !i.Contains(" : doute : ")), Is.Empty, string.Join("\n", with.PackIssues));
                Assert.That(with.Players.Count, Is.EqualTo(1));
                Assert.That(with.PackOf<Player>("exemple-reel"), Is.EqualTo("reel-test"));
            }
        }

        [Test]
        public void An_unknown_pack_is_reported_and_an_invalid_manifest_discards_the_pack()
        {
            using (var root = TestRoot.Create())
            {
                var manifest = TestPacks.Manifest("sans-licence", PackKind.Real);
                manifest.Attribution = null;
                manifest.ReferenceDate = null;
                root.WritePack(manifest);
                root.WritePackEntity("sans-licence", "players", TestPeople.RealPlayer());

                var catalog = GameDataCatalog.Load(root.Root, new[] { "sans-licence", "absent" });
                Assert.That(catalog.Packs, Is.Empty);
                Assert.That(catalog.Players, Is.Empty);
                AssertIssue(catalog, "attribution manquante");
                AssertIssue(catalog, "date de référence manquante");
                AssertIssue(catalog, "manifeste invalide ; pack écarté");
                AssertIssue(catalog, "pack absent : introuvable");
                Assert.That(catalog.Errors, Is.Empty, "un pack fautif ne bloque jamais le jeu de base");
            }
        }

        [Test]
        public void A_manifest_whose_id_differs_from_its_folder_is_refused()
        {
            using (var root = TestRoot.Create())
            {
                root.Write(System.IO.Path.Combine(root.Packs, "dossier", "pack.json"), DataJsonWriter.Serialize(TestPacks.Manifest("autre-id", PackKind.Custom)));
                var catalog = GameDataCatalog.Load(root.Root, new[] { "dossier" });
                Assert.That(catalog.Packs, Is.Empty);
                AssertIssue(catalog, "n'est pas le nom du dossier");
            }
        }

        [Test]
        public void A_names_pack_holds_only_names_and_they_are_resolved_typed_and_dated()
        {
            using (var root = TestRoot.Create())
            {
                root.WritePack(TestPacks.Manifest("noms-test", PackKind.Names));
                root.WritePackEntity("noms-test", "players", TestPeople.CustomPlayer());
                var names = new NamePack
                {
                    SchemaVersion = DataSchema.CurrentVersion,
                    Id = "noms",
                    Names =
                    {
                        new NameEntry { Id = "ladder", Target = NameTarget.Circuit, Name = "Nom d'échelle" },
                        new NameEntry { Id = "ladder", Target = NameTarget.Tier, Name = "Nom de palier" },
                    },
                };
                root.Write(Path.Combine(root.Packs, "noms-test", "names", "noms.json"), DataJsonWriter.Serialize(names));

                var catalog = GameDataCatalog.Load(root.Root, new[] { "noms-test" });
                AssertIssue(catalog, "un pack de noms ne contient que names/");
                Assert.That(catalog.Players, Is.Empty);
                Assert.That(catalog.Names.Resolve("ladder", "neutre", NameTarget.Circuit, null), Is.EqualTo("Nom d'échelle"));
                Assert.That(catalog.Names.Resolve("ladder", "neutre", NameTarget.Tier, null), Is.EqualTo("Nom de palier"));
                Assert.That(catalog.Names.Resolve("ladder", "neutre", NameTarget.Map, null), Is.EqualTo("neutre"), "seules les natures écrites sont remplacées");
            }
        }

        [Test]
        public void An_origin_that_does_not_match_the_kind_of_pack_discards_the_entity()
        {
            using (var root = TestRoot.Create())
            {
                root.WritePack(TestPacks.Manifest("perso-test", PackKind.Custom));
                root.WritePackEntity("perso-test", "players", TestPeople.RealPlayer());
                root.WritePack(TestPacks.Manifest("reel-test", PackKind.Real));
                root.WritePackEntity("reel-test", "players", TestPeople.CustomPlayer());

                var catalog = GameDataCatalog.Load(root.Root, new[] { "perso-test", "reel-test" });
                Assert.That(catalog.Players, Is.Empty);
                AssertIssue(catalog, "origine Real dans un pack Custom");
                AssertIssue(catalog, "origine Custom dans un pack Real");
                AssertIssue(catalog, "fiche écartée");
            }
        }

        [Test]
        public void An_identifier_already_taken_by_the_base_game_or_another_pack_is_refused()
        {
            using (var root = TestRoot.Create())
            {
                root.WriteBase("world/ecosystems", TestWorld.Ecosystem());
                root.WriteBase("teams", TestWorld.Organization());
                var baseGamePlayer = TestPeople.FictionalPlayer();
                baseGamePlayer.Id = "exemple-reel";
                root.WriteBase("players", baseGamePlayer);
                root.WritePack(TestPacks.Manifest("reel-test", PackKind.Real));
                root.WritePackEntity("reel-test", "players", TestPeople.RealPlayer());
                root.WritePack(TestPacks.Manifest("perso-a", PackKind.Custom));
                root.WritePack(TestPacks.Manifest("perso-b", PackKind.Custom));
                root.WritePackEntity("perso-a", "players", TestPeople.CustomPlayer());
                root.WritePackEntity("perso-b", "players", TestPeople.CustomPlayer());

                var catalog = GameDataCatalog.Load(root.Root, new[] { "reel-test", "perso-a", "perso-b" });
                Assert.That(catalog.Errors, Is.Empty, string.Join("\n", catalog.Errors));
                AssertIssue(catalog, "identifiant déjà pris (jeu de base)");
                AssertIssue(catalog, "identifiant déjà pris (pack perso-a)");
                Assert.That(catalog.Players.Count, Is.EqualTo(2), "le joueur de base et celui de perso-a");
                Assert.That(catalog.PackOf<Player>("custom-joueur-1"), Is.EqualTo("perso-a"));
            }
        }

        [Test]
        public void Only_one_real_pack_is_loaded_per_game()
        {
            using (var root = TestRoot.Create())
            {
                root.WritePack(TestPacks.Manifest("reel-un", PackKind.Real));
                root.WritePack(TestPacks.Manifest("reel-deux", PackKind.Real));
                var catalog = GameDataCatalog.Load(root.Root, new[] { "reel-un", "reel-deux" });
                Assert.That(catalog.Packs.ConvertAll(p => p.Id), Is.EqualTo(new[] { "reel-un" }));
                AssertIssue(catalog, "un seul pack réel par partie");
            }
        }

        [Test]
        public void A_dependency_on_a_pack_that_is_not_loaded_is_reported()
        {
            using (var root = TestRoot.Create())
            {
                var manifest = TestPacks.Manifest("perso-test", PackKind.Custom);
                manifest.DependsOn.Add("reel-absent");
                root.WritePack(manifest);
                var catalog = GameDataCatalog.Load(root.Root, new[] { "perso-test" });
                AssertIssue(catalog, "dépend du pack reel-absent, qui n'est pas chargé");
                Assert.That(catalog.Packs.Count, Is.EqualTo(1), "le pack reste chargé : le problème n'est que signalé");
            }
        }

        [Test]
        public void A_faulty_record_is_discarded_without_blocking_the_rest_of_the_pack_or_the_base_game()
        {
            using (var root = TestRoot.Create())
            {
                root.WritePack(TestPacks.Manifest("perso-test", PackKind.Custom));
                root.WritePackEntity("perso-test", "players", TestPeople.CustomPlayer());
                var faulty = TestPeople.CustomPlayer();
                faulty.Id = "custom-joueur-2";
                faulty.Memberships.Add(new PlayerMembership { OrganizationId = "club-test", ValidFrom = new PartialDate(2025), Status = MembershipStatus.Active });
                root.WritePackEntity("perso-test", "players", faulty);
                root.Write(Path.Combine(root.Packs, "perso-test", "players", "illisible.json"), "{ \"schemaVersion\": 1, \"id\": ");

                var catalog = GameDataCatalog.Load(root.Root, new[] { "perso-test" });
                Assert.That(catalog.Errors, Is.Empty);
                Assert.That(catalog.Players.ConvertAll(p => p.Id), Is.EqualTo(new[] { "custom-joueur-1" }));
                AssertIssue(catalog, "custom-joueur-2 : fiche écartée");
                AssertIssue(catalog, "fichier écarté");
            }
        }

        [Test]
        public void A_file_stored_loose_in_the_packs_folder_is_reported_when_listing_packs()
        {
            using (var root = TestRoot.Create())
            {
                root.Write(Path.Combine(root.Packs, "ancien.json"), "{ \"id\": \"ancien\" }");
                root.WritePack(TestPacks.Manifest("perso-test", PackKind.Custom));
                var issues = new List<string>();
                var packs = GameDataCatalog.ListPacks(root.Root, issues);
                Assert.That(packs.ConvertAll(p => p.Id), Is.EqualTo(new[] { "perso-test" }));
                Assert.That(issues.Exists(i => i.Contains("un pack est un dossier")), Is.True);
            }
        }

        [Test]
        public void A_pack_manifest_requires_its_provenance_and_a_provenance_consistent_with_its_kind()
        {
            var real = TestPacks.Manifest("reel-test", PackKind.Real);
            real.Provenance = new Provenance { Status = ProvenanceStatus.Design, Notes = "x" };
            Assert.That(real.Validate(), Does.Contain("un pack de données réelles ne peut pas avoir une provenance Design"));

            var custom = TestPacks.Manifest("perso-test", PackKind.Custom);
            custom.Provenance = new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "s" } };
            Assert.That(custom.Validate(), Does.Contain("un pack personnel a une provenance Design"));

            Assert.That(TestPacks.Manifest("reel-test", PackKind.Real).Validate(), Is.Empty);
            Assert.That(TestPacks.Manifest("noms-test", PackKind.Names).Validate(), Is.Empty);
        }
    }
}
