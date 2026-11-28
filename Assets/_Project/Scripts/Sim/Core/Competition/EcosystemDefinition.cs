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
    }

    /// <summary>Compétition récurrente d'un palier : ladder, ligue saisonnière, coupe, qualification ou événement.</summary>
    public sealed class CircuitDefinition
    {
        public string Id { get; set; }
        public string TierId { get; set; }

        /// <summary>Nom neutre ; le pack de noms réels peut le remplacer.</summary>
        public string DefaultName { get; set; }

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
    public sealed class EcosystemDefinition
    {
        public string Id { get; set; }
        public string GameModuleId { get; set; }
        public DateTime ValidFrom { get; set; }
        public DateTime? ValidUntil { get; set; }
        public List<string> RegionIds { get; set; } = new List<string>();
        public List<TierDefinition> Tiers { get; set; } = new List<TierDefinition>();
        public List<CircuitDefinition> Circuits { get; set; } = new List<CircuitDefinition>();
        public List<ProgressionLink> Links { get; set; } = new List<ProgressionLink>();
        public Provenance Provenance { get; set; }

        public bool IsValidAt(DateTime date) => date >= ValidFrom && (ValidUntil == null || date < ValidUntil.Value);
    }
}
