using System;
using System.Globalization;

namespace EM.Sim.Games.CounterStrike.Economy
{
    /// <summary>Faut-il jouer le round ou sauver son arme pour préserver l'économie du round suivant ?</summary>
    public static class SaveAdvisor
    {
        /// <param name="winChance">0..1 : chance estimée de gagner le round dans la situation actuelle.</param>
        /// <param name="equipmentValue">Valeur de l'équipement que le joueur peut ramener.</param>
        /// <param name="forfeitedLossBonus">Bonus de défaite perdu en survivant (T au temps écoulé) ; 0 sinon.</param>
        public static RoundEndDecision Decide(double winChance, int equipmentValue, int forfeitedLossBonus, BuyPolicy policy, out string reason)
        {
            if (policy == null) throw new ArgumentNullException(nameof(policy));
            if (winChance >= policy.SaveBelowWinChance)
            {
                reason = string.Format(CultureInfo.InvariantCulture, "chance de gagner suffisante ({0:0%}) : on joue", winChance);
                return RoundEndDecision.Play;
            }

            int netValue = equipmentValue - forfeitedLossBonus;
            if (netValue < policy.MinEquipmentValueToSave)
            {
                reason = "rien d'assez précieux à sauver (" + netValue + " $ nets) : on joue";
                return RoundEndDecision.Play;
            }

            reason = string.Format(CultureInfo.InvariantCulture, "save : {0:0%} de chance de gagner, {1} $ d'équipement à préserver", winChance, netValue);
            return RoundEndDecision.Save;
        }
    }
}
