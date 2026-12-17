using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using EM.Data;
using EM.Data.Json;
using EM.Sim.Core.Common;
using EM.Tests.Fixtures;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace EM.Tests.DataFiles
{
    /// <summary>
    /// Provenance imposée au chargement, champs obligatoirement écrits, énumérations écrites par le nom d'une seule valeur,
    /// ratios refusés hors de [0, 1] (NaN compris). Les fichiers de chargement sont des copies modifiées du premier fichier
    /// de chaque dossier de Data/, ou, pour un dossier encore vide, d'une fixture écrite par DataJsonWriter.
    /// </summary>
    public sealed class DataValidationTests
    {
        private const string RulesetFolder = "eras/rulesets";
        private const string BuyPolicyFolder = "eras/buy-policies";

        /// <summary>Dossiers que le catalogue exige non vides : une règle datée, un profil d'achat.</summary>
        private static readonly string[] RequiredFolders = { RulesetFolder, BuyPolicyFolder };

        /// <summary>Dossier de Data/, préfixe des erreurs que GameDataCatalog écrit pour ses fichiers, fixture si le dossier est vide.</summary>
        private static readonly object[] Folders =
        {
            new object[] { RulesetFolder, "règles", null },
            new object[] { "world/ecosystems", "écosystème", null },
            new object[] { "world/careers", "profil", null },
            new object[] { "world/params", "paramètres du monde", (Func<object>)(() => TestWorld.WorldParams()) },
            new object[] { "world/rating-models", "modèle de niveau", null },
            new object[] { "world/data-state", "date d'état", (Func<object>)(() => TestDataStates.State(null)) },
            new object[] { "world/import-maps", "table d'import", (Func<object>)(() => TestImportMaps.Map()) },
            new object[] { "teams", "organisation", null },
            new object[] { "players", "joueur", (Func<object>)(() => TestPeople.FictionalPlayer()) },
            new object[] { "staff", "staff", (Func<object>)(() => TestPeople.FictionalStaff()) },
            new object[] { "tournaments", "tournoi", (Func<object>)(() => { var t = TestCompetitionAndMeta.Tournament(); t.MapPool.Clear(); return t; }) },
            new object[] { "eras/tech", "technologie", (Func<object>)(() => TestCompetitionAndMeta.Technology()) },
            new object[] { BuyPolicyFolder, "profil d'achat", null },
        };

        /// <summary>Chaque type de fichier : la fixture valide, dont on remplace la provenance avant de la valider.</summary>
        private static readonly object[] DataTypes =
        {
            new object[] { "CsRuleset", (Func<Provenance, List<string>>)(p => { var x = TestRules.Ruleset(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "EcosystemDefinition", (Func<Provenance, List<string>>)(p => { var x = TestWorld.Ecosystem(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "ModeAProfile", (Func<Provenance, List<string>>)(p => { var x = TestWorld.ModeA(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "WorldParams", (Func<Provenance, List<string>>)(p => { var x = TestWorld.WorldParams(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "RatingModel", (Func<Provenance, List<string>>)(p => { var x = TestRatings.Model(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "DataState", (Func<Provenance, List<string>>)(p => { var x = TestDataStates.State(null); x.Provenance = p; return x.Validate(); }) },
            new object[] { "ImportMap", (Func<Provenance, List<string>>)(p => { var x = TestImportMaps.Map(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "Organization", (Func<Provenance, List<string>>)(p => { var x = TestWorld.Organization(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "Player", (Func<Provenance, List<string>>)(p => { var x = TestPeople.FictionalPlayer(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "StaffMember", (Func<Provenance, List<string>>)(p => { var x = TestPeople.FictionalStaff(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "Tournament", (Func<Provenance, List<string>>)(p => { var x = TestCompetitionAndMeta.Tournament(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "TacticalTechnology", (Func<Provenance, List<string>>)(p => { var x = TestCompetitionAndMeta.Technology(); x.Provenance = p; return x.Validate(); }) },
            new object[] { "BuyPolicy", (Func<Provenance, List<string>>)(p => { var x = TestRules.Policy(); x.Provenance = p; return x.Validate(); }) },
        };

        [TestCaseSource(nameof(Folders))]
        public void A_file_without_provenance_is_reported_at_load(string folder, string prefix, Func<object> fixture)
        {
            string id = null;
            var catalog = LoadWithModifiedFile(folder, fixture, json =>
            {
                id = (string)json["id"];
                Assert.That(json.Remove("provenance"), Is.True);
            });
            Assert.That(catalog.Errors, Is.EqualTo(new[] { prefix + " " + id + " : provenance manquante" }));
        }

        [TestCaseSource(nameof(Folders))]
        public void A_valid_file_of_each_folder_loads_without_error(string folder, string prefix, Func<object> fixture)
        {
            var catalog = LoadWithModifiedFile(folder, fixture, json => { });
            Assert.That(catalog.Errors, Is.Empty, string.Join("\n", catalog.Errors));
        }

        [TestCaseSource(nameof(Folders))]
        public void A_file_without_status_is_refused_at_load(string folder, string prefix, Func<object> fixture)
        {
            var e = Assert.Throws<InvalidDataException>(() => LoadWithModifiedFile(folder, fixture, json =>
                Assert.That(((JObject)json["provenance"]).Remove("status"), Is.True)));
            StringAssert.Contains("provenance.status", e.Message);
        }

        [Test]
        public void A_status_written_by_name_is_read()
        {
            var catalog = LoadWithModifiedFile(BuyPolicyFolder, null, json => json["provenance"]["status"] = "Design");
            Assert.That(catalog.Errors, Is.Empty);
        }

        [Test]
        public void The_unknown_value_of_an_enumeration_is_refused_when_written()
        {
            var e = Assert.Throws<InvalidDataException>(() => LoadWithModifiedFile(BuyPolicyFolder, null, json => json["provenance"]["status"] = "Unknown"));
            StringAssert.Contains("Unknown", e.Message);
        }

        [Test]
        public void A_status_written_as_a_number_is_refused_at_load()
        {
            var e = Assert.Throws<InvalidDataException>(() => LoadWithModifiedFile(BuyPolicyFolder, null, json => json["provenance"]["status"] = 4));
            StringAssert.Contains("provenance.status", e.Message);
        }

        [TestCase("Sourced, Estimated")]
        [TestCase("Estimated,Design")]
        [TestCase("Verified")]
        public void A_status_that_is_not_a_single_name_is_refused_at_load(string status)
        {
            var e = Assert.Throws<InvalidDataException>(() => LoadWithModifiedFile(BuyPolicyFolder, null, json => json["provenance"]["status"] = status));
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

        [Test]
        public void A_rating_model_without_valid_from_is_refused()
        {
            var e = Assert.Throws<InvalidDataException>(() => LoadWithModifiedFile("world/rating-models", null, json =>
                Assert.That(json.Remove("validFrom"), Is.True)));
            StringAssert.Contains("validFrom", e.Message);
        }

        [Test]
        public void A_rating_model_with_an_unknown_attribute_or_role_is_refused()
        {
            var attribute = Assert.Throws<InvalidDataException>(() => LoadWithModifiedFile("world/rating-models", null, json =>
                json["roles"][0]["weights"][0]["attribute"] = "Unknown"));
            StringAssert.Contains("Unknown", attribute.Message);
            var role = Assert.Throws<InvalidDataException>(() => LoadWithModifiedFile("world/rating-models", null, json =>
                json["igl"]["defaultPosition"] = "Goalkeeper"));
            StringAssert.Contains("PlayerRole", role.Message);
            var weight = Assert.Throws<InvalidDataException>(() => LoadWithModifiedFile("world/rating-models", null, json =>
                Assert.That(((JObject)json["roles"][0]["weights"][0]).Remove("weight"), Is.True)));
            StringAssert.Contains("roles[0].weights[0].weight", weight.Message);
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
            var club = TestWorld.Organization();
            club.Snapshots[0].Reputation = double.NaN;
            Assert.That(club.Validate(), Does.Contain("instantané du 2015-01-01 : réputation hors de [0, 1]"));

            club = TestWorld.Organization();
            club.Snapshots[0].Climate.Cohesion = double.NaN;
            Assert.That(club.Validate(), Does.Contain("instantané du 2015-01-01 : cohésion hors de [0, 1]"));

            var profile = TestWorld.ModeA();
            profile.FlawChances[0].Chance = double.NaN;
            Assert.That(profile.Validate(), Does.Contain("probabilité hors de [0, 1] pour le défaut TiltProne"));

            profile = TestWorld.ModeA();
            profile.Occupations[0].Share = double.NaN;
            Assert.That(profile.Validate(), Does.Contain("part négative ou invalide pour Student"));
            Assert.That(profile.Validate(), Does.Contain("les parts d'occupation ne font pas 100 %"));

            var world = TestWorld.WorldParams();
            world.TacticalSophistication = double.NaN;
            Assert.That(world.Validate(), Does.Contain("sophistication tactique hors de [0, 1]"));
        }

        /// <summary>
        /// Charge un Data/ minimal dans un dossier temporaire propre à ce processus et à ce test : une copie, modifiée par le
        /// test, du premier fichier du dossier visé (ou de la fixture si le dossier est vide), et le premier fichier tel quel
        /// de chaque dossier que le catalogue exige non vide (règles datées, profils d'achat). Le dossier est supprimé ensuite.
        /// </summary>
        internal static GameDataCatalog LoadWithModifiedFile(string folder, Func<object> fixture, Action<JObject> modify)
        {
            string root = TemporaryRoot();
            // Structure du vrai Data/ seulement : ni date d'état, ni fiche d'une entité réelle (ce qu'un import y dépose ne change aucun test).
            string sourceData = root + ".structure";
            try
            {
                CopyStructure(ProjectPaths.DataDirectory(DataFilesTests.FindRoot()), sourceData);
                string data = ProjectPaths.DataDirectory(root);
                if (JsonDataLoader.JsonFiles(Path.Combine(sourceData, folder)).Length > 0)
                {
                    // Le vrai Data/ entier : les références du fichier modifié se résolvent comme dans le jeu, sans contexte de fixture.
                    CopyDirectory(sourceData, data);
                    CopyFirstFile(sourceData, data, folder, fixture, modify, overwrite: true);
                    return GameDataCatalog.Load(root);
                }

                foreach (var required in RequiredFolders)
                {
                    if (required != folder) CopyFirstFile(sourceData, data, required, null, null);
                }

                CopyFirstFile(sourceData, data, folder, fixture, modify);
                WriteContext(data, folder);
                return GameDataCatalog.Load(root);
            }
            finally
            {
                DeleteQuietly(root);
                DeleteQuietly(sourceData);
            }
        }

        private static readonly System.Text.RegularExpressions.Regex RealOrigin = new System.Text.RegularExpressions.Regex("\"origin\"\\s*:\\s*\"Real\"");

        /// <summary>Copie les .json de Data/ qui ne dépendent pas d'un import : hors _cache/, hors date d'état, hors entités d'origine Real.</summary>
        private static void CopyStructure(string sourceData, string targetData)
        {
            Directory.CreateDirectory(targetData);
            foreach (var file in Directory.GetFiles(sourceData, "*.json", SearchOption.AllDirectories))
            {
                string relative = file.Substring(sourceData.Length + 1);
                if (relative.StartsWith("_cache" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
                if (relative.StartsWith(Path.Combine("world", "data-state") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
                if (RealOrigin.IsMatch(File.ReadAllText(file))) continue;
                string target = Path.Combine(targetData, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, true);
            }
        }

        /// <summary>
        /// Entités que la fixture du dossier référence, écrites seulement quand le dossier est vide dans Data/ et que la
        /// fixture est donc utilisée (les validateurs entre fichiers ne laissent pas de référence pendante) : l'écosystème de test pour les paramètres du monde et les tournois, les clubs pour les personnes et
        /// les tournois, la technologie de base pour la technologie.
        /// </summary>
        private static void WriteContext(string data, string folder)
        {
            void Write(string subFolder, IDataEntity entity) =>
                DataJsonWriter.WriteFile(Path.Combine(data, subFolder, entity.Id + ".json"), DataJsonWriter.Serialize(entity));

            if (folder == "world/params" || folder == "tournaments" || folder == "players" || folder == "staff") Write("world/ecosystems", TestWorld.Ecosystem());
            if (folder == "players" || folder == "staff" || folder == "tournaments")
            {
                Write("teams", TestWorld.Organization());
                var second = TestWorld.Organization();
                second.Id = "club-deux";
                Write("teams", second);
            }

            if (folder == "eras/tech")
            {
                var tech = TestCompetitionAndMeta.Technology();
                tech.Id = "tech-base";
                tech.Prerequisites.Clear();
                Write("eras/tech", tech);
            }
        }

        /// <summary>Dossier temporaire vide, propre à ce processus et à ce test.</summary>
        internal static string TemporaryRoot()
        {
            string root = Path.Combine(Path.GetTempPath(), "EsportManager.Tests." + Process.GetCurrentProcess().Id + "." + TestContext.CurrentContext.Test.ID);
            DeleteQuietly(root);
            return root;
        }

        /// <summary>Copie tous les .json de Data/ (hors _cache/).</summary>
        private static void CopyDirectory(string sourceData, string targetData)
        {
            foreach (var file in Directory.GetFiles(sourceData, "*.json", SearchOption.AllDirectories))
            {
                string relative = file.Substring(sourceData.Length + 1);
                if (relative.StartsWith("_cache" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
                string target = Path.Combine(targetData, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, true);
            }
        }

        private static void CopyFirstFile(string sourceData, string targetData, string folder, Func<object> fixture, Action<JObject> modify, bool overwrite = false)
        {
            string targetFolder = Directory.CreateDirectory(Path.Combine(targetData, folder)).FullName;
            var files = JsonDataLoader.JsonFiles(Path.Combine(sourceData, folder));
            JObject json;
            string fileName;
            if (files.Length > 0)
            {
                fileName = Path.GetFileName(files[0]);
                if (modify == null)
                {
                    File.Copy(files[0], Path.Combine(targetFolder, fileName), overwrite);
                    return;
                }

                // Lecture sans conversion des dates : une date partielle (« 2019 ») doit rester une chaîne.
                json = JsonDataLoader.ParseObject(File.ReadAllText(files[0]), files[0]);
            }
            else
            {
                Assert.That(fixture, Is.Not.Null, "dossier vide sans fixture : " + folder);
                json = JsonDataLoader.ParseObject(DataJsonWriter.Serialize(fixture()), folder);
                fileName = (string)json["id"] + ".json";
            }

            modify?.Invoke(json);
            File.WriteAllText(Path.Combine(targetFolder, fileName), json.ToString());
        }

        /// <summary>Le nettoyage ne doit pas masquer le verdict du test.</summary>
        internal static void DeleteQuietly(string directory)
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
