using System;
using System.Collections.Generic;
using System.IO;
using EM.Data;

namespace EM.Validators
{
    /// <summary>
    /// Charge Data/ et les packs demandés, et affiche ce que les validateurs trouvent (ADR-038). Codes de sortie : 0
    /// (aucune erreur du jeu de base ni de la garde des noms réels), 1 (erreurs, constat de la garde, pack Real ou Names
    /// qui ne fournit aucun nom ou pack local illisible, pack demandé introuvable ou écarté : la garde n'a alors pas
    /// tourné, ou données illisibles), 2 (arguments invalides : option inconnue, identifiant de pack vide ou
    /// blanc, racine vide ou invalide). Les problèmes de packs et les avertissements n'influent pas sur le code de sortie.
    /// Errors, Warnings et LeakGuardIssues ne citent pas d'entité de pack (visé par des tests, pas exhaustif) ; les problèmes de packs, oui : ne jamais les recopier dans
    /// un fichier versionné. Sans --packs, l'outil charge aussi, pour la seule garde des noms réels, chaque pack local de
    /// nature Real ou Names de UserData/packs/ (un chargement par pack) : à lancer avant tout commit qui touche Data/.
    /// </summary>
    internal static class Program
    {
        private const string Usage =
            "Usage : dotnet run --project Tools/validators -- [--root <dossier>] [--packs a,b] [--no-local-packs]\n" +
            "  --root            racine du projet (par défaut : retrouvée depuis le dossier courant par PROMPT_MAITRE.md)\n" +
            "  --packs           packs de UserData/packs/ à charger, séparés par des virgules (par défaut : aucun) ;\n" +
            "                    un pack introuvable ou écarté donne le code 1, un identifiant vide le code 2\n" +
            "  --no-local-packs  sans --packs, ne pas contrôler les packs locaux Real et Names pour la garde des noms réels\n" +
            "Codes : 0 propre ; 1 erreur du jeu de base, constat de la garde des noms réels (nom retrouvé dans Data/, entrée de noms identique\n" +
            "  à un nom du jeu de base, fichier de pack illisible ou écarté à la lecture, pack sans nom gardé, pack local illisible),\n" +
            "  pack demandé non chargé ; 2 arguments invalides\n" +
            "Le résumé de la dernière ligne compte ces erreurs (jeu de base, garde, packs demandés non chargés).\n";

        private static int Main(string[] args)
        {
            string root = null;
            bool rootGiven = false;
            bool packsGiven = false;
            bool noLocalPacks = false;
            var packs = new List<string>();
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--root" when i + 1 < args.Length:
                        root = args[++i];
                        rootGiven = true;
                        break;
                    case "--packs" when i + 1 < args.Length:
                        packsGiven = true;
                        foreach (var id in args[++i].Split(','))
                        {
                            if (string.IsNullOrWhiteSpace(id))
                            {
                                Console.Error.WriteLine("Identifiant de pack vide ou blanc dans --packs.");
                                return 2;
                            }

                            packs.Add(id.Trim());
                        }

                        break;
                    case "--no-local-packs":
                        noLocalPacks = true;
                        break;
                    case "--help":
                    case "-h":
                        Console.Write(Usage);
                        return 0;
                    default:
                        Console.Error.WriteLine("Argument inconnu ou incomplet : " + args[i]);
                        Console.Error.Write(Usage);
                        return 2;
                }
            }

            if (rootGiven && string.IsNullOrWhiteSpace(root))
            {
                Console.Error.WriteLine("--root est vide ou blanc.");
                return 2;
            }

            try
            {
                root = root == null ? ProjectPaths.FindRoot(Directory.GetCurrentDirectory()) : Path.GetFullPath(root);
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is NotSupportedException)
            {
                Console.Error.WriteLine("Racine invalide : " + e.Message);
                return 2;
            }

            if (!Directory.Exists(Path.Combine(root, "Data")))
            {
                Console.Error.WriteLine("Racine invalide (pas de dossier Data/) : " + root);
                return 2;
            }

            GameDataCatalog catalog;
            try
            {
                catalog = GameDataCatalog.Load(root, packs.Count == 0 ? null : packs);
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                Console.Error.WriteLine("Données illisibles (" + e.GetType().Name + ") : " + e.Message);
                return 1;
            }

            int missingPacks = 0;
            foreach (var id in packs)
            {
                if (catalog.Packs.Exists(p => p.Id == id)) continue;
                Console.Error.WriteLine("Pack demandé introuvable ou écarté : " + id + " (la garde des noms réels n'a pas tourné pour lui).");
                missingPacks++;
            }

            Print("Erreurs", catalog.Errors, Console.Error);
            Print("Problèmes de packs", catalog.PackIssues, Console.Out);
            Print("Avertissements", catalog.Warnings, Console.Out);

