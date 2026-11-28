using System;
using System.Collections.Generic;
using EM.Sim.Games.CounterStrike.Rules;

namespace EM.Sim.Games.CounterStrike.Economy
{
    /// <summary>Argent des joueurs d'une équipe et son compteur de défaites, pour un match.</summary>
    public sealed class TeamEconomy
    {
        private readonly List<PlayerWallet> _wallets = new List<PlayerWallet>();

        public TeamEconomy(string teamId, Side side, IEnumerable<string> playerIds, EconomyRules rules)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (playerIds == null) throw new ArgumentNullException(nameof(playerIds));
            TeamId = teamId;
            Side = side;
            foreach (var id in playerIds) _wallets.Add(new PlayerWallet(id, rules.StartMoney, rules.MaxMoney));
            if (_wallets.Count == 0) throw new ArgumentException("Une équipe sans joueur.", nameof(playerIds));
            LossBonus = new LossBonusTracker(rules);
        }

        public string TeamId { get; }
        public Side Side { get; private set; }
        public IReadOnlyList<PlayerWallet> Players => _wallets;
        public LossBonusTracker LossBonus { get; }

        public int TotalMoney
        {
            get
            {
                int total = 0;
                foreach (var wallet in _wallets) total += wallet.Money;
                return total;
            }
        }

        public bool Has(string playerId)
        {
            foreach (var wallet in _wallets)
            {
                if (wallet.PlayerId == playerId) return true;
            }

            return false;
        }

        public PlayerWallet Wallet(string playerId)
        {
            foreach (var wallet in _wallets)
            {
                if (wallet.PlayerId == playerId) return wallet;
            }

            throw new KeyNotFoundException("Joueur absent de " + TeamId + " : " + playerId);
        }

        /// <summary>Nouvelle mi-temps : camp, argent de départ, compteur de défaites réinitialisé.</summary>
        public void StartHalf(Side side, int startMoney)
        {
            Side = side;
            foreach (var wallet in _wallets) wallet.Reset(startMoney);
            LossBonus.ResetForHalf();
        }
    }
}
