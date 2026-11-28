using System.Collections.Generic;

namespace EM.Sim.Core.Common
{
    /// <summary>Statut d'une donnée : le jeu sépare strictement l'historique sourcé de l'estimé.</summary>
    public enum ProvenanceStatus
    {
        /// <summary>Fait historique : chaque valeur a une source (URL + date de consultation).</summary>
        Sourced = 0,

        /// <summary>Estimation documentée : la méthode est décrite dans les notes.</summary>
        Estimated = 1,

        /// <summary>Valeur provisoire, à vérifier avant d'être présentée comme un fait.</summary>
        Unverified = 2,

        /// <summary>Paramètre de game design, pas une affirmation historique.</summary>
        Design = 3,
    }

    /// <summary>D'où vient une donnée et ce qu'on peut en affirmer.</summary>
    public sealed class Provenance
    {
        public ProvenanceStatus Status { get; set; }

        /// <summary>« URL — consulté le AAAA-MM-JJ », ou renvoi vers un fichier de Research/.</summary>
        public List<string> Sources { get; set; } = new List<string>();

        public string Notes { get; set; }
    }
}