            // Garde des noms réels : ses constats sont des erreurs ici (code 1), alors qu'ils ne bloquent pas la partie.
            int guardErrors = catalog.LeakGuardIssues.Count;
            Print("Erreurs de la garde des noms réels", catalog.LeakGuardIssues, Console.Error);
            guardErrors += PackCounts(catalog);
            if (!packsGiven && !noLocalPacks) guardErrors += LocalGuard(root, catalog);

            // Résumé en dernier, garde comprise : une lecture de la seule dernière ligne ne doit pas conclure à tort.
            int total = catalog.Errors.Count + guardErrors + missingPacks;
            Console.WriteLine(catalog.Errors.Count + " erreur(s) du jeu de base, " + guardErrors + " erreur(s) de la garde des noms réels, " + missingPacks + " pack(s) demandé(s) non chargé(s), " + catalog.PackIssues.Count + " problème(s) de pack, " + catalog.Warnings.Count + " avertissement(s).");
            return total == 0 ? 0 : 1;
        }

        /// <summary>
        /// Noms que la garde surveille, par pack Real ou Names du catalogue ; un pack qui n'en donne aucun ne protège rien :
        /// erreur. Renvoie le nombre d'erreurs.
        /// </summary>
        private static int PackCounts(GameDataCatalog catalog)
        {
            int errors = 0;
            foreach (var pair in catalog.GuardedNameCounts)
            {
                Console.WriteLine("garde : pack " + pair.Key + " : " + pair.Value + " nom(s) gardé(s)");
                if (pair.Value == 0)
                {
                    Console.Error.WriteLine("Garde : le pack " + pair.Key + " ne fournit aucun nom à garder : il ne protège rien.");
                    errors++;
                }
            }

            return errors;
        }

        /// <summary>
        /// Un chargement par pack local Real ou Names, pour la seule garde des noms réels ; affiche les erreurs que le jeu de
        /// base seul n'avait pas (le détail est dans PackIssues : relancer avec --packs), le nombre de noms gardés par pack,
        /// et signale un pack illisible (manifeste invalide : sa nature est inconnue, ses noms ne seraient pas gardés).
        /// </summary>
        private static int LocalGuard(string root, GameDataCatalog baseCatalog)
        {
            int checkedPacks = 0;
            int errors = 0;
            var listIssues = new List<string>();
            var manifests = GameDataCatalog.ListPacks(root, listIssues);
            var unreadable = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var issue in listIssues)
            {
                // Seul le début du message (le pack ou le fichier) : la suite peut citer un extrait du contenu.
                // Une erreur par pack, même si son manifeste cumule plusieurs messages.
                string subject = issue.Split(new[] { " : " }, 2, StringSplitOptions.None)[0];
                if (!unreadable.Add(subject)) continue;
                Console.Error.WriteLine("Garde : pack local illisible, ses noms ne sont pas gardés : " + subject + " (détail : dotnet run --project Tools/validators -- --packs <id>)");
                errors++;
            }

            foreach (var manifest in manifests)
            {
                if (manifest.Kind != PackKind.Real && manifest.Kind != PackKind.Names) continue;
                checkedPacks++;
                try
                {
                    var guarded = GameDataCatalog.Load(root, new[] { manifest.Id });
                    var added = guarded.Errors.FindAll(e => !baseCatalog.Errors.Contains(e));
                    errors += added.Count + guarded.LeakGuardIssues.Count;
                    Print("Erreurs de la garde (pack " + manifest.Id + ", détail : --packs " + manifest.Id + ")", added, Console.Error);
                    Print("Constats de la garde des noms réels (pack " + manifest.Id + ", détail : --packs " + manifest.Id + ")", guarded.LeakGuardIssues, Console.Error);
                    if (!guarded.Packs.Exists(p => p.Id == manifest.Id))
                    {
                        Console.Error.WriteLine("Garde : pack " + manifest.Id + " écarté au chargement, ses noms ne sont pas gardés.");
                        errors++;
                        continue;
                    }

                    errors += PackCounts(guarded);
                }
                catch (Exception e) when (!(e is OutOfMemoryException))
                {
                    Console.Error.WriteLine("Garde : pack " + manifest.Id + " illisible (" + e.GetType().Name + ").");
                    errors++;
                }
            }

            Console.WriteLine("garde : " + checkedPacks + " pack(s) local(aux) contrôlé(s)");
            return errors;
        }

        private static void Print(string title, List<string> lines, TextWriter writer)
        {
            if (lines.Count == 0) return;
            writer.WriteLine(title + " :");
            foreach (var line in lines) writer.WriteLine("  - " + line);
        }
    }
}
