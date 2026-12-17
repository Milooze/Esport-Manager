using System;
using System.Collections.Generic;
using System.IO;

namespace EM.Data.Validation
{
    /// <summary>
    /// Sortie et code de retour de Tools/validators sur un catalogue chargé (ADR-038, ADR-040). Les erreurs du jeu de base
    /// sont publiques. Les problèmes de packs peuvent citer des données privées : par défaut, seuls des comptes par pack et
    /// par catégorie sortent ; le détail ne sort qu'avec details, sous l'en-tête « privé : ne pas recopier ». Le code est 1
    /// s'il y a une erreur du jeu de base, un pack demandé non chargé, ou un complément ou un contrat de complément qui a
    /// perdu sa cible dans Data/ (l'import se termine par ce contrôle) ; 0 sinon.
    /// </summary>
    public static class ValidatorReport
    {
        /// <summary>En-tête du détail des problèmes de packs.</summary>
        public const string DetailsHeader = "Détail des problèmes de packs (privé : ne pas recopier)";

        private const string CategoryComplements = "compléments";
        private const string CategoryDoubts = "doutes";
        private const string CategoryOthers = "autres problèmes";
        private static readonly string[] Categories = { CategoryComplements, CategoryDoubts, CategoryOthers };

        /// <summary>Dossier de Data/ qui garde le journal d'une écriture d'import interrompue (Tools/ingestion, ADR-046) : tant qu'il existe, Data/ n'est pas fiable.</summary>
        public const string PendingImportFolder = ".import-en-cours";

        /// <summary>Constat d'un import interrompu (validateurs, chargement du catalogue, --teams, --refresh).</summary>
        public const string PendingImportMessage = "un import a été interrompu : Data/" + PendingImportFolder + " existe ; lance dotnet run --project Tools/ingestion -- --import \"<page>\" --apply pour restaurer Data/";

        /// <summary>Vrai si Data/ garde le journal d'un import interrompu.</summary>
        public static bool ImportIsPending(string projectRoot) => Directory.Exists(Path.Combine(ProjectPaths.DataDirectory(projectRoot), PendingImportFolder));

        /// <summary>
        /// Contrôles de Data/ hors catalogue (ADR-046) : un import interrompu qui n'a pas été défait, et chaque fichier sourcé de
        /// Liquipedia absent (ou listé à tort) de la liste de Data/LICENSES.md. Chaque ligne est une erreur.
        /// </summary>
        public static List<string> RootErrors(string projectRoot)
        {
            var errors = new List<string>();
            if (ImportIsPending(projectRoot)) errors.Add(PendingImportMessage);

            errors.AddRange(LicenseList.Check(projectRoot));
            return errors;
        }

        /// <summary>Comme <see cref="Write(GameDataCatalog, IList{string}, bool, TextWriter, TextWriter)"/>, avec les contrôles de la racine (<see cref="RootErrors"/>) : chacun compte pour une erreur et donne le code 1.</summary>
        public static int Write(GameDataCatalog catalog, string projectRoot, IList<string> requestedPacks, bool details, TextWriter output, TextWriter errors)
        {
            var rootErrors = RootErrors(projectRoot);
            // Le chargement du catalogue signale déjà l'import interrompu : une seule fois dans le résumé.
            rootErrors.RemoveAll(e => catalog.Errors.Contains(e));
            return Write(catalog, requestedPacks, details, output, errors, rootErrors);
        }

        public static int Write(GameDataCatalog catalog, IList<string> requestedPacks, bool details, TextWriter output, TextWriter errors)
        {
            return Write(catalog, requestedPacks, details, output, errors, null);
        }

        private static int Write(GameDataCatalog catalog, IList<string> requestedPacks, bool details, TextWriter output, TextWriter errors, IList<string> rootErrors)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            int missingPacks = 0;
            foreach (var id in requestedPacks ?? new List<string>())
            {
                if (catalog.Packs.Exists(p => p.Id == id)) continue;
                errors.WriteLine("Pack demandé introuvable ou écarté : " + id);
                missingPacks++;
            }

            Print("Erreurs", catalog.Errors, errors);
            int rootCount = rootErrors == null ? 0 : rootErrors.Count;
            if (rootCount > 0) foreach (var error in rootErrors) errors.WriteLine("Erreur : " + error);
            PrintPackSummary(catalog, output);
            if (details) Print(DetailsHeader, catalog.PackIssues, output);
            Print("Avertissements", catalog.Warnings, output);

            int orphans = catalog.ComplementOrphanCount;
            int total = catalog.Errors.Count + missingPacks + orphans + rootCount;
            output.WriteLine(catalog.Errors.Count + " erreur(s) du jeu de base, " + missingPacks + " pack(s) demandé(s) non chargé(s), " + orphans + " complément(s) ou contrat(s) sans cible, " + catalog.PackIssues.Count + " problème(s) de pack, " + catalog.Warnings.Count + " avertissement(s)."
                + (rootErrors == null ? string.Empty : " " + rootCount + " erreur(s) de licences ou d'import en cours."));
            return total == 0 ? 0 : 1;
        }

        private static string Category(string issue)
        {
            if (issue.Contains(" : doute : ")) return CategoryDoubts;
            if (issue.Contains(" : complément ")) return CategoryComplements;
            return CategoryOthers;
        }

        /// <summary>Pack d'un problème (« pack P : … ») ; vide si le texte n'a pas ce préfixe.</summary>
        private static string PackOfIssue(string issue)
        {
            const string start = "pack ";
            int end = issue.IndexOf(" : ", StringComparison.Ordinal);
            return issue.StartsWith(start, StringComparison.Ordinal) && end > start.Length ? issue.Substring(start.Length, end - start.Length) : string.Empty;
        }

        /// <summary>Un compte par pack et par catégorie, sans le moindre texte de fiche.</summary>
        private static void PrintPackSummary(GameDataCatalog catalog, TextWriter output)
        {
            if (catalog.PackIssues.Count == 0 && catalog.ComplementReport.Count == 0) return;
            var counts = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
            foreach (var issue in catalog.PackIssues)
            {
                string pack = PackOfIssue(issue);
                if (!counts.TryGetValue(pack, out var row))
                {
                    row = new int[Categories.Length];
                    counts[pack] = row;
                }

                row[Array.IndexOf(Categories, Category(issue))]++;
            }

            output.WriteLine("Problèmes de packs (comptes ; --details pour le détail, privé) :");
            foreach (var pair in counts)
            {
                var parts = new List<string>();
                for (int i = 0; i < Categories.Length; i++)
                {
                    if (pair.Value[i] > 0) parts.Add(Categories[i] + " " + pair.Value[i]);
                }

                output.WriteLine("  - pack " + (pair.Key.Length == 0 ? "(sans pack)" : pair.Key) + " : " + string.Join(", ", parts));
            }

            foreach (var stats in catalog.ComplementReport)
            {
                output.WriteLine("  - pack " + stats.PackId + " : compléments fusionnés " + stats.Applied + " (" + stats.Blocks + " bloc(s)), écartés " + stats.Discarded + ", blocs ou contrats refusés " + stats.BlocksRefused + ", sans cible " + stats.Orphans);
            }
        }

        private static void Print(string title, List<string> lines, TextWriter writer)
        {
            if (lines.Count == 0) return;
            writer.WriteLine(title + " :");
            foreach (var line in lines) writer.WriteLine("  - " + line);
        }
    }
}
