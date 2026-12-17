using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using EM.Data;
using EM.Data.Validation;
using EM.Sim.Core.Common;
using EM.Sim.Core.People;
using NUnit.Framework;

namespace EM.Ingestion.Tests
{
    /// <summary>
    /// Corrections de la relecture QA 20 de l'import (ADR-046) : sondes devenues tests (Q1 à Q10), sous-page renommée ou supprimée
    /// (I-A), chemins de --out (m-a), chemins et contenu du journal (m-b, m-c), journal inachevé vu par --teams, --refresh et le
    /// chargement (m-f). Racines fictives seulement, aucun réseau.
    /// </summary>
    [TestFixture]
    public class ImportQa20Tests
    {
        private const string Beta = "Coupe Fictive Beta";
        private ImportWorld _w;

        [SetUp]
        public void SetUp() => _w = new ImportWorld();

        [TearDown]
        public void TearDown() => _w.Dispose();

        private static bool IsWindows => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

        private static string Blocking(ImportReport r) => string.Join("\n", r.Blocking);

        private void NewDay(string day)
        {
            _w.Day = day;
            var cache = _w.Cache;
            foreach (string title in new[] { ImportWorld.Main, ImportWorld.Phase }.Concat(ImportWorld.Teams))
                cache.MarkVerified(title, cache.TryRead(title), day, day + "T09:00:00Z");
            _w.WriteCodes(ImportWorld.Codes.Zip(ImportWorld.Teams, (c, t) => (c, t)).ToArray());
        }

        private void PutBeta(string day, string sdate = "2025-04-03", string edate = "2025-04-09")
        {
            string main = Fixtures.MainPage("1,1,2", "|tournament1=#Finale", 4).Replace("{{Infobox league|name=Coupe fictive|team_number=4}}",
                ImportWorld.LeagueBox(sdate: sdate, edate: edate, name: "Beta"));
            _w.Put(Beta, main, day);
            _w.Put(Beta + "/Finale", Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _), day);
        }

        private ImportReport ImportBeta() => Importer.Run(new ImportOptions { ProjectRoot = _w.Root, Title = Beta, Apply = true });

        private static string JournalDir(ImportWorld w) => Path.Combine(w.Root, "Data", Importer.JournalFolder);

        private string WriteJournal(string content, params string[] backups)
        {
            string dir = JournalDir(_w);
            Directory.CreateDirectory(dir);
            foreach (string b in backups) File.WriteAllText(Path.Combine(dir, b), "ancien contenu");
            string file = Path.Combine(dir, Importer.JournalFile);
            File.WriteAllText(file, content);
            return file;
        }

        private async Task<(int code, string output, string error)> Cli_(params string[] args)
        {
            var o = new StringWriter();
            var e = new StringWriter();
            int code = await Cli.RunAsync(args, n => "contact-factice", () => throw new InvalidOperationException("aucune connexion"), new FakeClock(), () => _w.Root, o, e, CancellationToken.None);
            return (code, o.ToString(), e.ToString());
        }

        // ---------------------------------------------------------------- sondes Q1 à Q10

