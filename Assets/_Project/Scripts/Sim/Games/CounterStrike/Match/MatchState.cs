using System;
using EM.Sim.Games.CounterStrike.Rules;

namespace EM.Sim.Games.CounterStrike.Match
{
    /// <summary>Score et déroulé d'un match : mi-temps, rounds pistol, balles de match, prolongations par périodes.</summary>
    public sealed class MatchState
    {
        private readonly MatchFormatRules _format;
        private int _periodRounds;
        private int _periodScoreA;
        private int _periodScoreB;

        public MatchState(MatchFormatRules format)
        {
            _format = format ?? throw new ArgumentNullException(nameof(format));
            var errors = format.Validate();
            if (errors.Count > 0) throw new ArgumentException("Format invalide : " + string.Join(" ; ", errors), nameof(format));
        }

        public MatchFormatRules Format => _format;
        public int ScoreA { get; private set; }
        public int ScoreB { get; private set; }
        public int RoundsPlayed { get; private set; }
        public bool IsFinished { get; private set; }

        /// <summary>0 = équipe A, 1 = équipe B, -1 = aucun (match en cours ou nul).</summary>
        public int WinnerIndex { get; private set; } = -1;

        public int LastRoundWinnerIndex { get; private set; } = -1;

        /// <summary>Le round qui vient d'être joué a clos une mi-temps : changement de camp et argent remis à zéro.</summary>
        public bool LastRoundEndedHalf { get; private set; }

        public bool InOvertime => RoundsPlayed >= _format.RegulationRounds;

        public bool NextIsPistolRound => !InOvertime && RoundsPlayed % _format.RoundsPerHalf == 0;

        public bool PreviousWasPistolRound =>
            RoundsPlayed > 0 && RoundsPlayed <= _format.RegulationRounds && (RoundsPlayed - 1) % _format.RoundsPerHalf == 0;

        /// <summary>Le prochain round est le dernier avant une remise à zéro de l'argent.</summary>
        public bool NextIsLastRoundOfHalf
        {
            get
            {
                int next = RoundsPlayed + 1;
                if (next <= _format.RegulationRounds) return next % _format.RoundsPerHalf == 0;
                if (!_format.OvertimeEnabled) return false;
                return (next - _format.RegulationRounds) % _format.OvertimeRoundsPerHalf == 0;
            }
        }

        public int Score(int teamIndex)
        {
            CheckIndex(teamIndex);
            return teamIndex == 0 ? ScoreA : ScoreB;
        }

        /// <summary>Rounds qu'il manque à l'équipe pour gagner (dans la période de prolongation en cours si besoin).</summary>
        public int RoundsNeededToWin(int teamIndex)
        {
            CheckIndex(teamIndex);
            if (IsFinished) return 0;
            if (!InOvertime) return _format.RoundsToWinRegulation - Score(teamIndex);
            int period = teamIndex == 0 ? _periodScoreA : _periodScoreB;
            return _format.RoundsToWinOvertimePeriod - period;
        }

        public bool IsMatchPoint(int teamIndex) => !IsFinished && RoundsNeededToWin(teamIndex) == 1;

        public void RegisterRoundWin(int teamIndex)
        {
            CheckIndex(teamIndex);
            if (IsFinished) throw new InvalidOperationException("Le match est terminé.");

            bool wasOvertime = InOvertime;
            if (teamIndex == 0) ScoreA++;
            else ScoreB++;
            RoundsPlayed++;
            LastRoundWinnerIndex = teamIndex;
            LastRoundEndedHalf = false;

            if (!wasOvertime)
            {
                if (Score(teamIndex) == _format.RoundsToWinRegulation)
                {
                    Finish(teamIndex);
                    return;
                }

                if (RoundsPlayed % _format.RoundsPerHalf == 0) LastRoundEndedHalf = true;
                if (RoundsPlayed == _format.RegulationRounds)
                {
                    if (!_format.OvertimeEnabled)
                    {
                        Finish(-1);
                        return;
                    }

                    ResetPeriod();
                }

                return;
            }

            _periodRounds++;
            if (teamIndex == 0) _periodScoreA++;
            else _periodScoreB++;
            if ((teamIndex == 0 ? _periodScoreA : _periodScoreB) == _format.RoundsToWinOvertimePeriod)
            {
                Finish(teamIndex);
                return;
            }

            if (_periodRounds % _format.OvertimeRoundsPerHalf == 0) LastRoundEndedHalf = true;
            if (_periodRounds == 2 * _format.OvertimeRoundsPerHalf) ResetPeriod();
        }

        private void ResetPeriod()
        {
            _periodRounds = 0;
            _periodScoreA = 0;
            _periodScoreB = 0;
        }

        private void Finish(int winnerIndex)
        {
            IsFinished = true;
            WinnerIndex = winnerIndex;
            LastRoundEndedHalf = false;
        }

        private static void CheckIndex(int teamIndex)
        {
            if (teamIndex != 0 && teamIndex != 1) throw new ArgumentOutOfRangeException(nameof(teamIndex));
        }
    }
}
