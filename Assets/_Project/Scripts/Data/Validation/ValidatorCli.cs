using System;
using System.Collections.Generic;
using System.IO;

namespace EM.Data.Validation
{
    /// <summary>
    /// Charge Data/ et les packs demandés, et affiche ce que les validateurs trouvent (ADR-038). Data/ est public : le
    /// contrôle « rien de privé dans Data/ » (ADR-039) fait partie des erreurs du jeu de base. Codes de sortie : 0 (aucune
    /// erreur du jeu de base), 1 (erreurs du jeu de base, pack demandé introuvable ou écarté, données illisibles), 2
    /// (arguments invalides : option inconnue, identifiant de pack vide ou blanc, racine vide ou invalide). Les problèmes de
    /// packs et les avertissements n'influent pas sur le code de sortie, sauf un complément ou un contrat de complément qui
    /// a perdu sa cible dans Data/ (code 1, ADR-040 : l'import se termine par ce contrôle). Les problèmes de packs citent des
    /// identifiants et peuvent citer des données privées : par défaut, seuls des comptes par pack et par catégorie sortent ;
    /// le détail ne sort qu'avec --details, sous un en-tête « privé » ; ne jamais le recopier dans un fichier versionné.
    /// Les packs de UserData/ ne se chargent que sur demande (--packs). La logique est ici (et non dans l'exécutable) pour que
    /// les tests de SimHarness couvrent les codes de sortie.
    /// </summary>
    public static class ValidatorCli
    {
        private const string Usage =
            "Usage : dotnet run --project Tools/validators -- [--root <dossier>] [--packs a,b] [--details]\n" +
            "  --root   racine du projet (par défaut : retrouvée depuis le dossier courant par PROMPT_MAITRE.md)\n" +
            "  --packs  packs de UserData/packs/ à charger, séparés par des virgules (par défaut : aucun) ;\n" +
            "           un pack introuvable ou écarté donne le code 1, un identifiant vide le code 2\n" +
            "  --details  détail des problèmes de packs (privé : ne pas recopier) ; par défaut, des comptes seulement\n" +
            "Codes : 0 propre ; 1 erreur du jeu de base (références, dates, contrôle « rien de privé dans Data/ »…),\n" +
            "  fichier de Data/ sourcé de liquipedia.net absent de la liste de Data/LICENSES.md, ou listé alors qu'il n'existe plus\n" +
            "  (ADR-046), import interrompu (Data/.import-en-cours existe : relancer --import --apply),\n" +
            "  pack demandé non chargé, complément ou contrat de complément sans cible dans Data/ ; 2 arguments invalides\n" +
            "Le résumé de la dernière ligne compte ces erreurs.\n";

        /// <summary>Analyse les arguments, charge Data/ (et les packs demandés), écrit le rapport et rend le code de sortie.</summary>
        public static int Run(string[] args, string currentDirectory, TextWriter output, TextWriter error)
        {
            string root = null;
            bool rootGiven = false;
            var packs = new List<string>();
            bool details = false;
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--root" when i + 1 < args.Length:
                        root = args[++i];
                        rootGiven = true;
                        break;
                    case "--packs" when i + 1 < args.Length:
                        foreach (var id in args[++i].Split(','))
                        {
                            if (string.IsNullOrWhiteSpace(id))
                            {
                                error.WriteLine("Identifiant de pack vide ou blanc dans --packs.");
                                return 2;
                            }

                            packs.Add(id.Trim());
                        }

                        break;
                    case "--details":
                        details = true;
                        break;
                    case "--help":
                    case "-h":
                        output.Write(Usage);
                        return 0;
                    default:
                        error.WriteLine("Argument inconnu ou incomplet : " + args[i]);
                        error.Write(Usage);
                        return 2;
                }
            }

            if (rootGiven && string.IsNullOrWhiteSpace(root))
            {
                error.WriteLine("--root est vide ou blanc.");
                return 2;
            }

            try
            {
                root = root == null ? ProjectPaths.FindRoot(currentDirectory) : Path.GetFullPath(root);
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is NotSupportedException)
            {
                error.WriteLine("Racine invalide : " + e.Message);
                return 2;
            }

            if (!Directory.Exists(Path.Combine(root, "Data")))
            {
                error.WriteLine("Racine invalide (pas de dossier Data/) : " + root);
                return 2;
            }

            GameDataCatalog catalog;
            try
            {
                catalog = GameDataCatalog.Load(root, packs.Count == 0 ? null : packs);
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                error.WriteLine("Données illisibles (" + e.GetType().Name + ") : " + e.Message);
                return 1;
            }

            // Les erreurs de licences (ADR-046) et un import interrompu comptent dans le résumé et dans le code (ValidatorReport).
            return ValidatorReport.Write(catalog, root, packs, details, output, error);
        }
    }
}
