using System;
using System.IO;

namespace EM.Data
{
    /// <summary>Emplacements du projet, retrouvés depuis n'importe quel sous-dossier (tests, runner, éditeur).</summary>
    public static class ProjectPaths
    {
        /// <summary>Fichier repère de la racine du projet.</summary>
        public const string RootMarker = "PROMPT_MAITRE.md";

        public static string FindRoot(string startDirectory)
        {
            if (startDirectory == null) throw new ArgumentNullException(nameof(startDirectory));
            var directory = new DirectoryInfo(startDirectory);
            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, RootMarker))) return directory.FullName;
                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException("Racine du projet introuvable (repère " + RootMarker + ") depuis " + startDirectory);
        }

        public static string DataDirectory(string root) => Path.Combine(root, "Data");

        /// <summary>Données locales de l'utilisateur (packs réels et personnels, logos) ; jamais versionnées.</summary>
        public static string UserDataDirectory(string root) => Path.Combine(root, "UserData");

        /// <summary>Un dossier par pack : pack.json et ses sous-dossiers (ADR-034).</summary>
        public static string PacksDirectory(string root) => Path.Combine(UserDataDirectory(root), "packs");
    }
}
