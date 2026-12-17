using System.IO;
using EM.Data;
using EM.Data.Json;
using EM.Sim.Core.Common;
using EM.Tests.Fixtures;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace EM.Tests.DataFiles
{
    /// <summary>Table d'import (ADR-046) : type, lecture stricte, règles des validateurs.</summary>
    public sealed partial class DataValidatorTests
    {
        // --- Type ImportMap ---

        [Test]
        public void A_valid_import_map_is_valid()
        {
            Assert.That(TestImportMaps.Map().Validate(), Is.Empty);
        }

        [Test]
        public void An_invalid_import_map_gives_exact_messages()
        {
            var map = TestImportMaps.Map();
            map.Id = null;
            map.GameModuleId = " ";
            map.Source = null;
            map.Provenance = null;
            map.Tiers.Clear();
            Assert.That(map.Validate(), Is.EqualTo(new[] { "identifiant manquant", "jeu manquant", "source manquante", "aucun niveau", "provenance manquante" }));
        }

        [Test]
        public void An_import_tier_without_key_or_circuit_or_with_bad_ids_is_refused()
        {
            var map = TestImportMaps.Map();
            map.Tiers[0].SourceTier = " ";
            map.Tiers[1].CircuitId = null;
            map.Tiers[2].CircuitId = "Circuit Faux";
            map.Tiers.Add(new ImportTier { SourceTier = "niveau-c", SourcePublisherTier = "", CircuitId = "major", RegionId = "Region Fausse" });
            map.Tiers.Add(null);
            Assert.That(map.Validate(), Is.EqualTo(new[]
            {
                "niveau n°1 : niveau de la source manquant",
                "niveau n°2 : circuit manquant",
                "niveau n°3 : circuit invalide (kebab-case ASCII attendu)",
                "niveau n°4 : niveau de l'éditeur vide (null ou un texte non vide)",
                "niveau n°4 : région invalide (kebab-case ASCII attendu)",
                "niveau n°5 : entrée vide",
            }));
        }

        [Test]
        public void A_duplicated_tier_pair_or_region_is_refused()
        {
            var map = TestImportMaps.Map();
            map.Tiers.Add(new ImportTier { SourceTier = "niveau-b", SourcePublisherTier = null, CircuitId = "major" });
            map.Regions.Add(new ImportRegion { SourceRegion = "reg-1", RegionId = "europe" });
            Assert.That(map.Validate(), Is.EqualTo(new[]
            {
                "niveau n°4 : doublon du niveau de la source, du niveau de l'éditeur et du type de niveau",
                "région n°2 : doublon de la région de la source",
            }));
        }

        [Test]
        public void An_entry_after_a_catch_all_of_the_same_tier_is_never_reached()
        {
            var map = TestImportMaps.Map();
            map.Tiers.Add(new ImportTier { SourceTier = "niveau-a", SourcePublisherTier = "editeur-y", CircuitId = "major" });
            Assert.That(map.Validate(), Has.Count.EqualTo(1));
            StringAssert.Contains("niveau n°4 : jamais atteint", map.Validate()[0]);
        }

        [Test]
        public void Tier_entries_differing_only_by_case_are_duplicates_as_the_reader_ignores_case()
        {
            var map = TestImportMaps.Map();
            map.Tiers.Add(new ImportTier { SourceTier = "NIVEAU-B", SourcePublisherTier = null, CircuitId = "major" });
            map.Regions.Add(new ImportRegion { SourceRegion = "REG-1", RegionId = "europe" });
            Assert.That(map.Validate(), Is.EqualTo(new[]
            {
                "niveau n°4 : doublon du niveau de la source, du niveau de l'éditeur et du type de niveau",
                "région n°2 : doublon de la région de la source",
            }));
        }

        [Test]
        public void A_tier_type_makes_a_distinct_entry_and_an_empty_type_is_refused()
        {
            var map = TestImportMaps.Map();
            map.Tiers.Add(new ImportTier { SourceTier = "niveau-b", SourcePublisherTier = null, SourceTierType = "qualif", CircuitId = "major" });
            Assert.That(map.Validate(), Is.Empty, "même niveau, type différent : pas un doublon");
            map.Tiers.Add(new ImportTier { SourceTier = "niveau-c", SourceTierType = " ", CircuitId = "major" });
            Assert.That(map.Validate(), Is.EqualTo(new[] { "niveau n°5 : type de niveau vide (null = aucun type exigé, ou un texte non vide)" }));
        }

        [Test]
        public void An_entry_after_a_catch_all_of_the_same_tier_and_type_is_never_reached_but_another_type_is_fine()
        {
            var map = TestImportMaps.Map();
            map.Tiers.Add(new ImportTier { SourceTier = "niveau-b", SourcePublisherTier = "editeur-y", SourceTierType = "qualif", CircuitId = "major" });
            Assert.That(map.Validate(), Is.Empty);
            map.Tiers.Add(new ImportTier { SourceTier = "niveau-b", SourcePublisherTier = null, SourceTierType = "qualif", CircuitId = "major" });
            map.Tiers.Add(new ImportTier { SourceTier = "niveau-b", SourcePublisherTier = "editeur-z", SourceTierType = "qualif", CircuitId = "major" });
            Assert.That(map.Validate(), Has.Count.EqualTo(1));
            StringAssert.Contains("niveau n°6 : jamais atteint", map.Validate()[0]);
        }

        [Test]
        public void An_import_region_needs_both_values_and_a_valid_id()
        {
            var map = TestImportMaps.Map();
            map.Regions[0].SourceRegion = null;
            map.Regions.Add(new ImportRegion { SourceRegion = "reg-2", RegionId = null });
            map.Regions.Add(new ImportRegion { SourceRegion = "reg-3", RegionId = "Faux Id" });
            map.Regions.Add(null);
            Assert.That(map.Validate(), Is.EqualTo(new[]
            {
                "région n°1 : région de la source manquante",
                "région n°2 : région du jeu manquante",
                "région n°3 : région du jeu invalide (kebab-case ASCII attendu)",
                "région n°4 : entrée vide",
            }));
        }

        [TestCase("sourcePublisherTier", "tiers")]
        [TestCase("sourceTierType", "tiers")]
        [TestCase("regionId", "tiers")]
        public void An_import_tier_field_that_must_be_written_is_refused_when_missing(string field, string list)
        {
            using (var root = TestRoot.Create(false))
            {
                var token = JObject.Parse(DataJsonWriter.Serialize(TestImportMaps.Map()));
                Assert.That(((JObject)token[list][0]).Remove(field), Is.True);
                string path = root.Write(Path.Combine(root.Data, "import-test.json"), token.ToString());
                var e = Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<ImportMap>(path));
                StringAssert.Contains(field, e.Message);
            }
        }

        [Test]
        public void An_import_map_written_with_null_fields_keeps_them()
        {
            var token = JObject.Parse(DataJsonWriter.Serialize(TestImportMaps.Map()));
            Assert.That(token["tiers"][0]["regionId"].Type, Is.EqualTo(JTokenType.Null));
            Assert.That(token["tiers"][1]["sourcePublisherTier"].Type, Is.EqualTo(JTokenType.Null));
        }

        [Test]
        public void An_import_map_with_an_unknown_key_is_refused()
        {
            using (var root = TestRoot.Create(false))
            {
                var token = JObject.Parse(DataJsonWriter.Serialize(TestImportMaps.Map()));
                token["regions"][0]["inconnu"] = 1;
                string path = root.Write(Path.Combine(root.Data, "import-test.json"), token.ToString());
                Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<ImportMap>(path));
            }
        }

        [Test]
        public void The_import_map_file_of_the_repository_is_in_the_style_of_the_writer()
        {
            string path = Path.Combine(ProjectPaths.DataDirectory(DataFilesTests.FindRoot()), "world", "import-maps", "liquipedia-cs.json");
            var map = JsonDataLoader.LoadFile<ImportMap>(path);
            Assert.That(File.ReadAllText(path), Is.EqualTo(DataJsonWriter.Serialize(map)));
            Assert.That(map.Provenance.Status, Is.EqualTo(ProvenanceStatus.Design));
        }

        // --- Règles des validateurs (Data/) ---

        [Test]
        public void A_valid_import_map_loads_without_error()
        {
            AssertClean(Load(w => w.ImportMaps.Add(TestImportMaps.Map())));
        }

        [Test]
        public void At_most_one_import_map_per_game_and_source()
        {
            var catalog = Load(w =>
            {
                w.ImportMaps.Add(TestImportMaps.Map());
                w.ImportMaps.Add(TestImportMaps.Map("import-bis"));
            });
            AssertError(catalog, "table d'import import-test : le jeu cs a déjà une table pour la source source-test (import-bis)");
        }

        [Test]
        public void Import_maps_of_another_source_or_game_are_accepted()
        {
            var catalog = Load(w =>
            {
                w.ImportMaps.Add(TestImportMaps.Map());
                w.ImportMaps.Add(TestImportMaps.Map("import-autre-source", "autre-source"));
                w.ImportMaps.Add(TestImportMaps.Map("import-autre-jeu", "source-test", "autre"));
            });
            AssertNoError(catalog, "a déjà une table");
        }

        [Test]
        public void An_import_map_needs_a_design_provenance()
        {
            var map = TestImportMaps.Map();
            map.Provenance = SourcedProvenance();
            AssertError(Load(w => w.ImportMaps.Add(map)), "table d'import import-test : provenance Design attendue");
        }

        [Test]
        public void An_unknown_circuit_is_refused()
        {
            var map = TestImportMaps.Map();
            map.Tiers[0].CircuitId = "circuit-inconnu";
            AssertError(Load(w => w.ImportMaps.Add(map)), "table d'import import-test : le circuit circuit-inconnu n'existe dans aucun écosystème du jeu cs");
        }

        [Test]
        public void A_circuit_of_the_ecosystem_of_another_game_is_refused()
        {
            var map = TestImportMaps.Map(gameModuleId: "autre");
            AssertError(Load(w => w.ImportMaps.Add(map)), "n'existe dans aucun écosystème du jeu autre");
        }

        [Test]
        public void An_unknown_region_is_refused_in_tiers_and_in_regions()
        {
            var map = TestImportMaps.Map();
            map.Tiers[1].RegionId = "region-inconnue";
            map.Regions[0].RegionId = "autre-region";
            var catalog = Load(w => w.ImportMaps.Add(map));
            AssertError(catalog, "table d'import import-test : la région region-inconnue n'existe dans aucun écosystème du jeu cs");
            AssertError(catalog, "table d'import import-test : la région autre-region n'existe dans aucun écosystème du jeu cs");
        }

        [Test]
        public void An_import_map_missing_provenance_is_reported_at_load()
        {
            var map = TestImportMaps.Map();
            map.Provenance = null;
            var catalog = Load(w => w.ImportMaps.Add(map));
            AssertError(catalog, "table d'import import-test : provenance manquante");
        }
    }
}
