using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;

namespace EM.Data
{
    /// <summary>
    /// Date d'état de Data/ pour un jeu (ADR-043, Data/world/data-state/) : le jour où l'import a lu l'état courant des
    /// pages réelles (identités, appartenances, résultats). Un fichier par jeu. Sans date (aucun état réel importé), le
    /// fichier est de provenance Design ; avec une date, il est Sourced. Le départ d'une carrière se fait à cette date.
    /// </summary>
    public sealed class DataState : IDataEntity
    {
        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public string GameModuleId { get; set; }

        /// <summary>Jour de l'état réel de Data/ (date complète, sans heure) ; null = aucun état réel importé. Écrit, null compris.</summary>
        [MustBeWritten]
        public DateTime? StateDate { get; set; }

        public Provenance Provenance { get; set; }

        public List<string> Validate()
        {
            var errors = new List<string>();
            ValueChecks.Required(Id, "identifiant manquant", errors);
            ValueChecks.Required(GameModuleId, "jeu manquant", errors);
            if (StateDate != null && StateDate.Value.TimeOfDay != TimeSpan.Zero) errors.Add("date d'état avec une heure : une date complète AAAA-MM-JJ est attendue");
            errors.AddRange(Provenance.ValidateRequired(Provenance));
            return errors;
        }
    }
}
