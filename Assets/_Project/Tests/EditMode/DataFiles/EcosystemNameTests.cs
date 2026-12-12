using System.IO;
using System.Linq;
using EM.Data;
using EM.Data.Json;
using EM.Data.Migrations;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Games.CounterStrike;
using EM.Tests.Fixtures;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace EM.Tests.DataFiles
{
    /// <summary>Noms des paliers et des circuits : chacun porte sa provenance, Sourced ou Design seulement (ADR-041).</summary>
    public sealed class EcosystemNameTests
    {
        private static Provenance Name(ProvenanceStatus status, string source = null, string notes = "Note de test.") =>
            new Provenance
            {
                Status = status,
                Notes = notes,
                Sources = source == null ? new System.Collections.Generic.List<string>() : new System.Collections.Generic.List<string> { source },
            };

        [Test]
        public void A_valid_ecosystem_has_no_error() => Assert.That(TestWorld.Ecosystem().Validate(), Is.Empty);

        [Test]
        public void A_tier_name_without_provenance_is_refused()
        {
            var ecosystem = TestWorld.Ecosystem();
            ecosystem.Tiers[1].NameProvenance = null;
            Assert.That(ecosystem.Validate(), Has.Member("palier t1 : nom : provenance manquante"));
        }

        [Test]
        public void A_circuit_name_without_provenance_is_refused()
        {
            var ecosystem = TestWorld.Ecosystem();
            ecosystem.Circuits[2].NameProvenance = null;
            Assert.That(ecosystem.Validate(), Has.Member("circuit tier2 : nom : provenance manquante"));
        }

        [TestCase(ProvenanceStatus.Unverified)]
        [TestCase(ProvenanceStatus.Estimated)]
        [TestCase(ProvenanceStatus.Unknown)]
        [TestCase((ProvenanceStatus)99)]
        public void A_name_status_other_than_sourced_or_design_is_refused(ProvenanceStatus status)
        {
            var ecosystem = TestWorld.Ecosystem();
            ecosystem.Circuits[0].NameProvenance = Name(status, "Source de test");
            var errors = ecosystem.Validate();
            Assert.That(errors.Any(e => e.StartsWith("circuit ladder : nom : ")), Is.True, string.Join("\n", errors));

            var tierEcosystem = TestWorld.Ecosystem();
            tierEcosystem.Tiers[0].NameProvenance = Name(status, "Source de test");
            errors = tierEcosystem.Validate();
            Assert.That(errors.Any(e => e.StartsWith("palier t0 : nom : ")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void A_sourced_name_without_source_is_refused()
        {
            var ecosystem = TestWorld.Ecosystem();
            ecosystem.Tiers[3].NameProvenance = Name(ProvenanceStatus.Sourced);
            Assert.That(ecosystem.Validate(), Has.Member("palier t3 : nom : provenance Sourced sans source"));
        }

        [Test]
        public void An_uncertain_name_without_notes_is_refused()
        {
            var ecosystem = TestWorld.Ecosystem();
            var provenance = Name(ProvenanceStatus.Design, null, null);
            provenance.Uncertain = true;
            ecosystem.Circuits[3].NameProvenance = provenance;
            Assert.That(ecosystem.Validate(), Has.Member("circuit major : nom : valeur incertaine sans explication dans notes"));
        }

        [Test]
        public void A_design_name_without_notes_is_refused()
        {
            var ecosystem = TestWorld.Ecosystem();
            ecosystem.Tiers[2].NameProvenance = Name(ProvenanceStatus.Design, null, null);
            ecosystem.Circuits[1].NameProvenance = Name(ProvenanceStatus.Design, null, "   ");
            var errors = ecosystem.Validate();
            Assert.That(errors, Has.Member("palier t2 : nom : libellé Design sans notes"));
            Assert.That(errors, Has.Member("circuit league : nom : libellé Design sans notes"));

            var withSource = TestWorld.Ecosystem();
            withSource.Tiers[2].NameProvenance = Name(ProvenanceStatus.Design, "Source de test", null);
            Assert.That(withSource.Validate(), Has.Member("palier t2 : nom : libellé Design sans notes"));
        }

        [Test]
        public void An_empty_name_with_a_null_provenance_gives_both_errors()
        {
            var ecosystem = TestWorld.Ecosystem();
            ecosystem.Tiers[0].DefaultName = "";
            ecosystem.Tiers[0].NameProvenance = null;
            var errors = ecosystem.Validate();
            Assert.That(errors, Has.Member("palier t0 : nom : nom manquant"));
            Assert.That(errors, Has.Member("palier t0 : nom : provenance manquante"));
        }

        [Test]
        public void An_empty_name_with_an_unverified_status_gives_both_errors()
        {
            var ecosystem = TestWorld.Ecosystem();
            ecosystem.Circuits[0].DefaultName = null;
            ecosystem.Circuits[0].NameProvenance = Name(ProvenanceStatus.Unverified, "Source de test");
            var errors = ecosystem.Validate();
            Assert.That(errors, Has.Member("circuit ladder : nom : nom manquant"));
            Assert.That(errors.Any(x => x.StartsWith("circuit ladder : nom : statut Unverified refusé")), Is.True, string.Join(", ", errors));
        }

        [Test]
        public void An_empty_or_missing_name_is_refused()
        {
            var ecosystem = TestWorld.Ecosystem();
            ecosystem.Tiers[0].DefaultName = "";
            ecosystem.Tiers[1].DefaultName = null;
            ecosystem.Circuits[0].DefaultName = "  ";
            var errors = ecosystem.Validate();
            Assert.That(errors, Has.Member("palier t0 : nom : nom manquant"));
            Assert.That(errors, Has.Member("palier t1 : nom : nom manquant"));
            Assert.That(errors, Has.Member("circuit ladder : nom : nom manquant"));
        }

        [Test]
        public void Design_and_sourced_names_are_admitted()
        {
            var ecosystem = TestWorld.Ecosystem();
            ecosystem.Tiers[0].NameProvenance = Name(ProvenanceStatus.Design);
            ecosystem.Tiers[1].NameProvenance = Name(ProvenanceStatus.Sourced, "Titre, https://exemple.test, consulté le 2026-12-12");
            Assert.That(ecosystem.Validate(), Is.Empty);
        }

        [Test]
        public void A_file_that_omits_nameProvenance_is_refused_at_load()
        {
            using (var root = TestRoot.Create(false))
            {
                string path = root.WriteBase("world/ecosystems", TestWorld.Ecosystem());
                JObject json = JsonDataLoader.ParseObject(File.ReadAllText(path), path);
                ((JObject)json["tiers"][0]).Remove("nameProvenance");
                ((JObject)json["circuits"][1]).Remove("nameProvenance");
                File.WriteAllText(path, json.ToString());
                var e = Assert.Throws<InvalidDataException>(() => JsonDataLoader.LoadFile<EcosystemDefinition>(path));
                StringAssert.Contains("tiers[0].nameProvenance", e.Message);
                StringAssert.Contains("circuits[1].nameProvenance", e.Message);
            }
        }

        [Test]
        public void The_ecosystem_files_of_data_load_and_every_name_has_its_provenance()
        {
            var catalog = GameDataCatalog.Load(DataFilesTests.FindRoot());
            Assert.That(catalog.Errors, Is.Empty, string.Join("\n", catalog.Errors));
            Assert.That(catalog.Ecosystems.Count, Is.GreaterThanOrEqualTo(3));
            foreach (var ecosystem in catalog.Ecosystems)
            {
                foreach (var tier in ecosystem.Tiers)
                {
                    AssertNamed(ecosystem.Id + " / " + tier.Id, tier.DefaultName, tier.NameProvenance);
                }

                foreach (var circuit in ecosystem.Circuits)
                {
                    AssertNamed(ecosystem.Id + " / " + circuit.Id, circuit.DefaultName, circuit.NameProvenance);
                }
            }
        }

        [TestCase("moderne-2023", "tier", "tier-open", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2023", "tier", "tier-amateur-open", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2023", "tier", "tier-amateur-intermediate", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2023", "tier", "tier-amateur-main", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2023", "tier", "tier-semipro", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2023", "tier", "tier-2", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2023", "tier", "tier-1", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2023", "tier", "tier-major-qualifier", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2023", "tier", "tier-major", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2023", "circuit", "open-ladder", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2023", "circuit", "open-cups", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2023", "circuit", "league-open", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2023", "circuit", "league-intermediate", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2023", "circuit", "league-main", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2023", "circuit", "league-advanced", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2023", "circuit", "tier2-circuit", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2023", "circuit", "tier1-circuit", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2023", "circuit", "major-qualifier", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2023", "circuit", "major", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-mrq", "tier", "tier-open", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2025-mrq", "tier", "tier-amateur-open", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-mrq", "tier", "tier-amateur-intermediate", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-mrq", "tier", "tier-amateur-main", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-mrq", "tier", "tier-semipro", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-mrq", "tier", "tier-2", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2025-mrq", "tier", "tier-1", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2025-mrq", "tier", "tier-major-qualifier", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-mrq", "tier", "tier-major", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-mrq", "circuit", "open-ladder", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-mrq", "circuit", "open-cups", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2025-mrq", "circuit", "league-open", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-mrq", "circuit", "league-intermediate", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-mrq", "circuit", "league-main", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-mrq", "circuit", "league-advanced", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-mrq", "circuit", "tier2-circuit", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2025-mrq", "circuit", "tier1-circuit", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2025-mrq", "circuit", "major-qualifier", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-mrq", "circuit", "major", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-vrs", "tier", "tier-open", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2025-vrs", "tier", "tier-amateur-open", ProvenanceStatus.Sourced, true)]
        [TestCase("moderne-2025-vrs", "tier", "tier-amateur-intermediate", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-vrs", "tier", "tier-amateur-main", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-vrs", "tier", "tier-semipro", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-vrs", "tier", "tier-2", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2025-vrs", "tier", "tier-1", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2025-vrs", "tier", "tier-major", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-vrs", "circuit", "open-ladder", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-vrs", "circuit", "open-cups", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2025-vrs", "circuit", "league-open", ProvenanceStatus.Sourced, true)]
        [TestCase("moderne-2025-vrs", "circuit", "league-intermediate", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-vrs", "circuit", "league-main", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-vrs", "circuit", "league-advanced", ProvenanceStatus.Sourced, false)]
        [TestCase("moderne-2025-vrs", "circuit", "tier2-circuit", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2025-vrs", "circuit", "tier1-circuit", ProvenanceStatus.Design, false)]
        [TestCase("moderne-2025-vrs", "circuit", "major", ProvenanceStatus.Sourced, false)]
        public void The_name_provenance_of_each_entry_is_fixed(string ecosystemId, string kind, string id, ProvenanceStatus status, bool uncertain)
        {
            var provenance = NameProvenanceOf(ecosystemId, kind, id);
            Assert.That(provenance.Status, Is.EqualTo(status), ecosystemId + " / " + id);
            Assert.That(provenance.Uncertain, Is.EqualTo(uncertain), ecosystemId + " / " + id);
        }

        [Test]
        public void The_table_covers_every_entry_of_the_three_files()
        {
            var catalog = GameDataCatalog.Load(DataFilesTests.FindRoot());
            var ids = new[] { "moderne-2023", "moderne-2025-mrq", "moderne-2025-vrs" };
            Assert.That(ids.Sum(i => catalog.Ecosystems.Single(e => e.Id == i).Tiers.Count + catalog.Ecosystems.Single(e => e.Id == i).Circuits.Count), Is.EqualTo(55));
        }

        [Test]
        public void The_major_qualifier_name_differs_between_2023_and_2025_and_2023_has_no_mrq()
        {
            var catalog = GameDataCatalog.Load(DataFilesTests.FindRoot());
            string name2023 = catalog.Ecosystems.Single(e => e.Id == "moderne-2023").Circuits.Single(c => c.Id == "major-qualifier").DefaultName;
            string name2025 = catalog.Ecosystems.Single(e => e.Id == "moderne-2025-mrq").Circuits.Single(c => c.Id == "major-qualifier").DefaultName;
            Assert.That(name2023, Is.Not.EqualTo(name2025));
            StringAssert.DoesNotContain("MRQ", name2023);
            Assert.That(name2023, Is.EqualTo("Regional Major Rankings (RMR)"));
            Assert.That(name2025, Is.EqualTo("Major Regional Qualifiers (MRQ)"));
        }

        private static Provenance NameProvenanceOf(string ecosystemId, string kind, string id)
        {
            var catalog = GameDataCatalog.Load(DataFilesTests.FindRoot());
            var ecosystem = catalog.Ecosystems.Single(e => e.Id == ecosystemId);
            return kind == "tier" ? ecosystem.Tiers.Single(t => t.Id == id).NameProvenance : ecosystem.Circuits.Single(c => c.Id == id).NameProvenance;
        }

        private static void AssertNamed(string label, string name, Provenance provenance)
        {
            Assert.That(string.IsNullOrWhiteSpace(name), Is.False, label);
            Assert.That(provenance, Is.Not.Null, label);
            Assert.That(provenance.Status == ProvenanceStatus.Sourced || provenance.Status == ProvenanceStatus.Design, Is.True, label);
            if (provenance.Status == ProvenanceStatus.Design)
            {
                Assert.That(provenance.Sources.Any(source => !string.IsNullOrWhiteSpace(source)), Is.True, label + " : nom Design sans source");
            }
        }

        [Test]
        public void The_game_module_carries_the_real_series_name()
        {
            Assert.That(new CounterStrikeModule().DefaultDisplayName, Is.EqualTo("Counter-Strike"));
        }

        [Test]
        public void A_version_0_ecosystem_gets_a_design_name_provenance_on_every_tier_and_circuit()
        {
            using (var root = TestRoot.Create(false))
            {
                var v0 = JsonDataLoader.ParseObject(DataJsonWriter.Serialize(TestWorld.Ecosystem()), "test");
                v0.Remove("schemaVersion");
                foreach (var entry in v0["tiers"].Concat(v0["circuits"])) ((JObject)entry).Remove("nameProvenance");
                v0["tiers"][1]["nameProvenance"] = JObject.FromObject(new { status = "Design", sources = new string[0], notes = "libellé maison" });
                v0["circuits"][0]["nameProvenance"] = JObject.FromObject(new { status = "Sourced", sources = new[] { "Titre, https://exemple.test, consulté le 2026-12-12" } });
                string path = root.Write(Path.Combine(root.Data, "world", "ecosystems", "test-eco.json"), v0.ToString());

                var copy = (JObject)v0.DeepClone();
                Assert.That(DataMigrator.EcosystemToVersion1(v0), Is.Not.Null);
                Assert.That(JToken.DeepEquals(v0, copy), Is.True, "EcosystemToVersion1 ne modifie pas son argument");

                byte[] before = File.ReadAllBytes(path);
                var dry = DataMigrator.Run(root.Root, true);
                Assert.That(dry.Errors, Is.Empty, string.Join("\n", dry.Errors));
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(before), "l'exécution à blanc ne modifie pas le fichier");
                Assert.That(dry.Changes.Any(c => c.Contains("nameProvenance")), Is.True, string.Join("\n", dry.Changes));

                var report = DataMigrator.Run(root.Root, false);
                Assert.That(report.Errors, Is.Empty, string.Join("\n", report.Errors));
                Assert.That(report.Changes, Is.Not.Empty);

                var ecosystem = JsonDataLoader.LoadFile<EcosystemDefinition>(path);
                Assert.That(ecosystem.Validate(), Is.Empty);
                Assert.That(ecosystem.Tiers.Count, Is.EqualTo(4));
                Assert.That(ecosystem.Circuits[0].NameProvenance.Status, Is.EqualTo(ProvenanceStatus.Sourced), "un nameProvenance déjà présent est conservé");
                Assert.That(ecosystem.Tiers[1].NameProvenance.Notes, Is.EqualTo("libellé maison"), "des notes Design déjà présentes sont conservées");
                foreach (var provenance in ecosystem.Tiers.Where((t, i) => i != 1).Select(t => t.NameProvenance).Concat(ecosystem.Circuits.Skip(1).Select(c => c.NameProvenance)))
                {
                    Assert.That(provenance.Status, Is.EqualTo(ProvenanceStatus.Design));
                    Assert.That(provenance.Notes, Is.EqualTo("libellé neutre d'avant l'ADR-041"));
                }

                Assert.That(DataMigrator.Run(root.Root, false).Changes, Is.Empty, "une seconde exécution ne change rien");
            }
        }
    }
}
