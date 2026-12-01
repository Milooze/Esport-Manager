using System.Collections.Generic;

namespace EM.Sim.Core.Common
{
    /// <summary>
    /// Identifiants d'une entité réelle dans ses sources : une nouvelle ingestion retrouve l'entité par eux, jamais par
    /// son pseudo ou son nom, qui peuvent changer (ADR-034). L'identifiant interne reste celui donné à la première ingestion.
    /// </summary>
    public sealed class ExternalIds
    {
        /// <summary>Titre exact de la page Liquipedia (ex. « Nom_de_page »).</summary>
        public string Liquipedia { get; set; }

        public bool IsEmpty => string.IsNullOrWhiteSpace(Liquipedia);

        public void Validate(List<string> errors)
        {
            if (Liquipedia != null && Liquipedia.Trim().Length == 0) errors.Add("identifiant Liquipedia vide");
        }
    }
}
