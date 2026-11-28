using System.Collections.Generic;
using EM.Sim.Games.CounterStrike.Rules;

namespace EM.Sim.Games.CounterStrike.Economy
{
    public readonly struct KillEvent
    {
        public KillEvent(string killerId, string victimId, string weaponId)
        {
            KillerId = killerId;
            VictimId = victimId;
            WeaponId = weaponId;
        }

        public string KillerId { get; }
        public string VictimId { get; }
        public string WeaponId { get; }
    }

    /// <summary>Ce qui s'est passé pendant un round, du point de vue de l'économie.</summary>
    public sealed class RoundResult
    {
        public Side WinnerSide { get; set; }
        public RoundWinCondition Condition { get; set; }

        /// <summary>Poseur de la bombe ; null si elle n'a pas été posée.</summary>
        public string PlanterId { get; set; }

        public string DefuserId { get; set; }
        public List<KillEvent> Kills { get; set; } = new List<KillEvent>();
        public List<string> SurvivorIds { get; set; } = new List<string>();

        public bool BombPlanted => PlanterId != null;
    }
}
