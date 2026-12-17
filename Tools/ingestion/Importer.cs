using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;
using EM.Data;
using EM.Data.Json;
using EM.Data.Validation;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;

namespace EM.Ingestion
{
    public sealed class ImportOptions
    {
        public string ProjectRoot { get; set; }

        /// <summary>Page principale du tournoi.</summary>
        public string Title { get; set; }

        /// <summary>Dossier de l'essai à blanc, hors du dépôt ; ignoré avec Apply.</summary>
        public string OutDir { get; set; }

        /// <summary>Vrai : promeut les fichiers dans Data/ après validation du dossier de travail.</summary>
        public bool Apply { get; set; }

        /// <summary>
        /// Appelé avant chaque étape de la promotion (« sauvegarde », « journal », « remplacement:&lt;fichier&gt; », « fin ») : sert aux
        /// tests d'interruption (injection d'échec). Une exception ordinaire déclenche la restauration ; un
        /// <see cref="SimulatedCrash"/> l'empêche, comme un arrêt brutal du processus.
        /// </summary>
        public Action<string> PromotionStep { get; set; }
    }

    /// <summary>Arrêt brutal simulé (tests) : la promotion s'arrête sans restaurer, le journal reste.</summary>
    public sealed class SimulatedCrash : Exception
    {
        public SimulatedCrash(string step) : base("arrêt brutal simulé à l'étape « " + step + " »") { }
    }

    public sealed class ImportReport
    {
        /// <summary>Constats bloquants : s'il y en a, rien n'est écrit dans Data/.</summary>
        public List<string> Blocking { get; } = new List<string>();

        /// <summary>Constats qui n'empêchent pas l'écriture (équipe sans fiche, tournoi sans résultats…).</summary>
        public List<string> Notes { get; } = new List<string>();

        public List<string> Created { get; } = new List<string>();
        public List<string> Modified { get; } = new List<string>();
        public List<string> Unchanged { get; } = new List<string>();

        /// <summary>Fichiers promus dans Data/, dans l'ordre (avec Apply seulement).</summary>
        public List<string> Promoted { get; } = new List<string>();

        /// <summary>Fichiers réellement remplacés dans Data/ avant la fin ou l'échec de la promotion, dans l'ordre.</summary>
        public List<string> Written { get; } = new List<string>();

        /// <summary>Fichiers remis dans leur état d'avant l'import (contenu d'origine rétabli).</summary>
        public List<string> Restored { get; } = new List<string>();

        /// <summary>Fichiers créés par l'import, supprimés par la restauration.</summary>
        public List<string> Removed { get; } = new List<string>();

        /// <summary>Fichiers que la restauration n'a pas pu rétablir : le journal reste, et la relance de --apply reprend.</summary>
        public List<string> RestoreProblems { get; } = new List<string>();

        /// <summary>Échec pendant l'écriture dans Data/ : type d'erreur et étape. Null si la promotion n'a pas échoué.</summary>
        public string PromotionFailure { get; set; }

        /// <summary>Ce qu'une relance a trouvé : le journal d'un import interrompu précédent, et ce qui en a été fait.</summary>
        public List<string> Recovery { get; } = new List<string>();

        /// <summary>Vrai si l'import a dû s'arrêter sur un journal inachevé qu'il n'a pas pu défaire.</summary>
        public bool RecoveryIncomplete { get; set; }

        /// <summary>
        /// Non nul si le journal d'un import interrompu est illisible, tronqué ou invalide : rien n'a été supprimé ni restauré, il
        /// faut regarder Data/.import-en-cours à la main (QA 20, m-b et m-c). Implique RecoveryIncomplete.
        /// </summary>
        public string RecoveryRefusal { get; set; }

        public string StateDay { get; set; }
        public string WorkRoot { get; set; }
        public bool Refused => Blocking.Count > 0;
    }

    /// <summary>
    /// Première écriture dans Data/ (ADR-046) : structures classées, tournoi, résultats et date d'état, depuis le cache seul
    /// (aucune requête). Tout est construit et écrit dans un dossier de travail hors du dépôt, chargé par GameDataCatalog ; la
    /// moindre erreur annule tout. Avec Apply, les seuls fichiers créés ou modifiés sont promus, la date d'état en dernier.
    /// </summary>
    public static class Importer
    {
        public const string GameModuleId = "cs";
        public const string SourceId = "liquipedia";
        public const string WorkMarker = ".em-import-work";
        public const string StateFallbackId = "etat-cs";
        public const string TeamsFolder = "teams";
        public const string TournamentsFolder = "tournaments";
        public const string StateFolder = "world/data-state";
        public const string JournalFolder = ValidatorReport.PendingImportFolder;
        public const string JournalFile = "journal.txt";
        public const string TempSuffix = ".tmp";
        public const string StateNotes = "Écrit par l'import (ADR-043, ADR-046) : jour de consultation commun à toutes les pages et à tous les codes lus.";

        private static readonly Regex ConsultedDay = new Regex(@"consulté le \d{4}-\d{2}-\d{2}", RegexOptions.Compiled);

