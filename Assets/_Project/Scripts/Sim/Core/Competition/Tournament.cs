using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;

namespace EM.Sim.Core.Competition
{
    /// <summary>Où se joue un tournoi.</summary>
    public enum Venue
    {
        /// <summary>Lieu absent : refusé. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,
        Online = 1,
        Lan = 2,

        /// <summary>Phases en ligne puis phase finale sur site.</summary>
        Hybrid = 3,
    }

    /// <summary>Format d'une phase de tournoi.</summary>
    public enum StageFormat
    {
        /// <summary>Format absent : refusé. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,
        Swiss = 1,
        RoundRobin = 2,
        GslGroups = 3,
        SingleElimination = 4,
        DoubleElimination = 5,
    }

    /// <summary>Comment une équipe est entrée dans le tournoi.</summary>
    public enum EntryKind
    {
        /// <summary>Entrée absente : refusée. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,
        Invitation = 1,
        Qualifier = 2,

        /// <summary>Place gagnée par le classement.</summary>
        Ranking = 3,

        OpenRegistration = 4,
    }

    /// <summary>
    /// Tournoi : dates, place dans la pyramide (circuit), dotation, phases, participants et résultats. Les montants et
    /// points inconnus restent nuls, jamais 0 (DATA_SCHEMA, ADR-034).
    /// </summary>
    public sealed class Tournament : IOriginEntity
    {
        /// <summary>Formats de série admis (BO2 existe en phase de groupes).</summary>
        private static readonly int[] AllowedBestOf = { 1, 2, 3, 5 };

        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public EntityOrigin Origin { get; set; }
        public string GameModuleId { get; set; }
        public ExternalIds ExternalIds { get; set; }
        public string DefaultName { get; set; }

        /// <summary>Circuit de l'écosystème en vigueur : place du tournoi dans la pyramide.</summary>
        public string CircuitId { get; set; }

        /// <summary>Série dont le tournoi est une édition (facultative) : elle se prolonge au-delà du calendrier annoncé.</summary>
        public string SeriesId { get; set; }

        /// <summary>Région ; null = tournoi international, écrit explicitement.</summary>
        [MustBeWritten]
        public string RegionId { get; set; }

        public Venue Venue { get; set; }

        /// <summary>Premier jour (inclus). Les dates d'un tournoi et de ses phases sont incluses toutes les deux.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Dernier jour (inclus), à la différence de ValidUntil d'une période, qui est exclu.</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Dotation totale en dollars US ; null = inconnue.</summary>
        public long? PrizePool { get; set; }

        public List<Payout> Payouts { get; set; } = new List<Payout>();

        /// <summary>Cartes du tournoi ; vide = pool des règles datées en vigueur au premier jour.</summary>
        public List<string> MapPool { get; set; } = new List<string>();

        /// <summary>Phases ; facultatives (sans elles, la simulation applique le format par défaut du circuit).</summary>
        public List<TournamentStage> Stages { get; set; } = new List<TournamentStage>();

        public List<TournamentParticipant> Participants { get; set; } = new List<TournamentParticipant>();

        /// <summary>Classement final d'un tournoi terminé.</summary>
        public List<TournamentResult> Results { get; set; } = new List<TournamentResult>();

        public Provenance Provenance { get; set; }

        public List<string> Validate()
        {
            var errors = new List<string>();
            EntityOrigins.ValidateId(Origin, Id, errors);
            EntityOrigins.Validate(Origin, Provenance, errors);
            ValueChecks.Required(GameModuleId, "jeu manquant", errors);
            ExternalIds?.Validate(errors);
            ValueChecks.Required(DefaultName, "nom manquant", errors);
            ValueChecks.Required(CircuitId, "circuit manquant", errors);
            if (RegionId != null && RegionId.Trim().Length == 0) errors.Add("région vide (null pour un tournoi international)");
            if (SeriesId != null && !DataIds.IsValid(SeriesId)) errors.Add("série invalide (kebab-case ASCII attendu)");
            if (Venue == Venue.Unknown) errors.Add("lieu manquant ou Unknown");
            else if (!Enum.IsDefined(typeof(Venue), Venue)) errors.Add("lieu inconnu");

            if (StartDate == default) errors.Add("date de début manquante");
            if (EndDate == default) errors.Add("date de fin manquante");
            else if (EndDate < StartDate) errors.Add("fin avant le début");
            if (PrizePool != null) ValueChecks.NonNegative(PrizePool.Value, "dotation", errors);

            ValidatePayouts(errors);
            ValidateMapPool(errors);
            var stageIds = ValidateStages(errors);
            ValidateParticipants(stageIds, errors);
            ValidateResults(errors);
            errors.AddRange(Provenance.ValidateRequired(Provenance));
            return errors;
        }

