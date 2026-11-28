using System;

namespace EM.Sim.Games.CounterStrike.Economy
{
    /// <summary>Argent d'un joueur pendant un match, toujours borné par le plafond de la version.</summary>
    public sealed class PlayerWallet
    {
        private readonly int _maxMoney;

        public PlayerWallet(string playerId, int startMoney, int maxMoney)
        {
            if (string.IsNullOrEmpty(playerId)) throw new ArgumentException("Identifiant de joueur manquant.", nameof(playerId));
            if (maxMoney < 0) throw new ArgumentOutOfRangeException(nameof(maxMoney));
            PlayerId = playerId;
            _maxMoney = maxMoney;
            Reset(startMoney);
        }

        public string PlayerId { get; }
        public int Money { get; private set; }

        /// <summary>Crédite en respectant le plafond ; renvoie le montant réellement crédité.</summary>
        public int Credit(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            int applied = Math.Min(amount, _maxMoney - Money);
            Money += applied;
            return applied;
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (amount > Money) return false;
            Money -= amount;
            return true;
        }

        public void Reset(int money)
        {
            if (money < 0) throw new ArgumentOutOfRangeException(nameof(money));
            Money = Math.Min(money, _maxMoney);
        }
    }
}