        /// <summary>
        /// Vrai si le dossier est le projet lui-même, se trouve dessous, ou n'est pas un chemin local ordinaire. Les deux chemins
        /// sont d'abord résolus (<see cref="ResolvePath"/>) : préfixe <c>\\?\</c> retiré, jonctions, liens, lecteurs de substitution et
        /// partages suivis jusqu'au chemin final du système. Sous Windows, un chemin réseau (<c>\\serveur\partage</c>, y compris
        /// <c>\\localhost\D$</c>) ou de périphérique (<c>\\.\D:</c>) est refusé d'office : on ne sait pas toujours le ramener au
        /// projet. Un chemin illisible compte comme dans le projet (refus).
        /// </summary>
        public static bool IsInsideProject(string projectRoot, string folder)
        {
            string root;
            string other;
            try
            {
                root = ResolvePath(projectRoot);
                other = ResolvePath(folder);
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is NotSupportedException || e is UnauthorizedAccessException)
            {
                return true;
            }

            if (IsNetworkOrDevicePath(other) && !IsNetworkOrDevicePath(root)) return true;
            return string.Equals(root, other, StringComparison.OrdinalIgnoreCase)
                || other.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsNetworkOrDevicePath(string resolved) =>
            Path.DirectorySeparatorChar == '\\' && resolved.StartsWith(@"\\", StringComparison.Ordinal);

        /// <summary>
        /// Chemin absolu sans préfixe \\?\ ni barre finale, dont chaque composant existant qui est une jonction ou un lien est
        /// remplacé par sa cible, puis dont la partie existante est remplacée par le chemin final du système (GetFinalPathNameByHandle
        /// sous Windows : lecteur de substitution, partage, jonction).
        /// </summary>
        public static string ResolvePath(string path)
        {
            string full = StripExtendedPrefix(Path.GetFullPath(path));
            string start = Path.GetPathRoot(full);
            string current = start;
            string[] parts = full.Substring(start.Length).Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in parts)
            {
                string next = Path.Combine(current, part);
                FileSystemInfo info = Directory.Exists(next) ? new DirectoryInfo(next) : File.Exists(next) ? new FileInfo(next) : null;
                if (info != null && info.LinkTarget != null)
                {
                    FileSystemInfo target = info.ResolveLinkTarget(true);
                    if (target != null) next = ResolvePath(target.FullName);
                }

                current = next;
            }

            current = current.Length > start.Length ? current.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) : current;
            return FinalPathOfExistingPart(current);
        }

        private static string StripExtendedPrefix(string full)
        {
            const string unc = @"\\?\UNC\";
            const string extended = @"\\?\";
            if (full.StartsWith(unc, StringComparison.Ordinal)) return @"\\" + full.Substring(unc.Length);
            if (full.StartsWith(extended, StringComparison.Ordinal)) return full.Substring(extended.Length);
            return full;
        }

        private static string FinalPathOfExistingPart(string path)
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return path;
            string existing = path;
            var rest = new List<string>();
            while (!string.IsNullOrEmpty(existing) && !Directory.Exists(existing))
            {
                string parent = Path.GetDirectoryName(existing);
                if (parent == null) return path;
                rest.Insert(0, Path.GetFileName(existing));
                existing = parent;
            }

