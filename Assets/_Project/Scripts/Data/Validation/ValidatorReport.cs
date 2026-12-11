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

        public static int Write(GameDataCatalog catalog, IList<string> requestedPacks, bool details, TextWriter output, TextWriter errors)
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
            PrintPackSummary(catalog, output);
            if (details) Print(DetailsHeader, catalog.PackIssues, output);
            Print("Avertissements", catalog.Warnings, output);

            int orphans = catalog.ComplementOrphanCount;
            int total = catalog.Errors.Count + missingPacks + orphans;
            output.WriteLine(catalog.Errors.Count + " erreur(s) du jeu de base, " + missingPacks + " pack(s) demandé(s) non chargé(s), " + orphans + " complément(s) ou contrat(s) sans cible, " + catalog.PackIssues.Count + " problème(s) de pack, " + catalog.Warnings.Count + " avertissement(s).");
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