        private void ValidatePayouts(List<string> errors)
        {
            long known = 0;
            int previousEnd = 0;
            foreach (var payout in Payouts)
            {
                if (payout == null)
                {
                    errors.Add("dotation par place vide");
                    continue;
                }

                string label = "dotation des places " + payout.PlaceFrom + " à " + payout.PlaceTo;
                if (payout.PlaceFrom < 1 || payout.PlaceTo < payout.PlaceFrom) errors.Add(label + " : places invalides");
                else if (payout.PlaceFrom <= previousEnd) errors.Add(label + " : places qui se recouvrent ou non triées");
                if (payout.Prize != null)
                {
                    ValueChecks.NonNegative(payout.Prize.Value, label + " : montant", errors);
                    if (payout.PlaceTo >= payout.PlaceFrom) known += payout.Prize.Value * (payout.PlaceTo - payout.PlaceFrom + 1);
                }

                if (payout.RankingPoints != null && payout.RankingPoints.Value < 0) errors.Add(label + " : points de classement négatifs");
                previousEnd = Math.Max(previousEnd, payout.PlaceTo);
            }

            // La somme peut rester sous la dotation (prix individuels, part de l'organisateur), jamais la dépasser.
            if (PrizePool != null && known > PrizePool.Value) errors.Add("les montants par place (" + known + ") dépassent la dotation (" + PrizePool.Value + ")");
        }

        private void ValidateMapPool(List<string> errors)
        {
            var maps = new HashSet<string>();
            foreach (var map in MapPool)
            {
                if (string.IsNullOrWhiteSpace(map)) errors.Add("carte vide dans le pool");
                else if (!maps.Add(map)) errors.Add("carte en double dans le pool : " + map);
            }
        }

        private HashSet<string> ValidateStages(List<string> errors)
        {
            var ids = new HashSet<string>();
            foreach (var stage in Stages)
            {
                if (stage == null)
                {
                    errors.Add("phase vide");
                    continue;
                }

                string label = "phase " + (stage.Id ?? "?");
                if (string.IsNullOrWhiteSpace(stage.Id)) errors.Add("phase sans identifiant");
                else if (!ids.Add(stage.Id)) errors.Add("phase en double : " + stage.Id);
                if (stage.Format == StageFormat.Unknown) errors.Add(label + " : format manquant ou Unknown");
                else if (!Enum.IsDefined(typeof(StageFormat), stage.Format)) errors.Add(label + " : format inconnu");
                CheckBestOf(stage.BestOf, label + " : format de série", errors);
                if (stage.DecidersBestOf != null) CheckBestOf(stage.DecidersBestOf.Value, label + " : format des matchs décisifs", errors);
                if (stage.FinalBestOf != null) CheckBestOf(stage.FinalBestOf.Value, label + " : format de la finale", errors);
                if (stage.TeamCount < 2) errors.Add(label + " : moins de deux équipes");
                if (stage.AdvancingCount < 0 || stage.AdvancingCount >= stage.TeamCount) errors.Add(label + " : nombre d'équipes qualifiées invalide");
                if (stage.StartDate == default || stage.EndDate == default) errors.Add(label + " : dates manquantes");
                else if (stage.EndDate < stage.StartDate) errors.Add(label + " : fin avant le début");
                else if (StartDate != default && EndDate != default && (stage.StartDate < StartDate || stage.EndDate > EndDate))
                {
                    errors.Add(label + " : hors des dates du tournoi");
                }
            }

            return ids;
        }

        private void ValidateParticipants(HashSet<string> stageIds, List<string> errors)
        {
            var teams = new HashSet<string>();
            foreach (var participant in Participants)
            {
                if (participant == null)
                {
                    errors.Add("participant vide");
                    continue;
                }

                string team = TeamKey(participant.OrganizationId, participant.OrganizationName);
                string label = "participant " + (team ?? "?");
                if (team == null) errors.Add("participant sans équipe, ou avec un identifiant et un nom : l'un ou l'autre");
                else if (!teams.Add(team)) errors.Add("participant en double : " + team);
                if (participant.Entry == EntryKind.Unknown) errors.Add(label + " : entrée manquante ou Unknown");
                else if (!Enum.IsDefined(typeof(EntryKind), participant.Entry)) errors.Add(label + " : entrée inconnue");
                if (participant.StartStageId != null && !stageIds.Contains(participant.StartStageId))
                {
                    errors.Add(label + " : phase d'entrée inconnue " + participant.StartStageId);
                }

                if (participant.Seed != null && participant.Seed.Value < 1) errors.Add(label + " : tête de série invalide");
            }
        }

