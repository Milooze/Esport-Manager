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
        public void The_real_Data_folder_passes_the_license_check()
        {
            Assert.That(LicenseList.Check(DataFilesTests.FindRoot()), Is.Empty);
        }
    }
}
