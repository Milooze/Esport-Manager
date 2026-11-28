using System;
using System.Collections.Generic;
using EM.Sim.Core.Diagnostics;
using EM.Sim.Games.CounterStrike.Rules;

namespace EM.Sim.Games.CounterStrike.Economy
{
    public readonly struct EconomyTransaction
    {
        public EconomyTransaction(string playerId, int requested, int applied, string reason)
        {
            PlayerId = playerId;
            Requested = requested;
            Applied = applied;
            Reason = reason;
        }

        public string PlayerId { get; }

        /// <summary>Montant prévu par le barème.</summary>
        public int Requested { get; }

        /// <summary>Montant réellement crédité après le plafond.</summary>
        public int Applied { get; }

        public string Reason { get; }
    }

    /// <summary>
    /// Fin de round : primes d'élimination par arme, prime de victoire selon la condition, bonus de défaite (paliers),
    /// bonus de pose pour les T, primes du poseur et du désamorceur, plafond. Chaque crédit est journalisé avec sa raison.
    /// </summary>
    public static class RoundEconomyResolver
    {
        public static IReadOnlyList<EconomyTransaction> Resolve(RoundResult result, TeamEconomy teamA, TeamEconomy teamB, CsRuleset ruleset, DecisionLog log = null)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (teamA == null) throw new ArgumentNullException(nameof(teamA));
            if (teamB == null) throw new ArgumentNullException(nameof(teamB));
            if (ruleset == null) throw new ArgumentNullException(nameof(ruleset));
            if (teamA.Side == teamB.Side) throw new InvalidOperationException("Les deux équipes sont dans le même camp.");

            var economy = ruleset.Economy;
            var winners = teamA.Side == result.WinnerSide ? teamA : teamB;
            var losers = ReferenceEquals(winners, teamA) ? teamB : teamA;
            var transactions = new List<EconomyTransaction>();

            // 1. Primes d'élimination ; tuer un coéquipier ne rapporte rien.
            foreach (var kill in result.Kills)
            {
                var killerTeam = TeamOf(kill.KillerId, teamA, teamB);
                if (killerTeam.Has(kill.VictimId)) continue;
                Credit(killerTeam, kill.KillerId, ruleset.KillRewardFor(kill.WeaponId), "élimination (" + kill.WeaponId + ")", transactions);
            }

            // 2. Prime de victoire.
            int winReward = economy.WinRewardFor(result.Condition);
            foreach (var wallet in winners.Players) Credit(winners, wallet.PlayerId, winReward, "victoire (" + result.Condition + ")", transactions);
            winners.LossBonus.RegisterWin();

            // 3. Bonus de défaite, et bonus de pose si les T perdent après avoir posé.
            int lossBonus = losers.LossBonus.RegisterLoss();
            bool plantBonus = losers.Side == Side.Terrorists && result.BombPlanted && economy.PlantBonusOnLoss > 0;
            foreach (var wallet in losers.Players)
            {
                bool denied = economy.NoLossBonusForTSurvivorsOnTimeExpiry
                    && losers.Side == Side.Terrorists
                    && result.Condition == RoundWinCondition.TimeExpired
                    && !result.BombPlanted
                    && result.SurvivorIds.Contains(wallet.PlayerId);
                if (denied)
                {
                    transactions.Add(new EconomyTransaction(wallet.PlayerId, 0, 0, "bonus de défaite refusé : survivant T au temps écoulé"));
                }
                else
                {
                    Credit(losers, wallet.PlayerId, lossBonus, "bonus de défaite (" + lossBonus + " $)", transactions);
                }

                if (plantBonus) Credit(losers, wallet.PlayerId, economy.PlantBonusOnLoss, "bonus de pose", transactions);
            }

            // 4. Primes personnelles d'objectif.
            if (result.BombPlanted && economy.PlanterReward > 0)
            {
                Credit(TeamOf(result.PlanterId, teamA, teamB), result.PlanterId, economy.PlanterReward, "pose de la bombe", transactions);
            }

            if (result.DefuserId != null && economy.DefuserReward > 0)
            {
                Credit(TeamOf(result.DefuserId, teamA, teamB), result.DefuserId, economy.DefuserReward, "désamorçage", transactions);
            }

            log?.Add("Économie", winners.TeamId + " gagne (" + result.Condition + ") : +" + winReward + " $ par joueur ; "
                + losers.TeamId + " touche " + lossBonus + " $ de bonus de défaite"
                + (plantBonus ? " et " + economy.PlantBonusOnLoss + " $ de bonus de pose." : "."));

            return transactions;
        }

        private static TeamEconomy TeamOf(string playerId, TeamEconomy teamA, TeamEconomy teamB)
        {
            if (teamA.Has(playerId)) return teamA;
            if (teamB.Has(playerId)) return teamB;
            throw new InvalidOperationException("Joueur inconnu dans ce match : " + playerId);
        }

        private static void Credit(TeamEconomy team, string playerId, int amount, string reason, List<EconomyTransaction> transactions)
        {
            int applied = team.Wallet(playerId).Credit(amount);
            transactions.Add(new EconomyTransaction(playerId, amount, applied, reason));
        }
    }
}
