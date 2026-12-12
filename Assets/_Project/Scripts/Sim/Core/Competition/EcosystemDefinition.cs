using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;

namespace EM.Sim.Core.Competition
{
    public enum CircuitFormat
    {
        Ladder = 0,
        LeagueSeason = 1,
        Cup = 2,
        Qualifier = 3,
        Event = 4,
    }

    public enum ProgressionRule
    {
        /// <summary>Les N premiers du circuit accèdent au suivant (promotion, qualification).</summary>
        TopFinishers = 0,

        /// <summary>Accès dès qu'un seuil est atteint (niveau de ladder, points).</summary>
        RankingThreshold = 1,

        /// <summary>Accès pour les N premiers d'un classement (ex. classement régional), pas d'un circuit.</summary>
        RankingPosition = 2,

        /// <summary>Sur invitation de l'organisateur.</summary>
        Invitation = 3,

        /// <summary>Inscription libre.</summary>
        OpenRegistration = 4,
    }

    /// <summary>Un palier de la pyramide ; rang 0 = la base.</summary>
    public sealed class TierDefinition
    {
        public string Id { get; set; }
        public int Rank { get; set; }
        public string DefaultName { get; set; }

        /// <summary>Provenance du seul nom (ADR-041) : Sourced (nom réel, avec source) ou Design (libellé descriptif) ; écrite obligatoirement.</summary>
        [MustBeWritten]
        public Provenance NameProvenance { get; set; }
    }

    /// <summary>Compétition récurrente d'un palier : ladder, ligue saisonnière, coupe, qualification ou événement.</summary>
    public sealed class CircuitDefinition
    {
        public string Id { get; set; }
        public string TierId { get; set; }

        /// <summary>Nom affiché du circuit : le vrai nom quand il est sourcé, sinon un libellé descriptif (ADR-041) ; un NamePack de l'utilisateur peut le remplacer à l'affichage.</summary>
        public string DefaultName { get; set; }

        /// <summary>Provenance du seul nom (ADR-041) : Sourced (nom réel, avec source) ou Design (libellé descriptif) ; écrite obligatoirement.</summary>
        [MustBeWritten]
        public Provenance NameProvenance { get; set; }

        public CircuitFormat Format { get; set; }
        public bool IsOnline { get; set; }

        /// <summary>Saisons ou éditions par an ; 0 = continu (ladder).</summary>
        public int SeasonsPerYear { get; set; }

        public bool AwardsRankingPoints { get; set; }
        public bool IsMajor { get; set; }
    }

    /// <summary>Passage d'un circuit à un autre.</summary>
    public sealed class ProgressionLink
    {
        public string FromCircuitId { get; set; }
        public string ToCircuitId { get; set; }
        public ProgressionRule Rule { get; set; }

        /// <summary>Places (TopFinishers, RankingPosition) ou seuil (RankingThreshold) ; 0 sinon.</summary>
        public int Value { get; set; }
    }

    /// <summary>
    /// Écosystème compétitif d'une période : paliers, circuits, passages. Il change avec les ères
    /// (ladders en ligne et LAN au début, ligues en ligne, circuits Tier 2 et qualifications du Major aujourd'hui).
    /// </summary>
    public sealed class EcosystemDefinition : IDataEntity
    {
        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public string GameModuleId { get; set; }
        public DateTime ValidFrom { get; set; }

        /// <summary>Premier jour hors de la période (exclu) ; null = période ouverte, écrit explicitement.</summary>
        [MustBeWritten]
        public DateTime? ValidUntil { get; set; }

        public List<string> RegionIds { get; set; } = new List<string>();
        public List<TierDefinition> Tiers { get; set; } = new List<TierDefinition>();
        public List<CircuitDefinition> Circuits { get; set; } = new List<CircuitDefinition>();
        public List<ProgressionLink> Links { get; set; } = new List<ProgressionLink>();
        public Provenance Provenance { get; set; }

        public bool IsValidAt(DateTime date) => date >= ValidFrom && (ValidUntil == null || date < ValidUntil.Value);

        /// <summary>Paliers et circuits uniques, références connues, au moins un Major, provenance renseignée.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            var tierIds = new HashSet<string>();
            foreach (var tier in Tiers)
            {
                if (!tierIds.Add(tier.Id)) errors.Add("palier en double : " + tier.Id);
                ValidateName("palier " + tier.Id + " : nom", tier.DefaultName, tier.NameProvenance, errors);
            }

            var circuitIds = new HashSet<string>();
            bool hasMajor = false;
            foreach (var circuit in Circuits)
            {
                if (!circuitIds.Add(circuit.Id)) errors.Add("circuit en double : " + circuit.Id);
                if (!tierIds.Contains(circuit.TierId)) errors.Add("palier inconnu pour " + circuit.Id + " : " + circuit.TierId);
                ValidateName("circuit " + circuit.Id + " : nom", circuit.DefaultName, circuit.NameProvenance, errors);
                hasMajor |= circuit.IsMajor;
            }

            if (!hasMajor) errors.Add("aucun circuit Major");

            foreach (var link in Links)
            {
                if (!circuitIds.Contains(link.FromCircuitId)) errors.Add("passage depuis un circuit inconnu : " + link.FromCircuitId);
                if (!circuitIds.Contains(link.ToCircuitId)) errors.Add("passage vers un circuit inconnu : " + link.ToCircuitId);
                bool needsValue = link.Rule == ProgressionRule.TopFinishers
                    || link.Rule == ProgressionRule.RankingThreshold
                    || link.Rule == ProgressionRule.RankingPosition;
                if (needsValue && link.Value <= 0) errors.Add("valeur manquante pour " + link.FromCircuitId + " → " + link.ToCircuitId);
            }

            errors.AddRange(Provenance.ValidateRequired(Provenance));
            return errors;
        }

        /// <summary>Un nom est Sourced ou Design (ADR-041) ; Estimated, Unverified, Unknown et hors énumération sont refusés.</summary>
        private static void ValidateName(string label, string name, Provenance provenance, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(name)) errors.Add(label + " : nom manquant");
            if (provenance == null)
            {
                errors.Add(label + " : provenance manquante");
                return;
            }

            foreach (var error in Provenance.ValidateRequired(provenance)) errors.Add(label + " : " + error);
            if (provenance.Status == ProvenanceStatus.Design && string.IsNullOrWhiteSpace(provenance.Notes))
            {
                errors.Add(label + " : libellé Design sans notes");
            }

            bool defined = Enum.IsDefined(typeof(ProvenanceStatus), provenance.Status);
            if (defined && provenance.Status != ProvenanceStatus.Unknown && provenance.Status != ProvenanceStatus.Sourced && provenance.Status != ProvenanceStatus.Design)
            {
                errors.Add(label + " : statut " + provenance.Status + " refusé (Sourced ou Design seulement)");
            }
        }
    }
}
