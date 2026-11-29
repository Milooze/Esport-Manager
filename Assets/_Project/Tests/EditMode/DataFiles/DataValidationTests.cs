using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using EM.Data;
using EM.Sim.Core.Common;
using EM.Tests.Fixtures;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace EM.Tests.DataFiles
{
    /// <summary>
    /// Provenance imposée au chargement, énumérations écrites par le nom d'une seule valeur, ratios refusés hors de [0, 1]
    /// (NaN compris). Les fichiers de chargement sont des copies modifiées des premiers fichiers de Data/.
    /// </summary>
    public sealed class DataValidationTests
    {
        private const string RulesetFolder = "eras/rulesets";
        private const string BuyPolicyFolder = "eras/buy-policies";

        /// <summary>Dossiers que le catalogue exige non vides : une règle datée, un profil d'achat.</summary>
        private static readonly string[] RequiredFolders = { RulesetFolder, BuyPolicyFolder };

        /// <summary>Dossier de Data/ et préfixe des erreurs que GameDataCatalog écrit pour ses fichiers.</summary>
        private static readonly object[] Folders =
        {
            new object[] { RulesetFolder, "règles" },
            new object[] { "world/ecosystems", "écosystème" },
            new object[] { "world/careers", "profil" },
            new object[] { "teams/archetypes", "club" },
            new object[] { BuyPolicyFolder, "profil d'achat" },
        };

        /// <summary>Chaque type de Data/ : la fixture valide, dont on remplace la provenance avant de la valider.</summary>
        private static readonly object[] DataTypes =
        {
            new object[] { "CsRuleset", (Func<Provenance, List<string>>)(p => { var x = TestRules.Ruleset(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "EcosystemDefinition", (Func<Provenance, List<string>>)(p => { var x = TestWorld.Ecosystem(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "ModeAProfile", (Func<Provenance, List<string>>)(p => { var x = TestWorld.ModeA(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "ClubProfile", (Func<Provenance, List<string>>)(p => { var x = TestWorld.Club(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "BuyPolicy", (Func<Provenance, List<string>>)(p => { var x = TestRules.Policy(); x.Provenance = p; return x.Validate(); }) },
        };

        [TestCaseSource(nameof(Folders))]
        public void A_file_without_provenance_is_reported_at_load(string folder, string prefix)
        {
            string id = null;
            var catalog = LoadWithModifiedFile(folder, json =>
            {
                id = (string)json["id"];
                Assert.That(json.Remove("provenance"), Is.True);
            });
            Assert.That(catalog.Errors, Is.EqualTo(new[] { prefix + " " + id + " : provenance manquante" }));
        }

        [TestCaseSource(nameof(Folders))]
        public void A_file_without_status_is_reported_at_load(string folder, string prefix)
        {
            string id = null;
            var catalog = LoadWithModifiedFile(folder, json =>
            {
                id = (string)json["id"];
                Assert.That(((JObject)json["provenance"]).Remove("status"), Is.True);
            });
            Assert.That(catalog.Errors, Is.EqualTo(new[] { prefix + " " + id + " : statut de provenance manquant ou Unknown" }));
        }

        [TestCase("Unknown", "statut de provenance manquant ou Unknown")]
        [TestCase("Design", null)]
        public void A_status_written_by_name_is_read(string status, string expectedError)
        {
            var catalog = LoadWithModifiedFile(BuyPolicyFolder, json => json["provenance"]["status"] = status);
            Assert.That(catalog.Errors.Count, Is.EqualTo(expectedError == null ? 0 : 1));
            if (expectedError != null) StringAssert.EndsWith(expectedError, catalog.Errors[0]);
        }

        [Test]
        public void A_status_written_as_a_number_is_refused_at_load()
        {
            var e = Assert.Throws<InvalidDataException>(() => LoadWithModifiedFile(BuyPolicyFolder, json => json["provenance"]["status"] = 4));
            StringAssert.Contains("provenance.status", e.Message);
        }

        [TestCase("Sourced, Estimated")]
        [TestCase("Estimated,Design")]
        [TestCase("Verified")]
        public void A_status_that_is_not_a_single_name_is_refused_at_load(string status)
        {
            var e = Assert.Throws<InvalidDataException>(() => LoadWithModifiedFile(BuyPolicyFolder, json => json["provenance"]["status"] = status));
            StringAssert.Contains("provenance.status", e.Message);
        }

        [TestCaseSource(nameof(DataTypes))]
        public void Every_data_type_requires_a_provenance_with_a_status(string type, Func<Provenance, List<string>> validateWith)
        {
            Assert.That(validateWith(null), Does.Contain("provenance manquante"), type);
            Assert.That(validateWith(new Provenance()), Does.Contain("statut de provenance manquant ou Unknown"), type);
            Assert.That(validateWith(new Provenance { Status = (ProvenanceStatus)42 }), Does.Contain("statut de provenance inconnu : 42"), type);
            Assert.That(validateWith(TestWorld.TestProvenance()), Is.Empty, type);
        }

        [TestCase(-0.01)]
        [TestCase(1.01)]
        [TestCase(double.NaN)]
        public void A_save_threshold_outside_zero_one_is_refused(double chance)
        {
            var policy = TestRules.Policy();
            policy.SaveBelowWinChance = chance;
            Assert.That(policy.Validate(), Is.EqualTo(new[] { "seuil de save hors de [0, 1]" }));
        }

        [TestCase(0.0)]
        [TestCase(1.0)]
        public void A_save_threshold_on_the_bounds_is_accepted(double chance)
        {
            var policy = TestRules.Policy();
            policy.SaveBelowWinChance = chance;
            Assert.That(policy.Validate(), Is.Empty);
        }

        [Test]
        public void Nan_ratios_are_refused_everywhere()
        {
            var club = TestWorld.Club();
            club.Reputation = double.NaN;
            Assert.That(club.Validate(), Does.Contain("réputation hors de [0, 1]"));

            club = TestWorld.Club();
            club.Dna.Cohesion = double.NaN;
            Assert.That(club.Validate(), Does.Contain("cohésion hors de [0, 1]"));

            var profile = TestWorld.ModeA();
            profile.FlawChances[0].Chance = double.NaN;
            Assert.That(profile.Validate(), Does.Contain("probabilité hors de [0, 1] pour le défaut TiltProne"));

            profile = TestWorld.ModeA();
            profile.Occupations[0].Share = double.NaN;
            Assert.That(profile.Validate(), Does.Contain("part négative ou invalide pour Student"));
            Assert.That(profile.Validate(), Does.Contain("les parts d'occupation ne font pas 100 %"));
        }

        /// <summary>
        /// Charge un Data/ minimal dans un dossier temporaire propre à ce processus et à ce test : une copie du premier
        /// fichier du dossier visé, modifiée par le test, et le premier fichier tel quel de chaque dossier que le catalogue
        /// exige non vide (règles datées, profils d'achat). Le dossier est supprimé ensuite.
        /// </summary>
        private static GameDataCatalog LoadWithModifiedFile(string folder, Action<JObject> modify)
        {
            string sourceData = ProjectPaths.DataDirectory(DataFilesTests.FindRoot());
            string root = Path.Combine(Path.GetTempPath(), "EsportManager.Tests." + Process.GetCurrentProcess().Id + "." + TestContext.CurrentContext.Test.ID);
            DeleteQuietly(root);
            try
            {
                string data = ProjectPaths.DataDirectory(root);
                foreach (var required in RequiredFolders)
                {
                    if (required != folder) CopyFirstFile(sourceData, data, required, null);
                }

                CopyFirstFile(sourceData, data, folder, modify);
                return GameDataCatalog.Load(root);
            }
            finally
            {
                DeleteQuietly(root);
            }
        }

        private static void CopyFirstFile(string sourceData, string targetData, string folder, Action<JObject> modify)
        {
            var files = Directory.GetFiles(Path.Combine(sourceData, folder), "*.json");
            Array.Sort(files, StringComparer.Ordinal);
            string target = Path.Combine(Directory.CreateDirectory(Path.Combine(targetData, folder)).FullName, Path.GetFileName(files[0]));
            if (modify == null)
            {
                File.Copy(files[0], target);
                return;
            }

            var json = JObject.Parse(File.ReadAllText(files[0]));
            modify(json);
            File.WriteAllText(target, json.ToString());
        }

        /// <summary>Le nettoyage ne doit pas masquer le verdict du test.</summary>
        private static void DeleteQuietly(string directory)
        {
            try
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
