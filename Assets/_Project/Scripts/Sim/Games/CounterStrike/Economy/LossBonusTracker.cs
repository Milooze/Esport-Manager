using System;
using EM.Sim.Games.CounterStrike.Rules;

namespace EM.Sim.Games.CounterStrike.Economy
{
    /// <summary>Compteur de défaites consécutives d'une équipe et bonus associé (paliers, remise à zéro ou décrément).</summary>
    public sealed class LossBonusTracker
    {
        private readonly EconomyRules _rules;

        public LossBonusTracker(EconomyRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            ResetForHalf();
        }

        public int LossCount { get; private set; }

        /// <summary>La prochaine défaite paierait le palier maximal : une eco ne ferait plus monter le bonus.</summary>
        public bool IsMaxed => NextLossBonus >= _rules.LossBonusLadder[_rules.LossBonusLadder.Count - 1];

        /// <summary>Bonus que l'équipe toucherait si elle perdait le prochain round.</summary>
        public int NextLossBonus => _rules.LossBonusForCount(Math.Min(LossCount + 1, _rules.LossBonusLadder.Count));

        /// <summary>Enregistre une défaite et renvoie le bonus dû.</summary>
        public int RegisterLoss()
        {
            LossCount = Math.Min(LossCount + 1, _rules.LossBonusLadder.Count);
            int bonus = _rules.LossBonusForCount(LossCount);
            if (_rules.LossCountCapAfterPayout.HasValue) LossCount = Math.Min(LossCount, _rules.LossCountCapAfterPayout.Value);
            return bonus;
        }

        public void RegisterWin()
        {
            LossCount = _rules.LossBonusAfterWin == LossBonusAfterWin.Reset ? 0 : Math.Max(LossCount - 1, 0);
        }

        public void ResetForHalf() => LossCount = _rules.StartingLossCount;
    }
}