            if (string.IsNullOrEmpty(existing)) return path;
            string final = FinalPathOfDirectory(existing);
            if (final == null) return path;
            foreach (string part in rest) final = Path.Combine(final, part);
            return final.Length > 3 ? final.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) : final;
        }

        private static string FinalPathOfDirectory(string directory)
        {
            using (SafeFileHandle handle = CreateFileW(directory, 0, 7, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero))
            {
                if (handle.IsInvalid) return null;
                var builder = new StringBuilder(1024);
                uint length = GetFinalPathNameByHandleW(handle, builder, (uint)builder.Capacity, 0);
                if (length == 0 || length >= builder.Capacity) return null;
                return StripExtendedPrefix(builder.ToString());
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFileW(string fileName, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetFinalPathNameByHandleW(SafeFileHandle file, StringBuilder path, uint length, uint flags);

        /// <summary>Deux textes de fiche sont égaux au jour de « consulté le » près (ADR-046, idempotence).</summary>
        public static bool SameIgnoringConsultedDay(string a, string b) =>
            string.Equals(ConsultedDay.Replace(a ?? string.Empty, "consulté le X"), ConsultedDay.Replace(b ?? string.Empty, "consulté le X"), StringComparison.Ordinal);

        public static ImportReport Run(ImportOptions options, Action<string> cacheNotice = null)
        {
            var report = new ImportReport();
            string root = Path.GetFullPath(options.ProjectRoot);
            if (!options.Apply)
            {
                if (string.IsNullOrWhiteSpace(options.OutDir)) { report.Blocking.Add("essai à blanc : --out <dossier hors du dépôt> est obligatoire"); return report; }
                if (IsInsideProject(root, options.OutDir)) { report.Blocking.Add("--out doit être hors du dépôt : « " + options.OutDir + " » est dans le projet"); return report; }
                if (JournalExists(root)) { report.Blocking.Add("un import précédent a été interrompu (Data/" + JournalFolder + " existe) : lance --import \"<page>\" --apply, qui restaure Data/ avant tout"); return report; }
            }
            else
            {
                RecoverPending(root, report);
                if (report.RecoveryIncomplete) return report;
            }

            string work = options.Apply ? Path.Combine(Path.GetTempPath(), "em-import-" + Guid.NewGuid().ToString("N")) : Path.GetFullPath(options.OutDir);
            report.WorkRoot = work;
            try
            {
                Build(options, root, work, report, cacheNotice);
                if (options.Apply && !report.Refused) Promote(root, work, report, options.PromotionStep);
            }
            finally
            {
                if (options.Apply) TryDelete(work);
            }

            return report;
        }

        /// <summary>Vrai si le journal d'une promotion interrompue (ou son dossier de sauvegardes) existe dans Data/.</summary>
        public static bool JournalExists(string projectRoot) => Directory.Exists(JournalPath(projectRoot));

        private static string JournalPath(string projectRoot) => Path.Combine(ProjectPaths.DataDirectory(projectRoot), JournalFolder);

        private static void TryDelete(string folder)
        {
            try { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static void Build(ImportOptions options, string root, string work, ImportReport report, Action<string> cacheNotice)
        {
            string cacheDir = Path.Combine(root, "Data", "_cache", "liquipedia");
            var blocking = report.Blocking;
            if (!Directory.Exists(cacheDir)) { blocking.Add("cache absent : lance d'abord --refresh, --teamcodes et --teams"); return; }
            var cache = new PageCache(cacheDir, cacheNotice) { Offline = true };

            GameDataCatalog catalog;
            try { catalog = GameDataCatalog.Load(root); }
            catch (Exception e) when (!(e is OutOfMemoryException)) { blocking.Add("Data/ illisible (" + e.GetType().Name + ")"); return; }
            if (catalog.Errors.Count > 0)
            {
                blocking.Add("Data/ ne se charge pas sans erreur (" + catalog.Errors.Count + ") : lance Tools/validators avant l'import ; première : " + catalog.Errors[0]);
                return;
            }

            ImportIndex index = ImportIndex.Build(catalog);
            blocking.AddRange(index.Issues);
            // Toute entité réelle de Data/ doit se relire : sinon la date d'état avancerait sur une fiche non revérifiée (ADR-046).
            if (index.UnindexedReal.Count > 0)
                blocking.Add("entité(s) réelle(s) de Data/ hors de l'index, donc non revérifiées : " + string.Join(", ", index.UnindexedReal.Take(12)) + (index.UnindexedReal.Count > 12 ? " … (" + index.UnindexedReal.Count + " au total)" : string.Empty) + " ; la date d'état n'avance pas tant qu'elles ne sont pas relues (identifiant Liquipedia et page en cache, ou retrait)");
            ImportMap map = catalog.ImportMaps.FirstOrDefault(m => m != null && m.GameModuleId == GameModuleId && m.Source == SourceId);
            if (map == null) { blocking.Add("aucune table d'import pour le jeu " + GameModuleId + " et la source " + SourceId + " dans Data/world/import-maps/"); return; }

            string missingProblem = cache.MissingProblem;
            if (missingProblem != null) { blocking.Add(PageCache.MissingFileName + " illisible (" + missingProblem + ") : la garde des pages manquantes ne se vérifie pas ; lance --refresh"); return; }
            if (!new TeamCodeCache(cacheDir).TryLoad(out TeamCodeFile codes, out string codeProblem))
            {
                blocking.Add(codeProblem ?? "cache de codes d'équipe absent : lance --teamcodes \"" + options.Title + "\" --refresh-codes");
                return;
            }

            TournamentResults results = TournamentResultsReader.Read(cache.TryRead, options.Title, codes, cache.MissingDay);
            PageRecord main = cache.TryRead(options.Title);
            if (main == null) { blocking.Add("page du tournoi absente du cache : " + options.Title); return; }
            string mainTitle = PageCache.NormalizeTitle(main.Title ?? options.Title);

            TournamentHeader header = TournamentReader.Read(main, mainTitle, map);
            if (header.Problem != null) { blocking.Add("tournoi « " + mainTitle + " » : " + header.Problem); return; }

            string ecosystemProblem = EcosystemProblem(catalog, header);
            if (ecosystemProblem != null) { blocking.Add("tournoi « " + mainTitle + " » : " + ecosystemProblem); return; }

            // Pages de l'index : relues, ni renommées ni manquantes (un réimport relit toutes les fiches réelles, ADR-046).
            var indexPages = new Dictionary<string, PageRecord>(StringComparer.Ordinal);
            foreach (string title in index.AllTitles)
            {
                PageRecord record = CheckedPage(cache, title, "fiche de Data/", blocking);
                if (record != null) indexPages[title] = record;
            }

            // Pages citées par les sources des fiches de l'index (sous-pages d'un tournoi comprises) : relues le même jour. Les
            // sources du tournoi qu'on réimporte sont ignorées : sa nouvelle lecture les remplace (QA 20, I-A). Pour un autre tournoi,
            // un refus donne la commande qui débloque : le réimporter.
            foreach (string title in index.CitedTitlesExcept(mainTitle))
            {
                if (indexPages.ContainsKey(title)) continue;
                var owners = index.CitedBy(title, mainTitle).Where(index.IsTournament).ToList();
                string hint = owners.Count == 0 ? null : string.Join(" ; ", owners.Select(o => "relance --import \"" + o + "\" --apply"));
                PageRecord record = CheckedPage(cache, title, "page citée par une fiche de Data/", blocking, hint);
                if (record != null) indexPages[title] = record;
            }

            // Jour commun (ADR-043) : pages du tournoi, codes, pages de l'index ; puis pages d'équipe si le classement est écrit.
            var days = new List<KeyValuePair<string, string>>();
            days.AddRange(results.PageDays);
            days.AddRange(results.CodeDays);
            foreach (var pair in indexPages) days.Add(new KeyValuePair<string, string>(pair.Key, pair.Value.ConsultedLocalDay));
            string stateDay = CommonDay(days, blocking);
            if (stateDay == null) return;
            DateTime stateDate = DateTime.ParseExact(stateDay, "yyyy-MM-dd", CultureInfo.InvariantCulture);

            bool finished = header.End < stateDate;
            var teamPages = new Dictionary<string, PageRecord>(StringComparer.Ordinal);
            if (finished)
            {
                if (!results.Complete)
                {
                    var issues = results.Issues.Distinct().ToList();
                    if (issues.Count == 0) blocking.Add("aucun classement complet et contrôlé pour « " + mainTitle + " » : le tournoi est fini, ses résultats ne s'écrivent pas autrement");
                    foreach (string issue in issues) blocking.Add("classement : " + issue);
                    return;
                }

                foreach (string team in results.Placements.Select(p => p.Team).Distinct(StringComparer.Ordinal).OrderBy(t => t, StringComparer.Ordinal))
                {
                    PageRecord record = indexPages.TryGetValue(team, out PageRecord known) ? known : CheckedPage(cache, team, "page d'équipe", blocking);
                    if (record != null) teamPages[team] = record;
                }

                if (blocking.Count > 0) return;
                var withTeams = new List<KeyValuePair<string, string>>(days);
                foreach (var pair in teamPages) withTeams.Add(new KeyValuePair<string, string>(pair.Key, pair.Value.ConsultedLocalDay));
                if (CommonDay(withTeams, blocking) == null) return;
            }
            else report.Notes.Add("tournoi fini le " + header.End.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ", jour de la date d'état " + stateDay + " ou après : écrit sans résultats (ADR-043)");

            if (blocking.Count > 0) return;
            report.StateDay = stateDay;

            // Index : fiches de tournois déjà écrites (autres que celui-ci). Chaque page citée garde la révision analysée (oldid) ;
            // un tournoi fini avant le nouveau jour d'état sans résultats doit d'abord être réimporté.
            foreach (string title in index.TournamentTitles)
            {
                if (title == mainTitle) continue;
                var existing = catalog.Tournaments.FirstOrDefault(t => t.Id == index.IdOf(title));
                foreach (CitedSource source in index.SourcesOf(title))
                {
                    if (source.Title == null) blocking.Add("tournoi « " + title + " » : une de ses sources n'a pas la forme attendue, la révision ne se compare pas ; relance --import \"" + title + "\" --apply");
                    else if (indexPages.TryGetValue(source.Title, out PageRecord cited) && cited.RevisionId != source.Revision)
                        blocking.Add("tournoi « " + title + " » : sa page « " + source.Title + " » a une autre révision (" + cited.RevisionId + ") que sa fiche (" + source.Revision + ") ; relance --import \"" + title + "\" --apply avant d'en changer la date d'état");
                }

                if (existing != null && existing.EndDate < stateDate && existing.Results.Count == 0)
                    blocking.Add("tournoi « " + title + " » : fini le " + existing.EndDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " et écrit sans résultats ; relance --import \"" + title + "\" --apply avant d'avancer la date d'état au " + stateDay);
            }

            // Structures : celles de l'index (régénérées) et les équipes classées.
            var orgTitles = new SortedSet<string>(index.OrganizationTitles, StringComparer.Ordinal);
            var indexOrgs = new HashSet<string>(orgTitles, StringComparer.Ordinal);
            foreach (string team in teamPages.Keys) orgTitles.Add(team);
            var idByTitle = new Dictionary<string, string>(StringComparer.Ordinal);
            var nameByTitle = new Dictionary<string, string>(StringComparer.Ordinal);
            var usedIds = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string title in indexOrgs) usedIds[index.IdOf(title)] = title;
            var organizations = new List<Organization>();
            foreach (string title in orgTitles)
            {
                PageRecord record = indexPages.TryGetValue(title, out PageRecord known) ? known : teamPages[title];
                bool inIndex = indexOrgs.Contains(title);
                if (!inIndex && index.IdOf(title) != null) { blocking.Add("structure « " + title + " » : ce titre est déjà celui d'un tournoi de Data/"); continue; }
                string id = inIndex ? index.IdOf(title) : null;
                string refusal = null;
                if (id == null)
                {
                    id = ImportSlug.Make(title, ImportSlug.TeamPrefix, out string slugProblem);
                    if (id == null) refusal = slugProblem;
                    else if (usedIds.TryGetValue(id, out string other)) refusal = "identifiant « " + id + " » déjà pris par « " + other + " »";
                    else if (!FileIsFreeOrOwned(root, catalog, TeamsFolder, id, title)) refusal = "le fichier Data/" + TeamsFolder + "/" + id + ".json existe et n'est pas une fiche importée de cette page";
                }

                OrganizationOutcome outcome = OrganizationReader.Read(record, title, id ?? "x", map, GameModuleId);
                nameByTitle[title] = outcome.DisplayName;
                if (outcome.Problem != null)
                {
                    blocking.Add("structure « " + title + " » : " + outcome.Problem);
                    continue;
                }

                if (outcome.NotWrittenReason != null)
                {
                    if (inIndex) blocking.Add("structure « " + title + " » : " + outcome.NotWrittenReason + " ; la fiche de Data/ ne se régénère pas");
                    else report.Notes.Add("structure « " + title + " » : " + outcome.NotWrittenReason + " : pas de fiche, résultat par nom");
                    continue;
                }

                if (outcome.RegionUnmapped)
                {
                    if (inIndex) blocking.Add("structure « " + title + " » : sa région « " + outcome.Region + " » n'a plus de correspondance : la fiche de Data/ ne se régénère pas");
                    else report.Notes.Add("structure « " + title + " » : région « " + (outcome.Region.Length == 0 ? "absente" : outcome.Region) + " » sans correspondance : pas de fiche, résultat par nom");
                    continue;
                }

                if (refusal != null)
                {
                    if (inIndex) blocking.Add("structure « " + title + " » : " + refusal);
                    else report.Notes.Add("structure « " + title + " » : " + refusal + " : pas de fiche, résultat par nom");
                    continue;
                }

                usedIds[id] = title;
                idByTitle[title] = id;
                organizations.Add(outcome.Organization);
            }

            if (blocking.Count > 0) return;

            // Tournoi.
            string tournamentId = index.IdOf(mainTitle);
            if (tournamentId == null)
            {
                tournamentId = ImportSlug.Make(mainTitle, ImportSlug.EventPrefix, out string tournamentSlugProblem);
                if (tournamentId == null) { blocking.Add("tournoi « " + mainTitle + " » : " + tournamentSlugProblem); return; }
                if (!FileIsFreeOrOwned(root, catalog, TournamentsFolder, tournamentId, mainTitle)) { blocking.Add("tournoi « " + mainTitle + " » : le fichier Data/" + TournamentsFolder + "/" + tournamentId + ".json existe et n'est pas une fiche importée de cette page"); return; }
                if (catalog.Tournaments.Any(t => t.Id == tournamentId)) { blocking.Add("tournoi « " + mainTitle + " » : identifiant « " + tournamentId + " » déjà pris"); return; }
            }

            var sources = new List<string>();
            var read = finished ? results.PagesRead.Select((p, i) => (title: p.Key, permalink: p.Value, day: results.PageDays[i].Value)).ToList()
                : new List<(string title, string permalink, string day)> { (mainTitle, main.Permalink, main.ConsultedLocalDay) };
            foreach (var page in read)
            {
                string source = ImportProvenance.Source(page.title, page.permalink, page.day);
                if (source == null) { blocking.Add("page « " + page.title + " » : permalien ou jour de consultation manquant, la source ne s'écrit pas"); continue; }
                sources.Add(source);
            }

            foreach (var organization in organizations)
            {
                if (organization.Provenance.Sources.Any(s => s == null)) blocking.Add("structure « " + organization.ExternalIds.Liquipedia + " » : permalien ou jour de consultation manquant");
            }

            if (blocking.Count > 0) return;

            var tournament = new Tournament
            {
                SchemaVersion = DataSchema.CurrentVersion,
                Id = tournamentId,
                Origin = EntityOrigin.Real,
                GameModuleId = GameModuleId,
                ExternalIds = new ExternalIds { Liquipedia = mainTitle },
                DefaultName = header.Name,
                CircuitId = header.CircuitId,
                RegionId = header.RegionId,
                Venue = header.Venue,
                StartDate = header.Start,
                EndDate = header.End,
                PrizePool = header.PrizePool,
                Provenance = ImportProvenance.Sourced(sources, TournamentReader.Notes + (finished ? TournamentReader.ResultsNote : TournamentReader.NoResultsNote)),
            };
            if (finished)
            {
                foreach (Placement placement in results.Placements)
                {
                    var result = new TournamentResult { PlaceFrom = placement.From, PlaceTo = placement.To };
                    if (idByTitle.TryGetValue(placement.Team, out string organizationId)) result.OrganizationId = organizationId;
                    else result.OrganizationName = nameByTitle[placement.Team];
                    tournament.Results.Add(result);
                }
            }

            // Date d'état : modifie le fichier existant (jamais un second).
            DataState existingState = catalog.DataStates.FirstOrDefault(s => s != null && s.GameModuleId == GameModuleId);
            if (existingState?.StateDate != null && existingState.StateDate.Value > stateDate)
            {
                blocking.Add("date d'état plus récente déjà écrite (" + existingState.StateDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ") que le jour commun des pages (" + stateDay + ")");
                return;
            }

            var state = new DataState
            {
                SchemaVersion = DataSchema.CurrentVersion,
                Id = existingState?.Id ?? StateFallbackId,
                GameModuleId = GameModuleId,
                StateDate = stateDate,
                Provenance = ImportProvenance.Sourced(new[] { ImportProvenance.StateSourcePrefix + stateDay }, StateNotes),
            };

            Write(root, work, report, organizations, tournament, state);
        }

        /// <summary>La fiche du cache d'un titre, ou null avec un constat : absente, redirection, renommée, manquante.</summary>
        private static PageRecord CheckedPage(PageCache cache, string title, string what, List<string> blocking, string hint = null)
        {
            string tail = hint == null ? string.Empty : " ; " + hint + " (sa nouvelle lecture remplace cette source)";
            string normalized = PageCache.NormalizeTitle(title);
            PageRecord record = cache.TryRead(title);
            if (record == null)
            {
                blocking.Add(what + " « " + normalized + " » absente du cache : lance --teams (ou --refresh)");
                return null;
            }

            if (record.IsRedirect)
            {
                blocking.Add(what + " « " + normalized + " » est devenue une redirection : aucun renommage automatique (ADR-046)" + tail);
                return null;
            }

            if (PageCache.NormalizeTitle(record.Title) != normalized)
            {
                blocking.Add(what + " « " + normalized + " » renommée en « " + record.Title + " » : aucun renommage automatique (ADR-046)" + tail);
                return null;
            }

            string note = cache.MissingDay(title);
            if (!string.IsNullOrEmpty(record.MissingLocalDay) && (note == null || string.CompareOrdinal(record.MissingLocalDay, note) > 0)) note = record.MissingLocalDay;
            string consulted = record.ConsultedLocalDay;
            if (note != null && (consulted.Length == 0 || string.CompareOrdinal(note, consulted) >= 0))
            {
                blocking.Add(what + " « " + normalized + " » notée manquante le " + note + tail);
                return null;
            }

            return record;
        }

        /// <summary>Le jour unique de consultation ; null (avec constats) s'il manque ou s'il y en a plusieurs.</summary>
        private static string CommonDay(List<KeyValuePair<string, string>> days, List<string> blocking)
        {
            if (days.Count == 0) { blocking.Add("aucune page lue : jour d'état introuvable"); return null; }
            bool refused = false;
            foreach (var item in days.Where(d => string.IsNullOrEmpty(d.Value)))
            {
                blocking.Add("jour de consultation non gardé : " + item.Key);
                refused = true;
            }

            var distinct = days.Where(d => !string.IsNullOrEmpty(d.Value)).Select(d => d.Value).Distinct(StringComparer.Ordinal).OrderBy(d => d, StringComparer.Ordinal).ToList();
            if (distinct.Count > 1)
            {
                refused = true;
                blocking.Add("jours de consultation différents (" + string.Join(", ", distinct) + ") : relis tout le même jour (--refresh, --teamcodes --refresh-codes, --teams)");
                foreach (string day in distinct)
                    blocking.Add("  " + day + " : " + string.Join(" ; ", days.Where(d => d.Value == day).Select(d => d.Key).Distinct(StringComparer.Ordinal).OrderBy(t => t, StringComparer.Ordinal).Take(6)));
            }

            if (refused) return null;
            string only = distinct[0];
            if (!DateTime.TryParseExact(only, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            {
                blocking.Add("jour de consultation illisible : « " + only + " »");
                return null;
            }

            return only;
        }

        private static string EcosystemProblem(GameDataCatalog catalog, TournamentHeader header)
        {
            string day = header.Start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            int candidates = 0;
            bool found = false;
            foreach (var ecosystem in catalog.Ecosystems)
            {
                if (!ecosystem.IsValidAt(header.Start)) continue;
                if (header.RegionId != null && !ecosystem.RegionIds.Contains(header.RegionId)) continue;
                candidates++;
                if (ecosystem.Circuits.Exists(c => c != null && c.Id == header.CircuitId)) found = true;
            }

            if (candidates == 0) return "aucun écosystème en vigueur le " + day + (header.RegionId == null ? string.Empty : " pour la région " + header.RegionId);
            return found ? null : "circuit " + header.CircuitId + " absent des écosystèmes en vigueur le " + day;
        }

        /// <summary>Le fichier est libre, ou c'est la fiche réelle déjà importée de ce titre (jamais d'écrasement d'une autre fiche, ni d'une fiche réelle d'un autre titre).</summary>
        public static bool FileIsFreeOrOwned(string root, GameDataCatalog catalog, string folder, string id, string title)
        {
            string path = Path.Combine(ProjectPaths.DataDirectory(root), folder, id + ".json");
            if (!File.Exists(path)) return true;
            string wanted = PageCache.NormalizeTitle(title);
            if (folder == TeamsFolder)
            {
                var existing = catalog.Organizations.FirstOrDefault(o => o.Id == id);
                return existing != null && existing.Origin == EntityOrigin.Real && PageCache.NormalizeTitle(existing.ExternalIds?.Liquipedia) == wanted;
            }

            var tournament = catalog.Tournaments.FirstOrDefault(t => t.Id == id);
            return tournament != null && tournament.Origin == EntityOrigin.Real && PageCache.NormalizeTitle(tournament.ExternalIds?.Liquipedia) == wanted;
        }

        private static void Write(string root, string work, ImportReport report, List<Organization> organizations, Tournament tournament, DataState state)
        {
            var blocking = report.Blocking;
            string workData = ProjectPaths.DataDirectory(work);
            string marker = Path.Combine(work, WorkMarker);
            if (Directory.Exists(workData))
            {
                if (!File.Exists(marker)) { blocking.Add("le dossier « " + work + " » contient déjà un Data/ qui n'est pas un dossier de travail de l'import : choisis un dossier vide"); return; }
                Directory.Delete(workData, true);
            }

            Directory.CreateDirectory(work);
            File.WriteAllText(marker, "Dossier de travail de Tools/ingestion (ADR-046) : Data/ y est une copie, supprimable.\n");
            CopyData(ProjectPaths.DataDirectory(root), workData);

            var changed = new List<string>();
            try
            {
                foreach (Organization organization in organizations.OrderBy(o => o.Id, StringComparer.Ordinal)) Emit(work, report, organization, TeamsFolder, changed);
                Emit(work, report, tournament, TournamentsFolder, changed);
                Emit(work, report, state, StateFolder, changed);
                UpdateLicenses(work, report, changed);
            }
            catch (InvalidDataException e)
            {
                blocking.Add(e.Message);
                return;
            }

            // Le dossier de travail doit se charger sans la moindre erreur.
            GameDataCatalog loaded = GameDataCatalog.Load(work);
            foreach (string error in loaded.Errors) blocking.Add("Data/ après écriture : " + error);
            foreach (string error in LicenseList.Check(work)) blocking.Add("Data/ après écriture : " + error);
            if (blocking.Count > 0) return;
            report.Promoted.AddRange(PromotionOrder(changed, state));
        }

        private static IEnumerable<string> PromotionOrder(List<string> changed, DataState state)
        {
            string stateRel = RelativePath(StateFolder, state.Id);
            string licensesRel = "Data/" + LicenseList.LicensesFileName;
            foreach (string rel in changed.Where(c => c != stateRel && c != licensesRel)) yield return rel;
            if (changed.Contains(licensesRel)) yield return licensesRel;
            if (changed.Contains(stateRel)) yield return stateRel;
        }

        private static string RelativePath(string folder, string id) => "Data/" + folder + "/" + id + ".json";

        private static void Emit(string work, ImportReport report, IDataEntity entity, string folder, List<string> changed)
        {
            string rel = RelativePath(folder, entity.Id);
            string path = Path.Combine(work, rel.Replace('/', Path.DirectorySeparatorChar));
            string json = DataJsonWriter.Serialize(entity);
            bool existed = File.Exists(path);
            if (existed)
            {
                string old = File.ReadAllText(path);
                bool same = entity is DataState ? string.Equals(old, json, StringComparison.Ordinal) : SameIgnoringConsultedDay(old, json);
                if (same)
                {
                    report.Unchanged.Add(rel);
                    return;
                }
            }

            DataJsonWriter.WriteEntity(work, entity);
            (existed ? report.Modified : report.Created).Add(rel);
            changed.Add(rel);
        }

        private static void UpdateLicenses(string work, ImportReport report, List<string> changed)
        {
            string path = Path.Combine(ProjectPaths.DataDirectory(work), LicenseList.LicensesFileName);
            string text = File.Exists(path) ? File.ReadAllText(path) : null;
            if (!LicenseList.TryUpdate(text, LicenseList.Scan(work), out string updated, out string problem))
            {
                report.Blocking.Add(problem);
                return;
            }

            string rel = "Data/" + LicenseList.LicensesFileName;
            if (string.Equals(updated, text, StringComparison.Ordinal))
            {
                report.Unchanged.Add(rel);
                return;
            }

            DataJsonWriter.WriteFile(path, updated);
            report.Modified.Add(rel);
            changed.Add(rel);
        }

        private static void CopyData(string source, string target)
        {
            Directory.CreateDirectory(target);
            foreach (string file in Directory.GetFiles(source)) File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
            foreach (string directory in Directory.GetDirectories(source))
            {
                string name = Path.GetFileName(directory);
                if (string.Equals(name, "_cache", StringComparison.OrdinalIgnoreCase) || string.Equals(name, JournalFolder, StringComparison.OrdinalIgnoreCase)) continue;
                CopyData(directory, Path.Combine(target, name));
            }
        }

        private sealed class JournalEntry
        {
            public string Relative;
            public string Backup; // nom du fichier de sauvegarde dans le dossier du journal ; null : le fichier n'existait pas
        }

        private static string PathOf(string root, string relative) => Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));

        private static void Step(Action<string> hook, string step) => hook?.Invoke(step);

        /// <summary>
        /// Remplace les fichiers un par un, la date d'état en dernier. Avant : sauvegarde de chaque fichier visé et journal dans
        /// Data/.import-en-cours. Sur échec : restauration complète (contenu d'origine rétabli, fichiers créés supprimés) ; si elle
        /// échoue à son tour, le journal reste et la relance de --apply la reprend.
        /// </summary>
        private static void Promote(string root, string work, ImportReport report, Action<string> hook)
        {
            if (report.Promoted.Count == 0) return;
            string journalDir = JournalPath(root);
            var entries = new List<JournalEntry>();
            string step = "sauvegarde";
            try
            {
                Step(hook, step);
                Directory.CreateDirectory(journalDir);
                for (int i = 0; i < report.Promoted.Count; i++)
                {
                    string target = PathOf(root, report.Promoted[i]);
                    var entry = new JournalEntry { Relative = report.Promoted[i] };
                    if (File.Exists(target))
                    {
                        entry.Backup = "b" + i.ToString(CultureInfo.InvariantCulture) + ".bak";
                        CopyFlushed(target, Path.Combine(journalDir, entry.Backup));
                    }

                    entries.Add(entry);
                }

                step = "journal";
                Step(hook, step);
                WriteJournal(journalDir, entries);

                foreach (JournalEntry entry in entries)
                {
                    step = "remplacement:" + entry.Relative;
                    Step(hook, step);
                    Replace(PathOf(work, entry.Relative), PathOf(root, entry.Relative));
                    report.Written.Add(entry.Relative);
                }

                step = "fin";
                Step(hook, step);
                AppendFlushed(Path.Combine(journalDir, JournalFile), "DONE\n");
            }
            catch (SimulatedCrash)
            {
                throw;
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                report.PromotionFailure = e.GetType().Name + " à l'étape « " + step + " »";
                Restore(root, journalDir, entries, report);
                return;
            }

            TryDelete(journalDir);
        }

        private static void WriteJournal(string journalDir, List<JournalEntry> entries)
        {
            var text = new System.Text.StringBuilder();
            text.Append("em-import-journal 1\n");
            foreach (JournalEntry entry in entries) text.Append("F|").Append(entry.Relative).Append('|').Append(entry.Backup ?? "-").Append('\n');
            text.Append("START\n");
            string path = Path.Combine(journalDir, JournalFile);
            WriteFlushed(path + TempSuffix, text.ToString());
            File.Move(path + TempSuffix, path, true);
        }

        // Écritures vidées sur le disque avant le remplacement suivant (QA 20, m-c) : après une coupure de courant, ni sauvegarde
        // ni journal ne sont à moitié écrits.
        private static void CopyFlushed(string from, string to)
        {
            using (var source = new FileStream(from, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var target = new FileStream(to, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                source.CopyTo(target);
                target.Flush(true);
            }
        }

        private static void WriteFlushed(string path, string text)
        {
            using (var target = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(text);
                target.Write(bytes, 0, bytes.Length);
                target.Flush(true);
            }
        }

        private static void AppendFlushed(string path, string text)
        {
            using (var target = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(text);
                target.Write(bytes, 0, bytes.Length);
                target.Flush(true);
            }
        }

        /// <summary>Remplace un fichier par un autre du même volume : copie à côté, puis déplacement par-dessus (jamais un fichier à moitié écrit).</summary>
        private static void Replace(string from, string to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            string temporary = to + TempSuffix;
            CopyFlushed(from, temporary);
            File.Move(temporary, to, true);
        }

        /// <summary>
        /// Rétablit chaque fichier du journal : sauvegarde recopiée si le contenu a changé, fichier créé supprimé. N'annonce que ce qui
        /// a vraiment changé. Le dossier du journal n'est retiré que si tout est rétabli.
        /// </summary>
        private static void Restore(string root, string journalDir, List<JournalEntry> entries, ImportReport report)
        {
            foreach (JournalEntry entry in entries)
            {
                string target = PathOf(root, entry.Relative);
                try
                {
                    if (File.Exists(target + TempSuffix)) File.Delete(target + TempSuffix);
                    if (entry.Backup != null)
                    {
                        string backup = Path.Combine(journalDir, entry.Backup);
                        if (!File.Exists(target) || !File.ReadAllBytes(target).AsSpan().SequenceEqual(File.ReadAllBytes(backup)))
                        {
                            Replace(backup, target);
                            report.Restored.Add(entry.Relative);
                        }
                    }
                    else if (File.Exists(target))
                    {
                        File.Delete(target);
                        report.Removed.Add(entry.Relative);
                    }
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    report.RestoreProblems.Add(entry.Relative + " (" + e.GetType().Name + ")");
                }
            }

            if (report.RestoreProblems.Count == 0) TryDelete(journalDir);
        }

        private static readonly Regex BackupName = new Regex(@"^b\d{1,6}\.bak$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>
        /// Journal d'un import précédent encore présent. Sans journal.txt : l'import s'est arrêté avant son écriture (le journal est
        /// écrit en entier, vidé sur disque, puis renommé avant tout remplacement) : rien n'a changé, le dossier est retiré.
        /// Journal complet (DONE) : retiré. Journal inachevé : Data/ est restauré d'après lui. Journal vide, tronqué ou invalide
        /// (ligne inconnue, chemin hors de Data/, nom de sauvegarde inattendu), fichier étranger dans le dossier : rien n'est
        /// supprimé ni restauré, l'import s'arrête avec RecoveryRefusal. Ce qui a été fait est dans report.Recovery, Restored et Removed.
        /// </summary>
        private static void RecoverPending(string root, ImportReport report)
        {
            string journalDir = JournalPath(root);
            if (!Directory.Exists(journalDir)) return;
            string path = Path.Combine(journalDir, JournalFile);
            if (!File.Exists(path))
            {
                string stranger = UnexpectedJournalContent(journalDir);
                if (stranger != null) { RefuseRecovery(report, "Data/" + JournalFolder + " contient « " + stranger + " », qui n'est ni un journal ni une sauvegarde de l'import"); return; }
                TryDelete(journalDir);
                report.Recovery.Add("journal d'un import interrompu avant la première écriture : aucun fichier de Data/ n'avait changé, journal supprimé");
                return;
            }

            string[] lines;
            try { lines = File.ReadAllLines(path); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                RefuseRecovery(report, "le journal est illisible (" + e.GetType().Name + ")");
                return;
            }

            if (!TryParseJournal(root, lines, out List<JournalEntry> entries, out bool started, out bool done, out string problem))
            {
                RefuseRecovery(report, "le journal est invalide : " + problem);
                return;
            }

            if (!started)
            {
                RefuseRecovery(report, "le journal est vide ou tronqué (aucune ligne START) : on ne sait pas si des fichiers de Data/ ont été remplacés");
                return;
            }

            if (done)
            {
                TryDelete(journalDir);
                report.Recovery.Add("journal d'un import terminé, resté en place : supprimé");
                return;
            }

            Restore(root, journalDir, entries, report);
            report.RecoveryIncomplete = report.RestoreProblems.Count > 0;
            report.Recovery.Add(report.RecoveryIncomplete
                ? "journal d'un import interrompu : restauration incomplète (" + report.RestoreProblems.Count + " fichier(s) non rétabli(s)), journal conservé"
                : "journal d'un import interrompu : Data/ restauré (" + report.Restored.Count + " fichier(s) remis en l'état, " + report.Removed.Count + " fichier(s) créé(s) supprimé(s))");
            foreach (string f in report.Restored) report.Recovery.Add("restauré : " + f);
            foreach (string f in report.Removed) report.Recovery.Add("supprimé (créé par l'import interrompu) : " + f);
            foreach (string f in report.RestoreProblems) report.Recovery.Add("non rétabli : " + f);
            // Les listes Restored et Removed du rapport ne parlent plus que de l'import en cours (la reprise est dans Recovery).
            report.Restored.Clear();
            report.Removed.Clear();
        }

        private static void RefuseRecovery(ImportReport report, string reason)
        {
            report.RecoveryRefusal = reason + " ; rien n'a été supprimé ni restauré : regarde Data/" + JournalFolder + " à la main (sauvegardes bN.bak, journal.txt), puis supprime le dossier ou corrige le journal";
            report.RecoveryIncomplete = true;
            report.Recovery.Add(report.RecoveryRefusal);
        }

        /// <summary>Premier élément de Data/.import-en-cours qui n'est ni une sauvegarde bN.bak ni le temporaire du journal ; null s'il n'y en a pas.</summary>
        private static string UnexpectedJournalContent(string journalDir)
        {
            foreach (string directory in Directory.GetDirectories(journalDir)) return Path.GetFileName(directory);
            foreach (string file in Directory.GetFiles(journalDir))
            {
                string name = Path.GetFileName(file);
                if (!BackupName.IsMatch(name) && !string.Equals(name, JournalFile + TempSuffix, StringComparison.Ordinal)) return name;
            }

            return null;
        }

        /// <summary>
        /// Lit le journal ligne par ligne. Valide : première ligne « em-import-journal 1 », puis des lignes F|chemin|sauvegarde, START,
        /// DONE. Un chemin est strictement sous Data/ (sans « .. », sans chemin absolu, sans _cache ni dossier du journal, et sa
        /// résolution par les liens reste sous Data/) ; une sauvegarde est « - » ou « bN.bak ».
        /// </summary>
        private static bool TryParseJournal(string root, string[] lines, out List<JournalEntry> entries, out bool started, out bool done, out string problem)
        {
            entries = new List<JournalEntry>();
            started = false;
            done = false;
            problem = null;
            if (lines.Length == 0 || lines[0] != "em-import-journal 1")
            {
                problem = lines.Length == 0 ? "fichier vide" : "première ligne inattendue";
                return false;
            }

            string dataFull;
            try { dataFull = ResolvePath(ProjectPaths.DataDirectory(root)); }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is NotSupportedException || e is UnauthorizedAccessException)
            {
                problem = "Data/ ne se résout pas";
                return false;
            }

            for (int n = 1; n < lines.Length; n++)
            {
                string line = lines[n];
                if (line == "START") { started = true; continue; }
                if (line == "DONE") { done = true; continue; }
                if (!line.StartsWith("F|", StringComparison.Ordinal)) { problem = "ligne " + (n + 1) + " inconnue"; return false; }
                string[] parts = line.Split('|');
                if (parts.Length != 3) { problem = "ligne " + (n + 1) + " mal formée"; return false; }
                string relative = parts[1];
                string badPath = BadRelativePath(root, dataFull, relative);
                if (badPath != null) { problem = "ligne " + (n + 1) + " : chemin « " + relative + " » refusé (" + badPath + ")"; return false; }
                if (parts[2] != "-" && !BackupName.IsMatch(parts[2])) { problem = "ligne " + (n + 1) + " : nom de sauvegarde « " + parts[2] + " » inattendu"; return false; }
                entries.Add(new JournalEntry { Relative = relative, Backup = parts[2] == "-" ? null : parts[2] });
            }

            if (done && !started) { problem = "DONE sans START"; return false; }
            return true;
        }

        private static string BadRelativePath(string root, string dataFull, string relative)
        {
            if (!relative.StartsWith("Data/", StringComparison.Ordinal) || relative.Length <= 5) return "ne commence pas par Data/";
            if (relative.IndexOfAny(new[] { '\\', ':', '\0', '*', '?', '"', '<', '>', '|' }) >= 0) return "caractère interdit";
            string[] segments = relative.Split('/');
            foreach (string segment in segments)
            {
                if (segment.Length == 0 || segment == "." || segment == "..") return "segment vide ou relatif";
            }

            if (string.Equals(segments[1], "_cache", StringComparison.OrdinalIgnoreCase) || string.Equals(segments[1], JournalFolder, StringComparison.OrdinalIgnoreCase)) return "dossier réservé";
            string resolved;
            try { resolved = ResolvePath(PathOf(root, relative)); }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is NotSupportedException || e is UnauthorizedAccessException) { return "chemin illisible"; }
            return resolved.StartsWith(dataFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? null : "résolu hors de Data/";
        }
    }
}
