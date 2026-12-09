using EM.Sim.Core.Modules;

namespace EM.Sim.Games.CounterStrike
{
    /// <summary>Module Counter-Strike : règles datées par version, économie round par round, format des matchs.</summary>
    public sealed class CounterStrikeModule : IGameModule
    {
        public const string ModuleId = "cs";

        public string Id => ModuleId;

        /// <summary>Nom par défaut du jeu de base (neutre, sans champ de provenance : voir BACKLOG P0 n°7) ; le pack de noms réels affiche le vrai nom.</summary>
        public string DefaultDisplayName => "FPS tactique 5v5";
    }

    public enum Side
    {
        Terrorists = 0,
        CounterTerrorists = 1,
    }

    public static class SideExtensions
    {
        public static Side Opposite(this Side side) => side == Side.Terrorists ? Side.CounterTerrorists : Side.Terrorists;
    }
}
