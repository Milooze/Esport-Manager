using System.Collections.Generic;

namespace EM.Sim.Games.CounterStrike.Rules
{
    /// <summary>Format d'un match : MR15 (30 rounds, premier à 16) ou MR12 (24 rounds, premier à 13), et prolongations.</summary>
    public sealed class MatchFormatRules
    {
        /// <summary>Rounds par mi-temps réglementaire (15 en MR15, 12 en MR12).</summary>
        public int RoundsPerHalf { get; set; }

        public bool OvertimeEnabled { get; set; }

        /// <summary>Rounds par mi-temps de prolongation (3 en MR3).</summary>
        public int OvertimeRoundsPerHalf { get; set; }

        /// <summary>Changement de camp au début de la prolongation (sinon, seulement entre les mi-temps de prolongation).</summary>
        public bool SwitchSidesAtOvertimeStart { get; set; }

        public int RegulationRounds => RoundsPerHalf * 2;
        public int RoundsToWinRegulation => RoundsPerHalf + 1;
        public int RoundsToWinOvertimePeriod => OvertimeRoundsPerHalf + 1;
        public string Label => "MR" + RoundsPerHalf;

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (RoundsPerHalf <= 0) errors.Add("nombre de rounds par mi-temps invalide");
            if (OvertimeEnabled && OvertimeRoundsPerHalf <= 0) errors.Add("nombre de rounds de prolongation invalide");
            return errors;
        }
    }
}