        // Q1 : un journal terminé (DONE) resté en place est retiré sans rien restaurer.
        [Test]
        public void Q1_ADoneJournalIsRemovedWithoutRollingBack()
        {
            _w.PutTournament();
            string before = _w.Fingerprint();
            Assert.That(_w.Apply().Refused, Is.False);
            string after = _w.Fingerprint();
            WriteJournal("em-import-journal 1\nF|Data/LICENSES.md|b0.bak\nF|Data/teams/equipe-un.json|-\nSTART\nDONE\n", "b0.bak");
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(r.Recovery.Single(), Does.Contain("terminé"));
            Assert.That(_w.Exists("Data/teams/equipe-un.json"), Is.True);
            Assert.That(_w.Read("Data/LICENSES.md"), Is.Not.EqualTo("ancien contenu"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(after));
            Assert.That(before, Is.Not.EqualTo(after));
        }

        // Q2 : un tournoi de l'index qui finit le jour même de la nouvelle date d'état, sans résultats, ne bloque pas.
        [Test]
        public void Q2_AnIndexedTournamentEndingOnTheNewStateDayDoesNotBlock()
        {
            _w.PutTournament(ImportWorld.LeagueBox(sdate: "2026-12-12", edate: "2026-12-15"));
            Assert.That(_w.Apply().Refused, Is.False);
            NewDay("2026-12-15");
            PutBeta("2026-12-15");
            ImportReport r = ImportBeta();
            Assert.That(r.Refused, Is.False, Blocking(r));
        }

        // Q3 : une source d'un tournoi de l'index qui n'a pas la forme attendue bloque.
        [Test]
        public void Q3_AMalformedSourceOfAnIndexedTournamentBlocks()
        {
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            string path = Path.Combine(_w.Root, "Data", "tournaments", "coupe-fictive-alpha.json");
            string text = File.ReadAllText(path);
            Assert.That(text, Does.Contain("&oldid=7 — consulté le 2026-12-14\","));
            File.WriteAllText(path, text.Replace("&oldid=7 — consulté le 2026-12-14\",", "&oldid=7 (copie) — consulté le 2026-12-14\","));
            Assert.That(_w.Load().Errors, Is.Empty);
            NewDay("2026-12-15");
            PutBeta("2026-12-15");
            ImportReport r = ImportBeta();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("n'a pas la forme attendue"));
        }

        // Q4 : un joueur ou un membre du staff réel est hors de l'index.
        [Test]
        public void Q4_RealPlayersAndStaffAreUnindexed()
        {
            var catalog = _w.Load();
            catalog.Players.Add(new Player { Id = "joueur-reel", Origin = EntityOrigin.Real });
            catalog.Staff.Add(new StaffMember { Id = "staff-reel", Origin = EntityOrigin.Real });
            catalog.Players.Add(new Player { Id = "joueur-fictif", Origin = EntityOrigin.Fictional });
            Assert.That(ImportIndex.Build(catalog).UnindexedReal, Is.EqualTo(new[] { "joueur joueur-reel", "staff staff-reel" }));
        }

        // Q5 : un chemin illisible compte comme dans le projet.
        [Test]
        public void Q5_AnUnreadablePathCountsAsInsideTheProject()
        {
            Assert.That(Importer.IsInsideProject(_w.Root, "a\0b"), Is.True);
        }

        // Q6 : une erreur inattendue alors que le journal existe le dit (jamais « rien n'a été écrit ») ; sans journal, elle dit l'inverse.
        [Test]
        public void Q6_AnUnexpectedErrorSaysWhetherAJournalIsLeft()
        {
            _w.PutTournament();
            var e = new StringWriter();
            int code = ImportCommands.RunImport(ImportWorld.Main, null, true, _w.Root, () => _w.Root, new StringWriter(), e,
                step => { if (step.StartsWith("remplacement:", StringComparison.Ordinal)) throw new SimulatedCrash(step); });
            Assert.That(code, Is.EqualTo(1));
            Assert.That(e.ToString(), Does.Contain("interrompue").And.Contain(Importer.JournalFolder).And.Not.Contain("n'a rien écrit"));

            using (var other = new ImportWorld())
            {
                other.PutTournament();
                var e2 = new StringWriter();
                int code2 = ImportCommands.RunImport(ImportWorld.Main, null, true, other.Root, () => other.Root, new StringWriter(), e2,
                    step => { if (step == "sauvegarde") throw new SimulatedCrash(step); });
                Assert.That(code2, Is.EqualTo(1));
                Assert.That(e2.ToString(), Does.Contain("n'a rien écrit dans Data/").And.Not.Contain("interrompue"));
            }
        }

        [Test]
        public async Task AJournalLockedByAnotherProcessIsSaidUnreadableWithCodeOneAndNothingIsDeleted()
        {
            Assume.That(IsWindows, "verrou de fichier propre à Windows");
            _w.PutTournament();
            string file = WriteJournal("em-import-journal 1\nSTART\n", "b0.bak");
            (int code, string output, string error) r;
            using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                r = await Cli_("--import", ImportWorld.Main, "--apply", "--root", _w.Root);
            }

