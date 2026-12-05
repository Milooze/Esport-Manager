using System;
using System.IO;
using EM.Data;
using EM.Data.Migrations;

namespace EM.Migrations
{
    /// <summary>
    /// Met Data/ et UserData/packs/ à la version courante du schéma (ADR-034). Codes de sortie : 0 (rien à faire ou
    /// migration réussie), 1 (au moins un fichier non migré), 2 (arguments).
    /// </summary>
    internal static class Program
    {
        private const string Usage =
            "Usage : dotnet run --project Tools/migrations -- [--root <dossier>] [--dry-run]\n" +
            "  --root     racine du projet (par défaut : retrouvée depuis le dossier courant par PROMPT_MAITRE.md)\n" +
            "  --dry-run  affiche ce qui serait fait, sans rien écrire\n";

        private static int Main(string[] args)
        {
            string root = null;
            bool dryRun = false;
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--root" when i + 1 < args.Length:
                        root = args[++i];
                        break;
                    case "--dry-run":
                        dryRun = true;
                        break;
                    case "--help":
                    case "-h":
                        Console.Write(Usage);
                        return 0;
                    default:
                        Console.Error.WriteLine("Argument inconnu : " + args[i]);
                        Console.Error.Write(Usage);
                        return 2;
                }
            }

            if (root != null && string.IsNullOrWhiteSpace(root))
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

            if (!Directory.Exists(Path.Combine(root, "Data")) && !File.Exists(Path.Combine(root, "PROMPT_MAITRE.md")))
            {
                Console.Error.WriteLine("Racine invalide (ni Data/ ni PROMPT_MAITRE.md) : " + root);
                return 2;
            }

            MigrationReport report = DataMigrator.Run(root, dryRun);
            string prefix = dryRun ? "[à blanc] " : string.Empty;
            foreach (var change in report.Changes) Console.WriteLine(prefix + change);
            foreach (var error in report.Errors) Console.Error.WriteLine("Non migré : " + error);
            if (report.Changes.Count == 0 && report.Errors.Count == 0) Console.WriteLine("Données déjà à la version courante.");
            return report.Errors.Count == 0 ? 0 : 1;
        }
    }
}