        private void ValidateResults(List<string> errors)
        {
            var teams = new HashSet<string>();
            var participants = new HashSet<string>();
            foreach (var participant in Participants)
            {
                string key = participant == null ? null : TeamKey(participant.OrganizationId, participant.OrganizationName);
                if (key != null) participants.Add(key);
            }

            foreach (var result in Results)
            {
                if (result == null)
                {
                    errors.Add("résultat vide");
                    continue;
                }

                string team = TeamKey(result.OrganizationId, result.OrganizationName);
                if (team == null) errors.Add("résultat sans équipe, ou avec un identifiant et un nom : l'un ou l'autre");
                else if (!teams.Add(team)) errors.Add("résultat en double : " + team);
                else if (participants.Count > 0 && !participants.Contains(team)) errors.Add("résultat d'une équipe absente des participants : " + team);
                if (result.PlaceFrom < 1 || result.PlaceTo < result.PlaceFrom) errors.Add("résultat de " + (team ?? "?") + " : places invalides");
            }
        }

        /// <summary>
        /// Clé d'une équipe : son identifiant, ou « nom: » suivi du nom d'une équipe hors du monde simulé ; null s'il n'y a
        /// ni l'un ni l'autre, ou les deux.
        /// </summary>
        private static string TeamKey(string organizationId, string organizationName)
        {
            bool hasId = !string.IsNullOrWhiteSpace(organizationId);
            bool hasName = !string.IsNullOrWhiteSpace(organizationName);
            if (hasId == hasName) return null;
            return hasId ? organizationId : "nom:" + organizationName;
        }

        private static void CheckBestOf(int value, string label, List<string> errors)
        {
            if (Array.IndexOf(AllowedBestOf, value) < 0) errors.Add(label + " : BO" + value + " non admis (1, 2, 3 ou 5)");
        }
    }

    /// <summary>Gain d'une tranche de places ; montant par équipe, null = inconnu.</summary>
    public sealed class Payout
    {
        public int PlaceFrom { get; set; }
        public int PlaceTo { get; set; }
        public long? Prize { get; set; }
        public int? RankingPoints { get; set; }
    }

    /// <summary>Phase d'un tournoi ; ses deux dates sont incluses, comme celles du tournoi.</summary>
    public sealed class TournamentStage
    {
        public string Id { get; set; }
        public string DefaultName { get; set; }
        public StageFormat Format { get; set; }
        public int BestOf { get; set; }

        /// <summary>Format des matchs de qualification ou d'élimination d'une phase suisse (souvent BO3).</summary>
        public int? DecidersBestOf { get; set; }

        /// <summary>Format de la finale d'une phase à élimination (souvent BO5).</summary>
        public int? FinalBestOf { get; set; }

        public int TeamCount { get; set; }
        public int AdvancingCount { get; set; }
        public DateTime StartDate { get; set; }

        /// <summary>Dernier jour de la phase (inclus).</summary>
        public DateTime EndDate { get; set; }
    }

    /// <summary>Équipe engagée : identifiant d'une équipe du monde simulé, ou nom d'une équipe hors du monde (jamais simulée).</summary>
    public sealed class TournamentParticipant
    {
        public string OrganizationId { get; set; }

        /// <summary>Nom d'une équipe hors du monde simulé ; exclusif d'OrganizationId.</summary>
        public string OrganizationName { get; set; }

        public EntryKind Entry { get; set; }

        /// <summary>Phase où l'équipe entre ; null = première phase.</summary>
        public string StartStageId { get; set; }

        public int? Seed { get; set; }
    }

    /// <summary>Place finale d'une équipe ; PlaceFrom &lt; PlaceTo pour une place partagée (ex. 3e-4e).</summary>
    public sealed class TournamentResult
    {
        public string OrganizationId { get; set; }

        /// <summary>Nom d'une équipe hors du monde simulé ; exclusif d'OrganizationId.</summary>
        public string OrganizationName { get; set; }

        public int PlaceFrom { get; set; }
        public int PlaceTo { get; set; }
    }
}