            Assert.That(r.code, Is.EqualTo(1));
            Assert.That(r.output, Does.Contain("illisible").And.Contain("rien n'a été supprimé"));
            Assert.That(File.Exists(Path.Combine(JournalDir(_w), "b0.bak")), Is.True);
        }

        // Q8 : une sous-page citée par un tournoi de l'index, devenue redirection, bloque (comme une page de l'index).
        [Test]
        public void Q8_ACitedSubPageThatBecameARedirectBlocks()
        {
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            NewDay("2026-12-15");
            _w.Put(ImportWorld.Phase, "#REDIRECT [[Ailleurs]]", "2026-12-15", 7);
            PutBeta("2026-12-15");
            ImportReport r = ImportBeta();
            Assert.That(r.Refused, Is.True);
            Assert.That(Blocking(r), Does.Contain("redirection"));
        }

        // Q10 : restauration incomplète à la relance : code 1 par la ligne de commande.
        [Test]
        public async Task Q10_AnIncompleteRecoveryExitsWithOne()
        {
            Assume.That(IsWindows, "verrou de fichier propre à Windows");
            _w.PutTournament();
            FileStream held = null;
            try
            {
                ImportReport r = Importer.Run(new ImportOptions
                {
                    ProjectRoot = _w.Root, Title = ImportWorld.Main, Apply = true,
                    PromotionStep = step =>
                    {
                        if (step == "remplacement:Data/world/data-state/etat-cs.json")
                        {
                            held = new FileStream(Path.Combine(_w.Root, "Data", "tournaments", "coupe-fictive-alpha.json"), FileMode.Open, FileAccess.Read, FileShare.Read);
                            throw new IOException("échec injecté");
                        }
                    },
                });
                Assert.That(r.RestoreProblems, Is.Not.Empty);
                var result = await Cli_("--import", ImportWorld.Main, "--apply", "--root", _w.Root);
                Assert.That(result.code, Is.EqualTo(1), result.output);
                Assert.That(result.output, Does.Contain("Restauration incomplète"));
            }
            finally
            {
                held?.Dispose();
            }
        }

        // ---------------------------------------------------------------- I-A : sous-page renommée ou supprimée

        /// <summary>La page d'Alpha cite désormais « #Grande Finale » ; l'ancienne sous-page est un alias de la nouvelle.</summary>
        private void RenameAlphaSubPage(string day)
        {
            NewDay(day);
            string main = Fixtures.MainPage("1,1,2", "|tournament1=#Grande Finale", 4).Replace("{{Infobox league|name=Coupe fictive|team_number=4}}", ImportWorld.LeagueBox());
            _w.Put(ImportWorld.Main, main, day, 8);
            _w.Put(ImportWorld.Main + "/Grande Finale", Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _), day, 11);
            _w.Cache.WriteAlias(_w.Cache.TryRead(ImportWorld.Main + "/Grande Finale"), ImportWorld.Phase);
        }

        /// <summary>La page d'Alpha cite « #Grande Finale » ; l'ancienne sous-page est notée manquante (supprimée).</summary>
        private void DeleteAlphaSubPage(string day)
        {
            NewDay(day);
            string main = Fixtures.MainPage("1,1,2", "|tournament1=#Grande Finale", 4).Replace("{{Infobox league|name=Coupe fictive|team_number=4}}", ImportWorld.LeagueBox());
            _w.Put(ImportWorld.Main, main, day, 8);
            _w.Put(ImportWorld.Main + "/Grande Finale", Fixtures.Bracket(new[] { "t01", "t04", "t03", "t02" }, out _), day, 11);
            _w.Cache.NoteMissing(ImportWorld.Phase, day);
        }

        [Test]
        public void ReimportingATournamentWhoseSubPageWasRenamedIsPossible()
        {
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            RenameAlphaSubPage("2026-12-15");
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(_w.Read("Data/tournaments/coupe-fictive-alpha.json"), Does.Contain("Grande Finale").And.Not.Contain("Alpha/Finale"));
            Assert.That(_w.Load().Errors, Is.Empty);
        }

        [Test]
        public void ReimportingATournamentWhoseSubPageWasDeletedIsPossible()
        {
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            DeleteAlphaSubPage("2026-12-15");
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(_w.Read("Data/tournaments/coupe-fictive-alpha.json"), Does.Not.Contain("Alpha/Finale"));
        }

        [TestCase("renamed")]
        [TestCase("deleted")]
        public void ASubPageOfAnotherIndexedTournamentRenamedOrDeletedBlocksWithTheCommandThatUnblocksIt(string how)
        {
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            if (how == "renamed") RenameAlphaSubPage("2026-12-15"); else DeleteAlphaSubPage("2026-12-15");
            PutBeta("2026-12-15");
            string before = _w.Fingerprint();
            ImportReport blocked = ImportBeta();
            Assert.That(blocked.Refused, Is.True);
            Assert.That(Blocking(blocked), Does.Contain("« " + ImportWorld.Phase + " »").And.Contain("relance --import \"" + ImportWorld.Main + "\" --apply"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));

            // La commande donnée débloque : le réimport d'Alpha réussit, puis Beta s'importe.
            ImportReport reimport = _w.Apply();
            Assert.That(reimport.Refused, Is.False, Blocking(reimport));
            ImportReport then = ImportBeta();
            Assert.That(then.Refused, Is.False, Blocking(then));
            Assert.That(_w.Load().Errors, Is.Empty);
            Assert.That(_w.Exists("Data/tournaments/coupe-fictive-beta.json"), Is.True);
        }

        [Test]
        public void ASubPageCitedOnlyByTheReimportedTournamentIsNotRequiredToBeInTheCache()
        {
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            RenameAlphaSubPage("2026-12-15");
            File.Delete(_w.Cache.PathFor(ImportWorld.Phase));
            ImportReport r = _w.Apply();
            Assert.That(r.Refused, Is.False, Blocking(r));
        }

        // ---------------------------------------------------------------- m-a : --out contourné

        private string InsideProjectForms(string leaf, out string[] forms)
        {
            string inside = Path.Combine(_w.Root, leaf);
            string drive = _w.Root.Substring(0, 1);
            forms = new[]
            {
                @"\\.\" + inside,
                @"\\localhost\" + drive + "$" + inside.Substring(2),
                @"\\?\UNC\localhost\" + drive + "$" + inside.Substring(2),
                @"\\?\" + inside,
                @"\\127.0.0.1\" + drive + "$" + inside.Substring(2),
            };
            return inside;
        }

        [Test]
        public void DeviceAndNetworkFormsOfAPathInsideTheProjectAreRefusedAndNothingIsWritten()
        {
            Assume.That(IsWindows, "chemins de périphérique et UNC propres à Windows");
            _w.PutTournament();
            InsideProjectForms("essai-m-a", out string[] forms);
            string before = _w.Fingerprint();
            foreach (string form in forms)
            {
                Assert.That(Importer.IsInsideProject(_w.Root, form), Is.True, form);
                ImportReport r = _w.Dry(form);
                Assert.That(r.Refused, Is.True, form);
                Assert.That(Directory.Exists(Path.Combine(_w.Root, "essai-m-a")), Is.False, form);
                Assert.That(_w.Fingerprint(), Is.EqualTo(before), form);
            }

            Assert.That(Directory.GetFiles(_w.Root, ".em-import-work", SearchOption.AllDirectories), Is.Empty);
        }

        [Test]
        public async Task TheCommandLineRefusesTheSameFormsWithCodeTwo()
        {
            Assume.That(IsWindows, "chemins de périphérique et UNC propres à Windows");
            _w.PutTournament();
            InsideProjectForms("essai-cli", out string[] forms);
            foreach (string form in forms)
            {
                var r = await Cli_("--import", ImportWorld.Main, "--out", form, "--root", _w.Root);
                Assert.That(r.code, Is.EqualTo(2), form);
                Assert.That(r.error, Does.Contain("hors du dépôt"), form);
            }

            Assert.That(Directory.Exists(Path.Combine(_w.Root, "essai-cli")), Is.False);
        }

        [Test]
        public void ASubstitutedDriveThatPointsAtTheProjectIsRefused()
        {
            Assume.That(IsWindows, "lecteur de substitution propre à Windows");
            string letter = null;
            foreach (char c in "ZYXWVUTS")
            {
                if (!Directory.Exists(c + @":\")) { letter = c.ToString(); break; }
            }

            Assume.That(letter, Is.Not.Null, "aucune lettre de lecteur libre");
            var start = new ProcessStartInfo("cmd.exe", "/c subst " + letter + ": \"" + _w.Root + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            using (var process = Process.Start(start))
            {
                process.WaitForExit();
                Assume.That(process.ExitCode, Is.EqualTo(0), "lecteur de substitution non créé");
            }

            try
            {
                Assert.That(Importer.IsInsideProject(_w.Root, letter + @":\essai"), Is.True);
                Assert.That(Importer.IsInsideProject(_w.Root, letter + @":\"), Is.True);
                Assert.That(Importer.IsInsideProject(_w.Root, Path.Combine(Path.GetTempPath(), "em-hors-projet-" + Guid.NewGuid().ToString("N"))), Is.False);
            }
            finally
            {
                var stop = new ProcessStartInfo("cmd.exe", "/c subst " + letter + ": /d") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                using (var process = Process.Start(stop)) process.WaitForExit();
            }
        }

        // ---------------------------------------------------------------- m-b : chemins du journal

        [TestCase("../victime.txt")]
        [TestCase("Data/../victime.txt")]
        [TestCase("Data/./teams/x.json")]
        [TestCase("Data//teams/x.json")]
        [TestCase("/victime.txt")]
        [TestCase("C:/victime.txt")]
        [TestCase("Data\\teams\\x.json")]
        [TestCase("Data/_cache/liquipedia/x.json")]
        [TestCase("Data/.import-en-cours/journal.txt")]
        [TestCase("Data")]
        [TestCase("Data/")]
        [TestCase("data/teams/x.json")]
        public void AJournalLineOutsideDataIsRefusedAndNothingIsDeleted(string relative)
        {
            _w.PutTournament();
            string victim = Path.Combine(_w.Root, "victime.txt");
            File.WriteAllText(victim, "à garder");
            WriteJournal("em-import-journal 1\nF|" + relative + "|-\nSTART\n");
            string before = _w.Fingerprint();
            ImportReport r = _w.Apply();
            Assert.That(r.RecoveryIncomplete, Is.True, relative);
            Assert.That(r.RecoveryRefusal, Does.Contain("invalide").And.Contain("rien n'a été supprimé"), relative);
            Assert.That(r.Written, Is.Empty);
            Assert.That(File.ReadAllText(victim), Is.EqualTo("à garder"));
            Assert.That(_w.Fingerprint(), Is.EqualTo(before), relative);
            Assert.That(Importer.JournalExists(_w.Root), Is.True);
        }

        [TestCase("../b0.bak")]
        [TestCase("b0.txt")]
        [TestCase("b.bak")]
        [TestCase("x/b0.bak")]
        public void AJournalLineWithAnUnexpectedBackupNameIsRefused(string backup)
        {
            _w.PutTournament();
            WriteJournal("em-import-journal 1\nF|Data/LICENSES.md|" + backup + "\nSTART\n");
            ImportReport r = _w.Apply();
            Assert.That(r.RecoveryRefusal, Does.Contain("sauvegarde"), backup);
            Assert.That(Importer.JournalExists(_w.Root), Is.True);
        }

        [Test]
        public void AJunctionInsideDataThatLeadsOutsideIsRefusedAndTheTargetIsKept()
        {
            Assume.That(IsWindows, "jonction propre à Windows");
            _w.PutTournament();
            string outside = Path.Combine(Path.GetTempPath(), "em-hors-data-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(outside);
            File.WriteAllText(Path.Combine(outside, "victime.txt"), "à garder");
            string link = Path.Combine(_w.Root, "Data", "lien");
            var start = new ProcessStartInfo("cmd.exe", "/c mklink /J \"" + link + "\" \"" + outside + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            using (var process = Process.Start(start))
            {
                process.WaitForExit();
                Assume.That(process.ExitCode, Is.EqualTo(0), "jonction non créée");
            }

            try
            {
                WriteJournal("em-import-journal 1\nF|Data/lien/victime.txt|-\nSTART\n");
                ImportReport r = _w.Apply();
                Assert.That(r.RecoveryRefusal, Does.Contain("hors de Data"));
                Assert.That(File.ReadAllText(Path.Combine(outside, "victime.txt")), Is.EqualTo("à garder"));
            }
            finally
            {
                Directory.Delete(link, false);
                Directory.Delete(outside, true);
            }
        }

        [TestCase("")]
        [TestCase("n'importe quoi\nSTART\n")]
        [TestCase("em-import-journal 2\nSTART\n")]
        [TestCase("em-import-journal 1\nINCONNU\nSTART\n")]
        [TestCase("em-import-journal 1\nF|Data/LICENSES.md\nSTART\n")]
        [TestCase("em-import-journal 1\nDONE\n")]
        public void AnInvalidJournalStopsTheImportWithAClearMessageAndDeletesNothing(string content)
        {
            _w.PutTournament();
            WriteJournal(content, "b0.bak");
            string before = _w.Fingerprint();
            ImportReport r = _w.Apply();
            Assert.That(r.RecoveryIncomplete, Is.True);
            Assert.That(r.RecoveryRefusal, Is.Not.Null);
            Assert.That(r.Recovery, Is.Not.Empty);
            Assert.That(_w.Fingerprint(), Is.EqualTo(before));
            Assert.That(File.Exists(Path.Combine(JournalDir(_w), "b0.bak")), Is.True, "la sauvegarde reste");
        }

        [Test]
        public async Task TheCommandLineSaysWhyItStoppedOnAnInvalidJournalWithCodeOne()
        {
            _w.PutTournament();
            WriteJournal("em-import-journal 1\nF|../victime.txt|-\nSTART\n");
            var r = await Cli_("--import", ImportWorld.Main, "--apply", "--root", _w.Root);
            Assert.That(r.code, Is.EqualTo(1));
            Assert.That(r.output, Does.Contain("Journal d'import refusé").And.Contain("rien n'a été supprimé"));
            Assert.That(Importer.JournalExists(_w.Root), Is.True);
        }

        // ---------------------------------------------------------------- m-c : journal vide ou tronqué, durabilité

        [Test]
        public void AnEmptyOrTruncatedJournalNeverDeletesTheBackups()
        {
            _w.PutTournament();
            WriteJournal(string.Empty, "b0.bak", "b1.bak");
            ImportReport empty = _w.Apply();
            Assert.That(empty.RecoveryRefusal, Does.Contain("fichier vide"));
            Assert.That(Directory.GetFiles(JournalDir(_w), "*.bak").Length, Is.EqualTo(2));

            File.WriteAllText(Path.Combine(JournalDir(_w), Importer.JournalFile), "em-import-journal 1\nF|Data/LICENSES.md|b0.bak\nF|Data/teams/equipe-un.json|-\n");
            ImportReport truncated = _w.Apply();
            Assert.That(truncated.RecoveryRefusal, Does.Contain("tronqué").And.Contain("START"));
            Assert.That(truncated.Written, Is.Empty);
            Assert.That(Directory.GetFiles(JournalDir(_w), "*.bak").Length, Is.EqualTo(2));
            Assert.That(_w.Exists("Data/teams/equipe-un.json"), Is.False);
        }

        [Test]
        public void ABackupFolderWithoutAJournalIsCleanedOnlyWhenItHoldsNothingButBackups()
        {
            _w.PutTournament();
            Directory.CreateDirectory(JournalDir(_w));
            File.WriteAllText(Path.Combine(JournalDir(_w), "b0.bak"), "x");
            File.WriteAllText(Path.Combine(JournalDir(_w), Importer.JournalFile + Importer.TempSuffix), "em-import-journal 1\n");
            ImportReport cleaned = _w.Apply();
            Assert.That(cleaned.Refused, Is.False, Blocking(cleaned));
            Assert.That(cleaned.Recovery.Single(), Does.Contain("avant la première écriture"));

            _w.PutTournament();
            Directory.CreateDirectory(JournalDir(_w));
            File.WriteAllText(Path.Combine(JournalDir(_w), "notes-de-l-utilisateur.txt"), "important");
            ImportReport stranger = _w.Apply();
            Assert.That(stranger.RecoveryRefusal, Does.Contain("notes-de-l-utilisateur.txt"));
            Assert.That(File.Exists(Path.Combine(JournalDir(_w), "notes-de-l-utilisateur.txt")), Is.True);
        }

        [Test]
        public void TheJournalAndTheBackupsAreWrittenWithoutLeavingTemporaryFiles()
        {
            _w.PutTournament();
            Assert.That(_w.Apply().Refused, Is.False);
            NewDay("2026-12-15");
            string seenJournal = null;
            ImportReport r = Importer.Run(new ImportOptions
            {
                ProjectRoot = _w.Root, Title = ImportWorld.Main, Apply = true,
                PromotionStep = step =>
                {
                    if (step.StartsWith("remplacement:", StringComparison.Ordinal) && seenJournal == null)
                        seenJournal = File.ReadAllText(Path.Combine(JournalDir(_w), Importer.JournalFile));
                },
            });
            Assert.That(r.Refused, Is.False, Blocking(r));
            Assert.That(seenJournal, Does.StartWith("em-import-journal 1\n").And.Contain("\nSTART\n").And.Not.Contain("DONE"));
            Assert.That(Directory.GetFiles(Path.Combine(_w.Root, "Data"), "*" + Importer.TempSuffix, SearchOption.AllDirectories), Is.Empty);
        }

        // ---------------------------------------------------------------- m-f : journal inachevé vu par --teams, --refresh et le chargement

        [Test]
        public async Task TeamsAndRefreshRefuseWhileAnImportJournalExistsAndSendNothing()
        {
            _w.PutTournament();
            WriteJournal("em-import-journal 1\nSTART\n");
            foreach (string command in new[] { "--teams", "--refresh" })
            {
                var r = await Cli_(command, ImportWorld.Main, "--root", _w.Root);
                Assert.That(r.code, Is.EqualTo(1), command);
                Assert.That(r.output, Does.Contain("un import a été interrompu").And.Contain("Rien n'est envoyé"), command);
            }
        }

        [Test]
        public void TheCatalogRefusesToLoadDataWhileAnImportJournalExists()
        {
            Assert.That(_w.Load().Errors, Is.Empty);
            WriteJournal("em-import-journal 1\nSTART\n");
            Assert.That(_w.Load().Errors, Is.EqualTo(new[] { ValidatorReport.PendingImportMessage }));
        }
    }

    /// <summary>Le dossier de travail d'un essai à blanc ne reprend jamais un journal inachevé (il refuse avant).</summary>
    [TestFixture]
    public class ImportPendingDryRunTests
    {
        [Test]
        public void ADryRunRefusesWhileTheJournalExists()
        {
            using (var w = new ImportWorld())
            {
                w.PutTournament();
                Directory.CreateDirectory(Path.Combine(w.Root, "Data", Importer.JournalFolder));
                ImportReport r = w.Dry();
                Assert.That(r.Refused, Is.True);
                Assert.That(string.Join("\n", r.Blocking), Does.Contain("interrompu"));
                Assert.That(Directory.Exists(w.Out), Is.False);
            }
        }
    }
}
