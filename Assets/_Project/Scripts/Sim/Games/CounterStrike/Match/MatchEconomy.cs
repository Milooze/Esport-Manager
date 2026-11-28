using System;
using System.Collections.Generic;
using EM.Sim.Core.Diagnostics;
using EM.Sim.Games.CounterStrike.Economy;
using EM.Sim.Games.CounterStrike.Rules;

namespace EM.Sim.Games.CounterStrike.Match
{
    /// <summary>
    /// Boucle économique d'un match : applique la fin de chaque round puis, à chaque mi-temps, le changement de camp
    /// et la remise à zéro de l'argent (argent de départ en temps réglementaire, argent de prolongation ensuite).
    /// </summary>
    public sealed class MatchEconomy
    {
        private readonly CsRuleset _ruleset;

        public MatchEconomy(CsRuleset ruleset, TeamEconomy teamA, TeamEconomy teamB)
        {
            _ruleset = ruleset ?? throw new ArgumentNullException(nameof(ruleset));
            TeamA = teamA ?? throw new ArgumentNullException(nameof(teamA));
            TeamB = teamB ?? throw new ArgumentNullException(nameof(teamB));
            if (teamA.Side == teamB.Side) throw new ArgumentException("Les deux équipes commencent dans le même camp.");
            Match = new MatchState(ruleset.MatchFormat);
            TeamA.StartHalf(TeamA.Side, ruleset.Economy.StartMoney);
            TeamB.StartHalf(TeamB.Side, ruleset.Economy.StartMoney);
        }

        public MatchState Match { get; }
        public TeamEconomy TeamA { get; }
        public TeamEconomy TeamB { get; }

        public TeamEconomy Team(int index) => index == 0 ? TeamA : (index == 1 ? TeamB : throw new ArgumentOutOfRangeException(nameof(index)));

        public IReadOnlyList<EconomyTransaction> CompleteRound(RoundResult result, DecisionLog log = null)
        {
            if (Match.IsFinished) throw new InvalidOperationException("Le match est terminé.");
            var transactions = RoundEconomyResolver.Resolve(result, TeamA, TeamB, _ruleset, log);
            Match.RegisterRoundWin(TeamA.Side == result.WinnerSide ? 0 : 1);

            if (!Match.IsFinished && Match.LastRoundEndedHalf)
            {
                bool regulationJustEnded = Match.RoundsPlayed == _ruleset.MatchFormat.RegulationRounds;
                bool switchSides = !regulationJustEnded || _ruleset.MatchFormat.SwitchSidesAtOvertimeStart;
                int money = Match.InOvertime ? _ruleset.Economy.OvertimeStartMoney : _ruleset.Economy.StartMoney;
                TeamA.StartHalf(switchSides ? TeamA.Side.Opposite() : TeamA.Side, money);
                TeamB.StartHalf(switchSides ? TeamB.Side.Opposite() : TeamB.Side, money);
                log?.Add("Économie", (switchSides ? "Changement de camp" : "Début de prolongation") + " : argent remis à " + money + " $.");
            }

            return transactions;
        }
    }
}
