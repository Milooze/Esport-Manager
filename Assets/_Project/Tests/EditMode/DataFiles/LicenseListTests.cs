using System;
using System.IO;
using System.Linq;
using EM.Data;
using EM.Data.Validation;
using NUnit.Framework;

namespace EM.Tests.DataFiles
{
    /// <summary>Liste des fichiers tirés de Liquipedia dans Data/LICENSES.md (ADR-046) : repérage, bloc généré, contrôle de Tools/validators.</summary>
    public sealed class LicenseListTests
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "em-licences-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_root, "Data", "teams"));
            Directory.CreateDirectory(Path.Combine(_root, "Data", "_cache", "liquipedia"));
        }

        [TearDown]
        public void TearDown()
        {
            try { Directory.Delete(_root, true); } catch (IOException) { }
        }

        private void Write(string relative, string sourcesJson)
        {
            string path = Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "{ \"schemaVersion\": 1, \"provenance\": { \"status\": \"Sourced\", \"sources\": " + sourcesJson + " } }");
        }

        private const string PageSource = "\"Liquipedia, « Equipe Fictive » (CC-BY-SA 3.0) — https://liquipedia.net/counterstrike/index.php?title=Equipe_Fictive&oldid=42 — consulté le 2026-12-14\"";

        private void WriteLicenses(string middle) =>
            File.WriteAllText(Path.Combine(_root, "Data", "LICENSES.md"), "Début\n\n" + LicenseList.BeginMarker + "\n" + middle + "\n" + LicenseList.EndMarker + "\n\nFin\n");

        [Test]
        public void Scan_finds_only_files_sourced_from_liquipedia_and_ignores_the_cache()
        {
            Write("Data/teams/a-equipe.json", "[" + PageSource + "]");
            Write("Data/teams/b-fictive.json", "[\"Invention du projet\"]");
            Write("Data/teams/c-sans.json", "[]");
            Write("Data/_cache/liquipedia/x.json", "[" + PageSource + "]");
            File.WriteAllText(Path.Combine(_root, "Data", "teams", "d-casse.json"), "{ pas du json");
            var entries = LicenseList.Scan(_root);
            Assert.That(entries.Select(e => e.Path), Is.EqualTo(new[] { "Data/teams/a-equipe.json" }));
        }

        [Test]
        public void Check_is_clean_without_liquipedia_files_even_with_no_licenses_file()
        {
            Write("Data/teams/b-fictive.json", "[\"Invention du projet\"]");
            Assert.That(LicenseList.Check(_root), Is.Empty);
        }

        [Test]
        public void Check_fails_for_a_liquipedia_file_missing_from_the_list()
        {
            Write("Data/teams/a-equipe.json", "[" + PageSource + "]");
            WriteLicenses("Aucun fichier.");
            var errors = LicenseList.Check(_root);
            Assert.That(errors.Count, Is.EqualTo(1));
            Assert.That(errors[0], Does.Contain("Data/teams/a-equipe.json").And.Contain("absent de la liste"));
        }

        [Test]
        public void Check_passes_when_the_list_has_every_file()
        {
            Write("Data/teams/a-equipe.json", "[" + PageSource + "]");
            LicenseList.TryUpdate(File.Exists(Path.Combine(_root, "Data", "LICENSES.md")) ? "" : MarkersOnly(), LicenseList.Scan(_root), out string updated, out string problem);
            Assert.That(problem, Is.Null);
            File.WriteAllText(Path.Combine(_root, "Data", "LICENSES.md"), updated);
            Assert.That(LicenseList.Check(_root), Is.Empty);
        }

        private static string MarkersOnly() => "Avant\n" + LicenseList.BeginMarker + "\n" + LicenseList.EndMarker + "\nAprès\n";

        [Test]
        public void Check_fails_when_the_licenses_file_or_its_markers_are_missing()
        {
            Write("Data/teams/a-equipe.json", "[" + PageSource + "]");
            Assert.That(LicenseList.Check(_root).Single(), Does.Contain("illisible ou absent"));
            File.WriteAllText(Path.Combine(_root, "Data", "LICENSES.md"), "- `Data/teams/a-equipe.json` mais sans marqueurs\n");
            Assert.That(LicenseList.Check(_root).Single(), Does.Contain("marqueurs absents"));
        }

        [Test]
        public void A_path_mentioned_outside_the_block_does_not_count()
        {
            Write("Data/teams/a-equipe.json", "[" + PageSource + "]");
            File.WriteAllText(Path.Combine(_root, "Data", "LICENSES.md"), "`Data/teams/a-equipe.json`\n" + LicenseList.BeginMarker + "\nvide\n" + LicenseList.EndMarker + "\n");
            Assert.That(LicenseList.Check(_root).Single(), Does.Contain("absent de la liste"));
        }

        [Test]
        public void The_block_is_sorted_short_and_idempotent_and_the_rest_of_the_file_is_untouched()
        {
            Write("Data/teams/b-equipe.json", "[" + PageSource + "]");
            Write("Data/teams/a-equipe.json", "[" + PageSource + ", \"Liquipedia (https://liquipedia.net/counterstrike/), API MediaWiki — consulté le 2026-12-14\"]");
            string original = "Avant\n\n" + LicenseList.BeginMarker + "\nvieux contenu\n" + LicenseList.EndMarker + "\n\nAprès, intact.\n";
            Assert.That(LicenseList.TryUpdate(original, LicenseList.Scan(_root), out string once, out _), Is.True);
            Assert.That(LicenseList.TryUpdate(once, LicenseList.Scan(_root), out string twice, out _), Is.True);
            Assert.That(twice, Is.EqualTo(once));
            Assert.That(once, Does.StartWith("Avant\n\n").And.EndWith("\n\nAprès, intact.\n").And.Not.Contain("vieux contenu"));
            Assert.That(once.IndexOf("a-equipe.json", StringComparison.Ordinal), Is.LessThan(once.IndexOf("b-equipe.json", StringComparison.Ordinal)));
            Assert.That(once, Does.Contain("« Equipe Fictive » (révision 42, consulté le 2026-12-14)"));
        }

        [Test]
        public void Missing_or_misplaced_markers_refuse_the_update()
        {
            Assert.That(LicenseList.TryUpdate("sans marqueurs", LicenseList.Scan(_root), out string same, out string problem), Is.False);
            Assert.That(same, Is.EqualTo("sans marqueurs"));
            Assert.That(problem, Does.Contain("marqueurs"));
            Assert.That(LicenseList.TryUpdate(LicenseList.EndMarker + LicenseList.BeginMarker, LicenseList.Scan(_root), out _, out problem), Is.False);
            Assert.That(LicenseList.TryUpdate(null, LicenseList.Scan(_root), out _, out problem), Is.False);
        }

        [Test]
        public void An_empty_list_is_written_as_such()
        {
            Assert.That(LicenseList.RenderBlock(new LicenseList.Entry[0]), Does.Contain("Aucun fichier de Data/"));
        }

        [Test]
        public void A_liquipedia_source_in_a_block_provenance_is_found()
        {
            File.WriteAllText(Path.Combine(_root, "Data", "teams", "bloc.json"), "{ \"provenance\": { \"status\": \"Design\", \"sources\": [] }, \"identity\": { \"provenance\": { \"sources\": [" + PageSource + "] } } }");
            File.WriteAllText(Path.Combine(_root, "Data", "teams", "nom.json"), "{ \"provenance\": { \"status\": \"Design\", \"sources\": [] }, \"circuits\": [ { \"nameProvenance\": { \"sources\": [" + PageSource + "] } } ] }");
            var entries = LicenseList.Scan(_root);
            Assert.That(entries.Select(e => e.Path), Is.EqualTo(new[] { "Data/teams/bloc.json", "Data/teams/nom.json" }));
            File.WriteAllText(Path.Combine(_root, "Data", "teams", "double.json"), "{ \"provenance\": { \"sources\": [" + PageSource + "] }, \"identity\": { \"provenance\": { \"sources\": [" + PageSource + "] } } }");
            Assert.That(LicenseList.Scan(_root).Single(e => e.Path.EndsWith("double.json")).Sources.Count, Is.EqualTo(1), "la même source n'est comptée qu'une fois");
            File.Delete(Path.Combine(_root, "Data", "teams", "double.json"));
            WriteLicenses("Aucun fichier.");
            Assert.That(LicenseList.Check(_root).Count, Is.EqualTo(2));
        }

        [Test]
        public void A_listed_file_that_no_longer_exists_or_is_no_longer_sourced_is_an_error()
        {
            Write("Data/teams/a-equipe.json", "[" + PageSource + "]");
            Write("Data/teams/b-ancienne.json", "[\"Invention du projet\"]");
            WriteLicenses(LicenseList.RenderLine(LicenseList.Scan(_root).Single()) + "\n- `Data/teams/supprimee.json` : y\n- `Data/teams/b-ancienne.json` : z");
            var errors = LicenseList.Check(_root);
            Assert.That(errors.Count, Is.EqualTo(2));
            Assert.That(errors[0], Does.Contain("Data/teams/supprimee.json").And.Contain("le fichier n'existe plus"));
            Assert.That(errors[1], Does.Contain("Data/teams/b-ancienne.json").And.Contain("n'est plus sourcé de Liquipedia"));
        }

        [Test]
        public void A_line_with_another_revision_or_consultation_day_than_the_fiche_is_refused()
        {
            Write("Data/teams/a-equipe.json", "[" + PageSource + "]");
            string line = LicenseList.RenderLine(LicenseList.Scan(_root).Single());
            Assert.That(line, Does.Contain("révision 42, consulté le 2026-12-14"));
            WriteLicenses(line);
            Assert.That(LicenseList.Check(_root), Is.Empty, "la ligne écrite par l'import est acceptée");

            WriteLicenses(line.Replace("révision 42", "révision 99"));
            Assert.That(LicenseList.Check(_root).Single(), Does.Contain("Data/teams/a-equipe.json").And.Contain("ne reprend pas la provenance de la fiche").And.Contain("révision 42"));

            WriteLicenses(line.Replace("2026-12-14", "2001-01-01"));
            Assert.That(LicenseList.Check(_root).Single(), Does.Contain("ne reprend pas la provenance de la fiche"));

            WriteLicenses(line.Replace("« Equipe Fictive »", "« Autre Equipe »"));
            Assert.That(LicenseList.Check(_root).Single(), Does.Contain("ne reprend pas la provenance de la fiche"));
        }

        [Test]
        public void The_line_check_accepts_windows_line_endings_and_several_files()
        {
            Write("Data/teams/a-equipe.json", "[" + PageSource + "]");
            Write("Data/teams/b-equipe.json", "[" + PageSource + "]");
            string block = string.Join("\r\n", LicenseList.Scan(_root).Select(LicenseList.RenderLine));
            WriteLicenses(block);
            Assert.That(LicenseList.Check(_root), Is.Empty);
        }

        [Test]
        public void An_empty_generated_block_with_a_stale_line_is_still_checked()
        {
            WriteLicenses("- `Data/teams/supprimee.json` : y");
            Assert.That(LicenseList.Check(_root).Single(), Does.Contain("le fichier n'existe plus"));
        }

        // --- Code de sortie de Tools/validators (ValidatorReport) ---

        private static (int Code, string Output, string Errors) Report(string root)
        {
            var catalog = GameDataCatalog.Load(root);
            Assert.That(catalog.Errors, Is.Empty, string.Join(", ", catalog.Errors));
            var output = new StringWriter();
            var errors = new StringWriter();
            int code = ValidatorReport.Write(catalog, root, new string[0], false, output, errors);
            return (code, output.ToString(), errors.ToString());
        }

        [Test]
        public void The_validator_exits_with_zero_when_the_data_and_the_licenses_are_clean()
        {
            using (var root = EM.Tests.Fixtures.TestRoot.Create())
            {
                var report = Report(root.Root);
                Assert.That(report.Code, Is.EqualTo(0), report.Output + report.Errors);
                Assert.That(report.Output, Does.Contain("0 erreur(s) de licences ou d'import en cours."));
            }
        }

        [Test]
        public void The_validator_exits_with_one_and_counts_a_liquipedia_file_missing_from_the_list()
        {
            using (var root = EM.Tests.Fixtures.TestRoot.Create())
            {
                var catalog = GameDataCatalog.Load(root.Root);
                Write2(root, "Data/world/note-externe.json", PageSource);
                File.WriteAllText(Path.Combine(root.Data, "LICENSES.md"), "x\n" + LicenseList.BeginMarker + "\nAucun fichier.\n" + LicenseList.EndMarker + "\n");
                var output = new StringWriter();
                var errors = new StringWriter();
                int code = ValidatorReport.Write(catalog, root.Root, new string[0], false, output, errors);
                Assert.That(code, Is.EqualTo(1));
                Assert.That(errors.ToString(), Does.Contain("Erreur : licences : Data/world/note-externe.json est sourcé de Liquipedia"));
                Assert.That(output.ToString(), Does.Contain("1 erreur(s) de licences ou d'import en cours."), "le résumé compte ces erreurs");
                Assert.That(output.ToString(), Does.StartWith("0 erreur(s) du jeu de base"));
            }
        }

        [Test]
        public void The_validator_exits_with_one_while_an_interrupted_import_journal_exists()
        {
            using (var root = EM.Tests.Fixtures.TestRoot.Create())
            {
                var catalog = GameDataCatalog.Load(root.Root);
                Directory.CreateDirectory(Path.Combine(root.Data, ValidatorReport.PendingImportFolder));
                var output = new StringWriter();
                var errors = new StringWriter();
                int code = ValidatorReport.Write(catalog, root.Root, new string[0], false, output, errors);
                Assert.That(code, Is.EqualTo(1));
                Assert.That(errors.ToString(), Does.Contain("un import a été interrompu").And.Contain(ValidatorReport.PendingImportFolder));
                Assert.That(output.ToString(), Does.Contain("1 erreur(s) de licences ou d'import en cours."));
            }
        }

        [Test]
        public void The_old_signature_without_a_root_keeps_its_summary_and_ignores_the_licenses()
        {
            using (var root = EM.Tests.Fixtures.TestRoot.Create())
            {
                var catalog = GameDataCatalog.Load(root.Root);
                var output = new StringWriter();
                int code = ValidatorReport.Write(catalog, new string[0], false, output, new StringWriter());
                Assert.That(code, Is.EqualTo(0));
                Assert.That(output.ToString(), Does.Not.Contain("licences"));
            }
        }

        private static (int Code, string Output, string Errors) Cli(params string[] args)
        {
            var output = new StringWriter();
            var errors = new StringWriter();
            int code = ValidatorCli.Run(args, Directory.GetCurrentDirectory(), output, errors);
            return (code, output.ToString(), errors.ToString());
        }

        [Test]
        public void The_validator_program_exits_with_one_for_a_liquipedia_file_missing_from_the_list_and_zero_once_listed()
        {
            using (var root = EM.Tests.Fixtures.TestRoot.Create())
            {
                Assert.That(Cli("--root", root.Root).Code, Is.EqualTo(0), "base propre");
                // Une source de Liquipedia ajoutée à un fichier valide : le catalogue reste sans erreur, seule la liste des licences est jugée.
                string policy = Directory.GetFiles(Path.Combine(root.Data, "eras", "buy-policies"), "*.json").Single();
                var json = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(policy));
                ((Newtonsoft.Json.Linq.JArray)json["provenance"]["sources"]).Add(Newtonsoft.Json.Linq.JToken.Parse(PageSource));
                File.WriteAllText(policy, json.ToString());
                File.WriteAllText(Path.Combine(root.Data, "LICENSES.md"), "x\n" + LicenseList.BeginMarker + "\nAucun fichier.\n" + LicenseList.EndMarker + "\n");
                var refused = Cli("--root", root.Root);
                Assert.That(refused.Code, Is.EqualTo(1));
                Assert.That(refused.Errors, Does.Contain("licences : Data/eras/buy-policies/"));
                Assert.That(refused.Output, Does.StartWith("0 erreur(s) du jeu de base").And.Contain("1 erreur(s) de licences ou d'import en cours."));
                Assert.That(LicenseList.TryUpdate(File.ReadAllText(Path.Combine(root.Data, "LICENSES.md")), LicenseList.Scan(root.Root), out string updated, out _), Is.True);
                File.WriteAllText(Path.Combine(root.Data, "LICENSES.md"), updated);
                Assert.That(Cli("--root", root.Root).Code, Is.EqualTo(0));
            }
        }

        [Test]
        public void The_catalog_itself_reports_an_interrupted_import_and_the_summary_counts_it_once()
        {
            using (var root = EM.Tests.Fixtures.TestRoot.Create())
            {
                Assert.That(GameDataCatalog.Load(root.Root).Errors, Is.Empty);
                Directory.CreateDirectory(Path.Combine(root.Data, ValidatorReport.PendingImportFolder));
                var catalog = GameDataCatalog.Load(root.Root);
                Assert.That(catalog.Errors, Is.EqualTo(new[] { ValidatorReport.PendingImportMessage }), "le jeu refuse de charger Data/ dans cet état");
                var output = new StringWriter();
                var errors = new StringWriter();
                int code = ValidatorReport.Write(catalog, root.Root, new string[0], false, output, errors);
                Assert.That(code, Is.EqualTo(1));
                Assert.That(errors.ToString().Split(new[] { "un import a été interrompu" }, StringSplitOptions.None).Length, Is.EqualTo(2), "signalé une seule fois");
                Assert.That(output.ToString(), Does.StartWith("1 erreur(s) du jeu de base").And.Contain("0 erreur(s) de licences ou d'import en cours."));
            }
        }

        [Test]
        public void The_validator_program_exits_with_one_while_an_import_journal_exists_and_with_two_for_bad_arguments()
        {
            using (var root = EM.Tests.Fixtures.TestRoot.Create())
            {
                Directory.CreateDirectory(Path.Combine(root.Data, ValidatorReport.PendingImportFolder));
                var pending = Cli("--root", root.Root);
                Assert.That(pending.Code, Is.EqualTo(1));
                Assert.That(pending.Errors, Does.Contain("un import a été interrompu"));
            }

            Assert.That(Cli("--inconnu").Code, Is.EqualTo(2));
            Assert.That(Cli("--help").Code, Is.EqualTo(0));
            Assert.That(Cli("--packs", " ").Code, Is.EqualTo(2));
        }

        private static void Write2(EM.Tests.Fixtures.TestRoot root, string relative, string sourcesJson)
        {
            string path = Path.Combine(root.Root, relative.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "{ \"provenance\": { \"status\": \"Sourced\", \"sources\": [" + sourcesJson + "] } }");
        }

        [Test]
        public void The_real_Data_folder_passes_the_license_check()
        {
            Assert.That(LicenseList.Check(DataFilesTests.FindRoot()), Is.Empty);
        }
    }
}
