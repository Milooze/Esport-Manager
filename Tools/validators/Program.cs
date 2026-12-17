using System;
using System.Collections.Generic;
using System.IO;
using EM.Data;
using EM.Data.Validation;

namespace EM.Validators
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
    /// Les packs de UserData/ ne se chargent que sur demande (--packs).
    /// </summary>
    internal static class Program
    {
        private const string Usage =
            "Usage : dotnet run --project Tools/validators -- [--root <dossier>] [--packs a,b] [--details]\n" +
            "  --root   racine du projet (par défaut : retrouvée depuis le dossier courant par PROMPT_MAITRE.md)\n" +
            "  --packs  packs de UserData/packs/ à charger, séparés par des virgules (par défaut : aucun) ;\n" +
            "           un pack introuvable ou écarté donne le code 1, un identifiant vide le code 2\n" +
            "  --details  détail des problèmes de packs (privé : ne pas recopier) ; par défaut, des comptes seulement\n" +
            "Codes : 0 propre ; 1 erreur du jeu de base (références, dates, contrôle « rien de privé dans Data/ »…),\n" +
            "  fichier de Data/ sourcé de liquipedia.net absent de la liste de Data/LICENSES.md (ADR-046),\n" +
            "  pack demandé non chargé, complément ou contrat de complément sans cible dans Data/ ; 2 arguments invalides\n" +
            "Le résumé de la dernière ligne compte ces erreurs.\n";

        private static int Main(string[] args)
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
                                Console.Error.WriteLine("Identifiant de pack vide ou blanc dans --packs.");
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

            int code = ValidatorReport.Write(catalog, packs, details, Console.Out, Console.Error);

            // Licences (ADR-046) : chaque fichier de Data/ sourcé de Liquipedia figure dans la liste de Data/LICENSES.md.
            var licenseErrors = LicenseList.Check(root);
            foreach (var error in licenseErrors) Console.Error.WriteLine("Erreur : " + error);
            if (licenseErrors.Count > 0)
            {
                Console.Out.WriteLine(licenseErrors.Count + " fichier(s) sourcé(s) de Liquipedia absent(s) de la liste des licences.");
                return 1;
            }

            return code;
        }
    }
}
