using System;
using System.Collections.Generic;

namespace EM.Sim.Core.Common
{
    /// <summary>Statut d'une donnée : le jeu sépare strictement l'historique sourcé de l'estimé.</summary>
    public enum ProvenanceStatus
    {
        /// <summary>
        /// Statut absent (valeur par défaut d'un fichier qui n'écrit pas « status ») : chaque Validate() le refuse.
        /// Ne s'écrit jamais dans un fichier.
        /// </summary>
        Unknown = 0,

        /// <summary>Fait historique : chaque valeur a une source (URL + date de consultation).</summary>
        Sourced = 1,

        /// <summary>Estimation documentée : la méthode est décrite dans les notes.</summary>
        Estimated = 2,

        /// <summary>Valeur provisoire, à vérifier avant d'être présentée comme un fait.</summary>
        Unverified = 3,

        /// <summary>Paramètre de game design, pas une affirmation historique.</summary>
        Design = 4,
    }

    /// <summary>D'où vient une donnée et ce qu'on peut en affirmer.</summary>
    public sealed class Provenance
    {
        public ProvenanceStatus Status { get; set; }

        /// <summary>« URL — consulté le AAAA-MM-JJ », ou renvoi vers un fichier de Research/.</summary>
        public List<string> Sources { get; set; } = new List<string>();

        public string Notes { get; set; }

        /// <summary>
        /// Provenance obligatoire de chaque fichier de Data/ : erreur si elle est absente, si son statut manque
        /// (ou vaut Unknown, ce qui revient au même après lecture), ou s'il n'est pas une valeur définie. Liste vide sinon.
        /// </summary>
        public static List<string> ValidateRequired(Provenance provenance)
        {
            var errors = new List<string>();
            if (provenance == null) errors.Add("provenance manquante");
            else if (provenance.Status == ProvenanceStatus.Unknown) errors.Add("statut de provenance manquant ou Unknown");
            else if (!Enum.IsDefined(typeof(ProvenanceStatus), provenance.Status)) errors.Add("statut de provenance inconnu : " + (int)provenance.Status);
            return errors;
        }
    }
}
