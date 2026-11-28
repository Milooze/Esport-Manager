using System;
using System.Collections.Generic;

namespace EM.Sim.Games.CounterStrike.Rules
{
    public enum LossBonusAfterWin
    {
        /// <summary>Une victoire remet le compteur de défaites consécutives à zéro.</summary>
        Reset = 0,

        /// <summary>Une victoire retire un seul palier au compteur.</summary>
        DecrementOne = 1,
    }

    public enum RoundWinCondition
    {
        Elimination = 0,
        BombDetonated = 1,
        BombDefused = 2,
        TimeExpired = 3,
    }

    public sealed class WinReward
    {
        public RoundWinCondition Condition { get; set; }
        public int Amount { get; set; }
    }

    public sealed class CategoryKillReward
    {
        public ItemCategory Category { get; set; }
        public int Amount { get; set; }
    }

    /// <summary>
    /// Barème économique d'une version du jeu. Toutes les valeurs viennent de Data/eras/rulesets :
    /// aucune n'est écrite dans le code du moteur.
    /// </summary>
    public sealed class EconomyRules
    {
        public int StartMoney { get; set; }
        public int MaxMoney { get; set; }

        /// <summary>Paliers du bonus de défaite ; index 0 = premier palier. Un seul palier = montant fixe.</summary>
        public List<int> LossBonusLadder { get; set; } = new List<int>();

        public LossBonusAfterWin LossBonusAfterWin { get; set; }

        /// <summary>Paliers déjà comptés au début de chaque mi-temps.</summary>
        public int StartingLossCount { get; set; }

        /// <summary>
        /// Plafond du compteur de défaites appliqué après chaque versement (4 depuis le 14 mai 2019 : une équipe au
        /// bonus maximal qui gagne un round redescend d'un palier à sa défaite suivante). null = pas de plafond
        /// distinct du barème.
        /// </summary>
        public int? LossCountCapAfterPayout { get; set; }

        public List<WinReward> WinRewards { get; set; } = new List<WinReward>();

        /// <summary>Versé à chaque T quand la bombe a été posée mais que le round est perdu.</summary>
        public int PlantBonusOnLoss { get; set; }

        /// <summary>Prime personnelle du poseur.</summary>
        public int PlanterReward { get; set; }

        /// <summary>Prime personnelle du désamorceur.</summary>
        public int DefuserReward { get; set; }

        /// <summary>Si vrai, les T survivants d'un round perdu au temps, sans pose, ne touchent pas le bonus de défaite.</summary>
        public bool NoLossBonusForTSurvivorsOnTimeExpiry { get; set; }

        /// <summary>Prime d'élimination par défaut de chaque catégorie d'arme.</summary>
        public List<CategoryKillReward> KillRewards { get; set; } = new List<CategoryKillReward>();

        /// <summary>Argent de départ de chaque mi-temps de prolongation.</summary>
        public int OvertimeStartMoney { get; set; }

        public int WinRewardFor(RoundWinCondition condition)
        {
            foreach (var reward in WinRewards)
            {
                if (reward.Condition == condition) return reward.Amount;
            }

            throw new KeyNotFoundException("Aucune prime de victoire pour " + condition);
        }

        public bool HasKillReward(ItemCategory category)
        {
            foreach (var reward in KillRewards)
            {
                if (reward.Category == category) return true;
            }

            return false;
        }

        public int KillRewardFor(ItemCategory category)
        {
            foreach (var reward in KillRewards)
            {
                if (reward.Category == category) return reward.Amount;
            }

            throw new KeyNotFoundException("Aucune prime d'élimination pour la catégorie " + category);
        }

        /// <summary>Bonus pour un compteur de défaites donné (1 = premier palier ; au-delà du barème, le dernier palier).</summary>
        public int LossBonusForCount(int lossCount)
        {
            if (lossCount <= 0) return 0;
            int index = Math.Min(lossCount, LossBonusLadder.Count) - 1;
            return LossBonusLadder[index];
        }

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (StartMoney < 0) errors.Add("argent de départ négatif");
            if (MaxMoney < StartMoney) errors.Add("plafond inférieur à l'argent de départ");
            if (LossBonusLadder == null || LossBonusLadder.Count == 0)
            {
                errors.Add("barème du bonus de défaite vide");
            }
            else if (StartingLossCount < 0 || StartingLossCount >= LossBonusLadder.Count)
            {
                errors.Add("compteur de défaites initial hors du barème");
            }

            if (LossCountCapAfterPayout.HasValue && LossBonusLadder != null
                && (LossCountCapAfterPayout.Value < 1 || LossCountCapAfterPayout.Value > LossBonusLadder.Count))
            {
                errors.Add("plafond du compteur de défaites hors du barème");
            }

            foreach (RoundWinCondition condition in Enum.GetValues(typeof(RoundWinCondition)))
            {
                bool found = false;
                foreach (var reward in WinRewards) found |= reward.Condition == condition;
                if (!found) errors.Add("prime de victoire manquante : " + condition);
            }

            if (OvertimeStartMoney < 0) errors.Add("argent de prolongation négatif");
            return errors;
        }
    }
}
