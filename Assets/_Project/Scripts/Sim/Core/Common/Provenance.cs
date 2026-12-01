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

    /// <summary>
    /// D'où vient une donnée et ce qu'on peut en affirmer. Chaque fichier en porte une ; un bloc (naissance, appartenance,
    /// contrat, instantané…) peut porter la sienne, qui remplace celle du fichier pour ce bloc (ADR-034).
    /// </summary>
    public sealed class Provenance
    {
        public ProvenanceStatus Status { get; set; }

        /// <summary>« Titre, URL, consulté le AAAA-MM-JJ », ou renvoi vers un fichier de Research/.</summary>
        public List<string> Sources { get; set; } = new List<string>();

        /// <summary>Méthode d'une estimation, points à vérifier, nature d'un doute.</summary>
        public string Notes { get; set; }

        /// <summary>Source douteuse, ambiguë ou contredite : la valeur s'affiche avec un signe de doute.</summary>
        [MayBeOmitted]
        public bool Uncertain { get; set; }

        /// <summary>
        /// Provenance obligatoire d'un fichier : erreur si elle est absente, si son statut manque (ou vaut Unknown, ce qui
        /// revient au même après lecture), s'il n'est pas une valeur définie, ou si elle ne dit pas ce que son statut
        /// exige (une source pour Sourced, une méthode pour Estimated, la nature du doute pour une valeur incertaine).
        /// Liste vide sinon.
        /// </summary>
        public static List<string> ValidateRequired(Provenance provenance)
        {
            var errors = new List<string>();
            if (provenance == null)
            {
                errors.Add("provenance manquante");
                return errors;
            }

            if (provenance.Status == ProvenanceStatus.Unknown) errors.Add("statut de provenance manquant ou Unknown");
            else if (!Enum.IsDefined(typeof(ProvenanceStatus), provenance.Status)) errors.Add("statut de provenance inconnu : " + (int)provenance.Status);
            else if (provenance.Status == ProvenanceStatus.Sourced && !HasAnySource(provenance)) errors.Add("provenance Sourced sans source");
            else if (provenance.Status == ProvenanceStatus.Estimated && string.IsNullOrWhiteSpace(provenance.Notes)) errors.Add("provenance Estimated sans méthode dans notes");

            if (provenance.Uncertain && string.IsNullOrWhiteSpace(provenance.Notes)) errors.Add("valeur incertaine sans explication dans notes");
            return errors;
        }

        /// <summary>
        /// Provenance facultative d'un bloc : absente, le bloc hérite de celle du fichier ; présente, elle obéit aux mêmes
        /// règles que celle d'un fichier. Les erreurs sont préfixées du nom du bloc.
        /// </summary>
        public static void ValidateBlock(Provenance provenance, string block, List<string> errors)
        {
            if (provenance == null) return;
            foreach (var error in ValidateRequired(provenance)) errors.Add(block + " : " + error);
        }

        /// <summary>Provenance qui s'applique à un bloc : la sienne, sinon celle du fichier.</summary>
        public static Provenance Effective(Provenance block, Provenance file) => block ?? file;

        private static bool HasAnySource(Provenance provenance)
        {
            if (provenance.Sources == null) return false;
            foreach (var source in provenance.Sources)
            {
                if (!string.IsNullOrWhiteSpace(source)) return true;
            }

            return false;
        }
    }
}
